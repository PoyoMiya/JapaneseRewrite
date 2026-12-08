# JapaneseRewrite

Outer Wilds の公式日本語訳を見直し、日本語のフォントと表示を整えるMODです。 Echoes of the Eye にも対応しています

An improved Japanese translation and Japanese font overhaul for Outer Wilds (including Echoes of the Eye).

・導入

Outer Wilds Mod Managerを導入し、Modマネージャー上から「Japanese Rewrite」を検索し、インストールしてください

GitHubからのダウンロードは不要です


・翻訳

ゲーム内の日本語テキスト 3,721項目のうち、約74%（2,760項目） に手を入れています

会話・ノマイの文章・記録など	2,424	2,334（約96%）

航行記録	483	311（約64%）

メニュー・操作案内などのUI	814	115（約14%）

主な方針としては

用語や固有名詞などは基本的に公式日本語訳のものを採用

(”燃え盛る双子座”→”残り火の双子座”など変えざるを得なかった物もいくつか)

登場人物名を英語表記からカタカナへ

可読性を上げるため、句読点や単語で折るように改行位置を調整

ゲームスクリプトから抽出した会話ツリーを参照し、キャラクター同士のやりとりを自然な形に

会話・ノマイの文章・航行記録の間で、訳語を統一

※宇宙服HUDの燃料/重力表示や、探査船の一部計器などはデザインを優先して英語に戻しています


・フォント

英語版でのフォントの使い分けを踏襲します。（日本語版では全ての表示に単一のフォントが使われていました）

会話・ノマイの文章など	Murecho Medium

メニュー・見出し・ゲームオーバー画面	Murecho SemiBold

航行記録・探査艇の表示・翻訳ツール	M PLUS 1 Code（Medium / Bold）

操縦席のモニター・シグナルスコープ	M PLUS 1 Code（画面に合わせて調整済）

起動時のゲームパッド推奨画面	M PLUS U 

あわせて、行間と会話の選択肢の間隔を、差し替えたフォントに合わせて整えます


・バグ修正

軽微な不具合を修正します

起動時のゲームパッドを推奨する画面で、本来意図された文章が表示されない問題

ボタンプロンプトをオフにすると、航行記録の説明欄のスクロール案内が空の枠になる問題


・MOD設定

他MODと干渉する場合を考えて各機能をオンオフ出来るようにしています

MODの翻訳	オフにすると公式の日本語訳で表示します	

フォントの修正	フォントの差し替えと表示の調整（再起動後に反映）	

軽微なバグ修正	上記のバグ修正	

おまけでテストプレイに使っていた翻訳切り替え機能を残しました

設定したキーを押すたびに、MOD訳・公式訳・英語原文を切り替えます (デフォルトはオフ)


・クレジット・ライセンス

MODのプログラム：MIT License

フォント（SIL Open Font License 1.1。ライセンス文は assets フォルダに同梱）

Murecho — Copyright 2021 The Murecho Project Authors

M PLUS 1 Code / M PLUS U — Copyright 2021 The M+ FONTS Project Authors

Outer Wilds および、そのテキストの権利は Mobius Digital / Annapurna Interactive に帰属します
