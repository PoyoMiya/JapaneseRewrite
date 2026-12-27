using HarmonyLib;
using OWML.Common;
using OWML.ModHelper;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

// namespace は、ご自分のプロジェクト名に合わせてください。
namespace JapaneseRewrite
{
    public class JapaneseRewrite : ModBehaviour
    {
        public static JapaneseRewrite Instance;

        // ================= 設定(MODの設定画面で個別にオン・オフ) =================
        // 既定値は翻訳チェック機能だけオフ、ほかはオン。default-config.json に無い項目も既定値で扱う。
        // 「再起動後に反映」の項目は、起動時の値をゲーム終了まで使う(途中で切り替えると表示が混ざるため)
        private static bool OptTranslation = true;   // MODの翻訳文を使う(オフなら公式の日本語訳)      … すぐ反映
        private static bool OptClassic = false;     // 古典SF風翻訳(MODの翻訳を Translation_ClassicSF.xml に替える) … すぐ反映
        private static bool OptSwitchKey = false;    // 翻訳チェック機能(キーで表示を切り替える)         … すぐ反映
        private static Key _switchKey = Key.F9;      // 翻訳チェック機能のキー(設定で選ぶ)               … すぐ反映
        private static bool OptScrollPrompt = true;  // フォントの修正に含む：航行記録のスクロール案内を常に出す … 再起動後
        private static bool OptFonts = true;         // フォントの修正(以下の項目と、スクロール案内・起動画面の修正もまとめて切り替え) … 再起動後
        private static bool OptConsoleFont = true;   //   操縦席の画面・シグナルスコープの文字をM PLUSに
        private static bool OptLineSpacing = true;   //   行間の補正
        private static bool OptOptionSpacing = true; //   会話の選択肢の間隔の補正
        private static bool OptHudEnglish = true;    //   計器・操縦席の表示を英語版の文字に
        private static bool OptCreditsEnglish = true;//   スタッフロールの英字を英語版のフォントに
        private static bool OptSplash = true;        // フォントの修正に含む：起動時のゲームパッド推奨画面の文字を出す … 再起動後

        private static bool _settingsLoaded;

        private static bool GetOpt(IModConfig c, string key, bool def)
        {
            try
            {
                if (c?.Settings == null || !c.Settings.ContainsKey(key)) return def;
                return c.GetSettingsValue<bool>(key);
            }
            catch { return def; }
        }

        private static Key GetKeyOpt(IModConfig c, string key, Key def)
        {
            try
            {
                if (c?.Settings == null || !c.Settings.ContainsKey(key)) return def;
                var name = c.GetSettingsValue<string>(key);
                return !string.IsNullOrEmpty(name) && Enum.TryParse(name.Trim(), true, out Key k) && k != Key.None ? k : def;
            }
            catch { return def; }
        }

        private void LoadSettings(IModConfig c, bool initial)
        {
            bool needReload = false;
            bool oldTranslation = OptTranslation;
            OptTranslation = GetOpt(c, "translation", true);
            bool oldClassic = OptClassic;
            OptClassic = GetOpt(c, "classicSF", false);
            bool oldSwitch = OptSwitchKey;
            OptSwitchKey = GetOpt(c, "translationCheck", false);
            _switchKey = GetKeyOpt(c, "translationCheckKey", Key.F9);
            if (!initial && oldSwitch && !OptSwitchKey && _mode != (OptTranslation ? 0 : 1))
            {
                // 翻訳チェック機能を切ったら、通常の表示に戻す
                _mode = OptTranslation ? 0 : 1;
                needReload = true;
            }
            if (initial)
            {
                // フォントの修正は1つの設定にまとめている(個々の処理は同じ値で切り替える)
                OptFonts = GetOpt(c, "fonts", true);
                // 以前の「軽微なバグ修正」(スクロール案内・起動画面の文字)もフォントの修正に含める
                OptConsoleFont = OptLineSpacing = OptOptionSpacing = OptHudEnglish = OptCreditsEnglish = OptFonts;
                OptScrollPrompt = OptSplash = OptFonts;
                _settingsLoaded = true;
            }
            else if (oldTranslation != OptTranslation || oldClassic != OptClassic)
            {
                // 翻訳文の切り替えは、言語を設定し直して読み込み直させる
                if (!OptTranslation && _mode == 0) _mode = 1;
                if (OptTranslation && _mode == 1) _mode = 0;
                needReload = true;
            }
            if (needReload) ReloadTranslation();
        }

        // MODの設定画面で値が変わったとき(と、読み込み時)にOWMLから呼ばれる
        public override void Configure(IModConfig config)
        {
            LoadSettings(config, !_settingsLoaded);
        }

        // assets/Translation.xml の中身(起動時に1度だけ読み込む)
        private static string _xml;

        // assets/Translation_ClassicSF.xml の中身(古典SF風翻訳。無ければ通常のMOD訳を使う)
        private static string _xmlClassic;

        // 今のMOD訳(古典SF風がオンで、ファイルがあればそちら)
        private static string ModXml => OptClassic && _xmlClassic != null ? _xmlClassic : _xml;

        // 差し替えたフォントに付ける目印(二重の差し替えを防ぐ)
        private const string FontTag = "_JapaneseRewrite";

        // 基本フォント名が空、または見つからない場合に、上から順に試すフォント
        private static readonly string[] FallbackFonts =
        {
            "Yu Gothic UI", "Yu Gothic", "Meiryo UI", "Meiryo", "BIZ UDGothic", "MS Gothic"
        };

        // 基本フォント(用途を判定できない文字に使う)
        private const string BaseFontName = "Murecho-Medium";

        // 英語版の元フォント名(の一部) → 用途と、その用途に使う同梱フォント
        private static readonly (string Key, string Label, string FontName)[] Categories =
        {
            ("Brandon",     "会話",                       "Murecho-Medium"),
            ("SpaceMono-Bold", "船のログ・船の表示(太字)",   "MPLUS1Code-Bold"),   // 上から順に判定するので、太字を先に置く
            ("SpaceMono",   "船のログ・船の表示・翻訳ツール", "MPLUS1Code-Medium"),
            ("SerifGothic", "メニュー・見出し・ゲームオーバー", "Murecho-SemiBold"),
        };

        // 会話の選択肢どうしの間隔(日本語のとき)。ゲーム本来の値は 30
        // 選択肢1つの高さは Murecho の行の高さ(約47)になるため、間隔を負にして
        // 選択肢の並びの間隔を、相手の台詞の行の間隔にそろえる。
        // 本文の行間(MinLinePitch)と同じ間隔になるよう、文字サイズ32・選択肢の高さ47を基準に計算する
        private const float OptionSpacing = MinLinePitch * 32f - 47f;

        // assets/jpfonts(アセットバンドル)に同梱したフォント。名前 → フォント
        private static readonly Dictionary<string, Font> _bundleFonts = new Dictionary<string, Font>();

        // 作成済みのフォント((名前, 大きさ) → フォント)。毎回作り直さないための保管所
        private static readonly Dictionary<string, Font> _fontCache = new Dictionary<string, Font>();

        // 用途ごとのフォント名(設定から読む)。空なら基本フォントのまま
        private static readonly Dictionary<string, string> _categoryFontNames = new Dictionary<string, string>();

        private static string[] _installedFonts = new string[0];

        private void Start()
        {
            Instance = this;
            if (!_settingsLoaded) LoadSettings(ModHelper.Config, true);
            if (!OptTranslation) _mode = 1;

            // ---- 翻訳テキスト ----
            var path = Path.Combine(ModHelper.Manifest.ModFolderPath, "assets", "Translation.xml");
            if (File.Exists(path)) _xml = File.ReadAllText(path);
            else ModHelper.Console.WriteLine("Translation.xml が見つかりません: " + path, MessageType.Error);

            var pathClassic = Path.Combine(ModHelper.Manifest.ModFolderPath, "assets", "Translation_ClassicSF.xml");
            if (File.Exists(pathClassic)) _xmlClassic = File.ReadAllText(pathClassic);
            else if (OptClassic) ModHelper.Console.WriteLine("Translation_ClassicSF.xml が見つからないため、古典SF風翻訳は使えません: " + pathClassic, MessageType.Warning);

            // 原文(英語)の表示用。無ければ、切り替えで英語は選べない
            var enPath = Path.Combine(ModHelper.Manifest.ModFolderPath, "assets", "Translation_en.xml");
            if (File.Exists(enPath)) _enXml = File.ReadAllText(enPath);
            else if (OptSwitchKey) ModHelper.Console.WriteLine("Translation_en.xml が見つからないため、英語原文には切り替えられません: " + enPath, MessageType.Warning);

            var harmony = new Harmony("Author.JapaneseRewrite");
            harmony.PatchAll(Assembly.GetExecutingAssembly());
            PatchCachedTexts(harmony);
            PatchOptionCursor(harmony);

            // ---- フォント ----
            _installedFonts = Font.GetOSInstalledFontNames();
            LoadBundleFonts();
            if (OptFonts)
            {
                InitCategoryFonts();
                CheckGlyphCoverage();
                ReplaceJapaneseFonts();
            }

            LoadManager.OnCompleteSceneLoad += (from, to) =>
            {
                ForgetDestroyedTexts();
                if (OptFonts) ReplaceJapaneseFonts();
                if (OptSplash) FixGamepadSplashFont();
            };
            if (OptSplash) FixGamepadSplashFont();

            // すでに日本語で起動している場合は、言語を設定し直して、テキストとフォントを反映させる
            var tt = TextTranslation.Get();
            if (tt != null && tt.GetLanguage() == TextTranslation.Language.JAPANESE)
            {
                // 起動直後はプロファイル画面がまだ準備できておらず、ゲーム側の言語変更の通知が
                // NullReferenceException を出す(表示には影響しない)。ログを汚さないよう握りつぶす
                try { tt.SetLanguage(TextTranslation.Language.JAPANESE); }
                catch (NullReferenceException) { }
            }
        }

