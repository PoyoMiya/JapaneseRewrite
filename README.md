# Japanese Rewrite
![Japanese Rewrite](https://raw.githubusercontent.com/PoyoMiya/JapaneseRewrite/main/docs/thumbnail.png)

Outer Wilds の公式日本語訳をもとに、文章の多くを原文から訳し直したMODです。

あわせて日本語のフォントと表示も整えます。**Echoes of the Eye**にも対応しています。

*An improved Japanese translation and Japanese font overhaul for Outer Wilds (including Echoes of the Eye).*

---
> **最新版 v0.1.3（2026/12/27）**
> 一部翻訳を見直しました。オマケ機能「古典SF風翻訳」を追加しました。
---

## 導入

1. [Outer Wilds Mod Manager](https://outerwildsmods.com/mod-manager/) を導入します。

2. 以下のリンク(**owmods://も含むすべて**)をコピーして、ブラウザのURLに貼り付けてください。Mod Managerが開くのでそのままインストールします。（更新する場合も同じです）

owmods://install-url/https://github.com/PoyoMiya/JapaneseRewrite/releases/latest/download/Himemiya.JapaneseRewrite.zip

---

## 翻訳

> [!Tip]
> **[全テキストのまとめページです。](https://poyomiya.github.io/JapaneseRewrite/)**
> MOD訳・古典SF風翻訳・公式訳・英語原文を見比べられます。（ネタバレ注意）

ゲーム内の日本語テキスト **3,726項目のうち、約60%（2,189項目）** の文章を書き直しました。（改行・表記・固有名詞だけの違いや、ごく小さな手直しは除く）
| 区分 | 項目数 | 書き直した項目 |
|---|---:|---:|
| **会話・ノマイの文章・記録など** | 2,423 | 2,003（約83%） |
| **航行記録** | 483 | 125（約26%） |
| **メニュー・操作案内などのUI** | 820 | 61（約7%） |

### 主な方針

- **用語や固有名詞は、基本的に公式日本語訳のものを採用**
  - 「燃え盛る双子星」→「残り火の双子星」など、変えざるを得なかったものもいくつかあります
- **登場人物名を英語表記からカタカナへ**
- **可読性を上げるため、句読点や単語の切れ目で折るように改行位置を調整**
- **ゲーム内の会話ツリーを参照し、会話のやりとりを自然な形に**
- **会話・ノマイの文章・航行記録の間で、訳語を統一**

> **※** 宇宙服HUDの燃料/重力表示、探査艇の計器など、一部はデザインを優先して英語表記に戻しています。

---

## フォント

英語版でのフォントの使い分けを踏襲します。（日本語版では、すべての表示に単一のフォントが使われていました）

| 表示する場所 | フォント |
|---|---|
| **会話・看板など** | Murecho Medium |
| **メニュー・見出し・ゲームオーバー画面** | Murecho SemiBold |
| **航行記録・探査艇の表示・翻訳ツール** | M PLUS 1 Code（Medium / Bold） |
| **操縦席のモニター・シグナルスコープ** | M PLUS 1 Code（画面に合わせて調整済み） |
| **起動時のゲームパッド推奨画面** | M PLUS U |

あわせて、行間と会話の選択肢の間隔を、差し替えたフォントに合わせて整えます。
フォントの修正に伴い、起動時のゲームパッドの推奨文章が表示されるようになりました。

---

## MOD設定

他のMODと干渉する場合に備えて、機能ごとにオン・オフできるようにしています。設定はゲーム内から変更できます。

| 設定 | 内容 | 
|---|---|
| **MODの翻訳** | オフにすると公式の日本語訳で表示します | 
| **古典SF風翻訳** | MODの翻訳を、昔の翻訳SF小説のような硬めの文体に切り替えます（初期値オフ） | 
| **フォントの修正** | フォントの差し替えと表示の調整（再起動後に反映） | 
| **翻訳切り替え機能** | 設定したキーを押すたびに、MOD訳・公式訳・英語原文を切り替えます（初期値オフ） | 
| **翻訳切り替えのキー** | 翻訳切り替え機能で使うキー（初期値 F9） | 

> **※** 翻訳切り替え機能は、テストプレイで使っていたものを残しました。公式訳や原文と見比べたいときにどうぞ。
>
> **※** 古典SF風翻訳は完全にオマケなので、初見プレイ等には推奨しません。

---

## クレジット・ライセンス

**翻訳の見直しとプログラムの作成には、「Claude Opus5.6」の補助を使用しています。訳文と仕様の判断・確認は作者が行っています。**

| 対象 | ライセンス・権利 |
|---|---|
| **MODのプログラム** | MIT License |
| **Murecho** | SIL Open Font License 1.1 — Copyright 2021 The Murecho Project Authors |
| **M PLUS 1 Code / M PLUS U** | SIL Open Font License 1.1 — Copyright 2021 The M+ FONTS Project Authors |

フォントのライセンス文は `assets` フォルダに同梱しています。

> **Outer Wilds** および、そのテキストの権利は Mobius Digital / Annapurna Interactive に帰属します。
