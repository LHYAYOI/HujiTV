# ルーン完成から方向指定・発射までの演出

## タブレットの操作

ルーンを完成させ、描いた指をいったん離す。背景が暗くなり、線が本の中央下に集まる。ルーンをつかむと魔法弾の見た目へ切り替わり、本の範囲内で上下左右に動かせる。指を離すとX座標に応じて1回発射する。バリアはその場で触れて離すと発動する。BookGameDragInput の Cast Origin、Cast Radius、Cast Shade で集合位置、つかめる範囲、暗幕の濃さを調整できる。

## 上画面との接続

- PCは `BookNetworkServer.Instance.CastAimChanged` を購読する。引数は登録済みの `PLAYER_SLOT` と `float`。左端が0、中央が0.5、右端が1。タブレットはドラッグ中に最新の位置を最大30回/秒で送り、発射パケットにも最終値を含める。
- 新しい端末から発射を受けると、PCは最終位置の `CastAimChanged`、選択終了の `CastSelectionChanged`、既存の `CastMagicReceived` の順で通知する。上画面側は発射処理まで選択したターゲットを保持する。既存の左右中央の方向は従来の発射処理・チュートリアル用。
- 上画面では照準中のプレイヤーごとに選択中のターゲットを保持する。有効なターゲットへの選択が切り替わった時に、照準を送ったプレイヤーの `slot` で `BookNetworkServer.Instance.NotifyTargetSelected(slot)` を1回呼ぶ。ターゲットが同じ間は繰り返し呼ばない。指定スロットのタブレットだけが BookHapticSettings の「方向選択」で振動する。戻り値は送信キューに入ったかを示す。PCとタブレットには同じ版を使う。

## Play Modeでの検証

BookScene で RuneSpellValidation を実行すると、完成・集合、照準の暗幕、上下左右のドラッグ、指を離した時の発射、フォーカス喪失時の取消、その場での発動を確認できる。結果と画面は Temp/RuneSpellValidation に出力する。

## 検証結果（2026-10-29）

- 現在のBookScene、Windows対象の既存UnityでRuneSpell COMPLETE。非Readable画像からの色取得、線の消去、4 ParticleSystem、集合前の入力拒否、弾の追従、Imageによる矢印、UIレイキャスト、左／中央／右の1回ずつの発射、即時クールダウン、尾の描画、取消、方向指定なしの即発動を確認。
- 粒子が次フレームにも保持されること、Coreの48頂点と非カリングを確認。01-dissolve／02-float／03-ready／04-aim／05-flightの実画面PNGを生成し、浮上・集合済み弾・画像矢印・発射を目視確認した。
- 既存Verify Rune FeedbackはRuneFeedback COMPLETE。Verify Book Obstacles In Current SceneはBookObstacleRuntime COMPLETE。手によるドラッグの体感・Android描画／実機入力・実PC間通信は今回未確認。
- 初期版はCanvasRenderer不足で粒子が実画面へ出なかった。RequireComponentを追加して修正。検証コードのリフレクションで同名オーバーロードの曖昧一致があり、DeclaredOnlyを指定して修正。修正後の最終検証は通過。
- Sceneを保存・差し替えず、Play Modeを終了。既存のScene・ページ・MagicData等の変更を維持した。