        // 場面が替わって消えた文字要素の控えを捨てる(残しておくと、遊び続けるうちにメモリーが増えていく)
        private static void ForgetDestroyedTexts()
        {
            try
            {
                Forget(_origOptionSpacing);
                Forget(_keepOfficialCache);
                Forget(_origByText);
                Forget(_origSizeByText);
                Forget(_rawLineSpacing);
                Forget(_inHudCache);
                Forget(_gameFontBeforeForce);
                _forcedOriginal.RemoveWhere(t => t == null);
                _pinnedFontTexts.RemoveWhere(t => t == null);
            }
            catch (Exception e)
            {
                Instance?.ModHelper.Console.WriteLine("消えた文字の控えを整理できませんでした: " + e.Message, MessageType.Warning);
            }
        }

        private static void Forget<TKey, TValue>(Dictionary<TKey, TValue> map) where TKey : UnityEngine.Object
        {
            // Unity では、消えたものは null と等しいと判定される
            foreach (var key in map.Keys.Where(k => (UnityEngine.Object)k == null).ToList()) map.Remove(key);
        }

        // ================= 用途ごとのフォント =================

        private void InitCategoryFonts()
        {
            foreach (var c in Categories)
            {
                if (FontExists(c.FontName)) _categoryFontNames[c.Key] = c.FontName;
                else ModHelper.Console.WriteLine($"{c.Label}のフォント「{c.FontName}」が見つかりません。基本フォントを使います。", MessageType.Warning);
            }
        }

        // Murecho に無いが、航行記録とノマイの文章(M PLUS 1 Code で表示)にしか出てこない文字。警告の対象から外す
        private const string NotShownInMurecho = "覗頸叶稀拮穿劫";

        // 同梱フォントごとに、翻訳文で使っている日本語の文字のうち、収録されていないものを調べる。
        // 収録されていない文字は、Unity が Windows の別のフォントから字形を借りて表示するため、その文字だけ見た目が変わる。
        // 欠けている文字があるときだけ、警告を出す。
        private void CheckGlyphCoverage()
        {
            if (_xml == null) return;
            try
            {
                var chars = new HashSet<char>((_xml + (_xmlClassic ?? "")).Where(c => c >= '\u3000' && !char.IsSurrogate(c)));
                var names = new[] { BaseFontName }.Concat(Categories.Select(c => c.FontName)).Distinct();
                foreach (var name in names)
                {
                    if (!_bundleFonts.TryGetValue(name, out var font)) continue;
                    // Murecho に無くても、Murecho では表示しない文字は数えない
                    bool murecho = name.StartsWith("Murecho");
                    var missing = chars.Where(c => !font.HasCharacter(c) && !(murecho && NotShownInMurecho.IndexOf(c) >= 0)).OrderBy(c => c).ToList();
                    if (missing.Count == 0) continue;
                    ModHelper.Console.WriteLine(
                        $"「{name}」に無い文字 {missing.Count}字(別のフォントで代わりに表示されます): {new string(missing.ToArray())}",
                        MessageType.Warning);
                }
            }
            catch (Exception e)
            {
                ModHelper.Console.WriteLine("文字の収録状況の確認で例外: " + e.Message, MessageType.Warning);
            }
        }

        // ================= 会話の選択肢の間隔 =================
        // ゲームは選択肢の入れ物(OptionsRoot)に、選択肢どうしの間隔 30 を設定している。
        // 公式のAXISは行の高さが文字の大きさとほぼ同じだが、Murecho は行の上下にゆとりがある(文字 32 に対し行 46)。
        // その分だけ選択肢の間が広く見えるため、日本語のときだけ間隔を詰めて、公式の見た目に近づける。
        private static readonly Dictionary<VerticalLayoutGroup, float> _origOptionSpacing = new Dictionary<VerticalLayoutGroup, float>();

        private static void AdjustOptionSpacing(Text t)
        {
            var parent = t.transform.parent;
            if (parent == null || parent.name != "OptionsRoot") return;
            var vg = parent.GetComponent<VerticalLayoutGroup>();
            if (vg == null) return;

            if (!_origOptionSpacing.ContainsKey(vg)) _origOptionSpacing[vg] = vg.spacing;
            float want = (IsJapanese() && OptFonts && OptOptionSpacing) ? OptionSpacing : _origOptionSpacing[vg];
            if (Mathf.Approximately(vg.spacing, want)) return;

            vg.spacing = want;
            LayoutRebuilder.MarkLayoutForRebuild(parent as RectTransform);
        }

        // ---- 選択肢のカーソル(ボタンの絵と矢印)の高さ ----
        // カーソルは公式フォントの行の高さに合わせた位置に置かれている。Murecho は行の上のゆとりが広く、
        // その分だけ文字が下がるので、カーソルも同じだけ下げて、1行目の文字の中心にそろえる。
        // 値は文字サイズ32のときのもの(1080p の画面で測った、文字とカーソルの中心の差)。大きくすると下がる
        private const float OptionCursorDrop = 8.4f;

        // カーソルは選択が変わるたびにここを通るので、その時に位置を合わせる
        private static void OnOptionSelected(Component __instance)
        {
            try
            {
                var text = __instance.GetComponentInChildren<Text>(true);
                if (text == null) return;
                float drop = IsJapanese() && OptFonts && OptOptionSpacing ? OptionCursorDrop * text.fontSize / 32f : 0f;

                foreach (var g in __instance.GetComponentsInChildren<Graphic>(true))
                {
                    if (g is Text || g.transform == __instance.transform || text.transform.IsChildOf(g.transform)) continue;
                    // 絵の中に絵が入っているときは、外側だけ動かす(二重に動かさない)
                    var outer = g.transform.parent == null ? null : g.transform.parent.GetComponentInParent<Graphic>();
                    if (outer != null && !(outer is Text) && outer.transform != __instance.transform
                        && outer.transform.IsChildOf(__instance.transform)) continue;

                    var rt = g.rectTransform;
                    var tag = g.GetComponent<OrigPosTag>();
                    if (tag == null)
                    {
                        if (drop == 0f) continue;
                        tag = g.gameObject.AddComponent<OrigPosTag>();
                        tag.y = rt.anchoredPosition.y;
                    }
                    float want = tag.y - drop;
                    if (!Mathf.Approximately(rt.anchoredPosition.y, want))
                        rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, want);
                }
            }
            catch (Exception e)
            {
                Instance?.ModHelper.Console.WriteLine("選択肢のカーソルの位置を合わせられませんでした: " + e.Message, MessageType.Warning);
            }
        }

        private void PatchOptionCursor(Harmony harmony)
        {
            try
            {
                harmony.Patch(AccessTools.Method(typeof(DialogueOptionUI), "SetSelected"),
                    postfix: new HarmonyMethod(AccessTools.Method(typeof(JapaneseRewrite), nameof(OnOptionSelected))));
            }
            catch (Exception e)
            {
                ModHelper.Console.WriteLine("選択肢のカーソルの調整を準備できませんでした: " + e.Message, MessageType.Warning);
            }
        }

        // ================= 同梱フォント =================

        private void LoadBundleFonts()
        {
            var bundlePath = Path.Combine(ModHelper.Manifest.ModFolderPath, "assets", "jpfonts");
            if (!File.Exists(bundlePath)) return;

            try
            {
                var bundle = ModHelper.Assets.LoadBundle("assets/jpfonts");
                foreach (var font in bundle.LoadAllAssets<Font>())
                {
                    _bundleFonts[font.name] = font;
                }
            }
            catch (Exception e)
            {
                ModHelper.Console.WriteLine("同梱フォントの読み込みに失敗しました: " + e.Message, MessageType.Error);
            }
        }

        private static bool FontExists(string name) => _bundleFonts.ContainsKey(name) || _installedFonts.Contains(name);

        // 名前と大きさからフォントを得る。同梱フォントを優先し、無ければWindowsのフォントから作る
        private static Font GetFont(string name, int size)
        {
            if (_bundleFonts.TryGetValue(name, out var bundled)) return bundled;

            var key = name + "@" + size;
            if (_fontCache.TryGetValue(key, out var cached) && cached != null) return cached;

            var font = Font.CreateDynamicFontFromOSFont(name, size);
            font.name = name + FontTag;
            _fontCache[key] = font;
            return font;
        }

        // ================= 基本フォント(4つの枠)の差し替え =================

        private void ReplaceJapaneseFonts()
        {
            var tt = TextTranslation.Get();
            if (tt == null) return;

            string fontName = ChooseBaseFontName();
            if (fontName == null) return;

            // 言語選択欄など(各言語の文字を表示する場所)は、同梱フォントでは文字が足りないため、
            // 多言語の文字を補えるWindowsのフォントを使う
            string langFontName = FallbackFonts.FirstOrDefault(n => _installedFonts.Contains(n)) ?? fontName;

            int ja = (int)TextTranslation.Language.JAPANESE;
            int count = ReplaceAt(tt.m_fonts, ja, fontName, "m_fonts")
                      + ReplaceAt(tt.m_dynamicFonts, ja, fontName, "m_dynamicFonts")
                      + ReplaceAt(tt.m_languageFonts, ja, langFontName, "m_languageFonts")
                      + ReplaceAt(tt.m_gameOverFonts, ja, fontName, "m_gameOverFonts");

            if (count > 0)
            {
                if (tt.GetLanguage() == TextTranslation.Language.JAPANESE)
                {
                    // 起動直後はプロファイル画面などがまだ準備できておらず、ゲーム側の言語変更の通知が
                    // NullReferenceException を出す(ゲーム側の処理の空振りで、表示には影響しない)。ログを汚さないよう握りつぶす
                    try { tt.SetLanguage(TextTranslation.Language.JAPANESE); }
                    catch (NullReferenceException) { }
                }
            }
        }

        private string ChooseBaseFontName()
        {
            var candidates = new[] { BaseFontName }.Concat(FallbackFonts);
            string chosen = candidates.FirstOrDefault(FontExists);

            if (chosen != BaseFontName)
                ModHelper.Console.WriteLine($"基本フォント「{BaseFontName}」が見つかりません。assets/jpfonts が入っているか確認してください。", MessageType.Warning);
            if (chosen == null)
                ModHelper.Console.WriteLine("日本語フォントが見つかりません。", MessageType.Error);
            return chosen;
        }

