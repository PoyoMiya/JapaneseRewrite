# Japanese Rewrite
![Japanese Rewrite](https://raw.githubusercontent.com/PoyoMiya/JapaneseRewrite/main/docs/thumbnail.png)

Outer Wilds の公式日本語訳をもとに、文章の多くを原文から訳し直したMODです。

あわせて日本語のフォントと表示も整えます。**Echoes of the Eye**にも対応しています。

*An improved Japanese translation and Japanese font overhaul for Outer Wilds (including Echoes of the Eye).*

---
> **最新版 v0.1.2（2026/12/09）**
> 翻訳切り替え機能で、表示中の会話・看板・壁文字もその場で瞬時に切り替わるようになりました。
---

## 導入

1. [Outer Wilds Mod Manager](https://outerwildsmods.com/mod-manager/) を導入します。

2. 以下のリンク(**owmods://も含むすべて**)をコピーして、ブラウザのURLに貼り付けてください。Mod Managerが開くのでそのままインストールします。

owmods://install-url/https://github.com/PoyoMiya/JapaneseRewrite/releases/latest/download/Himemiya.JapaneseRewrite.zip

---

## 翻訳

> [!Tip]
> **[全テキストのまとめページです。](https://poyomiya.github.io/JapaneseRewrite/)**
> MOD訳・公式訳・英語原文を見比べられます。（ネタバレ注意）

ゲーム内の日本語テキスト **3,721項目のうち、約74%（2,760項目）** に手を入れました。
| 区分 | 項目数 | 変更した項目 |
|---|---:|---:|
| **会話・ノマイの文章・記録など** | 2,424 | 2,334（約96%） |
| **航行記録** | 483 | 311（約64%） |
| **メニュー・操作案内などのUI** | 814 | 115（約14%） |

### 主な方針

- **用語や固有名詞は、基本的に公式日本語訳のものを採用**
  - 「燃え盛る双子座」→「残り火の双子座」など、変えざるを得なかったものもいくつかあります
- **登場人物名を英語表記からカタカナへ**
- **可読性を上げるため、句読点や単語の切れ目で折るように改行位置を調整**
- **ゲーム内の会話ツリーを参照し、会話のやりとりを自然な形に**
- **会話・ノマイの文章・航行記録の間で、訳語を統一**

> **※:** 宇宙服HUDの燃料/重力表示、探査艇の計器など、一部はデザインを優先して英語表記に戻しています。

---

## フォント

英語版でのフォントの使い分けを踏襲します。（日本語版では、すべての表示に単一のフォントが使われていました）

| 表示する場所 | フォント |
|---|---|
| **会話・ノマイの文章など** | Murecho Medium |
| **メニュー・見出し・ゲームオーバー画面** | Murecho SemiBold |
| **航行記録・探査艇の表示・翻訳ツール** | M PLUS 1 Code（Medium / Bold） |
| **操縦席のモニター・シグナルスコープ** | M PLUS 1 Code（画面に合わせて調整済み） |
| **起動時のゲームパッド推奨画面** | M PLUS U |

あわせて、行間と会話の選択肢の間隔を、差し替えたフォントに合わせて整えます。

---

## バグ修正

ゲーム本体の軽微な不具合を修正します。

| 不具合 | 内容 |
|---|---|
| **起動画面の文字** | 起動時のゲームパッドを推奨する画面で、本来意図された文章が表示されない |
| **航行記録のスクロール案内** | ボタンプロンプトをオフにすると、説明欄のスクロール案内が空の枠になる |

---

## MOD設定

他のMODと干渉する場合に備えて、機能ごとにオン・オフできるようにしています。設定はゲーム内から変更できます。

| 設定 | 内容 | 
|---|---|
| **MODの翻訳** | オフにすると公式の日本語訳で表示します | 
| **フォントの修正** | フォントの差し替えと表示の調整（再起動後に反映） | 
| **軽微なバグ修正** | 上記のバグ修正 | 
| **翻訳切り替え機能** | 設定したキーを押すたびに、MOD訳・公式訳・英語原文を切り替えます（初期値オフ） | 

>  翻訳切り替え機能は、テストプレイで使っていたものを残しました。公式訳や原文と見比べたいときにどうぞ。

---

## クレジット・ライセンス

**翻訳の見直しとプログラムの作成には、「Claude Opus5.5」の補助を使用しています。訳文と仕様の判断・確認は作者が行っています。**

| 対象 | ライセンス・権利 |
|---|---|
| **MODのプログラム** | MIT License |
| **Murecho** | SIL Open Font License 1.1 — Copyright 2021 The Murecho Project Authors |
| **M PLUS 1 Code / M PLUS U** | SIL Open Font License 1.1 — Copyright 2021 The M+ FONTS Project Authors |

フォントのライセンス文は `assets` フォルダに同梱しています。

> **Outer Wilds** および、そのテキストの権利は Mobius Digital / Annapurna Interactive に帰属します。