        private int ReplaceAt(Font[] fonts, int index, string fontName, string label)
        {
            if (fonts == null || index < 0 || index >= fonts.Length) return 0;

            var original = fonts[index];
            if (original != null && (original.name.EndsWith(FontTag) || _bundleFonts.ContainsValue(original))) return 0;

            switch (label)
            {
                case "m_fonts": _offStatic = original; break;
                case "m_dynamicFonts": _offDynamic = original; break;
                case "m_languageFonts": _offLang = original; break;
                case "m_gameOverFonts": _offGameOver = original; break;
            }

            int size = (original != null && original.fontSize > 0) ? original.fontSize : 32;
            fonts[index] = GetFont(fontName, size);
            return 1;
        }

        // ================= 公式のまま表示する場所 =================
        // 英語版でこのフォントを使っていた文字は、MODのフォントに替えず、公式の日本語フォント(AXIS)と、
        // 公式と同じ大きさの計算で表示する(バニラのまま)。VCR OSD Mono は、シグナルスコープや操縦席の画面の文字。
        private static readonly string[] KeepOfficialFonts = { "VCR" };

        // 上の場所に使う同梱フォント。大きさや位置の計算は公式のまま、フォントだけをこれに替える。
        // 同梱されていなければ、公式の日本語フォントで表示する
        private const string ConsoleFontName = "MPLUS1Code-Medium-Console";
        private static Font ConsoleFont => OptFonts && OptConsoleFont && _bundleFonts.TryGetValue(ConsoleFontName, out var f) ? f : null;

        // 同梱フォントに替えた文字の大きさを、公式の見た目に合わせる。
        // VCR OSD Mono と公式のAXISは静的フォントで、文字要素の「文字サイズ」に関係なく、フォント固有の大きさで描かれる。
        // 動的フォントは文字サイズどおりに描かれるので、元の文字サイズのままだと極小になる。
        // 公式のAXISの固有の大きさを文字サイズにすれば、公式と同じ見た目の大きさになる
        private static void FitConsoleFont(Text text, Font orig, Font newFont = null)
        {
            if (text == null) return;
            var cf = ConsoleFont;
            if (cf != null && !cf.dynamic) return; // 静的フォントなら公式と同じ扱いで、大きさは変えない
            if (orig != null && !orig.dynamic && _offStatic != null && !_offStatic.dynamic && _offStatic.fontSize > 0)
            {
                if (text.fontSize != _offStatic.fontSize) text.fontSize = _offStatic.fontSize;
            }
            var applier = text.GetComponent<TextStyleApplier>();
            if (applier != null)
            {
                applier.font = newFont ?? text.font;
                applier.fixedWidth = text.fontSize;
            }
        }

        // 差し替える前の、公式の日本語フォント
        private static Font _offStatic, _offDynamic, _offLang, _offGameOver;

        private static readonly Dictionary<Text, bool> _keepOfficialCache = new Dictionary<Text, bool>();

        private static bool IsKeepOfficial(Text t, Font orig)
        {
            if (t == null) return false;
            if (_keepOfficialCache.TryGetValue(t, out var v)) return v;
            if (orig == null) return false; // 元フォントがまだ分からない間は決めない
            v = KeepOfficialFonts.Any(k => orig.name.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0);
            _keepOfficialCache[t] = v;
            return v;
        }

        // MODのフォントが渡されたら、同じ枠の公式フォントに戻す
        private static Font ToOfficial(Font f)
        {
            if (f == null) return f;
            var tt = TextTranslation.Get();
            if (tt == null) return f;
            int ja = (int)TextTranslation.Language.JAPANESE;
            if (tt.m_fonts != null && ja < tt.m_fonts.Length && f == tt.m_fonts[ja] && _offStatic != null) return _offStatic;
            if (tt.m_dynamicFonts != null && ja < tt.m_dynamicFonts.Length && f == tt.m_dynamicFonts[ja] && _offDynamic != null) return _offDynamic;
            if (tt.m_gameOverFonts != null && ja < tt.m_gameOverFonts.Length && f == tt.m_gameOverFonts[ja] && _offGameOver != null) return _offGameOver;
            if (tt.m_languageFonts != null && ja < tt.m_languageFonts.Length && f == tt.m_languageFonts[ja] && _offLang != null) return _offLang;
            if (IsOurFont(f) && _offDynamic != null) return f.dynamic ? _offDynamic : (_offStatic ?? _offDynamic);
            return f;
        }

        // ゲームのフォント管理が割り当てを終えた直後に、対象の文字だけ、公式と同じ計算でやり直す
        private static readonly FieldInfo ContainerListField = AccessTools.Field(typeof(FontAndLanguageController), "_textContainerList");

        [HarmonyPatch(typeof(FontAndLanguageController), "InitializeFont")]
        public static class Patch_InitializeFont_KeepOfficial
        {
            public static void Postfix(FontAndLanguageController __instance)
            {
                try
                {
                    if (!IsJapanese() || !OptFonts) return; // フォントを差し替えていなければ、もともと公式のまま
                    var list = ContainerListField?.GetValue(__instance) as System.Collections.IList;
                    if (list == null) return;

                    foreach (var item in list)
                    {
                        var ty = item.GetType();
                        var text = ty.GetField("textElement").GetValue(item) as Text;
                        var origForCheck = ty.GetField("originalFont").GetValue(item) as Font;
                        if (text == null || !IsKeepOfficial(text, origForCheck)) continue;

                        bool isLang = (bool)ty.GetField("isLanguageFont").GetValue(item);
                        bool isGameOver = (bool)ty.GetField("isGameOverFont").GetValue(item);
                        bool shouldScale = (bool)ty.GetField("shouldScale").GetValue(item);
                        bool useDefaultSpacing = (bool)ty.GetField("useDefaultLineSpacing").GetValue(item);
                        var originalFont = ty.GetField("originalFont").GetValue(item) as Font;
                        float originalSpacing = (float)ty.GetField("originalSpacing").GetValue(item);
                        int originalFontSize = (int)ty.GetField("originalFontSize").GetValue(item);
                        var originalScale = (Vector3)ty.GetField("originalScale").GetValue(item);
                        var originalSizeDelta = (Vector2)ty.GetField("originalSizeDelta").GetValue(item);
                        if (originalFont == null) continue;

                        // 同梱のコンソール用フォントが静的フォントなら、公式のAXISの代わりにそれで公式と同じ計算をする。
                        // 動的フォントなら、計算は公式のAXISで行い、あとでフォントだけ替える
                        var cf = ConsoleFont;
                        bool cfStatic = cf != null && !cf.dynamic && !isLang && !isGameOver;
                        Font font = cfStatic ? cf : isLang ? _offLang : isGameOver ? _offGameOver : (originalFont.dynamic ? _offDynamic : _offStatic);
                        if (font == null) continue;

                        _inSetter = true;
                        try
                        {
                            if (isGameOver)
                            {
                                text.font = font;
                            }
                            else if (font.dynamic || originalFont == font)
                            {
                                text.font = font;
                                text.fontSize = TextTranslation.GetModifiedFontSize(originalFontSize);
                                text.rectTransform.localScale = originalScale;
                                text.rectTransform.sizeDelta = originalSizeDelta;
                                text.lineSpacing = (useDefaultSpacing && originalFont != font) ? TextTranslation.GetDefaultFontSpacing() : originalSpacing;
                            }
                            else
                            {
                                // 公式の「静的フォント」の計算(FontAndLanguageController.InitializeFont と同じ)
                                int modified = TextTranslation.GetModifiedFontSize(font.fontSize);
                                text.font = font;
                                if (shouldScale)
                                {
                                    text.fontSize = modified;
                                    Vector3 localScale = originalScale * ((float)originalFontSize / modified);
                                    text.rectTransform.localScale = localScale;
                                    text.rectTransform.sizeDelta = new Vector2(
                                        originalSizeDelta.x * originalScale.x / localScale.x,
                                        originalSizeDelta.y * originalScale.y / localScale.y);
                                }
                                else
                                {
                                    text.fontSize = TextTranslation.GetModifiedFontSize(originalFontSize);
                                }
                                text.lineSpacing = useDefaultSpacing ? TextTranslation.GetDefaultFontSpacing() : originalSpacing;
                            }
                        }
                        finally { _inSetter = false; }

                        // 計算が済んだら、文字の大きさと拡大率はそのままに、フォントだけ同梱のものに替える。
                        // VCR OSD Mono(静的フォント)の文字サイズは見た目の大きさと一致しないため、
                        // 元の文字サイズから計算すると極小になる。公式のAXISで出した大きさを引き継げば、見た目がそろう
                        if (ConsoleFont != null && !cfStatic && !isLang && !isGameOver)
                        {
                            _inSetter = true;
                            try { text.font = ConsoleFont; } finally { _inSetter = false; }
                            FitConsoleFont(text, originalFont);
                            text.SetAllDirty();
                            continue;
                        }

                        var applier = text.GetComponent<TextStyleApplier>();
                        if (applier != null)
                        {
                            applier.font = text.font;
                            applier.fixedWidth = text.font.fontSize; // 公式の日本語と同じ
                        }
                        text.SetAllDirty();
                    }
                }
                catch (Exception e)
                {
                    Instance?.ModHelper.Console.WriteLine("公式のまま表示する処理で例外: " + e.Message, MessageType.Warning);
                }
            }
        }

        // ================= 用途ごとのフォントの振り分け =================
        // Unityの文字要素(Text)のフォント設定そのものに割り込む。
        // 文字要素が最初に持っていたフォント(=英語版のフォント)を覚えておき、日本語のときは、その用途のフォントに置き換える。
        // ゲームのフォント管理を通らない文字(会話など)も、ここで拾える。

        // 文字要素 → 英語版の元フォント
        private static readonly Dictionary<Text, Font> _origByText = new Dictionary<Text, Font>();
        private static bool _inSetter;

        private static bool IsOurFont(Font f) => f != null && (f.name.EndsWith(FontTag) || _bundleFonts.ContainsValue(f));

        private static bool IsJapanese()
        {
            var tt = TextTranslation.Get();
            return tt != null && tt.GetLanguage() == TextTranslation.Language.JAPANESE;
        }

        // 文字要素の元フォントを記録する(最初に見たときのフォント)。MODが作った文字は対象外
        // 文字要素 → 元の文字サイズ(プレハブに設定されていた値)
        private static readonly Dictionary<Text, int> _origSizeByText = new Dictionary<Text, int>();

        private static Font RecordOriginal(Text text, Font current)
        {
            if (_origByText.TryGetValue(text, out var orig)) return orig;

            // 航行記録の項目などは、ひな形を複製して作られる。ひな形のフォントを差し替えた後に複製されると、
            // 複製はすでに日本語フォントを持っていて、元フォントが分からなくなる。
            // そこで、元フォントを目印の部品(OrigFontTag)に書いておく。部品は複製にもそのまま引き継がれる。
            var tag = text.GetComponent<OrigFontTag>();
            if (tag != null && tag.font != null)
            {
                _origByText[text] = tag.font;
                _origSizeByText[text] = tag.size;
                return tag.font;
            }

            if (current == null || IsOurFont(current)) return null;
            _origByText[text] = current;
            _origSizeByText[text] = text.fontSize;
            try
            {
                if (tag == null) tag = text.gameObject.AddComponent<OrigFontTag>();
                tag.font = current;
                tag.size = text.fontSize;
            }
            catch { }
            return current;
        }

        // ===== 文字の実際の高さで、大きさを合わせる =====
        // 静的(ビットマップ)フォントの中には、名目のサイズより文字の形が大きく作られているもの(VCR OSD Mono など)がある。
        // 動的フォントに替えると、同じ文字サイズでも見た目が小さくなるため、「M」の実際の高さを比べて文字サイズを計算し直す。
        // 普通の作りのフォントは比率がほぼ1なので、変えない。
        private static float GlyphHeight(Font font, char c, int size)
        {
            if (font == null) return 0f;
            CharacterInfo ci;
            if (font.dynamic)
            {
                font.RequestCharactersInTexture(c.ToString(), size);
                if (!font.GetCharacterInfo(c, out ci, size)) return 0f;
            }
            else
            {
                if (!font.GetCharacterInfo(c, out ci)) return 0f;
            }
            return Mathf.Abs(ci.glyphHeight);
        }

        private static float MeasureRef(Font font, int size, out char used)
        {
            foreach (var c in new[] { 'M', 'A', '0', 'E' })
            {
                var h = GlyphHeight(font, c, size);
                if (h > 0f) { used = c; return h; }
            }
            used = '\0';
            return 0f;
        }

        private static void FixSizeByGlyph(Text text, Font orig, Font newFont)
        {
            if (orig == null || orig.dynamic || newFont == null || !newFont.dynamic) return;
            if (!_origSizeByText.TryGetValue(text, out var baseSize) || baseSize <= 0) return;
            if (orig.fontSize <= 0) return;

            int size = TextTranslation.GetModifiedFontSize(baseSize);

            // 元の見た目の高さ:静的フォントは、文字サイズ/固有サイズ の比で拡大縮小される
            float origH = MeasureRef(orig, 0, out var c);
            if (origH <= 0f) return;
            origH *= (float)baseSize / orig.fontSize;

            float newH = GlyphHeight(newFont, c, size);
            if (newH <= 0f) return;

            float ratio = origH / newH;
            if (ratio > 0.8f && ratio < 1.25f) return; // ほぼ同じなら変えない

            int target = Mathf.Clamp(Mathf.RoundToInt(size * ratio), 1, 300);
            if (text.fontSize != target) text.fontSize = target;
        }

        // ===== 行間の補正 =====
        // 日本語の行間は、公式のAXISに合わせた値(0.7倍)に固定されている。フォントによっては、その値では
        // 折り返した行どうしが上下にくっついてしまう。実際の行の間隔は「フォントの行の高さ × 行間の設定」なので、
        // MODのフォントで表示する文字について、行の間隔が文字の大きさの MinLinePitch 倍を下回らないよう、行間を引き上げる。
        private const float MinLinePitch = 1.22f; // 1.05 では詰まりすぎ、公式(約1.4)では広すぎるため、その中間
        private static readonly Dictionary<Text, float> _rawLineSpacing = new Dictionary<Text, float>();
        private static bool _inLineSpacingSetter;

        // フォントの行の高さが、文字の大きさの何倍か
        private static float LineRatio(Font f) => (f != null && f.fontSize > 0) ? (float)f.lineHeight / f.fontSize : 0f;

        private static float WantedSpacing(Font font, float raw)
        {
            if (!OptLineSpacing || !IsJapanese() || !IsOurFont(font)) return raw;
            float r = LineRatio(font);
            if (r <= 0f) return raw;
            return Mathf.Max(raw, MinLinePitch / r);
        }

        // ゲームが行間を設定するたびに、本来の値を覚えておき、必要なら引き上げて設定する
        [HarmonyPatch(typeof(Text), nameof(Text.lineSpacing), MethodType.Setter)]
        public static class Patch_TextLineSpacingSetter
        {
            public static void Prefix(Text __instance, ref float value)
            {
                if (_inLineSpacingSetter || __instance == null) return;
                try
                {
                    _rawLineSpacing[__instance] = value;
                    value = WantedSpacing(__instance.font, value);
                }
                catch { }
            }
        }

        // フォントを替えたとき(これから入るフォント)にも、行間をそろえ直す
        private static void ApplyLineSpacingFix(Text t, Font font)
        {
            if (!_rawLineSpacing.TryGetValue(t, out var raw)) { raw = t.lineSpacing; _rawLineSpacing[t] = raw; }
            float want = WantedSpacing(font, raw);
            if (Mathf.Approximately(t.lineSpacing, want)) return;
            _inLineSpacingSetter = true;
            try { t.lineSpacing = want; } finally { _inLineSpacingSetter = false; }
        }

        // 元フォントの用途を判定し、その用途のフォントが設定されていれば、それを返す。無ければ null
        private static Font ResolveCategoryFont(Text text, Font origFont, Font incoming)
        {
            if (origFont == null) return null;
            string orig = origFont.name;

            // 言語選択欄は、各言語の名前(中文、한국어、Русский など)を、それぞれの文字で表示する。
            // 日本語フォントに替えると表示できない文字が出るため、ゲームに任せる
            if (orig.IndexOf("LanguageOption", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return null;
            }

            var cat = Categories.FirstOrDefault(c => orig.IndexOf(c.Key, StringComparison.OrdinalIgnoreCase) >= 0);
            if (cat.Key == null || !_categoryFontNames.TryGetValue(cat.Key, out var fontName)) return null;

            int size = incoming != null && incoming.fontSize > 0 ? incoming.fontSize : 35;
            return GetFont(fontName, size);
        }

        private static void SyncApplier(Text text, Font font)
        {
            // 日本語フォントは英語のフォントより行の高さがあるため、高さの決まった枠(操縦席のモニターなど)では
            // 「枠に収まらない行を丸ごと隠す」設定(Truncate)に引っかかり、文字が消えてしまう。はみ出しを許す。
            if (text.verticalOverflow == VerticalWrapMode.Truncate)
            {
                text.verticalOverflow = VerticalWrapMode.Overflow;
            }

            var applier = text.GetComponent<TextStyleApplier>();
            if (applier == null) return;
            applier.font = font;
            if (applier.fixedWidth > 0f) applier.fixedWidth = font.fontSize;
        }

        // フォントが設定される直前:元フォントを記録し、日本語なら用途別のフォントに差し替える
        [HarmonyPatch(typeof(Text), nameof(Text.font), MethodType.Setter)]
        public static class Patch_TextFontSetter
        {
            public static void Prefix(Text __instance, ref Font value)
            {
                if (_inSetter || __instance == null || _pinnedFontTexts.Contains(__instance)) return;
                try
                {
                    var orig = RecordOriginal(__instance, __instance.font);
                    if (IsJapanese() && value != null && orig != null && UseOriginalInCredits(__instance))
                    {
                        if (value != orig) _gameFontBeforeForce[__instance] = value;
                        value = orig;
                        _forcedOriginal.Add(__instance);
                        return;
                    }
                    if (!OptFonts) return;
                    if (IsJapanese() && value != null && IsKeepOfficial(__instance, orig))
                    {
                        if (ConsoleFont != null)
                        {
                            value = ConsoleFont;
                            FitConsoleFont(__instance, orig, value);
                            // 行間もそろえる(シグナルスコープの「周波数：」と周波数名の2行がくっつかないように)
                            ApplyLineSpacingFix(__instance, value);
                        }
                        else value = ToOfficial(value);
                        return;
                    }
                    if (!IsJapanese() || value == null) return;

                    if (!IsOurCategoryFont(value) || IsBaseFont(value))
                    {
                        var font = ResolveCategoryFont(__instance, orig, value);
                        if (font != null)
                        {
                            value = font;
                            SyncApplier(__instance, font);
                        }
                    }
                    FixSizeByGlyph(__instance, orig, value);
                    ApplyLineSpacingFix(__instance, value);
                }
                catch (Exception e)
                {
                    Instance?.ModHelper.Console.WriteLine("フォントの振り分けで例外: " + e.Message, MessageType.Warning);
                }
            }
        }

        // 文字要素が有効になったとき:元フォントを記録し、日本語なら用途別のフォントに差し替える
        [HarmonyPatch(typeof(Text), "OnEnable")]
        public static class Patch_TextOnEnable
        {
            public static void Postfix(Text __instance)
            {
                if (__instance == null || _pinnedFontTexts.Contains(__instance)) return;
                try
                {
                    AdjustOptionSpacing(__instance);

                    var orig = RecordOriginal(__instance, __instance.font);
                    if (IsJapanese() && orig != null && UseOriginalInCredits(__instance))
                    {
                        _forcedOriginal.Add(__instance);
                        if (__instance.font != orig)
                        {
                            if (__instance.font != null) _gameFontBeforeForce[__instance] = __instance.font;
                            _inSetter = true;
                            try { __instance.font = orig; } finally { _inSetter = false; }
                            SyncApplier(__instance, orig);
                        }
                        return;
                    }
                    if (!OptFonts) return;
                    if (IsJapanese() && IsKeepOfficial(__instance, orig))
                    {
                        var off = ConsoleFont ?? ToOfficial(__instance.font);
                        if (off != __instance.font)
                        {
                            _inSetter = true;
                            try { __instance.font = off; } finally { _inSetter = false; }
                        }
                        if (ConsoleFont != null)
                        {
                            FitConsoleFont(__instance, orig);
                            ApplyLineSpacingFix(__instance, __instance.font);
                        }
                        return;
                    }
                    if (!IsJapanese()) return;

                    if (!IsOurCategoryFont(__instance.font) || IsBaseFont(__instance.font))
                    {
                        var font = ResolveCategoryFont(__instance, orig, __instance.font);
                        if (font != null && __instance.font != font)
                        {
                            _inSetter = true;
                            try { __instance.font = font; } finally { _inSetter = false; }
                            SyncApplier(__instance, font);
                        }
                    }
                    FixSizeByGlyph(__instance, orig, __instance.font);
                    ApplyLineSpacingFix(__instance, __instance.font);
                }
                catch (Exception e)
                {
                    Instance?.ModHelper.Console.WriteLine("フォントの振り分け(OnEnable)で例外: " + e.Message, MessageType.Warning);
                }
            }
        }

        // ===== スタッフロール・計器の英字ラベル：英語版の元フォントのまま表示する =====
        // スタッフロールのシーン(名前に Credits を含む)で、日本語の文字を含まない文字要素は、
        // 差し替えをせず英語版の元フォントに戻す。日本語を含む行はこれまでどおり日本語フォント
        private static bool IsCreditsScene()
        {
            var name = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name ?? "";
            return name.IndexOf("Credits", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool HasJapanese(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            foreach (var c in s) if (c >= '\u3000') return true;
            return false;
        }

        // HUD(宇宙服の計器)の英字ラベル。英語版と同じ文字・フォントで出す
        // 計器(宇宙服のHUD)と操縦席の英字表示は、英語版と同じ文字・フォントで出す。
        // ・どこに出ても英語のままにする表示(操縦席の計器名など)は、文字で判定する
        // ・HUDの中(親の名前に HUD か Gauge を含む)は、日本語を含まない文字(数字・O・2など)をすべて英語版のフォントにする
        // ・HUDの「重力」は、操縦席の損傷モニターと同じ訳を使っているため、HUDの中だけ「GRAVITY」に書き換える
        private static readonly HashSet<string> EnglishLabelsAnywhere = new HashSet<string>
            { "FUEL", "TEMP", "EJECT", "DAMAGE", "ALTIMETER", "LANDINGCAM", "MASTERALARM", "WARNING:USEONLYINEMERGENCY" };
        private static readonly Dictionary<Text, bool> _inHudCache = new Dictionary<Text, bool>();

        private static string Squash(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var sb = new System.Text.StringBuilder(s.Length);
            foreach (var c in s) if (!char.IsWhiteSpace(c)) sb.Append(c);
            return sb.ToString();
        }

        private static bool IsInHud(Text t)
        {
            if (_inHudCache.TryGetValue(t, out var v)) return v;
            v = false;
            for (var tr = t.transform.parent; tr != null; tr = tr.parent)
            {
                if (tr.name.IndexOf("HUD", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    tr.name.IndexOf("Gauge", StringComparison.OrdinalIgnoreCase) >= 0) { v = true; break; }
            }
            _inHudCache[t] = v;
            return v;
        }

        // 親のどれかの名前に word を含むか
        private static bool IsUnder(Text t, string word)
        {
            for (var tr = t.transform.parent; tr != null; tr = tr.parent)
                if (tr.name.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }

        private static bool IsHudEnglishLabel(Text t)
        {
            if (t == null || t.text == null) return false;
            string sq = Squash(t.text);
            if (sq.Length == 0) return false;
            if (EnglishLabelsAnywhere.Contains(sq)) return true;
            // 「着陸カメラ」は、操縦席の画面の枠と損傷モニターで同じ訳を使う。
            // 損傷モニター(親の名前に Damage を含む)の中は日本語のまま、それ以外は英語版の「LANDING CAM」にする
            // 文字の書き換え(LANDING CAM・GRAVITY)はMODの訳の一部なので、MOD翻訳の表示のときだけ行う
            // (翻訳切り替えで公式訳にしたときは、公式どおり「着陸カメラ」「重力」のまま)
            // 「着陸写真機」は古典SF風翻訳での訳
            if ((sq == "着陸カメラ" || sq == "着陸写真機") && _mode == 0)
            {
                if (IsUnder(t, "Damage")) return false;
                _inSetter = true;
                try { t.text = "LANDING CAM"; } finally { _inSetter = false; }
                return true;
            }
            if (!IsInHud(t)) return false;
            if (sq == "重力" && _mode == 0)
            {
                _inSetter = true;
                try { t.text = "GRAVITY"; } finally { _inSetter = false; }
                return true;
            }
            return !HasJapanese(t.text);
        }

        // 英語版のフォントに戻した文字要素(あとで日本語が入ったら用途別のフォントに戻すため)
        private static readonly HashSet<Text> _forcedOriginal = new HashSet<Text>();
        // 英語版のフォントに戻す直前に、ゲームが設定しようとしていたフォント(日本語に戻すときに使う)
        private static readonly Dictionary<Text, Font> _gameFontBeforeForce = new Dictionary<Text, Font>();

        private static bool UseOriginalInCredits(Text t)
            => t != null && ((OptCreditsEnglish && IsCreditsScene() && !HasJapanese(t.text)) || (OptHudEnglish && IsHudEnglishLabel(t)));

        // 文字が入れ替わったとき(スタッフロールは文字を後から流し込む)にも判定し直す
        [HarmonyPatch(typeof(Text), nameof(Text.text), MethodType.Setter)]
        public static class Patch_TextTextSetter_Credits
        {
            public static void Postfix(Text __instance)
            {
                if (_inSetter || __instance == null || _pinnedFontTexts.Contains(__instance)) return;
                try
                {
                    if (!IsJapanese()) return;
                    bool keepOrig = UseOriginalInCredits(__instance);
                    // 英語版のフォントにしていない文字要素で、英語版のフォントにする必要もなければ何もしない
                    if (!keepOrig && !_forcedOriginal.Contains(__instance)) return;
                    var orig = RecordOriginal(__instance, __instance.font);
                    if (orig == null) return;
                    Font want;
                    if (keepOrig) want = orig;
                    else
                    {
                        // 有効になった時点ではまだ英語の文字だったため英語版のフォントにしたが、
                        // その後で日本語の文字が入った(損傷モニターの「着陸カメラ」など)。用途別のフォントに戻す
                        _forcedOriginal.Remove(__instance);
                        if (__instance.font != orig) return;
                        want = OptFonts ? ResolveCategoryFont(__instance, orig, orig) : null;
                        if (want == null) _gameFontBeforeForce.TryGetValue(__instance, out want);
                    }
                    if (want == orig) _forcedOriginal.Add(__instance);
                    if (want == null || want == __instance.font) return;
                    _inSetter = true;
                    try { __instance.font = want; } finally { _inSetter = false; }
                    SyncApplier(__instance, want);
                }
                catch (Exception e)
                {
                    Instance?.ModHelper.Console.WriteLine("スタッフロールのフォント処理で例外: " + e.Message, MessageType.Warning);
                }
            }
        }

        // ゲームが「日本語のフォント」として渡してくる基本フォントかどうか。
        // 基本フォントは会話用と同じフォントなので「用途別に差し替え済み」と見分けがつかない。
        // 翻訳ツールなどは基本フォントを直接受け取るため、これは差し替え済みとみなさず、元フォントで振り分け直す
        private static bool IsBaseFont(Font f)
        {
            if (f == null) return false;
            return f.name == BaseFontName + FontTag || (_bundleFonts.TryGetValue(BaseFontName, out var b) && b == f);
        }

        // 用途別に作ったフォントかどうか(二重の差し替えを防ぐ)
        private static bool IsOurCategoryFont(Font f)
        {
            if (f == null) return false;
            foreach (var name in _categoryFontNames.Values)
            {
                if (f.name == name + FontTag || (_bundleFonts.TryGetValue(name, out var b) && b == f)) return true;
            }
            return false;
        }

        // ================= 翻訳テキスト =================

        // ---- 航行記録のスクロール案内は、ボタンプロンプトの設定がオフでも出す ----
        // 設定でボタンプロンプトをオフにすると、ゲームは案内の中身を消すが、説明欄のスクロール案内の枠だけは
        // 消し忘れて空の枠が残る(ゲーム本体の不具合)。続きがあることを見逃さないよう、この案内だけは設定に関係なく出す
        private static readonly HashSet<ScreenPrompt> _scrollPrompts = new HashSet<ScreenPrompt>();

        [HarmonyPatch(typeof(ShipLogEntryDescriptionField), "Start")]
        public static class Patch_ShipLogDescriptionStart
        {
            public static void Postfix(ShipLogEntryDescriptionField __instance)
            {
                try
                {
                    foreach (var name in new[] { "_scrollPromptKbm", "_scrollPromptGamepad" })
                        if (AccessTools.Field(typeof(ShipLogEntryDescriptionField), name)?.GetValue(__instance) is ScreenPrompt p)
                            _scrollPrompts.Add(p);
                }
                catch (Exception e)
                {
                    Instance?.ModHelper.Console.WriteLine("スクロール案内の登録で例外: " + e.Message, MessageType.Warning);
                }
            }
        }

        [HarmonyPatch(typeof(ScreenPrompt), nameof(ScreenPrompt.IsVisible))]
        public static class Patch_ScrollPromptIsVisible
        {
            private static readonly FieldInfo IsVisibleField = AccessTools.Field(typeof(ScreenPrompt), "_isVisible");

            public static void Postfix(ScreenPrompt __instance, ref bool __result)
            {
                if (__result || !OptScrollPrompt || !_scrollPrompts.Contains(__instance)) return;
                try
                {
                    // ゲームが「表示する」と指示していて、設定でオフにされているだけのときに限り、表示する
                    if ((bool)IsVisibleField.GetValue(__instance) && !PlayerData.GetPromptsEnabled())
                        __result = GUIMode.AreScreenPromptsVisible();
                }
                catch { }
            }
        }

        // ---- 翻訳チェック機能:表示の切り替え(MODの訳 → 公式の訳 → 原文(英語) → MODの訳 …)----
        // Outer Wilds は新しい入力システム(Input System)を使っており、従来の Input.GetKeyDown では
        // キーが取れない。そのため Keyboard.current でキーを読む(Unity.InputSystem.dll の参照が必要)
        private static readonly string[] ModeNames = { "MOD翻訳", "公式日本語訳", "英語原文" };
        private static int _mode;            // 0: MOD, 1: 公式, 2: 英語
        private static string _officialXml;  // ゲームが読み込んだ公式の日本語訳(最初に通ったときに覚えておく)
        private static string _enXml;

        private void Update()
        {
            if (!OptSwitchKey) return;
            var kb = Keyboard.current;
            if (kb == null || !kb[_switchKey].wasPressedThisFrame) return;
            var tt = TextTranslation.Get();
            if (tt == null || tt.GetLanguage() != TextTranslation.Language.JAPANESE) return;

            int prev = _mode;
            for (int i = 0; i < ModeNames.Length; i++)
            {
                _mode = (_mode + 1) % ModeNames.Length;
                if (!((_mode == 0 && !OptTranslation) || (_mode == 1 && _officialXml == null) || (_mode == 2 && _enXml == null))) break;
            }
            if (_mode == prev) return; // 切り替え先が無い

            ReloadTranslation();

            string msg = "表示：" + (_mode == 0 && OptClassic && _xmlClassic != null ? "古典SF風翻訳" : ModeNames[_mode]);
            ModHelper.Console.WriteLine(msg, MessageType.Info);
            _toastText = msg;
            _toastUntil = Time.unscaledTime + ToastSeconds;
        }

        // ---- 表示中の会話・看板・壁文字を、今の翻訳で描き直す ----
        // 会話(看板・メモも同じ仕組み)：表示中のページと選択肢を、ページを進めずに作り直す。
        //   ゲームの DialogueNode.GetNextPage と同じ組み立て方(ノード名＋ページの鍵 を翻訳)で本文を作る
        // 壁文字(翻訳ツール)：表示する文章を差し替えると、ツール側が自分で読み直す(翻訳済みの文章は短い演出で出る)
        private static readonly FieldInfo F_TreeNode = AccessTools.Field(typeof(CharacterDialogueTree), "_currentNode");
        private static readonly FieldInfo F_TreeBox = AccessTools.Field(typeof(CharacterDialogueTree), "_currentDialogueBox");
        private static readonly FieldInfo F_TreeName = AccessTools.Field(typeof(CharacterDialogueTree), "_characterName");
        private static readonly FieldInfo F_NodeName = AccessTools.Field(typeof(DialogueNode), "_name");
        private static readonly FieldInfo F_NodePages = AccessTools.Field(typeof(DialogueNode), "_listPagesToDisplay");
        private static readonly FieldInfo F_NodeOpts = AccessTools.Field(typeof(DialogueNode), "_listDialogueOptions");
        private static readonly FieldInfo F_TrText = AccessTools.Field(typeof(NomaiTranslatorProp), "_nomaiTextComponent");
        private static readonly FieldInfo F_TrID = AccessTools.Field(typeof(NomaiTranslatorProp), "_currentTextID");
        private static readonly FieldInfo F_TrNode = AccessTools.Field(typeof(NomaiTranslatorProp), "_textNodeToDisplay");
        // 村の道しるべなど(TranslatedSign)：英語以外のときだけ読める看板。文章はUIの訳(番号)から取る
        private static readonly FieldInfo F_SignText = AccessTools.Field(typeof(TranslatedSign), "_text");
        private static readonly FieldInfo F_SignBox = AccessTools.Field(typeof(TranslatedSign), "_currentDialogueBox");

        // 今の設定の翻訳を読み込み直し、画面の文字に反映する
        private static void ReloadTranslation()
        {
            var tt = TextTranslation.Get();
            if (tt == null || tt.GetLanguage() != TextTranslation.Language.JAPANESE) return;

            // 読み込み直す前(今の訳)の文字を控えておき、読み込み直した後に、作り置きの文字を置き換える
            var before = TakeSnapshot();
            // 言語を設定し直すと、ゲームが翻訳を読み込み直し、メニューなどの文字も更新される
            try { tt.SetLanguage(TextTranslation.Language.JAPANESE); }
            catch (NullReferenceException) { }
            ReplaceCachedTexts(before, TakeSnapshot());
            // 表示中の会話・壁文字はそのままでは変わらないので、描き直させる
            RefreshOpenTexts();
        }

        private static void RefreshOpenTexts()
        {
            // 文字の見た目(フォント・大きさ・行間)の調整も、表示中の文字に掛け直す。
            // 言語を設定し直すと、ゲームが一部の文字の設定を戻してしまい、
            // 道具を出し直す(文字が有効になり直す)まで崩れたままになるため。
            // ゲーム側が次のフレームで設定し直すものもあるので、1フレーム後にもう一度掛ける
            ReapplyFontFixes();
            if (Instance != null) Instance.StartCoroutine(ReapplyFontFixesNextFrame());

            try
            {
                foreach (var tree in FindObjectsOfType<CharacterDialogueTree>())
                {
                    if (tree == null || !tree.InConversation()) continue;
                    var node = F_TreeNode?.GetValue(tree) as DialogueNode;
                    var box = F_TreeBox?.GetValue(tree) as DialogueBoxVer2;
                    if (node == null || box == null) continue;
                    var pages = F_NodePages?.GetValue(node) as List<string>;
                    int page = node.CurrentPage;
                    if (pages == null || page < 0 || page >= pages.Count) continue;
                    string main = TextTranslation.Translate((F_NodeName?.GetValue(node) as string) + pages[page]).Trim();
                    var opts = new List<DialogueOption>();
                    if (!node.HasNext() && F_NodeOpts?.GetValue(node) is List<DialogueOption> all) opts.AddRange(all);
                    box.SetDialogueText(main, opts);
                    string who = F_TreeName?.GetValue(tree) as string;
                    if (!string.IsNullOrEmpty(who)) box.SetNameField(TextTranslation.Translate(who));
                }
            }
            catch (Exception e)
            {
                Instance?.ModHelper.Console.WriteLine("表示中の会話を描き直せませんでした: " + e.Message, MessageType.Warning);
            }
            try
            {
                foreach (var sign in FindObjectsOfType<TranslatedSign>())
                {
                    if (sign == null || !sign.InConversation()) continue;
                    var box = F_SignBox?.GetValue(sign) as DialogueBoxVer2;
                    if (box == null || F_SignText == null) continue;
                    box.SetDialogueText(UITextLibrary.GetString((UITextType)F_SignText.GetValue(sign)), new List<DialogueOption>());
                }
            }
            catch (Exception e)
            {
                Instance?.ModHelper.Console.WriteLine("表示中の看板を描き直せませんでした: " + e.Message, MessageType.Warning);
            }
            try
            {
                foreach (var tr in FindObjectsOfType<NomaiTranslatorProp>())
                {
                    var nt = F_TrText?.GetValue(tr) as NomaiText;
                    if (nt == null || F_TrNode?.GetValue(tr) == null) continue;
                    string text = nt.GetTextNode((int)F_TrID.GetValue(tr));
                    if (text != null) F_TrNode.SetValue(tr, text);
                }
            }
            catch (Exception e)
            {
                Instance?.ModHelper.Console.WriteLine("表示中の壁文字を描き直せませんでした: " + e.Message, MessageType.Warning);
            }
        }

        // ---- 作り置きの文字を、切り替え後の訳に置き換える ----
        // 「話しかける：(人名)」などの操作案内は場面の読み込み時に、ワープの出発・到着時刻はワープした時に
        // 文字が組み立てられ、そのまま使い回される。翻訳を読み込み直しても変わらないので、
        // 切り替える前後の訳を見比べて、同じ項目の新しい訳に置き換える

        // ある時点の訳。UI：番号 → 文字、Names：会話の人名の鍵 → 文字
        private class TextSnapshot
        {
            public readonly Dictionary<int, string> UI = new Dictionary<int, string>();
            public readonly Dictionary<string, string> Names = new Dictionary<string, string>();
        }

        private const int UiTalkTo = 273;                                       // 「話しかける：」
        private static readonly int[] UiWarpLog = { 1300, 802, 800, 801 };      // 戻りワープの案内・出発時刻・到着時刻
        private static int[] _uiIds;                                            // UIの訳にある番号(Translation.xml から調べる)
        private static readonly List<WeakReference> _prompts = new List<WeakReference>(); // 作られた操作案内
        private static int _promptsPruneAt = 1024;
        // ワープの記録に使われた、これまでの訳(番号 → 文字の一覧)
        private static readonly Dictionary<int, HashSet<string>> _warpVariants = new Dictionary<int, HashSet<string>>();

        private static int[] UiIds()
        {
            if (_uiIds != null) return _uiIds;
            var ids = new List<int>();
            if (_xml != null)
            {
                int from = _xml.IndexOf("<table_ui>", StringComparison.Ordinal);
                int to = from < 0 ? -1 : _xml.IndexOf("</table_ui>", from, StringComparison.Ordinal);
                if (to > from)
                    foreach (Match m in Regex.Matches(_xml.Substring(from, to - from), @"<key>\s*(\d+)\s*</key>"))
                        ids.Add(int.Parse(m.Groups[1].Value));
            }
            return _uiIds = ids.Distinct().ToArray();
        }

        private static TextSnapshot TakeSnapshot()
        {
            var s = new TextSnapshot();
            try
            {
                foreach (int id in UiIds())
                {
                    string v = UITextLibrary.GetString((UITextType)id);
                    if (!string.IsNullOrEmpty(v)) s.UI[id] = v;
                }
                foreach (var tree in Resources.FindObjectsOfTypeAll<CharacterDialogueTree>())
                {
                    string key = tree == null ? null : F_TreeName?.GetValue(tree) as string;
                    if (string.IsNullOrEmpty(key) || s.Names.ContainsKey(key)) continue;
                    string v = TextTranslation.Translate(key);
                    if (!string.IsNullOrEmpty(v)) s.Names[key] = v;
                }
                foreach (int id in UiWarpLog)
                {
                    if (!s.UI.TryGetValue(id, out var v)) continue;
                    if (!_warpVariants.TryGetValue(id, out var set)) _warpVariants[id] = set = new HashSet<string>();
                    set.Add(v);
                }
            }
            catch (Exception e)
            {
                Instance?.ModHelper.Console.WriteLine("今の訳を控えられませんでした: " + e.Message, MessageType.Warning);
            }
            return s;
        }

        // 切り替え前の文字 → 切り替え後の文字 の対応表を作る。
        // 今の訳にも同じ文字があるもの(もう置き換わっている、または訳が同じもの)は入れない
        private static Dictionary<string, string> MakeReplaceMap<T>(Dictionary<T, string> before, Dictionary<T, string> after)
        {
            var current = new HashSet<string>(after.Values.Select(v => v.Trim()));
            var map = new Dictionary<string, string>();
            foreach (var kv in before.OrderBy(kv => kv.Key))
            {
                string from = kv.Value.Trim();
                if (from.Length == 0 || current.Contains(from) || map.ContainsKey(from)) continue;
                if (after.TryGetValue(kv.Key, out var to) && to.Trim().Length > 0) map[from] = to.Trim();
            }
            return map;
        }

        // 文字の区切り方：そのまま → ボタンの絵で区切る → すべてのタグと改行で区切る
        private static readonly Regex[] PromptSplitters =
        {
            null, new Regex(@"(<CMD[^<>]*>)"), new Regex(@"(<[^<>]+>|[\r\n]+)")
        };

        // 操作案内の文字を置き換える。前後の空白と、<CMD>(ボタンの絵が入る場所)などのタグは残す
        private static string ReplaceText(string text, Dictionary<string, string> ui, Dictionary<string, string> names, string oldTalk, string newTalk)
        {
            if (string.IsNullOrEmpty(text)) return text;
            // 訳の文自体にタグや改行が入っているものもあるので、大きいまとまりから順に試す
            foreach (var splitter in PromptSplitters)
            {
                var parts = splitter == null ? new[] { text } : splitter.Split(text);
                for (int i = 0; i < parts.Length; i += 2) // 奇数番目はタグと改行
                    parts[i] = ReplacePart(parts[i], ui, names, oldTalk, newTalk);
                string joined = string.Concat(parts);
                if (joined != text) return joined;
            }
            return text;
        }

        private static string ReplacePart(string part, Dictionary<string, string> ui, Dictionary<string, string> names, string oldTalk, string newTalk)
        {
            string core = part.Trim();
            if (core.Length == 0) return part;
            string lead = part.Substring(0, part.IndexOf(core, StringComparison.Ordinal));
            string tail = part.Substring(lead.Length + core.Length);

            // 「話しかける：(人名)」
            if (!string.IsNullOrEmpty(oldTalk) && core.Length > oldTalk.Length && core.StartsWith(oldTalk, StringComparison.Ordinal)
                && core.IndexOf('<') < 0)
            {
                string rest = core.Substring(oldTalk.Length);
                string name = rest.Trim();
                string gap = rest.Substring(0, rest.IndexOf(name, StringComparison.Ordinal));
                return lead + newTalk + gap + (names.TryGetValue(name, out var n) ? n : name) + tail;
            }
            if (ui.TryGetValue(core, out var to) || names.TryGetValue(core, out to)) return lead + to + tail;
            return part;
        }

        private static void ReplaceCachedTexts(TextSnapshot before, TextSnapshot after)
        {
            var ui = MakeReplaceMap(before.UI, after.UI);
            var names = MakeReplaceMap(before.Names, after.Names);
            before.UI.TryGetValue(UiTalkTo, out var oldTalk);
            after.UI.TryGetValue(UiTalkTo, out var newTalk);
            oldTalk = oldTalk?.Trim() ?? "";
            newTalk = newTalk?.Trim() ?? "";
            if (newTalk.Length == 0) oldTalk = "";

            // 操作案内(話しかける・読む・乗る・道具の使い方など)
            try
            {
                PrunePrompts();
                foreach (var w in _prompts)
                {
                    if (!(w.Target is ScreenPrompt p)) continue;
                    string text = p.GetText();
                    string to = ReplaceText(text, ui, names, oldTalk, newTalk);
                    if (to != text) p.SetText(to);
                }
            }
            catch (Exception e)
            {
                Instance?.ModHelper.Console.WriteLine("操作案内を切り替えられませんでした: " + e.Message, MessageType.Warning);
            }

            // 画面に出ている、そのほかの表示(UIの訳と全体が一致するものだけ)
            try
            {
                foreach (var t in FindObjectsOfType<Text>())
                {
                    if (t == null || string.IsNullOrEmpty(t.text)) continue;
                    string core = t.text.Trim();
                    if (core.Length > 0 && ui.TryGetValue(core, out var to)) t.text = t.text.Replace(core, to);
                }
            }
            catch (Exception e)
            {
                Instance?.ModHelper.Console.WriteLine("画面の表示を切り替えられませんでした: " + e.Message, MessageType.Warning);
            }
        }

        private static void PrunePrompts()
        {
            var seen = new HashSet<object>();
            _prompts.RemoveAll(w => { var t = w.Target; return t == null || !seen.Add(t); });
            _promptsPruneAt = Math.Max(1024, _prompts.Count * 2);
        }

        // 操作案内が作られたら覚えておく(ゲームには、作られた案内の一覧が無いため)
        private static void OnPromptCreated(ScreenPrompt __instance)
        {
            _prompts.Add(new WeakReference(__instance));
            if (_prompts.Count >= _promptsPruneAt) PrunePrompts();
        }

        // ワープの記録は、組み立て済みの文字が返ってくる。別の訳で書かれた部分を、今の訳に置き換える
        private static void OnGetTextNode(ref string __result)
        {
            if (string.IsNullOrEmpty(__result) || _warpVariants.Count == 0) return;
            try
            {
                foreach (int id in UiWarpLog)
                {
                    if (!_warpVariants.TryGetValue(id, out var set)) continue;
                    string now = UITextLibrary.GetString((UITextType)id);
                    if (!string.IsNullOrEmpty(now)) __result = ReplaceVariants(__result, set, now);
                }
            }
            catch { }
        }

        private static string ReplaceVariants(string text, IEnumerable<string> variants, string now)
        {
            foreach (var v in variants)
            {
                if (v == now || v.Trim().Length == 0) continue;
                // 改行や空白の数は、組み立てたときに変わっていることがあるので、違っていてもよいことにする
                string pattern = string.Join(@"\s*", v.Split((char[])null, StringSplitOptions.RemoveEmptyEntries).Select(Regex.Escape));
                if (v.EndsWith(" ")) pattern += " ?";
                text = Regex.Replace(text, pattern, m => now);
            }
            return text;
        }

        // 上の2つをゲームに組み込む。片方が失敗しても、MODのほかの機能には影響させない
        private void PatchCachedTexts(Harmony harmony)
        {
            const BindingFlags all = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            try
            {
                var post = new HarmonyMethod(AccessTools.Method(typeof(JapaneseRewrite), nameof(OnPromptCreated)));
                foreach (var ctor in typeof(ScreenPrompt).GetConstructors(all)) harmony.Patch(ctor, postfix: post);
            }
            catch (Exception e)
            {
                ModHelper.Console.WriteLine("操作案内の切り替えを準備できませんでした: " + e.Message, MessageType.Warning);
            }
            try
            {
                var post = new HarmonyMethod(AccessTools.Method(typeof(JapaneseRewrite), nameof(OnGetTextNode)));
                foreach (var type in AccessTools.GetTypesFromAssembly(typeof(NomaiText).Assembly).Where(t => typeof(NomaiText).IsAssignableFrom(t)))
                    foreach (var m in type.GetMethods(all).Where(m => m.Name == "GetTextNode" && m.ReturnType == typeof(string) && !m.IsAbstract))
                        harmony.Patch(m, postfix: post);
            }
            catch (Exception e)
            {
                ModHelper.Console.WriteLine("ワープの記録の切り替えを準備できませんでした: " + e.Message, MessageType.Warning);
            }
        }

        private static void ReapplyFontFixes()
        {
            if (!OptFonts) return;
            try
            {
                foreach (var t in FindObjectsOfType<Text>())
                    if (t != null && t.isActiveAndEnabled) Patch_TextOnEnable.Postfix(t);
            }
            catch (Exception e)
            {
                Instance?.ModHelper.Console.WriteLine("文字の見た目を掛け直せませんでした: " + e.Message, MessageType.Warning);
            }
        }

        private static System.Collections.IEnumerator ReapplyFontFixesNextFrame()
        {
            yield return null;
            ReapplyFontFixes();
        }

        // ---- 切り替えたことを画面に表示する ----
        // ゲームの通知(ヘルメットのHUD)はメニューや宇宙服を脱いでいるときに出ないため、
        // Unity の画面描画(OnGUI)で、どの場面でも画面上部に表示する
        private const float ToastSeconds = 2.5f;
        private static string _toastText;
        private static float _toastUntil;
        private static GUIStyle _toastStyle, _toastShadow;

        // ---- 起動時の「ゲームパッド推奨」画面の文字を出す ----
        // この文字は固定フォント「Adobe - SerifGothicStd」を使っていて、文字は組み立てられるのに画面に何も写らない
        // (英語版・MODなしでも同じ、ゲーム本体の不具合)。
        // 日本語のとき：「Outer Wilds」は同じ書体の動的フォント(SerifGothicStd_Dynamic)、続く日本語は M PLUS U Regular で、
        //              英語版と同じ並び(1行目「Outer Wilds＋のプレイには」、2行目「ゲームパッドが最適です…」)に組み直す。
        //              1つの文字要素の中ではフォントを混ぜられないため、文字要素を3つに分ける
        // 英語などのとき：文字全体を SerifGothicStd_Dynamic にする
        private const string SplashTitleFontName = "Adobe - SerifGothicStd_Dynamic";
        // 日本語部分のフォント。無ければ Murecho-Medium で代用
        private const string SplashJpFontName = "MPLUSU-Regular"; // フォント束(jpfonts)への追加が必要
        private const string SplashJpFallbackFontName = "Murecho-Medium";
        private const string SplashPartName = "JapaneseRewrite_SplashPart";
        // 起動画面の文字を描く解像度。0 で画面の解像度どおりにくっきり描く。
        // 48 にすると英語版(大きさ48の文字の画像を引き伸ばして描く)と同じ、やわらかい輪郭になる
        private const int SplashRasterSize = 0;

        // このMODが自分でフォントを決めた文字要素。用途別のフォント差し替えの対象から外す
        private static readonly HashSet<Text> _pinnedFontTexts = new HashSet<Text>();

        private static void SetFontPinned(Text t, Font f)
        {
            _pinnedFontTexts.Add(t);
            _inSetter = true;
            try { t.font = f; } finally { _inSetter = false; }
        }

        private static Font FindLoadedFont(string name) =>
            Resources.FindObjectsOfTypeAll<Font>().FirstOrDefault(f => f != null && f.name == name);

        private static Text FindSplashText()
        {
            foreach (var t in Resources.FindObjectsOfTypeAll<Text>())
            {
                if (t == null || !t.gameObject.scene.IsValid() || t.name != "Text") continue;
                var parent = t.transform.parent;
                if (parent != null && parent.name == "GamepadSplashCanvas") return t;
            }
            return null;
        }

        private static void FixGamepadSplashFont()
        {
            if (OptSplash && Instance != null && FindSplashText() != null) Instance.StartCoroutine(FixGamepadSplashRoutine());
        }

        private static System.Collections.IEnumerator FixGamepadSplashRoutine()
        {
            // 文字(翻訳)が入るのを待つ。最大2秒
            Text t = null;
            for (float waited = 0f; waited < 2f; waited += Time.unscaledDeltaTime)
            {
                t = FindSplashText();
                if (t == null) yield break;
                if (!string.IsNullOrEmpty(t.text)) break;
                yield return null;
            }
            if (t == null || _pinnedFontTexts.Contains(t)) yield break;

            try
            {
                var title = FindLoadedFont(SplashTitleFontName);
                Font jp = null;
                if (!_bundleFonts.TryGetValue(SplashJpFontName, out jp))
                {
                    _bundleFonts.TryGetValue(SplashJpFallbackFontName, out jp);
                    Instance?.ModHelper.Console.WriteLine($"{SplashJpFontName} がフォント束に無いため、起動画面は {SplashJpFallbackFontName} で表示します。", MessageType.Warning);
                }
                string s = t.text;
                int close = s.IndexOf("</color>", StringComparison.Ordinal);

                // 英語など、あるいは形が想定と違うとき：全体を1つのフォントで
                if (!IsJapanese() || title == null || jp == null || close < 0)
                {
                    var whole = IsJapanese() ? (jp ?? title) : (title ?? jp);
                    if (whole != null) SetFontPinned(t, whole);
                    t.verticalOverflow = VerticalWrapMode.Overflow;
                    yield break;
                }

                string head = s.Substring(0, close + "</color>".Length);          // <color=orange>Outer Wilds</color>
                string rest = s.Substring(close + "</color>".Length);
                int nl = rest.IndexOf('\n');
                string line1 = (nl >= 0 ? rest.Substring(0, nl) : rest).Trim();   // のプレイには
                string line2 = (nl >= 0 ? rest.Substring(nl + 1) : "").Trim();   // ゲームパッドが最適です…

                // 翻訳の切り替えで元の文字に戻されないよう、元の要素の翻訳処理を止める
                var loc = t.GetComponent<LocalizedText>();
                if (loc != null) loc.enabled = false;

                Text MakePart(string text)
                {
                    var go = UnityEngine.Object.Instantiate(t.gameObject, t.transform.parent, false);
                    go.name = SplashPartName;
                    var l = go.GetComponent<LocalizedText>();
                    if (l != null) { l.enabled = false; UnityEngine.Object.Destroy(l); }
                    var pt = go.GetComponent<Text>();
                    SetFontPinned(pt, jp);
                    pt.text = text;
                    pt.horizontalOverflow = HorizontalWrapMode.Overflow;
                    pt.verticalOverflow = VerticalWrapMode.Overflow;
                    return pt;
                }

                // 1行目の「Outer Wilds」(元の要素をそのまま使う)
                SetFontPinned(t, title);
                t.text = head;
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
                t.verticalOverflow = VerticalWrapMode.Overflow;

                int size = t.fontSize;
                float Asc(Font f) => f.fontSize > 0 ? f.ascent * size / (float)f.fontSize : size * 0.8f;
                float Pitch(Font f) => f.fontSize > 0 ? f.lineHeight * size / (float)f.fontSize : size * 1.25f;

                var basePos = t.rectTransform.anchoredPosition;
                float titleWidth = t.preferredWidth;
                float baselineShift = Asc(jp) - Asc(title); // 2つのフォントの、行の上端から文字の基準線までの差

                // 1行目の残り(「Outer Wilds」の右に続ける)
                var p1 = MakePart(line1);
                p1.rectTransform.anchoredPosition = basePos + new Vector2(titleWidth, baselineShift);

                // 2行目
                Text p2 = null;
                if (line2.Length > 0)
                {
                    p2 = MakePart(line2);
                    // 行間は英語版(Serif Gothic の行の高さ)に揃える
                    p2.rectTransform.anchoredPosition = basePos + new Vector2(0f, baselineShift - Pitch(title));
                }

                // 英語版と同じ質感にする:英語版は大きさ48で作った文字の画像を引き伸ばして描くため、輪郭が少しやわらかい。
                // 3つとも「48相当の解像度で描いて、拡大して表示する」ようにして、同じぼけ具合にそろえる
                if (SplashRasterSize > 0)
                {
                    float sf = t.canvas != null ? t.canvas.rootCanvas.scaleFactor : 1f;
                    float k = size * sf / SplashRasterSize;               // 拡大率
                    if (k > 1.01f)
                    {
                        foreach (var part in new[] { t, p1, p2 })
                        {
                            if (part == null) continue;
                            var rt = part.rectTransform;
                            // 見た目の左上を動かさずに、小さく描いて拡大する
                            Vector2 topLeft = rt.anchoredPosition + new Vector2(-rt.rect.width * rt.pivot.x, rt.rect.height * (1f - rt.pivot.y));
                            Vector2 visualSize = rt.rect.size;
                            rt.pivot = new Vector2(0f, 1f);
                            rt.sizeDelta = visualSize / k;
                            rt.localScale = new Vector3(k, k, 1f);
                            rt.anchoredPosition = topLeft;
                            part.fontSize = Mathf.Max(1, Mathf.RoundToInt(size / k));
                        }
                    }
                }
            }
            catch (Exception e)
            {
                Instance?.ModHelper.Console.WriteLine("ゲームパッド推奨画面の組み直しで例外: " + e.Message, MessageType.Warning);
            }
        }

        private void OnGUI()
        {
            if (_toastText == null || Time.unscaledTime > _toastUntil) return;
            if (_toastStyle == null)
            {
                _bundleFonts.TryGetValue(BaseFontName, out var f);
                int size = Mathf.Max(20, Screen.height / 30);
                _toastStyle = new GUIStyle { font = f, fontSize = size, alignment = TextAnchor.UpperCenter };
                _toastStyle.normal.textColor = Color.white;
                _toastShadow = new GUIStyle(_toastStyle);
                _toastShadow.normal.textColor = new Color(0f, 0f, 0f, 0.8f);
            }
            // 消える前の0.5秒で薄くする
            float a = Mathf.Clamp01((_toastUntil - Time.unscaledTime) / 0.5f);
            var old = GUI.color; GUI.color = new Color(1f, 1f, 1f, a);
            var rect = new Rect(0, Screen.height * 0.08f, Screen.width, Screen.height * 0.1f);
            GUI.Label(new Rect(rect.x + 2, rect.y + 2, rect.width, rect.height), _toastText, _toastShadow);
            GUI.Label(rect, _toastText, _toastStyle);
            GUI.color = old;
        }

        [HarmonyPatch(typeof(OWUtilities), nameof(OWUtilities.RemoveByteOrderMark), new[] { typeof(TextAsset) })]
        public static class Patch_RemoveByteOrderMark
        {
            public static void Postfix(ref string __result)
            {
                if (_xml == null || __result == null) return;

                var tt = TextTranslation.Get();
                if (tt == null || tt.GetLanguage() != TextTranslation.Language.JAPANESE) return;
                if (!__result.Contains("<TranslationTable_XML")) return;

                if (_officialXml == null) _officialXml = __result;
                if (_mode == 1) __result = _officialXml;
                else if (_mode == 2 && _enXml != null) __result = _enXml;
                else if (OptTranslation) __result = ModXml;
                else __result = _officialXml;
            }
        }
    }
    // 文字要素の元フォント(英語版のフォント)を覚えておく目印。複製されたときにも引き継がれる
    public class OrigFontTag : MonoBehaviour
    {
        public Font font;
        public int size;
    }

    // 選択肢のカーソルの、元の高さを覚えておく目印。複製されたときにも引き継がれる
    public class OrigPosTag : MonoBehaviour
    {
        public float y;
    }
}
