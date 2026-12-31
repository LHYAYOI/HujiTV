# Project Status

### 2026-12-28　チュートリアルの乗車・本画面再確認

- 通常速度の画面あり Play Mode で、金縁が的に重なること、初期の案内絵が出ないこと、絵本から寝室に進むことを確認。
- PC 上の P1 右利き・P2 左利きで発射を操作し、両者の発射受信を確認。実機は未使用。無音の 3 画面動画は Logs/StoryLookReview/StoryLookReviewTrio.mp4。

### 2026-12-28　チュートリアルの案内と的の縁

- TutorialStoryArt の利き手・本開き・メニューの挿絵表示を削除。文字案内と絵本導入の挿絵は維持。
- 金縁を的の面に近づけ、PNG の透明な内周の中心に合わせた。斜めから見た際の位置ずれを抑える。画像の内周位置を確認。Play Mode での見え方は未確認。

### 2026-12-28　チュートリアルの挿絵と夜空

- TutorialStoryArt が暗闇の練習に星空、利き手・開く・メニューの案内絵、的の金縁を追加。CaveStory のベッド、花瓶、アーチを絵本風の挿絵で表示。穴と当たり判定、進行処理は維持。
- Resources/TutorialArt の PNG は今回 AI 生成した画像を切り出したもの。Story_AI はベッド・花瓶・アーチ・部屋、Lesson_AI は手・開いた本・メニュー・金縁。Room は未使用。
- 検証コピーの通常速度・画面あり・無音 Play Mode で P1 右利き、P2 左利きを PC から操作。両席のボールとにおいの受信、絵本から寝室到達を確認。3画面動画は Logs/StoryLook/StoryLookTrio.mp4。実機は未確認。

### 2026-12-28　絵本導入の垂直レール

- YasudaGameScene 専用の CavePractice.prefab で SP_Practice_Ride のノット7～10を下りカーブ、垂直区間、引き起こしに変更。3段のベッドと出口アーチを合わせ、CaveRail.asset を既存ジェネレーターで再生成。今後も走路を変える際は表示用メッシュの更新と穴の中心の確認が必要。
- PracticeRide はレールと同じスプライン上方向で車体・視点を回転。CaveStory は絵本15秒時に垂直区間を約3.13→3.93m/sで通す。字幕は穴の縁に隠れない距離へ寄せ、近クリップ面は絵本終了時に復元。
- 検証コピーの画面あり・通常速度・無音の Play Mode で絵本導入から開始。乗車視点でレール、各段の顔と字幕、姿勢の復帰と寝室到達を確認。動画はローカル Logs/BedRail/BedRailRide.mp4。今回は本の接続と実機は未検証。

### 2026-12-28　練習の初回発射の負荷を軽減

- BookGameDragInput で弾プレビュー・合成シェーダー・方向矢印を非同期先読み。Editor ではタイトル準備時に PracticeEffects が練習用ボールの Visual と発射光を小さな RenderTexture に事前描画。通常の発射・命中・通信は変更なし。
- 検証コピーの通常速度・画面あり・無音、動画収録なし。PC 上で P1 右、P2 左の本に自動入力。初弾を含む計測開始40〜46秒の最大 Update 間隔は乗車 201→189ms、P1 277→86ms、P2 292→84ms。2人のボール再発射、におい、寝室到達まで確認。乗車単独の Profiler では粒子の初回マテリアル初期化を伴う約130msのフレームが再現しなくなった。3画面時に残る約189msの単発の遅れは未特定。実機とビルド、再録画時の負荷は未検証。計測ログはローカル Logs/CastPerf。

### 2026-12-28　暗闇の練習と落下演出の3画面録画

- PC上の検証用Unity 3本を通常速度・画面あり・無音で接続。P1右利き、P2左利きで本に自動入力し、表紙・目次・ボール・オバケ大全・においを通過。乗車側で両魔法とも P1 LEFT と P2 RIGHT を受信。3段の落下で字幕が顔を避け、寝室で開き直した両方の本に利き手設定が維持されることを確認。実機タッチは未確認。ローカル動画は Logs/BedTrio/BedTrio.mp4。

### 2026-12-28　落下中の字幕位置と乗車動画

- CaveStory の Fall Caption X で落下中の字幕の横位置を指定。初期値は左端から画面幅の21%。見下ろす前に移動し、3段目の通過後に中央へ戻る。
- YasudaGameScene 検証コピーの通常速度・無音の画面あり Play Mode で、両席を Ride Chapters と同じ操作・命中テストで進行。3段で顔と字幕が重ならず、寝室へ進むことを確認。本と端末の接続は今回の確認対象外。動画はローカルの Logs/BedMovie/BedFallRide.mp4。

### 2026-12-28　暗闇の練習とベッドの落下

- YasudaGameScene 専用 CavePractice の結晶・岩・天井・水面を非表示にした。レールと教材の既存の距離・接近フェードを残し、絵本の床は局所的に暗くした。全体の RenderSettings は変更していない。
- Story descent に3段のベッドを事前配置。CaveStory で花瓶から真下へ視線を移し、各ベッドの穴を順に通ってから暗闇で寝室のアーチへ復帰。穴は CaveSurface の描画上の切り抜き。操作方法は PRACTICE_TEXT.md を参照。
- 無音の検証用コピーで通常速度 Play Mode を使用。両席は Ride Chapters と同じ操作・命中テストで進行。専用素材の適用とカメラ修正後は絵本導入から再確認し、3段の穴と寝室への復帰を確認。タブレットの再検証は未実施。寝ている子の顔が字幕の後ろを通る瞬間がある。確認画像はローカルの Logs/BedFall。

### 2026-12-26　洞窟チュートリアルの3画面確認

- YasudaGameScene と BookScene 2台を検証コピーの画面あり Play Mode でローカル接続。通常速度、無音。検証用のボタン・ポインター入力で P1 右利き、P2 左利きを選択し、表紙スワイプ、目次からボール、左右の的、オバケ大全、におい、絵本導入、寝室への遷移を通過。両魔法とも上画面で P1 LEFT と P2 RIGHT を受信。寝室で本を開き直した後もルーン位置は右・左を維持。
- ローカルの録画は Logs/CaveFilm/CaveTutorial.mp4。実機タッチと手描きの操作性は未確認。ゲーム本体の変更なし。

### 2026-12-26　結晶の洞窟と絵本導入

- YasudaGameScene の PracticeRoom 参照を専用の [CavePractice](Prefabs/Practice/Cave/CavePractice.prefab) に差し替えた。旧共有 Prefab と他シーンは維持。手順・文言・配置は [チュートリアル設定](PRACTICE_TEXT.md)。作業前のローカル控えは Logs/CaveRide/Before.zip。
- 通信値 40～47 を使用。CaveTablet が端末ごとの利き手選択、表紙、目次操作とゴースト閲覧を報告。右利きなら右、左利きなら左に呪文のルーンを配置し、本編に入っても同一セッションでは維持する。元のページアセットは変更しない。洞窟だけ全魔法で方向を選び、専用弾がない即時魔法にはボールを代用。
- 乗車側は PracticeRoom が参加者の達成を集計し、PracticeRide がノット 1～5 で停止。新しい練習では「開ける」不要。CaveStory でアーチ通過、花瓶、遠ざかるベッドと睡眠記号、出口の書き割りを再生して寝室へ。アーチ・結晶・花瓶・ベッド・睡眠記号は仮素材。本文・秒数は PracticeLesson.asset。旧資料 PDF の練習欄は変更前のもの。
- 通常速度・無音の検証コピーで上画面と２冊を localhost 接続。自動操作で P1 右利き、P2 左利き。利き手選択と開表紙は操作先を直接呼び、目次と大全ボタンのイベント、ルーン・矢印のポインター入力を再現。両席のボール（6）とにおい（9）の受信、弱点閲覧、両方の達成、寝室での左右維持を確認。Logs/CaveRide の QA.log・n0～n2.txt。最終調整後は利き手ボタン位置と左右の本、絵本導入チャプターから最後の文と寝室への切り替えを別々に再確認。実機・全魔法の個別試射・最終版の３画面再通しは未確認。

### 2026-12-24　共有用の操作ガイド

- [デバッグとステージ配置ガイド](YasudaGameScene_Guide.pdf)（全5ページ）。無音の検証コピーで Hierarchy の検索結果、Play Mode の Ride Chapters と Magic Fire Debug を撮影。乗車画像は過去の寝室検証から使用。全ページを描画し、検索用の文字を抽出して確認。今回は全章の試走や実機での発射は未実施。

### 2026-12-24　上画面のデバッグ手順と配置一覧

- [ステージ配置資料](STAGE_PREFAB_AUDIT.md) 冒頭に Magic Fire Debug、Ride Chapters の操作と Hierarchy 検索名を追加。両ウィンドウのコード、YasudaGameScene と配置先の Prefab を照合。資料のみの変更で Play Mode は未実施。

### 2026-12-23　右上の目次のカーソル色を調整

- BookPageMenu で現在の見開きは従来の黄色（#FFDC7C）に戻し、カーソルを合わせた行と押下中の行にはオレンジ（#ED882E）を重ねる。
- 検証コピーの BookScene を Play Mode で再生し、両大全でのホバー、呪文一覧での行移動・退出・押下と「開ける」への移動を EventSystem の模擬入力で確認。画像は Logs/MenuTrial。タブレット実機は未確認。

### 2026-12-23　BookScene 右上のページ一覧（試用）

- 左上の大全切り替え栞を維持し、ページ別の栞を右上のメニューに変更。BookScene > BookGameBootstrap > Book Game Bootstrap の Show Page Tabs を有効のまま、Use Page Menu をオフにして再生すれば旧表示。元ファイルのローカル控えは Logs/MenuTrial/Before。Inspectorでの切り替えは再生開始時に反映。
- BookPageTabs は従来の位置計算とアイコンを担当。BookPageMenu は現在のページ順で一覧を組み、選択時は既存の NavigateToTab で移動。表記変更は BookPageMenu.Title で行う。試用版では解放前も一覧にお化け名を表示する。
- 無音・通常速度の画面あり検証コピーで BookScene を再生。右上・外側・×、13番目→4番目、一覧を開いたまま左上の切り替え、オバケ大全2番目→ジュモン大全4番目への復帰、「開ける」をなぞって中央発射操作とメニュー再表示、旧栞での4番目への移動を確認。画像とログは Logs/MenuTrial。タブレット実機、サーバーとの通信とチュートリアル通しは今回未確認。

### 2026-12-23　寝室1戦目を15秒に延長・大全の色名を統一

- YasudaGameScene の BedroomGhostConversation が参照する1戦目の BattleData（651405540）のみ10秒から15秒に変更。YasudaBookViewController で、元絵の色名とふりがなの上に「オレンジのヤツ」を表示。対象は MiniGhostHiddenNotes と PV_Obake_MiniGhost_R。将来 Obake_Minighost2.png 自体の文字を直す際は UpdateGhostHint とその呼び出し・表示用フィールドを外せる。
- 無音、画面あり、通常速度のPC内3画面検証。照準対象が2体になってから両方の表紙を開き、ミニお化けのヒントを3秒表示し、呪文へ戻って自動入力。15秒の設定を確認。上画面でP1「におい」右を7.83秒、P2「水」左を8.54秒で受信。9.06秒で全滅通知と撃破記録。解放前の見出しは両席で確認。解放後の実画面・実機・人の所要時間は未確認。動画はローカル Logs/Guide15/Bedroom-15s.mp4（映像の取得間隔は最大約0.47秒）。

### 2026-12-23　寝室1戦目で両席とも表紙から弱点を確認して発射

- 通常速度・画面あり・無音の検証コピー3つで、プレイヤー2人とも照準対象が2体になるまで表紙で待機。両冊でオバケ大全のミニお化けのヒントを表示し、3秒間待ってジュモン大全へ戻り、ルーン・方向選択を自動入力した。実機や初見プレイヤーの所要時間は未測定。
- 制限10秒。P1の「におい」右を8.13秒、P2の「水」左を9.04秒で受信。9.60秒で全滅イベントと撃破記録を確認。画面上でオレンジに見える敵は大全では「黄色いヤツ」。ゲーム本体変更なし。同期動画はローカル Logs/GuideRace/Bedroom-Guide.mp4。

### 2026-12-23　寝室1戦目のPC内2人同時接続テスト

- 画面あり・無音・通常速度の検証コピー3つ。YasudaGameScene に TransportClientTest 経由で BookScene を2冊接続。「話し声？」直前から開始し、両席で栞の移動処理を使って該当ページを先に開き、対象2体が射程に入ってからポインター入力を自動化。
- P1の「におい」ID 9・右を2.48秒後、P2の「水」ID 10・左を3.24秒後に上画面で受信。青とオレンジにそれぞれ着弾。3.83秒後に m_onAllDefeated が発火し、COMPLETED・対象0体・MINI_GHOST撃破記録を確認。人の操作時間や実機の通信遅延は未計測。ゲーム本体の変更なし。画像とログはローカル Logs/DualRefs。

### 2026-12-23　GUID修正後の画面ありPlay Mode確認

- 検証コピーで通常速度・無音、PC上のポインター入力を自動化。BookValidation の12〜13ページ「閉める」を2画なぞり、中央方向の発射確定と入力待機への復帰を確認。起動時はページDBの一覧が優先される。
- YasudaGameScene と TransportClientTest → BookScene をP1で接続。練習の左の的にボール（ID 6）を当てて次へ。チャプターで寝室1戦目に入り、別々の再生で「におい」（ID 9）を左へ撃つとオレンジが生存、右へ撃つと青の撃破演出と照準対象2→1を確認。
- 通常の通信発射は PlayerController が同じDBを使用。シーン内の MagicManager.RequestCast も別途ID 3・9で実行し、CloseMagic・SmellMagic の通知を確認。対象の参照エラーなし。初回上画面に CancellationTokenSource の二重Disposeメッセージが1回あり、通常戦闘2回では再現せず。画像とログはローカル Logs/RefRide。実機とP2は未確認。

### 2026-12-23　前回監査の未解決GUIDを35件から32件へ

- 担当内の3件を修正。BookValidation.prefab の TestPage は旧データが CloseMagic を参照していたため PD_Jumon_Close に置換。TestRuneData も同ページの CloseRune に統一。共用 MagicManager.prefab は承認を受けて TestMagicDatabase を現行 MagicDatabase に変更。シーン個別の設定は維持。
- 前回のUnity監査結果とGit履歴、現行の Assets・Packages・Library/PackageCache の.metaを照合。対象6拡張子で再走査し、残りは共通描画設定11、他担当19、復旧用2。詳細はローカルの Logs/YasudaAudit/GUID-report.md。既存の未解決参照が実際の描画・動作に及ぼす影響と Play Mode は未確認。

### 2026-12-23　Editorメニュー統合と未使用データ整理

- Tools → YasudaHaruto に16項目を集約。Rune Editor、Roller Coaster（8項目）、Preview → Soft Edge Pulse を移動。担当内の手順書も更新。
- 旧ページドロッププレビュー、旧デモ2人通信テストと専用素材の計7点、再生成で残った線路8・外壁5・天井10点を対応する.metaとともに削除（約383 MiB）。旧デモのシーン、シーンから直接参照されない実行時用素材、現行の検証機能は維持。
- Unity 6000.3.23f1 の検証コピーでコンパイル、メニュー16件の重複なし、残存828点のGUIDと保護対象604点の維持、新たな未解決GUIDなしを確認。Logs/MenuAfter.log、Logs/YasudaAudit/verify-result.txt、削除一覧は Logs/YasudaAudit/removed.txt。
- 既存の未解決GUID候補35件は原因未調査。Play Modeと各作成ツールの実行は未確認。

### 2026-12-23　チュートリアル表示文を Inspector に集約

- Tools → YasudaHaruto → チュートリアルの表示文 で Resources/PracticeLesson.asset を選択。乗車画面の見出し7、席別8（P1・P2接頭辞を含む）、着弾反応5、本の案内10を日本語のInspectorで編集可能。[初期文と編集方法](PRACTICE_TEXT.md)。案内が空欄なら非表示。栞のフォント代替は維持。
- PracticeCaption / PracticeRoom / PracticeTablet で同じアセットを参照。本の発射案内は左・右・上を独立して編集。各ビルドに設定を含むため、別端末にライブ同期はしない。
- Unity 6000.3.23f1 の検証コピーでバッチテスト成功（Logs/PracticeText.log）。メニュー、専用Editorの選択、日本語ラベル、PrefabとResourcesの参照一致、初期値、案内分岐、SerializedObjectでの文言変更・空欄を確認。今回は画面ありPlay Modeと実機での表示確認は未実施。

### 2026-12-23　停車式チュートリアルと本2冊の確認

- Prefabs/Practice/PracticeRoom.prefab 内の SP_Practice_Ride を固定走路に変更。ノット0から発進し、1で赤白の的、2で右に26度注視しゴーストの的・大全・弱点、3で扉。ノット4で寝室へ切り替え、5までは断面を見せないための余長。Spirit rail の RailSplineMesh は map/bunki/duct_lane.fbx の rail_straight から PracticeRoute.asset をEditorで生成。スプライン形状変更時は線路も再生成する。ノット順を維持すること。
- PracticeRide.Speed は区間の平均速度2.6m/s、GhostLookAngle は2か所目の注視補正。教材の配置は Escort 子を調整。各区間の移動開始時に暗がりで配置を切り替え、PracticeLighting で接近中に見せる。停止時まで新しい操作を要求しない。PracticeLane で成功した席の本を弾ませ、PracticeBookGuide で完成→中央下→矢印→発射を例示。見本は各席が完了するまでループし、端末の指の動きとは同期しない。
- [表示文一覧](PRACTICE_TEXT.md) を追加。テキスト内容は従来どおり。Main/Main_GameScene.unity にも同じ練習室Prefabの参照がある。シーンファイルや共有スクリプトは変更なし。
- 無音、通常速度、画面ありのUnity検証用コピー3つでYasudaGameSceneとTransportClientTestからのBookScene 2冊をPC内接続。ポインター入力を自動化し、両席のボール2回・大全切替・におい、P1の開けるで寝室へ。P2は扉のページを開いて待機。両方とも closed=True / ready=True まで確認。3画面の録画はローカル Logs/TwoBooksRide/L/Tutorial.mp4。実機の手触り、音、Main_GameSceneの再生は未確認。線路をEditorで上書きした直後に古い描画が残ったため保存データを開き直して再確認した。

### 2026-12-23　走行式チュートリアル

- YasudaGameScene の Prefabs/Practice/PracticeRoom.prefab を更新。Main/Main_GameScene.unity にも同じPrefabの参照あり。シーンファイル・他担当のコード・タブレット側の進行条件は変更なし。
- PracticeRide は実際のワゴンを直線上で進め、Spirit rail の事前配置区間を継ぎ目で循環。本編の duct_lane.fbx の rail_straight と RideRailReveal.shader を使用。Speed は 1.35m/s、ApproachSeconds は 3.2秒、ApproachDistance は 7m。開始地点からの相対配置は Escort 配下で調整。Fireflies は無効。開扉時はその地点から SP_Practice_Exit を使って加速。
- PracticeLane の Drift で左右の揺れ幅を調整。最初は赤白の的、次は同じ木目に青いゴーストの絵をピン留め。大全確認から弱点命中までは同じ的を保持。GuideBook の Animator は無効。PracticeBookGuide が紙面の左右を投影し、実データのルーンと方向別の発射例を表示。文案は保留し「栞」がフォント未収録の時だけ「しおり」で表示。
- 2026-12-23　無音・画面あり・通常速度の検証コピーで YasudaGameScene のタイトルから出発。Editor用 TryShot / TryRead で両席の入力を代行。1回目は4秒ずらして両席命中、ボール無効→大全→におい→開ける→寝室移行まで確認。録画 Logs/TwoBooksRide/H/Ride.mp4。実機・タブレット通信の再検証、Main_GameScene の再生は未実施。

### 2026-12-22　練習用の的の視認性と寝室BGMの初回デコード

- Prefabs/Practice/PracticeRoom.prefab の左右の的を調整。白い照準が回る帯に既存の濃い Ink を使用し、色付きの縁を広げ、中心とお化けの絵を縮小。照準、本編の共通素材、命中位置と判定は変更なし。
- 録画なしの比較で寝室進入時に AudioManager.CrossFadeBgmCoroutine → SoundManager.LoadFMODSound が198.7ms。YasudaGameScene の RideCheckpoints に BedRoom_BGM の SoundData を参照させ、通常のタイトル準備中に未読込の音声だけ LoadAudioData する。同期デコードのコストはタイトル準備側に移る。再生タイミングは AreaBgmTrigger を維持。音源・インポート設定・担当外コードは未変更。
- 無音・通常速度の画面ありPlay Mode。録画なしの約9秒間のProfiler比較でメインスレッド最長213.4→41.9ms。Logs/TwoBooksRide/{baseline,after}/markers.txt には10ms以上のサンプルを保存。PC上で本2冊を同時接続し、入力自動化でターミナルから寝室へ。前回Bと今回Cで寝室進入の前3秒～後5秒の乗車映像の最大フレーム間隔582→105ms。両方とも表紙閉じ・呪文13件・busy=False。完成動画はローカル Logs/TwoBooksRide/C/Tutorial-C.mp4 と Bedroom-Entry.mp4。今回の全編23秒付近（初回ボール命中）には別の約508msの録画間隔があり原因未特定。実機負荷・音の聴感は未検証。

### 2026-12-22　扉通過時の本の再読込を廃止・練習室の本編演出

- 練習終了時に PracticeTablet が BookScene 全体を再ロードしていた。EXIT で CloseBook を再生し、BookGameBootstrap.FinishPractice と BookGameController.RestoreCatalogs で通常の呪文・大全を同じ描画先に入れ替える。セッション変更と交換失敗時の再ロードは維持。通常の LessonTablet は練習状態の解除後に購読する。
- PracticeRoom.prefab に本編の TargetLockUICanvas と StoryText を事前配置。PracticeEffects が練習専用の左右・中央の判定を本編 LockOnTargetController、MagicBulletController の追尾と着弾に接続。PracticeCaption は StoryTextController.Appear を使い、ルーンのお手本だけ従来の描画を維持。Hamada側ファイル変更なし。
- PC上の画面あり・無音Play Mode 3つで両冊からポインター自動操作。ターミナル→練習→P1が「開ける」→寝室まで確認。両冊とも同じインスタンスで spells=13、closed=True、init=True、busy=False。録画59～69秒の最大フレーム間隔はP1 796→116ms、P2 2225→119ms。乗車側の暗転に582msの間隔あり。白い未選択レティクルがクリーム色の的に重なる所はやや見えにくい。実機の所要時間は未確認。
- 動画はローカル Logs/TwoBooksRide/B/Bedroom-Entry.mp4（扉～寝室）、Tutorial-Updated.mp4（全編）。前回はAフォルダ。

### 2026-12-22　練習室をPC上の2冊の本で通し確認

- 検証用コピー3つの画面あり・無音Play Mode（Time.timeScale=1）で YasudaGameScene に BookScene の Player 1・2 を同時接続。実際のタブレットの代わりにルーン座標に沿ってポインター入力を自動化し、栞ボタンを使用。両席ともボール2回、大全の閲覧、においで撃破、最後にP1が中央へ「開ける」を撃ち、寝室の起床演出に到達。乗車側で全7発の方向と魔法IDを確認。ゲーム本体の変更なし。
- 録画はローカルの Logs/TwoBooksRide/A/Tutorial.mp4（72.52秒）。寝室移行時の本の再読込で灰色表示とP2の約2.2秒のフレーム間隔あり。両方とも表紙に復帰。実機でのタッチと切替負荷は未確認。

### 2026-12-22　YasudaGameScene 出発時の練習とチャプター移動

- 通常の出発で駅から寝室に移る間に、シーン直下の非アクティブな PracticeRoom を使用。Prefabs/Practice/PracticeRoom.prefab の P1・P2 配下に本・的・発射位置、BedroomDoor に扉、SP_Practice_Exit に走路を事前配置。原点はワゴン停車位置で Y=-1000。レイヤー30を維持し、配置はシーンのインスタンスで調整。Resources/PracticeLesson.asset で案内・秒数・ページ参照を設定。Assets/item/book の既存モデル・アニメ・画像を使用。
- Scripts/Tutorial の PracticeRoom がPC側の段階を管理。PracticeLane が各席の演出、PracticeCaption が乗車画面、PracticeTablet がタブレットの案内と閲覧報告を担当。両席でボール命中→青い的にボール無効→オバケ大全閲覧→においで撃破。最後はどちらかの「開ける」中央命中で進む。通過後に本編のページ構成へ復帰。旧 LessonDirector とは状態値を分離。共通発表シーンには配置なし。
- 旧数字キーでの章移動は廃止。Play Mode で Tools/YasudaHaruto/Ride Chapters。次の練習の参加者、各席の命中・閲覧テスト、従来の11地点への移動を用意。寝室直接指定は練習を経由しない。
- 作業用コピーで通常速度・画面あり・無音のPlay Mode。PC上の2接続で練習段階の送受信、片方で開扉、寝室復帰と寝室2戦目への章移動を確認。別途 BookScene に段階を入力し大全切替、ボール→におい→開けるの追加と通常13種に戻ることを確認。実機2台での通し操作は未確認。検証後に未接続時の案内と通信バナーの重なりを防止。

### 2026-12-22　最適化を一旦保留、チュートリアルは方針検討中

- 再開時の候補は音声の先読み（寝室・廊下のBGM読み込みが再走でも約210〜240ms）、廊下の追加灯の影と他区間の描画、ターミナルの高密度メッシュ、敵初回生成。左右のロウは第一段階を実施済み。さらに手を入れる場合は法線・接線の負荷を個別計測し、見た目を比較。Editor固有の初回コンパイルと章移動時のGCを分け、Development Buildでも検証する。下記2件の実測記録を参照。
- 対象候補は YasudaGameScene の通常出発から寝室まで。旧 LessonDirector は中央方向と段階で判定し、BookGameBootstrap は練習時に栞を作らない。2人の個別命中、大全閲覧、ページ開放には変更が必要。添付 book_mdl_tex_anim.unitypackage の5素材は既存 Assets/item/book と内容・GUID一致。インポートや実装は未実施。

### 2026-12-22　壁の左右のロウを軽量化

- WallWaxRunoff は区間ローカルの最大範囲と Renderer.isVisible を併用。視野外で影や別カメラにも使われない流れは時刻と乱数だけ進め、再表示時に更新する。WallWaxMesh は標準 URP/Lit の未使用頂点色を省略。法線・接線、流速、44本の目印、壁の材質は維持。
- YasudaGameScene の検証コピーで変更前後とも通常速度・画面あり・無音、Doors から第2分岐へ。戦闘中の WallWaxRunoff.LateUpdate 中央値15.405→11.998ms、フレーム時間中央値34.038→30.422ms。各1走、4フレーム間隔で抽出、撮影と集計付近を除外。35本の頂点位置と法線を5段階で比較しバイナリ一致。ローカル資料 Logs/WaxPerfQA/Compare.html。実機ビルド未計測。

### 2026-12-22　YasudaGameScene の負荷調査（実装変更なし）

- ローカル資料 Logs/RideProfileQA/Report.html。無音・画面あり・等速の検証コピーで Unity Profiler を使用。章移動でタイトルから寝室、廊下、指揮者、第2分岐と壁戦、リザルトを区間別に計測。タイトル・寝室・廊下は再走。実機ビルドとGPU律速は未確認。
- 改善候補は壁戦の WallWaxRunoff.LateUpdate（等間隔サンプル中央値12.73ms）、BGM切替の SoundManager.LoadFMODSound（再走でも約210〜240ms）、廊下の追加灯の影。初回の寝室約1秒停止にはEditorのシェーダーコンパイルが含まれ、再走は約86ms。章移動直後のGCは通常走行と分けて扱う。

### 2026-12-22　壁オバケの部屋の左右のロウをシーンで調整

- YasudaGameScene の壁10区間に Wax Origin を左右22本ずつ配置。[配置資料](STAGE_PREFAB_AUDIT.md)参照。壁の共有Prefab・材質・敵本体のしずくは変更なし。
- 無音・画面あり・通常速度の検証コピーで変更前後とも Doors から第2分岐を選択。進入・点火・ドリーズームと戦闘時の乗車画像を比較。44本の位置・乱数・初期速度・太さ、Flow Rate 0.17 を照合。今回の視野と距離で生成された35本の流れを記録。検証中だけ左の1本を25cm下げ、上端が2.66→2.41m、隣は2.66mを維持。

### 2026-12-22　寝室出口の注視点と霧の位置を事前配置

- YasudaGameScene の BedRoom/Bedroom Door Anchors 配下で Camera Focus と Fog Origin を個別に移動できる。共有の BedRoom と hatake の DoorAutoOpen は未変更。[配置資料](STAGE_PREFAB_AUDIT.md)参照。
- 変更前後の検証コピーで通常速度・画面あり・無音の Play Mode を実行。CatchBall から2戦目の時間切れと反撃を経て、魔法発射デバッグの P1「開ける」で扉を開き、廊下約4mまで乗車画面を比較。

### 2026-12-21　廊下の窓の稲光を事前配置

- YasudaGameScene の Hallway/HallWindowFlash に額縁と左壁の2灯を配置。調整方法は[配置資料](STAGE_PREFAB_AUDIT.md)を参照。未配置のシーンでは従来の生成処理を維持。
- 無音・画面ありの検証コピーで変更前後に Hall の入口から通常速度で走行。初回発光は10.007m→10.008m、消灯まで0.944秒→0.958秒。絵の左半分・窓桟の影・左壁への広がりと二段の点滅を乗車画像で比較。両灯の最大光量は25600と500のまま。

### 2026-12-21　壁オバケの部屋の天井裏板と照明を事前配置

- YasudaGameScene の WallBranchRoom/ Straight hallway 直下に Data/WallRoom/WallRoomLighting.prefab を追加。入口・戦闘・角・出口の裏板4枚は WallCeilingPanel.asset を共用。曲がり角のスポットと補助面、出口の点光源をシーンで編集できる。[配置資料](STAGE_PREFAB_AUDIT.md) 参照。共有の部屋Prefabは未変更。未配置シーンは従来の生成経路を使用。
- 検証コピーで変更前後に無音・通常速度・画面ありで Doors から第2分岐を選択。発射ウィンドウのP1の「火をつける」で5回命中し撃退。それぞれ同じワゴンで扉を通って帰還トンネルへ進んだ。最終版と検証シーンのSHA256一致。
- 戦闘中は2灯とも消灯、角は最大135で約4秒後に消灯、出口灯は再発進時に5。比較画像で天井の隙間や出口照明に目立つ変化なし。Logs/WallLightingQA の before と final に test.txt と乗車画像を保存。走行中の例外なし。Unity終了時の既存のJobTempAlloc警告あり。時間切れと他シーンは未確認。

### 2026-12-21　魔法発射デバッグの2列表示とPlayer 2有効化

- Tools → YasudaHaruto → Magic Fire Debug。左がPlayer 1、右がPlayer 2。上部の「Player 2 をデバッグ用に有効化」で再生中のTargetSelectorの強制有効フラグを切り替える。ウィンドウ終了時に元の設定へ復帰。実機の接続状態は変更しない。
- YasudaGameScene とウィンドウのファイルが一致する検証コピーで、無音・通常速度・画面あり。寝室1戦目でチェックのオン→オフ→オン、両列のスライダー操作、P1から青に「におい」、P2からオレンジに「水」を確認。2体が倒れ、撃破記録も成立。閉じた後はP2無効・照準解除。Logs/ParallelMagicQA の test.txt、locked.jpg、hit.jpg 参照。実機未確認。終了時に従来のJobTempAlloc警告あり。

### 2026-12-21　魔法発射デバッグの照準表示と操作簡略化

- Tools → YasudaHaruto → Magic Fire Debug でスライダーを動かしたプレイヤーのレティクルを表示。魔法ごとの「発射」から方向 NONE を渡し、既存の照準先に応じた軌道を使用。即時魔法は「発動」。発射時はその人のデバッグ照準を解除し、ウィンドウ終了時に両方を解除する。BookNetworkServer の追加状態は UNITY_EDITOR 限定。通信の詠唱状態には書き込まない。
- YasudaGameScene の無音・通常速度・画面ありの検証コピーで寝室1戦目を再生。P2を一時的に有効化し、スライダー操作前、P1のみ、両者、P1発射後、P2発射後の照準状態を確認。P1のにおいで青、P2の水でオレンジを撃破し全滅記録も成立。Logs/AimWindowQA の dual3.txt、locked.jpg、hit.jpg 参照。実機未確認。Unity終了時の既存の JobTempAlloc 警告あり。

### 2026-12-21　寝室1戦目で2人分のデバッグ発射を確認

- YasudaGameScene と発射ウィンドウが一致する検証コピーで、無音・画面あり・通常速度。Voices から開始し、TargetSelector の m_forceEnablePlayer2ForDebug を再生中だけ有効化。ウィンドウのプレイヤータブ、照準スライダー、方向ボタンを操作した。ゲームコード、シーン、既定設定の変更なし。
- P1 は照準0.856で青の MiniGhostA に「におい」左、P2 は0.195でオレンジの MiniGhostB に「水」右。2発目まで別々の照準先が維持され、両方の弾生成・撃破状態・全滅記録の成立を確認。実機通信は対象外。Logs/DualSpellQA の dual3.txt、Run3.log、locked.png、hit.png、after.png を参照。終了時に従来の JobTempAlloc 警告あり。

### 2026-12-21　魔法発射デバッグウィンドウ

- Unity の Tools → YasudaHaruto → Magic Fire Debug から開く。上画面の Play 中に、魔法ごとの左・中央・右ボタンで現在の照準先へ発射。照準位置はスライダーで変更可能。即時魔法は照準不要。Player 2 はゲーム側で有効なときに使用可能。
- Scripts/Book/Validation/Editor/MagicFireDebugWindow.cs が PlayerController の参照を SerializedObject で読み、既存の FireBullet を呼ぶ。キー割当やシーンには変更なし。実行中に登録を変えたら再読込する。
- 無音の画面あり検証コピーで YasudaGameScene を再生。ウィンドウに13種を読み込み、Player 1 で照準なしの点灯イベント、MouthTarget に火の3方向の異なる制御点、落とす・開けるの弾生成を確認。Logs/SpellWindowQA/test2.txt に記録。Player 2、実機通信、全魔法の着弾効果は未確認。

### 2026-12-21　壁の部屋の燭台を事前配置

- YasudaGameScene で旧燭台22台を Data/WallRoom/WallCandle.prefab に置換。既存の親、位置、回転を維持。従来の WallCandleSequence が組み立てる L 字型から、炎3つと中央の LightShake 付きライト1つを保存。左右の休止ライトは除外。共有の WallBranchRoom と Arai の素材は変更なし。
- Hierarchy で t:WallCandle を検索し各台の Transform を調整する。[配置資料](STAGE_PREFAB_AUDIT.md) に手順を記載。WallCandle がない部屋だけ旧方式で生成する。
- 画面あり・無音・通常速度で Doors から SetRoute(1) を使い、旧配置と新配置を比較。22台の位置・回転と点火順が一致。最終版は2.807秒で全点火し、0.259秒後からドリーで画角60度→33度。乗車画像とログは Logs/CandlePlacement の before、final。最終版に例外なし。終了時に従来の JobTempAlloc 警告あり。戦闘終了以降と他シーンは未確認。

### 2026-12-21　蜘蛛の部屋側の出口を事前配置

- YasudaGameScene の StageSpline/Room4_Odoriba/Spider Room Exit 40 を従来と同じローカル位置 (45.55, -6.44, -10.8) で配置。RideAction の RollerCoasterStageEntry がこの SplineContainer を優先し、未配置のシーンのみ従来どおり生成する。共有Prefabの変更なし。位置調整時は [配置資料](STAGE_PREFAB_AUDIT.md) を参照。
- 最終版のシーンとスクリプトのSHA256が一致するコピーで無音・画面あり・通常速度。Doors から SetRoute(2) を呼び、PCの FireBullet で MouthTarget に OpenMagic を発射。出口の口は1つ。ワゴン112830が事前配置した出口線から Path_06_Landing_Main の44.012mへ合流し、蜘蛛と戦わず SP_08_Spiral_Descent に到達。Logs/ExitPlacement の ride.txt、Run.log と乗車画像を参照。
- 初回コピーのパッケージ不足を復旧し、Unityの再保存で生じた無関係な変更を除いて再試走。最終走行で例外とゼロ方向警告は0件。終了時に過去の検証でも出ていた JobTempAlloc 警告あり。実機の本と他シーンの再生は未確認。

### 2026-12-21　YasudaGameScene のステージ配置調査

- [ステージ配置とPrefab化候補](STAGE_PREFAB_AUDIT.md) に編集時と検証コピーのPlay Mode 4時点の差、上書きされる座標、移行順を記録。既存のコースター出口Prefabの事前配置、壁の燭台22台、天井裏と照明の順で提案。
- 資料のみ。ゲーム側は未変更。通し走行と負荷比較は未実施。検証時の一覧はローカルの Logs/StageLayoutAudit に保存。

### 2026-12-21　通常の音声設定でのリプレイ確認（調査のみ）

- YasudaGameScene、AudioManager.asset、EditorDiskReplayRecorder.cs が元と同一の検証コピーで、-noaudio なし、Unity の出音だけミュートして3回再生。いずれも 48000 Hz / Stereo。以前の音声無効化検証で出た 44100 / 48000 Hz の要求エラーは0件。
- 別件で初回映像の遅れにより Capture clock gap exceeded 2 seconds が3回とも発生。最初の試走でチャプター移動後に作り直された録画セッションは映像・音声とも進行。今回は音声設定の確認までとの指定で未修正。Logs/ReplaySoundAudit の results.txt、settled.txt を参照。

### 2026-12-21　第1・第2分岐の走行方向と乗車視点

- YasudaGameScene と SHA256 が一致する検証コピーで、無音・画面あり・通常速度。Doors で停止後に WallRoomBranch.SetRoute(0)、別走で SetRoute(1) を呼び、各3回確認。第1は KeyRoom_Entry から KeyRoom_Main の約31m地点まで、第2は壁オバケに正対して照準が出るまで。Look rotation viewing vector is zero は全走行で0件。各ルート内のワゴンIDは同一。ゲーム側の変更なし。
- Logs/Branch12Audit の b1-overview.jpg、b2-overview.jpg が乗車画面。画像保存を外した angles.txt では乗換時のワゴンとカメラの角度差は前フレーム比でともに0.00度。試走中の最大カメラ変化は第1が3.38度、第2が1.12度。小部屋では LookTargetToilet と MoveLookTarget が設定済み。無音設定によりエディターのリプレイ録画で音声サンプルレートのエラーあり。

### 2026-12-21　第3分岐でのワゴンの向きの警告を修正

- YasudaGameScene の Path_03_Branch_ToLanding で、乗換先の1m地点が3番目のノットに一致。手前側のハンドルが長さ0で、Unityが返す接線の長さが約0.00000358になり、CartController.MoveUpdate の LookRotation で警告を再現した。
- このノットの TangentIn.z だけを -0.08766667（直前の直線0.263mの1/3）に変更。接線の長さは約0.263。乗換座標とレール全長11.1496077mは一致。共通コード、他の分岐、切替設定は変更なし。
- 画面あり・無音・等速の検証コピーで変更前後を比較。該当警告は1件から0件。Doors から SetRoute(2) で進み、PCの FireBullet で口に「開ける」を当てて同じワゴンでコースター本線24m超まで確認。Logs/DirectionAudit 内の old.txt、run.txt、Old.log、Run.log、new-overview.jpg を参照。

### 2026-12-21　旧ドアレール削除後の第3分岐からコースター入口

- YasudaGameScene と SHA256 が一致する無音の検証コピーで、画面あり・通常速度の Play Mode を実施。Doors から SetRoute(2) で第3分岐を選択。ToLanding → Landing_Entry → Landing_Main の4.821mで停車。PC側の照準を MouthTarget に合わせ、PlayerController.FireBullet で「開ける」を発射。約1秒後に着弾し、Landing_ToCoaster → Stage Coaster Spline の36.169mまで同一ワゴンで進行。タブレット入力、コースター後半は未確認。
- 最初のレール切替直後に CartController.MoveUpdate の LookRotation で方向ベクトルがゼロという警告が1件。停止や進行不能は再現せず、ゲーム側の変更なし。Logs/ThirdRideAudit の run.txt、Run.log、run-overview.jpg が再試走の記録。初回は検証側の着弾状態の読み取りに失敗したため除外。

### 2026-12-21　踊り場の旧ドアレール削除と寝室の試走

- YasudaGameScene から SP_06_Landing_Door、子の Path_06_Landing_Door と BunkiBasePosition、親の子リストと WallRoomBranch の第3分岐の表示参照を削除。Unity で表示先の残り6件を確認。踊り場の走行用 Entry と Main は維持。削除後の第3分岐自体は未走行。
- シーンの SHA256 が一致する検証コピーで、無音・画面あり・等速でタイトルから寝室を経て廊下まで2回再生。正面発進、額縁からの登場と会話、照準、ベッド浮上と通過、扉前の2戦目を確認。両戦で時間切れと反撃、別の試走で水・におい、ボール・水による撃破と再発進を確認。どちらも「開ける」着弾後に廊下へ移行。検証コードから PlayerController.FireBullet を使用し、タブレット操作は未確認。
- Logs/BedroomAudit の play.txt と rail-overview.jpg が時間切れ、win.txt と win-overview.jpg が撃破時。下の旧レール整理時の未確認事項はこの試走で更新。

### 2026-12-21　寝室の旧レール整理と廊下から第3分岐の試走

- YasudaGameScene の旧 Sp_BedRoom（49.4m）と SP_01_Bedroom_Main の未設定の SplineController2（1183142330）を削除。旧レール下には親のコントローラーから位置を求める演出があった。子20個とその配下を Bedroom_Events に残し、計49個のローカル位置が削除前のUnity上の値と一致（誤差0.0001以内）。これらは固定配置となり、今後レールを編集しても自動追従しない。寝室の通し再生は未確認。
- 無音・画面ありの検証コピーで廊下チャプターから等速再生。群れと指揮者戦を時間切れで進み、約108秒で分岐へ切り替わり、3択で停止。廊下の SwitchPoint は81.6m指定だが、GimmickSpline の位置計算で Unity Splines が正規化値を1に制限し、約76.9mの終端に置かれる。動作に問題がないため設定維持。
- 分岐で SetRoute(2) を呼び、ToLanding → Landing_Entry → Landing_Main → 口の扉前まで確認。SP_06_Landing_Door は第3の表示対象だが、この走行では通らない。子の BunkiBasePosition は OnHit 0件。表示対象リストとコライダーが残るため未削除。Logs/RailAudit/play.txt、rail1096.png、rail1284.png を参照。

### 2026-12-21　YasudaGameScene のスプライン早見表

Hierarchy で `SP_` はワゴンの走行区間、`Path_` はその子の形状、`Look_` は視線、`Enemy_Bedroom_` は寝室の敵用。壁・コースター・階段は走行と形状が同一オブジェクト。番号は区間の識別用で、章移動キーとは別。

- StageSpline の開始は SP_01_Bedroom_Main → 02_Hallway_Main → 03_Branch_Main。分岐の切替先は WallRoomBranch.SetRoute が選択時に設定する。
- 第1は 03_Branch_ToKeyRoom → 04_KeyRoom_Entry → 04_KeyRoom_Main の12.7m地点。
- 第2は 03_Branch_ToWallRoom → 05_WallRoom_Main（WallBranchRoom 内）。
- 第3は 03_Branch_ToLanding → 06_Landing_Entry → BunkiBasePosition の OnHit から EnterLanding → 06_Landing_Main。SpiderSet から 06_Landing_ToCoaster → 07_Coaster_Main。出口は実行時に生成して踊り場へ合流。08_Spiral_Descent は SpiralStealthEncounter が参照。
- 保留中の候補は StageSpline 直下の旧 Sp_BedRoom（49.4m、自己参照のみ）と SP_01_Bedroom_Main の Spline 未設定の追加 SplineController2（1183142330）。06_Landing_Door は第3の表示切替対象で、直接の走行先としては未確認。いずれも残した。
- 廊下の切替設定は81.6m、実測長は約76.9m。位置は変更せず、実走での終端判定は要確認。
- シーン内36件の名前のみ変更。無音のUnity検証コピーで変更前後の関連コンポーネント62件、参照99件、切替9件を照合。Logs/RailAudit/Before.txt と After.txt。Play Modeは未実施。

- 2026-12-21　YasudaGameScene の整理前のシーンを Scenes/Yasuda_GameSceneOld.unity に別GUIDで複製。元とSHA256一致。シーンのみでスクリプトと素材は共用。UpperScreenWindows の設定、Main_Game_Scene_Happyou は変更なし。
- タイトルの ObservatoryPlatform はシーン直下（Y=-400）。Resources/ObservatoryPlatform.prefab に両ホーム、灯り11、吊り本棚の光6、空、暗幕、溝の光、帰着口、出発レールを配置。RideCheckpoints の Station が参照し、出発後に非表示、リザルトで再利用。帰還線のみ接続先に合わせメッシュ生成。出発レールは Art/Terminal/DepartureRail.asset で、走行点は TerminalTrack.UseUpperGate に残る。線路形状を変える際は走行点と双方を合わせる。
- タイトルに駅は1つ。鏡像は奥の延長であり、待機視点の微動を止めると壁・本棚のちらつきが収まった。RideSceneFlow.Station で待機視点を固定し、出発0.6秒で追従に戻す。無音の画面あり等速Playでタイトル→出発→寝室、章移動でリザルト→帰還→タイトルを確認。待機24枚でカメラ位置は同一、帰還線1本・帰着後の駅1つ。Logs/StationInspect/Verify/overview.jpg と run.txt を参照。全編通し・実機未確認。既存のTAA/MSAA警告は残る。

- 2026-12-18　BookSpreadCover の _CoverTex の X 倍率を負にして、見開き外周を左オレンジ・右紫へ反転。前後の閉じた表紙と両大全を検証コピーで確認（Logs/UraReverse/check.jpg）。

- 2026-12-18　タイトルのダイジェスト動画の再生・停止を V キーに変更。Esc 停止も維持。

- 2026-12-18　BookScene の BookFlipView に BookSpreadCover.mat を設定。共有 BookFlip.mat のバリアントで _CoverTex のみ Hyoshi_Ura.png に変更し、見開き外周の幅 2.09・高さ 360/310 + 0.12 に合わせた。検証コピーで両大全の見開き、前後の閉じた表紙を確認（Logs/UraCoverCheck/check.jpg）。Android実機未確認。

- 2026-12-18　壁室入口の「ドロドロ」だけ TMP のサイズ 130%、色 #E8C99A に設定。StickyText は維持。検証コピーの乗車視点で1行表示・4文字のみ色とサイズが変わることを確認（Logs/StickyBeige/StickyText.mp4）。

- 2026-12-18　YasudaGameScene 壁室入口「ドロドロでむせかえるような湿気の部屋！」の TextEffectController に StickyText を2件目として追加。対象「ドロドロ」の4文字だけ下辺をずらしながら伸縮。既存の出現とフェードは維持。Data/WallRoom/StickyText.asset で強さ・周期・秒数を調整。検証コピーの壁チャプターで同時刻の効果あり・なしを比較し、表示中19点で変化した文字は4文字のみ（Logs/StickyCheck/run.txt）。

- 2026-12-18　Obake_Huti2 を参照する7件のページデータに GuideRightFrame を割り当て、枠の右上の「だい」だけを描画対象から除外。ミニゴースト右ページは解放前後とも原稿を (0,0)、310×360 に復帰。解放後のスタンプは黄色のイラストを避けて Y=205 に調整。

- 2026-12-18　おばけ大全ミニゴースト右ページの解放前・解放後から BedroomMiniWeakness の追加2行を外した。スタンプは維持。右上の「だい」は共通枠 Obake_Huti2.png 内。検証コピーの解放前表示は Logs/GuideNotesCheck/right.png。

- 2026-12-18　BookScene の BookFlipView で表紙をじゅもん大全、裏表紙をおばけ大全に固定。大全変更時の表紙差し替えを撤去。検証コピーで起動→おばけ大全へ切り替え→表紙→最後までめくり裏表紙を確認（Logs/BookFixedSides）。YasudaGameScene の廊下1枚目 door001 は X 上書きを外し -5.850492 に復帰。2枚目 door004 は -6.171023 を維持。

- 2026-12-18　YasudaGameScene の寝室入口はシーン直下 Bedroom entry bookshelf に常設。BedroomWakeUpEntry から生成処理を削除し、元の Cube の BoxCollider は維持。棚を 0.34 m 上げて底面 Y=-1.294 m（床中央 -1.286 m）。TerminalChannelLight の本棚用加算色は従来の17%にして下寄りの照り返しに変更。溝の底光・吊り棚の光柱は維持。検証コピーの乗車視点比較は Logs/ShelfAfter の titlePair.jpg と bed0260Pair.jpg。

- 2026-12-18　YasudaGameScene の寝室会話2行目を「ニドと家には帰れないぞ～」へ。出発ボタンは白地の内側に回転する渦を配置。壁室左右の WallWaxRunoff.m_flowRate は 0.20 → 0.17。廊下を進む順に2枚目の door004 のみ X +0.15 m。上部の壁面との距離を同じサンプル位置で -11 cm から +4 cm に修正（Logs/DoorTwoBefore、DoorTwoAfter）。

- 2026-12-18　YasudaGameScene の RideCheckpoints に UI_Start / UI_Start_Guruguru を割り当て、出発時は左右の回転とボタンをまとめて0.44秒で拡大・消去。Hallway_all の door001 だけローカルXを +0.12 m。検証コピーで乗車視点を比較し、上端の壁面との差を約 -10 cm から +2 cm に修正（Logs/DecDoorAfter）。TerminalChannelLight の読み込み失敗時の Material(null) 例外を防止。再インポートで元の失敗は再現せず。
- 2026-12-18　BookScene の BookGameController に Hyoshi_Jumon / Hyoshi_Obake を設定。初期化時、大全切り替え成功時、リザルトの図鑑への遷移時に FlipView.SetCovers で表紙を同期。裏表紙画像は未使用。検証コピーで初期表紙→開く→おばけ大全へ切り替え→閉じるまで確認（Logs/DecBookFinal）。

- 2026-12-18　YasudaGameScene と Main_Game_Scene_Happyou（共通シーン変更了承済み）の寝室1戦目・2戦目の StealthBattleController.m_onAllDefeated を EncounterDefeatRecord.RecordBedroomGhostClear に接続。どちらか一戦を全滅で MINI_GHOST（大全ID 22）を1回記録。時間切れを含む完了イベントには接続しない。両シーンの設定からメソッド名を読み取り、Unity依存をスタブ化したC#で全滅なし・1戦目のみ・2戦目のみ・両方の記録数が0/1/1/1と確認。実プレイとリザルト通信は未確認。

- 2026-12-18　YasudaGameScene の BedroomWakeUpEntry は元の Cube (2) をそのまま表示し、「なんということでしょう」の右の Cube のみ本棚化。廊下 door001 の誤った X 上書き 0.045 を解除し、Hallway_all 原位置（ローカル約 -5.85）へ。無音の検証コピーで寝室・廊下を章移動して等速 Play。Logs/Dec18Review/FixCheck/overview.jpg に乗車視点。
- 2026-12-18　BookScene の生成栞6種と左見出し両端を統一。大全はゴースト→壁→マエストロ→クモ→ポルターガイスト。IDは維持。生成3種は背景を左右に追加し栞画像を明示、未解放時のみ左の名前と説明を隠す。GuideResultPaper も画像ごとの材質を反映。BOOK_AI_ART_20261218.md に復旧手順。無音等速Playで呪文13・大全5見開きを確認（Logs/Dec18Review/BookCheck/overview.jpg）。実機・リザルト解放演出は未確認。

- 2026-12-18　YasudaGameScene の左右のロウ（WallWaxRunoff）のみ Flow Rate を 0.30→0.20 に変更。材質は壁と共通、点火時間2.8秒を維持。検証コピーの通常速度・無音 Play Mode で流速0.20を確認。今回の変更まとめは Logs/Dec18Review/AllReview/Showcase.mp4（約3分04秒）、同じ乗車映像の左右は WaxSides.mp4（26秒）。章移動と被弾テストを使用。タイトルから直に本を開くと検証用のシーン移動でタイトルが残るため、BookScene は単独で収録し結合。実機通信・全編連続プレイの検証ではない。

- 2026-12-18　YasudaGameScene の壁ルートを無音の検証コピーで等速録画。Logs/Dec18Review/SlowRide/WallRide.mp4（86秒）と WaxSides.mp4（本編12～38秒の左右を並べた映像）。流速0.30、壁材質rouka、点火設定2.8秒。13.66秒に点火開始、16.41秒に22か所点灯、16.71秒からドリー。左右の流れは壁と同色で控えめ。時間切れ後の再発進と右折まで確認。ゲーム設定の変更なし。

- 2026-12-18　YasudaGameScene の壁ルートで Runoff Material を未指定に戻し、壁と同じ材質を使用。先端の形状と光漏れ対策は維持。Flow Rate は 0.46→0.30、WallGhostEncounter の Ignition Seconds はシーン側で 2.4→2.8 秒。全点灯後の待ちは0.25秒を維持。設定と参照を静的確認。下記の録画はこの再調整前。

- 2026-12-18　YasudaGameScene の壁ルートのみ修正。入口右壁下・床の白い帯は Directional Light (2)、奥の紫は StageSpline (2)/Room4_Odoriba/Anim/Spot Light（165714263）。後者は平行光を抑えた状態で1灯だけ戻して再現した（Logs/Dec18Review/WallFix/overview.jpg、左が抑制時）。WallRoomRide の Landing Spot と RideNeutralSun で乗車カメラ描画中だけ直射光と隣接スポットを抑え、描画後に復元。ターミナルの既定値は維持。
- 左右のロウは WallWaxRunoff の Runoff Material に Data/WallRoom/WallRunoff.mat を設定。既存の廊下テクスチャを利用。WallWaxMesh の変形に沿って先端と膨らみの照り返しを変える。色調整は Wax / Sheen。無音の検証コピーで等速 Play Mode、入口の光漏れ解消、左右の流れ、13.48～15.86秒の22か所点火と16.13秒からのドリーを確認。Logs/Dec18Review/WallWax/WallRide.mp4 と compare.jpg（左が修正前）。他ルートの実走と実機ビルドは未確認。

- 2026-12-18　壁部屋の確認のみ。YasudaGameScene の無音検証コピーで RideStop.Wall から等速録画（Logs/Dec18Review/WallRide/WallRide.mp4、86秒）。13.47～15.86秒に22か所が点火、16.15秒からドリー、17.36秒時点で画角60→33度。左右のロウは暗い。入口の右壁下と床、対面時の右床に白い筋が残る。検証コピーでDirectional Light (2)を無効にすると消え、Ceiling backingを外すと拡大。天井の継ぎ目自体が原因かは未確定。Logs/Dec18Review/WallLight/overview.jpg は左から現状・平行光なし・遮光板なし。ゲーム側は変更なし。

- 2026-12-18　YasudaGameScene のタイトルは上段2で出発しない。出発は既存ボタン・Enter・Space。F8でRideCheckpointsのDigest Clip（Scenes/ShowcaseDigest.mp4）をループし、F8かEscで戻る。発表用動画の交換はこの欄。PCビルドでの音量・動画終了点は未確認。
- 旧Space汚れ、拭き取り入力と通信、判定マスクを撤去。旧通信番号6と10は欠番。HamadaのPlayerController.TakeDamageは許可を得て変更、既存DamageTaken→BookDrippingInkが両方の本へ一度送信し、未購読時は5秒の一時汚れを直接送る。壁の色付き汚れと階段は独自の発動経路を維持。汚れの画像定義はResources/BookObstacles/Rubに残す。
- 寝室入口の仮壁を本棚へ。HamadaのStoryTextを使うBedroomGhostCaptionはAngleと左右のOffsetで調整。照準中はHatakeのHeartbeatVignetteを使用。廊下の最初の右扉を4.5cm通路側へ。廊下と壁部屋に天井裏板を追加。
- 壁部屋は既存のくぼみ22か所を実行時にL字燭台へ差し替える。素材にテクスチャがないため既存材質を使用。対面してから2.4秒かけて点火、0.25秒後にドリー。WallWaxRunoffのFlow Rateでロウ速度を調整。ターミナルFBXを更新しシャフトは吊り本棚だけ。溝は底光と天板からの面照明をシェーダーで近似。
- 本の仮画像16点と復旧方法はBOOK_AI_ART_20261218.md。IDは維持して表示順を変更。無音検証コピーの章移動と一部早送りでタイトル動画、寝室会話・照準、廊下、壁点火→ズーム、本の順序と一時汚れの自動消滅を確認。Logs/Dec18Review参照。音声無効時は既存Replay録画にサンプルレートエラーあり。タブレット2台同時、全編通し、ロウの動きや遮光の全区間は未確認。


- 2026-12-18　Develop と origin/Develop の差分なしを確認。作業ガイドを整理し、履歴は冒頭と対象機能の関連箇所から確認する運用に更新。YasudaGameScene と発表版の区別、本の現行クラス、着弾表示の参照を確認。ゲーム本体・モデル設定・変更権限には変更なし。今回は静的確認のみ。

- 2026-12-17　Develop b048ee86 の WatanabeGameScene を Hamada 統合済み YasudaGameScene に反映。寝室進入BGM、会話A/Bと2人目のセリフ、発見間隔0.15秒、水平速度での走行音、キャッチボール戦30秒と投受SEの個別指定解除。両方で異なる5件は Yasuda の魔法弾・プレイヤー設定・霧解除・ドア発光・壁部屋を維持。詳細は Logs/WatanabeSync/Comparison.md。
- 検証コピーで章移動を併用し、タイトル→寝室、廊下、分岐→壁戦、リザルト→タイトルのAudioSource再生状態を確認（Logs/WatanabePlay/run.txt）。Bunki_BGMは音源未指定でフェードアウト停止。実音の聴感、実機、全編通し、30秒経過時の挙動は未確認。

- 2026-12-17　Develop 3cbd9245 で Hamada_GameScene と YasudaGameScene を比較し、YasudaGameScene のみに統合。比較基準は Hamada 34baec50（Happyou 59a2b500 と一致）。蜘蛛戦と卵21個・照明・スプライン・カメラ・5秒制限・終了イベント、即時魔法の参照、ロックオンUI、廊下4文と壁入口の文章を反映。右ルートは選択前に無効化。壁の文章は Wagon route 配下に移し、向き・位置・表示区間を調整。匂い弾の重複を整理。マウスデバッグはOFFのまま。BGM、群れ、指揮者、寝室の視線、壁部屋は Yasuda 優先。
- 検証コピーのPlay Modeで分岐キーから蜘蛛戦の時間切れと再発進、明かりと水の命中処理による撃破・記録・再発進、廊下・壁の文章を確認。左分岐・タブレット実機・全編通しは未確認。Logs/HamadaSync/Comparison.md に差分21件、Logs/HamadaPlay、HamadaWin、HamadaRouteCheck、HamadaRead に検証結果。

- 2026-12-17　YasudaGameScene の寝室出口を納品版 Bedroom_door.fbx（Data に別GUIDで保存）へ変更。本体と子のはめ込みに BedroomOpen を設定し、OPEN命中時に水色部分のみ開度に同期して発光。廊下開始時の自動開放は対象外。検証コピーで出口手前から OPEN の HitData を渡して確認（Logs/DoorGlow/BedroomDoor.mp4）。実機からの発射は未確認。

- 2026-12-17　YasudaGameScene の壁のロウを天井際と燭台のくぼみ下端から流す。長さによる途中終了を廃止し、Straight の床まで滴が到達してから広がるようにした。検証コピーで中央扉から壁戦まで録画（Logs/WaxFloor/WallWax.mp4、Detail.jpg）。

- 2026-12-17　YasudaGameScene の壁を流れるロウの固定色・自己発光・独自の光沢を廃止。各壁の共有材質と既存のロウのテクスチャ領域を使い、法線マップ用の接線を変形時に再計算。中央扉から壁戦まで乗車視点で比較（Logs/WaxMatch/Detail.jpg、WallWax.mp4）。

- 2026-12-17　WallWaxRunoff の発生位置を燭台から rouka02 の既存のロウと壁の継ぎ目に変更。各面の位置・本数・長さを固定シードでばらし、繰り返し時に速度と休止時間を変更。中央扉から戦闘まで検証コピーで録画（Logs/WaxLooseC/WallWaxRide.mp4、Compare.jpg）。撃破後の通路は未試走。
- 2026-12-17　ゲーム通信を UDP 5555 に統一。PC・本・探索応答・検証コードで ServerDiscoveryProtocol.GamePort を参照。探索用 UDP 7776 は維持。検証コピーでループバックの接続・探索応答を確認（Logs/WaxLooseC/run.txt）。PCとタブレットの旧ビルドは更新が必要。実機間の通信は未確認。

- 2026-12-17　YasudaGameScene の BattleManager に WallWaxRunoff を追加。壁室の直線10区間の左右20か所で、既存の WallWaxMesh を使い燭台下の壁面と横桟に沿ってロウが流れるようにした。顔・指用は従来どおり16段。検証コピーで中央扉から入室し壁戦の接近まで確認。Logs/WallWaxB/WallWaxRide.mp4、wax.jpg。戦闘クリア後の出口側と実機は未確認。

- 2026-12-17　YasudaGameScene の Wall room threshold を床だけの WallEntranceFloor.asset に差し替え、中央扉の右下から出ていた旧レールを除去。HappyouWallEntrance 原本は維持。RideRailReveal は距離フェードに青白い光の流れと透けを追加。BattleManager の Spirit は初期値0.78、0で従来の表示。検証コピーで中央扉をF2で開け、壁室までの乗車映像と前後比較を確認（Logs/SpiritRideB/SpiritRail.mp4、Compare.jpg）。今回、左右の扉・寝室は未試走。

- 2026-12-17　YasudaGameScene の BattleManager に RideRailReveal を追加。寝室〜廊下・3分岐・壁室の4つのRendererに走行中だけ専用材質を適用し、車体から2.1〜3.7mの区間で線路をフェード。走行経路・元のFBX材質・タイトル・帰還線・コースターは変更なし。Unity検証コピーでF1〜F3の扉進入、寝室36mから出口側への接近を確認。Logs/RailFadeA/RailReveal.mp4、Compare.jpg。寝室の開錠と全ルート通し・実機は未確認。

- 2026-12-17　YasudaGameScene の RideCheckpoints に指揮者戦終了時と同じ FogSetter を割り当て、8・9キーで途中開始するときだけ分岐手前の黒い霧を終了時の濃度にした。検証コピーで 7→8→9→8 のキー入力を再現し、対象の濃度は順に 0.78→0→0→0。中央扉の通過と壁室内まで確認。Logs/FogChaptersA/Doors.jpg、Wall.jpg。通常の戦闘完了からの通しは未試走。

- 2026-12-17　中央扉の選択確定時から 3.6 秒かけて RideNeutralSun の色を補間。分岐の停車線・扉の通過線・壁室内で連続させ、照準プレビュー中は開始しない。検証コピーで分岐チャプターから F2 で選び、壁戦まで 24fps の各フレームで補間率が単調に 0→1 となることを確認。Logs/DoorBlendB/WallEntrance.mp4。本の実機詠唱・左右の扉は今回未試走。

- 2026-12-17　天文台型の壁戦・帰還線・ターミナルで RideNeutralSun が乗車カメラ描画中だけ平行光を無彩色（RGB 各 0.55）にし、描画後に復元。帰着口は半径 2.32m の円光に変更。帰還線は奥行き 2.8〜10m で黒に減衰し、出口に近づくと解除。検証用 Unity コピーで壁戦と帰還・再出発を確認、寝室とチャプター移動後の廊下では上書きなし。Logs/SunRoundC/StationReturn.mp4、BeforeAfter.jpg。全分岐通し・実機未確認。

- 2026-12-17　YasudaGameScene の天文台型ターミナルは帰還線に乗ってから専用 Volume で LightShaftVolume の密度を 0 にし、本棚の光は維持。寝室への切替で解除。リザルトの筒を外し、黒背景にレール・ワゴン・大全を残して TerminalDawn の光から帰着する。壁戦後の出口から見えるコースター外壁も退避。検証コピーで壁復帰から4種の撃破記録を入れてタイトル・再出発・寝室まで録画（Logs/StationDawnFinal/StationReturn.mp4）。壁戦の紫は Directional Light (2) の直射と HallwayVolume の散乱を切り分けた（Logs/StationDawnC/WallLighting.jpg）。壁戦照明は変更なし。実機通信・全編通しは未確認。

- 2026-12-17　YasudaGameScene の WallBranchRoom / Straight hallway / Exit curve_last 1 のみ既存の nagarouka.fbx の直角メッシュに戻し、床・奥壁を隣の直線に合わせた。丸い壁で隠れていた復帰位置の顔と両手が見えるようになった。くぼみのなくなった箇所の燭台1個を外し残り22個。壁の移動先・走行スプラインは維持。検証コピーで壁復帰チャプターから出口まで確認。Logs/WallCorner/Compare.jpg、Review.jpg。戦闘中の押し戻しは今回未確認。

- 2026-12-17　YasudaGameScene の Moving wall に追加されていた燭台2個を取り除き、廊下の23個は維持。WallRoomRide の Battle Eye Lift をこのシーンだけ0.1mに設定。壁戦中の BattleCamera に高さ補正を入れ、通常視点へのブレンド終了後に解除。検証コピーで中央扉入室、接近・時間切れ攻撃、出口走行まで確認。Logs/WallSeatFinal/BeforeAfter.jpg 左が変更前、右が変更後。魔法撃破ルートは今回未検証。

- 2026-12-17　YasudaGameScene の WallBranchRoom 内で廊下用の燭台3個を移動し、同じ Arai の flyobject_candle1/2 を20個追加。使用中の直線10区画の両側とカーブ3区画のくぼみへ子として配置。回転・傾きを止め上下±3.5cm。Moving wall 配下の2個と共有Prefabは変更なし。検証コピーで分岐→壁戦と壁復帰→出口を再生し23個の有効化と乗車視点を確認。Logs/NicheFinal/CandleRide.jpg。実機の負荷未計測。

- 2026-12-17　rouka02.unitypackage 内の Assets/map/rouka/rouka02.fbx を GUID 維持で Data/WallRoom に保存。YasudaGameScene の WallBranchRoom のみ直線11・曲線3のメッシュと原点を調整し、既存材質と走行路を維持。Unity 検証コピーで分岐中央から壁戦までと壁復帰チャプターから帰還トンネルまでを確認（Logs/RoukaRide/preview.jpg）。Straight の自己交差ポリゴン除外警告あり。確認画像では目立つ隙間なし。戦闘全体の通しは未確認。

- 2026-12-16　ゲームシーンの起動・チャプター・リザルト帰還・本サーバー維持を BattleManager の RideCheckpoints で判定。Start At Title は既定オン。Use Observatory Presentation は YasudaGameScene でオン（宇宙、帰着トンネル、壁追加演出）。単独ロビー・旧タイトルの初回移動先は従来どおり。検証コピーで別フォルダ・別名の RideRenameCheck を起動し、タイトル→リザルト指定→帰着・再読込→寝室→廊下指定まで同じシーンと通信オブジェクトを維持。Logs/RenameRideFinal/run.txt と compare.jpg。実機通信・ビルド・壁戦は未確認。

- 2026-12-16　YasudaGameScene に origin/Develop a59ef001 の Assets/WatanabeKaito/Scenes/Watanabe_Sound.unity から廊下の音・扉・水平注視・群れ・指揮者戦の停車とカメラ設定を統合。承認済みの共通スクリプト、AudioManager、音源も反映。壁の位置・レール・接近時の揺れはYasuda版を維持。5キーで寝室出口と同じBGM、6は大量登場直前、7は扉手前50.5mから。検証コピーで廊下冒頭から大量登場、扉、指揮者戦の時間切れと戦闘完了後の走行まで確認。壁は別途チャプター移動で接近音を確認。Missing Script 0。Logs/HallSoundThrough/run.txt、Logs/HallSoundTest/sheet.jpg。実音のバランス、実機操作、全編通しは未確認。

- 2026-12-16　YasudaGameScene の BedroomWakeUpEntry を有効化し Forward Start をオン。見回しは無効のまま、明転の終端で停止、0.65秒後に1.1秒で0.7m/sまで滑らかに発進。開始地点の速度ギミックの上書きを避け、距離補間後に通常走行へ戻す。検証コピーのタイトル出発から寝室でFPSCameraのまま0.845m停止→1.23mで通常走行に復帰を確認。Logs/BedroomStartForward。

- 2026-12-16　YasudaGameSceneの冒頭のBedroomWakeUpEntryとBedRoomWakeUpLookAroundを無効化。明転中は0.65→1m/sに加速し、見回しと停車を省略。Bedroom to Wall.assetは走行Splineの高低差とバンク（最大約44度）を含めて幅40%で再生成。壁奥の光は点灯1.7秒・維持0.6秒・消灯1.6秒。検証コピーでタイトルから寝室、19.45m地点へ移動してカーブを1.9m/sで走行、壁復帰チャプターの光を確認。Logs/BedroomRollCheck/BedroomRail.mp4、生成用 Logs/BedroomBankBake.cs.txt はローカル。戦闘込みの通しは未確認。

- 2026-12-16　YasudaGameScene の帰還トンネル・タイトル・出発線は RailStraight 幅60%の Terminal Rail Tile と通常線の材質を共用。その他の線路は幅40%に再生成（15メッシュ、口手前、Spider Room Exit 40）。壁の曲がり角は1.7秒で点灯、1秒維持、2秒で消灯。検証コピーでリザルト帰着・タイトル・壁復帰・寝室の乗車映像と光量を確認。Logs/TracksFinal40/Rails.mp4 と run.txt。分岐・コースター全線は今回未走行。生成記録 Logs/RideRailsBake40.cs.txt はローカルのみ。

- 2026-12-16　上画面全体の白飛び・黒転の調査。WindowsStandaloneSupport 切替後に Unity Editor.log で追加ライト・影の配列が256→32に制限される警告が連発。再起動後の YasudaGameScene 読込時には同警告なし。別起動の RideRailCheck 498フレームでは全面白・黒は未再現。再起動後のユーザー環境で症状解消は未確認。描画設定・シーン変更なし。

- 2026-12-16　YasudaGameScene のルートに Data/YasudaTracks/Ride Rails.prefab を配置。寝室・廊下・分岐〜中央の既存線を連結し、左右の扉にも分岐線を敷設。幅60%、走行Splineと停車位置は変更なし。急カーブを平滑化した生成済みMeshで、自動追従なし。生成用コードはローカル Logs/RideRailsBake.cs.txt。検証コピーの乗車視点で話し声手前、廊下冒頭、分岐〜F2中央扉通過をチャプター別に確認（Logs/RideRailCheck/RideRails.mp4）。左右の入室と全編連続走行は未確認。

- 2026-12-16　YasudaGameScene の壁の後退中は床・両側・上辺から連続で土煙を出す。角の光は1.7秒で点灯、1.6秒保持、2秒で消灯。Unity検証コピーにて攻撃後の退避から再発進まで録画（Logs/WallSmoke60/Wall.mp4）。火の連射は未試走。ターミナル前後、Data/YasudaTracks の専用メッシュ12本、口手前と出口のレールを元幅の60%に変更。出口は専用Variantでレール19本と枕木5本の寸法確認。全ルート通しの試走は未実施。

- 2026-12-16　YasudaGameScene の吊り本棚は天窓の帰着フェードから独立。6〜26mで遠景の光を補正し遮蔽は深度判定を維持。検証コピーで帰着・タイトル・再出発を録画確認（Logs/ShelfDistance/StationRide.mp4）。

- 2026-12-16　YasudaGameScene の吊り本棚6か所に底面からの光を追加。ターミナルのレール中心間隔を1.395m、枕木幅を1.8375mに縮小。壁の接近時は Position 2〜6に沿って踏み込みと地響きを従来の0.35〜2.5倍に補正。検証コピーで出発を録画し壁戦を攻撃位置まで確認（Logs/ShelfAndWall/StationRide.mp4、run.txt）。火で押し返すケースは未実走。

- 2026-12-16　YasudaGameScene の帰着時のみ TerminalGateLining で石壁の明るさをトンネルに合わせ、下り坂では既存の足元灯を滑らかに戻す。リザルトチャプターからタイトルまで検証（Logs/GateBlend/StationRide.mp4、Compare.jpg 左が変更前）。352フレームで上部70%の平均輝度22→48。ボスからの通し・実機ビルドは未確認。

- 2026-12-16　YasudaGameScene 往復ホームの灯りを5.8m間隔で配置し、ゲートの白飛びを抑制。出発時は照度の急減を廃止し、揺れを収めてから車体のみの絵を保持し寝室へ明転。検証コピーでリザルトチャプター→帰着→タイトル→再出発→寝室を録画（Logs/RoundLightC/StationRide.mp4）。画面下15%の平均輝度は帰着370〜448フレームで80〜208→92〜110、出発680〜830で67〜193→94〜111。ボス撃破からの通し・実機ビルドは未確認。

- 2026-12-16　YasudaGameScene の帰着口は GuideTunnelShell の末端を36cm延長し駅の内壁と全周で重ねた。星空はゲート通過後に天窓の光と同期して戻す。検証コピーでリザルトからタイトルまで確認（Logs/StationSeal/Arrival.mp4、compare.jpg 左が修正前）。

- 2026-12-16　YasudaGameScene 帰着時の天窓4か所は円形ゲート通過まで光柱・スポットライトを非表示。駅ローカル Z=3.65→-2.5 で滑らかに復帰。検証コピーでリザルトチャプターからトンネル・停車・タイトル再表示まで録画確認（Logs/ArrivalShaftFinal/Arrival.mp4、compare.jpg 左が修正前）。通常のボス撃破からの通しは未確認。

- 2026-12-16　YasudaGameScene の天窓の光を上方へ1.8m延長。TerminalShaft は深度テクスチャで壁の手前までを12点積算。PC用 URP の検証コピーで停車・出発を再生、Logs/ShaftCheck/view140.jpg で左右の光の横切れ解消を確認。帰着時は未確認。

- 2026-12-16　MS-197/Fix/Terminal の Happyou を YasudaGameScene に複製、旧 Yasuda_GameScene の GUID を維持。旧版退避 Logs/YasudaBeforeSpace_20261216161822.unity。Yasuda のみ TerminalTrack.Observatory で FBX を Z=-14.3025m で反転接続。出発側の煉瓦アーチを生成せず、上り線・天窓の光・星空と流星を生成。RideCheckpoints の Wagon Lift 0.06m、FPS 視点追加 0.03m。C# コンパイルと FBX 投影・シーン複製差分確認済み。Unity でのシェーダー・実走・帰着は未確認。

- 2026-12-16　Happyou 中央扉は WallBranchRoom を0.67m下げ、専用メッシュ HappyouHallway / HappyouWallEntrance で床面をY=-1.64mに調整。Wagon route の先頭7ノットをローカルY=0.37に変更（レールに対して+18cm）、最終点は0.19を維持。検証コピーでF2入室から壁戦停車・照準表示まで確認（Logs/WallFloorRide）。撃破後の出口走行は未確認。

- 2026-12-16　Happyouのシーン配置SplineContainerを48→44に整理。単独のSpline (2)、寝室Spline (1)、旧Sp_Bunki_Door2 (1)一式、SwarmGhostEventSplineの配置のみ削除。元Prefabは維持。Logs/SplineAudit/BeforeCleanup.unityに退避。Unityで再読込後、残存オブジェクトのMonoBehaviourからのシーン内参照2092件が一致（Logs/SplineAfter）。通し走行は未確認。F2はSp_Bunki_Door2→Room4_Odoriba/WallBranchRoom/Wagon route。壁側の固定物はStraight hallway、可動物はMoving wallの子へ。

- 2026-12-16　タイトルロゴ onceuponaride.png は元画像とGUIDを維持し、縮小時の輪郭対策で圧縮なし・MipMap有効・Trilinearに変更。Logs/StationLogoTest のHappyouで同サイズ比較（2048×1584 DXT5 1段→RGBA32 12段）。同じ画像を参照するHamada_GameScene・BackUPにも取り込み設定が適用される。

- 2026-12-16　Happyou の帰還トンネルに TerminalTrack と共通のレール・枕木を生成。上部ゲート経由のみ床の線を消し、床下げと足元灯（ゲート7m前から減光）を追加。Logs/ResultRailsLit でリザルトチャプターからタイトルまで乗車視点を確認。撃破演出を含む通しは未確認。

- 2026-12-16　帰着時に左右の最後の支柱がアーチ内縁と干渉していたため、出発口を停車位置から10.5mへ移動。終点30mを維持、暗転開始は入口1m後（従来比+0.375秒）。Logs/StationPostで帰着時の支柱拡大と再出発時の通過を確認。

- 2026-12-16　出発トンネルのアーチ外周2列の奥行きをホーム側1.45m・2.9mから奥側0.65m・1.5mへ変更。開口と内縁は維持。Logs/StationArchInsetで帰着・タイトル・再出発時の側壁とのつながりを乗車視点で確認。

- 2026-12-16　Happyou の帰着後に背景が紫に明滅した原因は、HallwayLightingProfile の4秒の照明遷移中に実時間3秒で帰着画像を外していたため。Parkで同プロファイルを即時適用し、固定待機をIsBlending判定に変更。出発トンネルの入口リングからホームへ石積みと真鍮色の縁のアーチを延長。Logs/StationMood・StationArchでリザルトチャプターから再出発・寝室まで確認。タイトル待機中はHallwayVolumeが1で安定。ボスからの通しは未確認。

- 2026-12-16　Happyou の帰着・タイトル・出発に共通の TerminalTrack.UseUpperGate でホーム灯3灯を4倍、出口側に暖色の補助灯を追加。出発トンネルの入口から1mで従来の照度に戻し、以降は従来の暗転を使用。Logs/StationBright で初回タイトル、リザルトチャプターからの到着と再読込、再出発、寝室まで乗車視点を確認。ボスからの通しは未確認。

- 2026-12-16　Happyou の BedroomGhostConversation で、額縁から出る後半に2体が互いを向くよう変更。絵の中心から相手へ Partner Look Weight 0.22 で寄せ、乗客から奥へ向く方向から最大52度に制限。未設定シーンは0で従来通り。検証コピーで3キーから双方の台詞中に目が見えないことを乗車視点で確認（Logs/GhostPaintingLimit）。

- 2026-12-16　Happyou の蜘蛛の巣7か所を撤去し、仮配置前とシーンのSHA256一致を確認。Corner・DoorのPrefabは薄いグレー系（不透明度40%）に調整。再配置と調整後の見た目確認は未実施。

- 2026-12-16　Main_Game_Scene_Happyou の Hallway に HallSilk2〜7（SpiderWebCorner）を仮配置。分岐左の D3/Door に SpiderDoorSilk（SpiderWebDoor）を追加。開閉時は扉に追従。Unity 検証コピーで5・8・F3から乗車視点を録画（Logs/WebRideB）。

- 2026-12-16　Main_Game_Scene_Happyou の上画面チャプターを進行順に変更。1 タイトル、2 寝室、3 「…話し声？」手前（寝室10m）、4 キャッチボール、5 廊下始点、6 廊下一斉出現の3m手前、7 指揮者、8 分岐、9 壁戦、0 壁復帰、マイナス リザルト。共通のRideSceneFlowとRideCheckpointsを使用。直接壁ルートへ入るときは他ルートの本棚等を非表示にする。壁が戻ってから右の開口部と床を照らし、0.85秒後に再発進。遠景用の光は近づくと消える。追加の壁はなし。検証コピーのInput Systemから3・5・6・9・0・マイナスで確認。Logs/ChapterOne、Logs/ChapterFinal。9のテストでは火のHitDataを5回送り、退場から右折を録画。音声と実機は未確認。
- 2026-12-16　装飾用のPrefabs/SpiderWebCorner（左上原点）とSpiderWebDoor（中心原点）を追加。ローカルXY面の両面表示。SpiderWebMeshのInspectorでサイズ、中心の奥行き、糸の数・太さ・たるみ、欠け、乱れ、色を調整。検証コピーで両Prefabを生成・描画確認。配置先は未指定のためシーンへの固定配置なし。

- 2026-12-15　廊下の HallWindowLightning に Flash Pulse カーブを追加。額縁と左壁で同じカーブを使い、短い予光（78%）→減光（2%）→約0.31秒で本発光（100%）→0.94秒で消灯。照射範囲と最大輝度は維持。Main_Game_Scene_Happyou の無音・通常速度の検証コピーで廊下入口から確認。Logs/HallDoubleFlash/finalHall/Hall.mp4 の約4秒、pulse.jpg に記録。

- 2026-12-15　HallWindowLightning の左壁用ライトを額縁と同じ投影軸に合わせ、広角用Cookieで額縁左端まで光量を補正。絵の照射と窓桟の影は従来のまま。Main_Game_Scene_Happyou の無音検証コピーで廊下始点から通常速度で再生し、左壁と絵の間の暗い帯の解消、右への光漏れがないことを確認。Logs/HallBlend/finalHall/compare.jpg、Hall.mp4（約4秒で発光）。

- 2026-12-15　Main_Game_Scene_Happyou の検証コピーで寝室開始から指揮者戦まで通常速度・無音で通し確認。PC上の本を自動操作。1戦目は時間切れ、2戦目はボールと水で撃退。Logs/SeatJourney/take/SeatJourney.mp4（159秒）、view.csv。1:18～1:20のベッド通過で貫通なし、抜けた直後は着地シェイクあり。1:42「開ける」命中後に視点復帰、1:55額縁と左壁への稲光、2:35指揮者戦開始。2:32付近にBattleCameraの速い振り向きあり。ゲーム本体は変更なし。

- 2026-12-15　壁オバケの顔と指先4か所に WallWaxFlow / WallWaxMesh を追加。WallGhostPresentation の Wax で Use Mesh をオフにすると従来素材に切替。色は wall_ghost_base.png の暖色に合わせ、成長2.3秒前後・重力落下・床に1.7秒残って縮小。水平な直線床（実測Y=-0.9701）基準で枕木への個別衝突なし。天井や被弾時の汚れは変更なし。
- HallWindowLightning は窓から左壁・床への補助光を同じタイミングで点滅。絵の照射設定は維持し、1m手前で低光量で準備。RideCheckpoints は発表版の FPSCamera に CinemachineCameraOffset を実行時追加。目線+6.9cmで廊下正面のワゴンの高さ約32%→約16%。車体や専用カメラは変更なし。
- Main_Game_Scene_Happyou の無音・通常速度の検証コピーで廊下入口からの映像と壁戦を個別確認。Logs/WaxMeshFilm/rideHall/Hall.mp4、hall2/test.jpg（通常視点の比較）、wax/Hall.mp4（壁戦、途中で切替テスト）、wax/WaxStages.jpg（指先拡大）。全区間の通し確認は未実施。

- 2026-12-15　Main_Game_Scene_Happyou の無音検証コピーで6番から通常速度・発射なしで時間切れを確認。Logs/WallTimeoutFilm/take/WallRide.mp4（約67秒）。24秒台に壁X=16.69でDecale無効、最接近・攻撃時も指先の緑の光は再発せず。約44秒でロウ色の汚れ、48秒から後退、66秒で右折完了。63～65秒の緑色は画面下のワゴン上の本。ゲーム本体の変更なし。

- 2026-12-15　WallGhostPresentation.ShineFromCorner の散乱上限を1.5から0.95に調整。右奥の照明位置・向き・強度と減衰距離は維持。Main_Game_Scene_Happyou の無音検証コピーでPCの本から火を5発当て、撃退から右折まで通常速度で確認。Logs/WallSoftFilm/take/WallRide.mp4（約18秒）、compare.jpg（左が前回55秒、右が今回12秒）。右からの光が残り、奥の顔と手が見えやすくなった。

- 2026-12-15　Main_Game_Scene_Happyou を無音の検証コピー2つで通常速度再生。6番から壁のX=16.69まで待ち、PCのPlayer 1の本でルーン描画・中央発射を自動操作。火5発の受信・命中、撃退、同じワゴンの右折を確認。左手の緑の投影は再発せず、天井ロウなし（天井の子オブジェクト578回確認）。右奥から暖色が差し、曲がる直前は霞がやや明るい。乗車動画 Logs/WallTurnFilm/take/WallRide.mp4（約61秒）、入力画像 book-input.jpg。実機未使用。

- 2026-12-15　WallCeilingDust の天井ロウを撤去。細粒・薄煙と壁オバケ本体のロウは維持。右折案内の光源を角から右へ3.6m→8.3mの通路奥に移し、角の壁で光源を隠して柔らかく照射。Main_Game_Scene_Happyou の Decale が接近時に画面左の指を緑に染めていたので、WallRoomRide の Overlapping Decal に指定。対面時に一時停止し再発進・無効化時に復元。
- 無音・通常速度の検証コピーで、時間切れまで接近させて緑の投影を再現後、修正版で同じ位置を通過させて消失を確認。火の着弾を直接5回入力し、押し戻しから右折まで確認。本からの入力は今回未実施。Logs/WaxCorner/compare.jpg（左が旧、右が修正後）、corner-final.jpg。URPの影解像度自動調整の警告は継続。

- 2026-12-15　WallCeilingDust の土の塊を廃止し、天井から EFF_wall_L01/L02 が交互に1.5～2.6秒間隔で落ちるよう変更。天井分のみ少し暖色を足し、サイズ1.25倍。細粒・薄煙・壁の移動時の煙・顔と指のロウは従来通り。WallGhostEncounter の再発進時に WallGhostPresentation.RevealCorner を呼び、右の曲がり角から斜めに照射。Corner Light Intensity で調整可能。ワゴン接近時は霧の散乱を減らし通過後に消灯。
- Main_Game_Scene_Happyou の無音・通常速度の検証コピーで6番から火の着弾処理を5回直接入力し、ロウ2種の落下と右折前後の光を確認。Logs/WaxCorner/wax-fall.jpg、guide.jpg。今回は本からの発射・時間切れ経路は未確認。URPの追加ライトの影解像度自動低下の警告あり。

- 2026-12-15　Main_Game_Scene_Happyou の壁戦を無音・通常速度の画面あり Play Mode で再確認。6番の開始処理から PC 上の BookScene を Player 1 で接続し、本のページ選択・なぞり・中央矢印でのリリースを自動化。火を7回送信、5回命中で撃退。最後の送信は撃退直後で対象なし。出口の開扉、リザルト、ターミナル帰着とタイトルまで録画。ロウは接近時に見え、遠くでは暗く小さい。実機未使用。Logs/WallBookFilm/take2/WallRide.mp4（79.75秒・1080p・24fps）、ride.txt、tablet.txt。今回ゲーム本体の変更なし。

- 2026-12-15　Main_Game_Scene_Happyou の壁戦後に扉を塞いでいたのは Hallway/a4 の背景スプライト。WallRoomRide の Exit Backdrop に指定し、リザルトへ向かう再発進時にだけ非表示にする。既存の鍵付き片開き扉は 5.45m で自動開扉し、手前から照らす。WallBranchRoom の顔と人差し指の計4ボーンに Resources/WallWax の EFF_wall_L01・L02 を追従。元のプレハブとメッシュは親階層から複製し、材質は既存の壁オバケと同じ URP 設定とテクスチャを使用。
- ターミナル帰着時は GuideReturnRide から RideSceneFlow へ駅の位置・向きを渡す。再読込直後は背景が明るくなるため到着画像を3秒保持してから0.65秒で実景に戻す。保持中も出発可。初回タイトルは従来の配置。
- 無音の検証コピーで6番から通常速度の Play Mode。火の着弾を直接5回入力して撃退し、両素材の生成と追従、扉が90度開きトンネルへ通過、帰着からタイトルへの光の連続性、再出発後の寝室を確認。Logs/WallWaxReturn の wall-exit.jpg、terminal-return.jpg、depart.jpg、results.txt、pass.log 参照。本からの発射、時間切れ、7番からの直接帰還は今回未確認。無音設定のため既存の録音機能で音声初期化エラーあり。

- 2026-12-15　Main_Game_Scene_Happyou の寝室1台・廊下2台の時計に map/object02 の clock.fbx と clock.mat を組み合わせた StationRideClock.prefab を使用。踊り場での非表示参照を維持。寝室の BedroomDoorSpellGate は停車時に扉中央の48cm上を注視し、開ける着弾で前方へ復帰。TerminalTrack の上部ゲート経路ではレール上面を待機列の床（駅ローカルY=-0.19m）に合わせ、帰還の最後2mからタイトルまで車体を4～17cm浮かせる。周期3.6秒、出発時に減衰。
- 無音・通常速度の検証コピーで3台の配置と材質、初回タイトルの上下幅、7番の帰着とタイトル再読込を確認。3番から2戦目にボールと水、扉に開けるの着弾処理を直接入力し、照準位置と廊下への通過を確認（本からの発射は未実施）。画像と記録は Logs/StationClock。廊下2台は位置・向き・有効状態の確認まで。

- 2026-12-15　ユーザー指定により検証用Unityは無音で起動する。検証コピーでのみ AudioManager の Disable Audio を有効、音量を0にし、起動時に `-noaudio` を付ける。
- 2026-12-15　Main_Game_Scene_Happyou の指揮者戦で旧 ScreenEdgeFx 参照を解除し、StealthAimVignette に指揮者戦を任意指定。指揮者本体か右上段を狙える間に SoftEdgePulse を表示。検証コピーで4番の移動処理から通常速度で再生し、停車約0.64秒後の表示と30秒経過後の解除、旧版の強さ0を確認。Logs/HappyouVignette/maestro.jpg、silent.log。寝室とシャンデリア戦は設定比較のみ。

- 2026-12-15　天井から落ちる塊と薄煙は Silt のアルファを使い、粒ごとの固定乱数で縦横比・輪郭・透ける位置を変える。細粒は従来の描画を使用。WallCeilingDust.cs と同名シェーダーで UV の後に SizeX、StableRandomX を渡す。専用シーンの通常速度 Play Mode で輪郭と濃淡、停止後の破棄を確認。乗車画像は Logs/WallDustShapes/dust5.35.jpg。本編分岐は未走行。

- 2026-12-15　壁オバケの天井の埃を、ワゴン前から壁までの全幅と左右の縁に分けて放出。Ceiling Dust Per Second は毎秒の薄煙数で、細粒はその36倍。塊は初回1.5～3秒後、以後2.2～4.5秒間隔で落ちる。専用シーンの検証コピーを通常速度で再生し、細粒・塊・壁前進時の煙と、停止後の発生器破棄を確認。乗車画像は Logs/WallFineDust/dust9.58.jpg。本編分岐は未走行。

- 2026-12-15　壁オバケの天井用に WallCeilingDust と専用マテリアル・シェーダーを追加。WallGhostPresentation の Ceiling Dust Per Second が毎秒の発生数（既定3）に直接対応する。移動時の四辺と床は既存の RideSilt を使用。専用シーンの検証コピーを通常速度で再生し、乗車視点で両方の煙を確認。停止を呼んで4.1秒後に発生器の破棄も確認。画像は Logs/WallCeilingCheck/dust9.5.jpg。本編の第2分岐からの再走は未実施。

- 2026-12-14　大全切替の光は紙の範囲に戻し、栞はTabLight.shaderの共有マテリアルで各スプライトの輪郭に沿って発光。枚数の違いを隠すためピークで栞を一度消す。検証コピーLogs/PortraitTabShapeで両方向の切替と栞間の表示を確認（復路モバイル設定、RenderCount 188→189→190）。実機は未確認。

- 2026-12-14　大全切替の光を栞Canvasの手前に移し、切替栞とページ栞の上端まで同じ1枚で覆う。検証コピーLogs/PortraitTabGlowで往復を確認（復路はモバイル設定、RenderCount 104→105→106）。実機負荷は未確認。

- 2026-12-14　BookScene のページ番号は角飾りに中央揃えし、Bloom 強度0.12・閾値1.15に調整。手動の大全切替は直前の見開きを保持。リザルト自動遷移でも離れる側を記憶。手動切替だけ64×32の暖色グラデーションを重ね、光の頂点で本文と栞を変更。検証コピーのPlay Modeで「くらやみのクモ」6・7→「においをかぐ」18・19→6・7を確認、往復時のBookFlipView.RenderCountは147→148→149（復路はモバイル設定）。Logs/PortraitCatalogFinal。端末上の負荷・リザルト経由の再確認は未実施。

- 2026-12-14　納品ZIP（20261214T013903Z）の4枚を既存のJumon_Smell1、Jumon_Smell（着弾）、Jumon_Light2、Jumon_Open2に反映。灯りの右ページは旧StealthLight2を残してLight2へ参照変更。SmellRuneは赤点を結ぶ1画に更新。検証コピーのBookSceneで2880×1800の3見開きを撮影、正逆の1画成功・直線の近道失敗を確認（Logs/PortraitJumonCheck）。端末実機と上画面の着弾表示は未確認。

- 2026-12-14　栞は見開き幅の3.6%を基準にし、枚数と左右の余白で上限を調整。TransportClientTest は横持ち1280×800基準で拡縮し、振動テストボタン・専用ハンドラを削除。Happyou はタイトルで本のセッションを開始し、寝室で同じセッションの魔法受付を開始。直接起動時も BookSystem をルートへ移して再読込で失われないようにした。帰還時は保持画像をsRGBとして描画。
- 検証コピーのPlay Modeで、2880×1800の表示、ローカル接続からタイトル通知でBookSceneへ入る動作、帰還後タイトルと寝室のセッションID一致、左端の輝度変化（修正前27→83、修正後27→27）を確認。Logs/PortraitReturnAfterFinal。既存の GimmickRangeShower.OnDrawGizmos で編集時の例外あり。出発時のSpaceによる汚れ送信の抑止は静的確認のみ。端末実機・無線通信は未確認。

- 2026-12-13　ステルスの揺れで砂粒を減らし、RideSiltを使った煙が減速・拡大して消えるように変更。検証コピーでのみ壁出口を階段に接続し、乗車視点で額縁の左右に煙が広がることを確認（Logs/PortraitSmokeRide、StealthSoftCloud.mp4、30fps）。壁の土煙・本番ルートは変更なし。実機での負荷は未計測。

- 2026-12-13　Happyou／BookScene。壁は防衛中の火5発で撃破。現在位置と残弾数で押し戻し先を算出し、後退中の連射は予定位置を基準にする。栞は1枚ずつ0.38秒から0.105秒まで加速、めくり途中は次の1枚から最新指定へ変更。始点の許容半径上限0.04→0.06。大全のゴースト・壁に薄紫の紙を追加し栞の画像を指定、ポルターガイストに左右の枠を追加。壁と階段の砂埃は粒度・時間差・ノイズを調整。階段終了時の破棄済みライト参照も防止。
- 複製元は作業開始時のHEAD 0b328920、対象は未変更。Assets/Hamada/Prefabs/MagicBullets/MagicBulletSmell.prefab と Assets/Hamada/Prefabs/Particles/Mat/EM_Ball_Smell.mat・EM_BallTrail_Smell.mat から YasudaHaruto/Prefabs/MagicBullets に Take・ThrowMakura・Tooth 用の別GUIDを作成。弾のデータと色を変更しHappyouに登録。着弾は既存の共通演出を流用。Assets/WatanabeKaito/Materials/Enemy/Wall/WallGhostDust.mat から Resources/RideSilt.mat を複製し、濃淡のある粒子テクスチャと色を設定。元の共有資産には変更なし。
- 検証コピーのPlay Mode（Logs/PortraitTabCheck、PortraitGameCheck）で栞の13→途中で2へ変更→13、火ルーン始点のずれ0.05で描画開始・0.09で拒否、大全5見開きの解放前後、弾3色の並列表示、壁への重複通知・前進・連射を含む5発撃破と土煙を確認。階段の土煙は検証中だけ壁出口のm_exitToResultをfalseにして撮影。本番の出口設定は維持。実機タッチ、端末通信、新規弾の魔法ごとのゲーム効果は未検証。

- 2026-12-12　Happyou では BookNetworkServer.SendObstacle から旧拭き取り汚れを送らず、DamageTaken の一時墨を維持。検証コピーで両スロットのID1・2から SendDirt への呼び出しなし、TakeDamage 2回で各5秒の一時墨を確認（Logs/PortraitPlayback/DamageInk.log）。実機通信は未確認。

- 2026-12-12　BookScene で Skip Fixed Spreads を有効化。先頭と末尾のサンプル見開き（Page_001・004）を表示対象外にし、本文の番号と既存の表紙を維持。検証コピーで呪文1〜13・大全1〜5の両端、開閉、再表示、切替を確認（Logs/PortraitEdgesFull/run.txt）。

- 2026-12-12　編集対象は Main_Game_Scene_Happyou に復帰。共有の大全ID22・24を12/12納品画像に更新。未解放はNG、解放後は通常。ID22のみ右ページにCompを載せ、GuideResultPaperで発光後に押印。検証コピーで撃破記録2件を与えたHappyouのリザルト（Logs/PortraitStamp/Ride.mp4）と、BookSceneに解放を直接通知した右ページ（Logs/PortraitStampBookUI/Book.jpg）を確認。撮影用Canvas切替で栞位置は実機と異なる可能性あり。端末間通信は未検証。

- 2026-12-12　GimmickStoryText は1件ずつ表示。Display Interval 秒後に消去を開始し、StoryTextController.IsDisappearing が解除されてから次を表示。最後の1件のみ退出まで保持。検証コピーで3件の重なりなし、フェード中退出、再入場、消去時間0、単体表示を確認（Logs/PortraitPlayback/SequenceFade.log）。

- 2026-12-12　指定の Arai/Script/Gimmick/GimmickStoryText.cs に Text Controllers リストを追加。OnEnter から登録順に Display Interval 秒おき（初期2秒）に表示し、OnExit で中断・表示分を消去。空リストは旧単体参照を使用。検証コピーで3件の順序、空欄、途中退出、再入場、無効化、単体互換を確認（Logs/PortraitPlayback/Sequence.log）。

- 2026-12-12　指定の Hamada/Scripts/UI/StoryTextController.cs に任意の波打ち移動を追加。Point A/B 両方がある時だけ Appear から文章全体が移動。シーン・Prefab の設定変更なし。検証コピーで StoryText.prefab の未設定、開始、上下、親移動後の到着、再表示、フェード中断、復帰、無効化を確認（Logs/PortraitPlayback/Wave.log）。

- 2026-12-12　TakeruTest 寝室の PsyPower は Perlin ノイズで Vale の強さと周期を変化。Pulse Rate は額縁1.85、ベッド1.45。拡大率の大きな額縁のみ Fit Surface で _range=0、_width=0.00003 に補正。検証コピー Logs/PortraitPsyFit/Ride.mp4、同フレームの901/902/903.jpgで補正前・後・発光なしを比較。

- 2026-12-12　TakeruTest 寝室の額縁・ベッドで BedroomLiftAura の子メッシュに PhyPower.unitypackage の PsyPower を使用。Data/StageDecember に shadergraph と mat のみ取り込み。各対象の _Vale は0.65秒で0→1。検証コピーで1戦目を完了扱いにし、額縁の絵と枠→ベッド→浮上→減衰→消灯を確認（Logs/PortraitPsy/Ride.mp4）。

- 2026-12-12　Main_Game_Scene_TakeruTest の分岐待機中は WallRoomBranch の Idle Pulse Strength を0.38に設定。扉と枠3組が同時に明滅し、消灯時間とピークを変化させる。0の他シーンでは順送りを維持。検証コピーで寝室の起床を省いて分岐から再生し、停車中237フレームで3枚の強度一致を確認。Logs/PortraitDoorPulseFinal/Ride.mp4。

- 2026-12-12　以降の編集対象は Main_Game_Scene_TakeruTest。寝室のベッドからキャッチボール手前までの横への切り返しを解消。SpeedChange (4) で減速し、約0.92m短縮した分を停車・注視・再加速・廊下接続に反映。検証コピーで1戦目を省略して走行し、2.5→0.4m/sから41.44mで停車、2体が正面に入ることを確認。Logs/PortraitApproachFinal/Ride.mp4。戦闘後の廊下接続は未走行。

- 2026-12-12　Happyou 寝室の hamon だけを同じサイズ・発光・放出頻度で繰り返し、出現移動の50%から0.3秒かけて消す。煙は単発のまま。検証コピーのUnity Play Modeで絵を抜けるまでの波紋を確認。Logs/PortraitContinuous/Ride.mp4。

- 2026-12-12　Happyou 寝室の赤いミニお化けと通過エフェクトは SpawnGhost 開始0.2秒後の Head_picture 中央を共通基準に変更。額縁を抜けてから待機位置へ曲がるようにした。検証コピーの Unity Play Mode で2回撮影。最終版 Logs/PortraitCentered/Ride.mp4（960×540・24fps）で波紋と絵の中心差1px未満、頭と胴が枠内から出ることを確認。

- 2026-12-12　Happyou 寝室で波紋が約1.33m手前に浮く現象を乗車映像で再現。Head_picture のワールド境界中心から手前0.025m、面内右0.085m・下0.03mに変更し、hamon の片面メッシュのランダム反転を解除。寝室専用Prefabの Spawn Ghost Glow Intensity は0、シーンの上書きも撤去。Logs/PortraitPlayback の検証用コピーでUnity Play Modeを複数回実行。960×540、24fps、頭が出る6・9・12フレームで波紋と断面の中心差は約1〜3px。最終映像 Logs/PortraitRide/Ride.mp4。次回再生時はコピーと元の変更分を同期すること。

- 2026-12-12　寝室の波紋は額縁Prefab変更前の先行再生0.85秒・前面から0.025m・単発に戻した。RunAwayPortrait では出現姿勢の頭側35%の頂点から中心と幅を推定し、旧サイズを上限に頭幅の112%を目安に調整。BedroomCandle の固定波紋は除去し紫の発光を維持。C#コンパイル成功。Unity使用中につき見た目は未確認。

- 2026-12-12　寝室の RunAwayPortrait では、切替前と同じサイズ（Prefabの1.25倍）・発光・単発再生で、hamon の先行時間を廊下と同じ0.15秒に変更。表示位置は額縁の手前0.12m。煙の先行時間は0.85秒のまま。C#コンパイル済み。Play Mode未確認。

- 2026-12-12　寝室の波紋強化を撤回。従来の単発再生・サイズ・発光・手前0.025mに戻し、額縁の紫の発光と廊下は維持。

- 2026-12-12　Happyou 寝室の BedroomGhostConversation で廊下と共通の EFF_GhostSmoke_Orange の hamon だけを出現中にループ。発光倍率 Ripple Intensity を2、従来の寝室比でサイズ1.2倍・放出頻度1.25倍、手前オフセットは廊下と同じ0.12m。共有素材と煙は変更なし。C#コンパイル、Prefab参照と放出時間の計算を確認。Play Mode未確認。

- 2026-12-12　Happyou の壁お化けのみ WallGhostPresentation の Reticle Drop を0.6mに設定。共通UIの追従後にレティクルの表示だけを下げ、倍率4・カメラ注視点・当たり判定は維持。C#コンパイル済み。Play Mode未確認。

- 2026-12-12　Main_Game_Scene_Happyou だけで TrokkoController 内の現行 BattleCamera に CameraDollyZoom を追加。従来の Wall dolly seat anchor を再接続し、壁戦と螺旋階段の既存呼び出しを復旧。WallBranchRoom の CenterCollider の TargetableObject.m_targetUIScale をシーン上で4に設定（通常直径4m、単独選択時5m相当）。シーン内ID重複なし、Prefab・カメラ・座席・ターゲット参照確認済み。Unity使用中のためPlay Mode未確認。

- 2026-12-12　Happyou の BattleCamera が TrokkoController 内のカメラに変更され、WallGhostPresentation の旧 m_shake が空になっていた。踏み込み・後退・押し戻し・被弾は現在のカメラの CameraShake へ送信し、単体シーン用の直接指定は予備として維持。Happyou の壁戦では初回前進時に通常振動の両ゲインが0なら Perlin の振幅0.1・周波数1を使用し、再発進／無効化で解除。新カメラ参照、回転拡張、6D Wobble、C# コンパイルと差分確認済み。Play Mode未確認。旧カメラに追加されていた CameraDollyZoom は新カメラに無く、ズームは今回の対象外。

- 2026-12-12　Happyou 出発トンネルの入口で Linear スプラインの接線がゼロになり、最初の断面が反転して通路を塞いでいた。GuideTunnelShell で接線がゼロのときは隣接する断面間の方向を採用。C# コンパイル成功。内壁の三角形を再現した計算で通路の315本の検査線が入口に当たる数は315本から0本に減少。Unity使用中のため乗車映像は未確認。

- 2026-12-12　Main_Game_Scene_Happyou のホーム開放端に帰還用 GuideTunnelShell と実体レールを21m延長。停車位置から9mで進入し、10mから2.2秒で車体以外を暗転、黒を1秒保持して寝室に2.6秒で明転する。Assets/Hamada/Prefabs/Boss/RunAwayPortrait/RunAwayPortrait.prefab（複製時 Git M、作業中の内容を使用、元ファイル変更なし）を Assets/YasudaHaruto/Prefabs/BedroomRunAwayPortrait.prefab に別GUIDで複製。SpawnGhost の発光対象をモデル全体に広げ、Head_picture のみ BedroomCandle 専用材質で紫の波紋・UV変形を描画。既存の粒子と枠の材質は維持。BedroomPortraitFlight の実行時画像指定を撤去。C#コンパイル、Unity取込データのメッシュID、素材とStateの参照、30/60/120fps暗転計算を確認。Unity使用中のためシェーダーの実機描画とPlay Modeは未確認。

- 2026-12-12　Happyou の発車は3.1m地点を4m/sで通過し、乗車カメラに追従する車体専用カメラで暗転中も前進・揺れを継続。明転中に寝室の先頭から0.845m進んで起床演出へ。4〜7キーは寝室BGMの自動開始を抑え、4は廊下の既存トリガーを実行、5〜7は通常の分岐進入と同じ1.5秒フェード停止。1〜3は従来の寝室BGM。C#コンパイル、30/60/120fpsの移動と揺れの計算、シーン参照、AudioManagerの登録と2曲のWAV信号を確認。Unity使用中のためPlay Modeでの映像・実音は未確認。

- 2026-12-12　Main_Game_Scene_Happyou の出発時は黒背景にワゴンのみを描画して1秒保持し、寝室へ2.6秒かけて明転。7キーはリザルトトンネルの水平区間の中央（始点から11m）で開始。帰着時はロゴを固定位置で0.85秒かけて表示し、表示完了後に次周の初期化を開始。C# コンパイル済み。Unity での再生確認は未実施。

- 2026-12-12　Happyou で乗車視点と車両中心がベッドを抜けた時点から揺れを開始。ターミナル発車後3.1mで車体のみの描画へ即切替、寝室への明転は2.2秒。寝室の額縁は絵の面だけ Art/BedroomCandle.png を中央寄せで表示。ミニお化けの字幕を直前の StoryText の元フォント AnHina05 に統一。コースター区間のみ wagon を最大8cm上げる。C# コンパイル、画像の一致、FBX のUV、字幕2行の全グリフと参照を確認。Play Mode は未確認。

- 2026-12-12　Happyou の帰還レールをターミナル上部の円形通路から降りるルートに変更。開放端へ向けて停車し、出発後6.8mで Trolley レイヤーの車体だけを残して暗転。明転後に寝室の起床を開始する。ベッドの着地は Cinemachine の出力更新時に0.9秒間、上下移動と回転を加算。BedroomSuspendedBed の Impact Strength で調整可能。C# コンパイル、FBX 頂点とレール位置、30/60/120fps での揺れの数値を確認。Unity 使用中のため乗車映像は未確認。

- 2026-12-12　Main_Game_Scene_Happyou 寝室の出現位置を額縁中心の下45cmから上4cmへ変更し、下端に合わせて補正。見送り後の発進を調整し、注視後に額縁、ベッドの順で青紫の光が下から広がるよう変更。ベッド奥の通過位置を固定し、額縁通過で減光と揺れ、ワゴン後端と視点の通過で落下、着地でシェイクと後方からの煙を再生。C# コンパイル・イベント参照・浮上時間計算・差分確認済み。Play Mode の見え方は未確認。

- 2026-12-12　Main_Game_Scene_Happyou で初回と帰着時にターミナルの乗車視点に Art/Terminal/onceuponaride.png を表示。帰着時は停車映像を保持しながら同じシーンを非同期で読み直し、戦闘とステージを初期化。出発ボタン・Enter・Space・2で前進して寝室の起床演出にクロスフェード。上画面用ビルドプロファイルに同シーンを追加し、ロビーのタイトル行きもここへ接続。寝室の RunAwayPortrait インスタンスを Y 軸に180度回転。C# コンパイル・画像とシーン参照・差分チェック済み。Unity 使用中のため Play Mode の通し確認は未実施。

- 2026-12-12　Main_Game_Scene_Happyou の寝室に Hamada の RunAwayPortrait を配置。会話、出現、逃走、退場を各 State に接続。額縁からベッドへ青紫の発光を移し、浮上保持、額縁退場後の揺れ、車両通過後の落下・煙・シェイクを追加。分岐の MouthTarget は踊り場の停車点手前2.7mから有効化。Unity の応答ファイルで C# コンパイル成功。照準条件は代替オブジェクトで検証。Play Mode での見え方と通し走行は未確認。

- 2026-12-12　旧ゴーストを大全・初期リスト・リザルトの掲載対象から外し、新版ゴースト（ID22）の表示順を先頭に変更。指揮者・クモ・壁・ポルターガイストが続く。データ上で5種類の順序を確認。

- 2026-12-12　封印カバーを一時解除。大全6種の初期ページが完成版と同じ左右の紙面を参照し、栞にも通常の挿絵を使用する設定を確認。

- 2026-12-12　大全のミニお化け（22）と壁お化け（24）に納品の左右4枚を反映。画像は Data/PageView/Images/Page/Obake に保存。未解放時は左の挿絵を覆い、右の情報と寝室の弱点補足を表示。透過PNGに合わせてリザルトの紙にページ背景色を使用。Unityの検証コピーで解放前後の左右Spriteの読み込みを確認。見開きプレビューは Logs/GuideArtDec12。

- 2026-12-11　寝室のベッド着弾時は昇降のみ開始。額縁が先に飛び出してからワゴンが追い、ベッド手前では上昇位相0.16～0.38で通過する。額縁の退出は2.05秒。従来の進入速度から計算すると、最初の下降後に通過を開始する。今回の確認は設定とタイミング計算まで。

- 2026-12-11　額縁の魔法がベッドに届いたイベントでワゴンを発進させ、額縁は1.05秒間その場でベッドの上昇に合わせて上を向く。寝室の `SpeedChange (10)` を無効化し、通過速度も進入時と同じ2.5 m/sに設定。寝室開始からの通常速度Play Modeで、額縁の上向き約31度、34～40 mのワゴン速度2.5 m/sを確認。乗車画面は `Logs/BedLiftPace/lift.png`。

- 2026-12-11　寝室では魔法着弾後の追加待機を0秒にし、ベッド手前のゲートはどの昇降位相でもその場で通過を開始する。通常速度Play Modeで下降中（位相0.55）のゲート到達を再現し、同フレームに22 cmの隙間確保が有効になり、速度2.4 m/sで進むことを確認した。
- 壁オバケの撃退・被弾後の再発進時に、出口スプラインの終点と接線から帰還トンネルを先に生成する。通常速度の検証では出口まで約45 mの時点で準備完了、継ぎ目の差は0.03 mm未満、接線の角度差は0度。乗車視点は `Logs/BedReturnQA/approach.png` と `entered.png`。

- 2026-12-11　寝室のベッドは、ワゴン到着後の最低停止時間・必須往復数をともに0にした。0.15秒の減速後、上昇中の位相0.25～0.45で通過を開始する。通過中は既存の22 cmのクリアランスを使用。

- 2026-12-11　ターミナルのタイトル表記を「わんすあぽんあライド」に変更。

- 2026-12-11　廊下の肖像画は `5_StoryText_2` のカメラ区間と注視トリガーを復元。レール7.21 mで肖像画、12 mで進行方向側の注視点にそれぞれ2秒で向く。窓の稲光は10 mで発光し、`HallWindowLightning` は照明だけを担当する。

- 2026-12-11　寝室と廊下で照準中に使う自作ビネット（`SoftEdgePulse`）の端からの広がりを0.492から0.36、最大不透明度を1から0.65に調整。ゲームとEditorのプレビューは同じ初期値を使う。

## 2026-12-11　廊下の走行・戦闘スプラインをArai版に統一

- `Yasuda_GameScene` の `StageSpline (2)/Sp_Hallway (1)/Spline` はWatanabe版と同じ19制御点だった。Araiの `5_StoryText_2` の17制御点へ変更し、接線・回転を含むスプラインデータの一致と寝室からの接続先を確認した。
- 速度区間、戦闘用の注視・カメラ切替、群れと指揮者の出現・停車はArai版に合わせた。巡回はAraiの8ルート。額縁の稲光、自作ビネット、シャンデリア前の滑らかな視点移行はYasuda側の演出を維持する。
- 検証用コピーの通常速度Play Modeで廊下入口から走行。36.50 mで群れ戦に停車し、検証からシャンデリアの落下処理を呼んで戦闘完了・再発進を確認。70.25 mで指揮者1体が戦闘を開始した。記録は `Logs/HallAraiQA/run.txt`。

## 2026-12-11　寝室2戦目のワープとターミナルへの乗り入れ

- 上段 `3` は扉前のキャッチボールの停車マーカーを基準に、その0.8 m手前から開始する。ベッドの昇降演出を飛ばしてもワゴン・視点の高さを確保するため、通常走行と同じ `BedroomBedClearance.BeginPass()` を呼ぶ。
- リザルトは同じワゴンで帰還トンネルからホームの溝へ約9.3 m進み、停止後に自動でタイトルへ移る。上段 `7` でも同じ経路を確認できる。ホームの開放端から入り、乗車方向の正面に円形ゲートが見える構成。
- `Resources/TerminalPlatform.prefab` はタイトルと帰還先の共通モデル。`TerminalTrack` の駅ローカル座標から軌道・停車位置を決め、タイトルカメラも同じ停車位置からホームを望む。帰還トンネルの外壁はホーム入口で終わる。
- 検証用コピーの通常速度Play Modeで、寝室の途中開始から2体の照準表示、リザルト開始からホーム停車・自動タイトル遷移を確認した。乗車視点の画像は `Logs/ArrivalQA/bed8.png`、`platform.png`、`stop.png`、タイトルは `title.png`。

## 2026-12-11　上画面の出発・帰還と区間ワープ

- 上画面用のビルドプロファイルは `BuildProfiles/UpperScreenWindows.asset`。Editorでは `Scenes/BookServerLobby.unity` から再生する。タブレットの接続確認後に「タイトルへ」を押すと、ターミナルに移る。「出発する」で暗転し、寝室の見回しから始まる。
- 上段数字は `1` タイトル、`2` 寝室冒頭、`3` 寝室2戦目の手前、`4` 指揮者戦の手前、`5` ドア選択、`6` 迫るカベ、`7` リザルト。分岐選択は `F1`～`F3`、Player 2のテスト発射は `F4`～`F6`。`2` は新しい乗車として開始。ゲーム内で `3`～`7` に移ると、それまでの撃破記録を引き継ぐ。
- `Scripts/Showcase/RideSceneFlow.cs` が暗転とシーン遷移、`RideCheckpoints.cs` がレールへの配置を担当する。戦闘開始位置を調整するときは `Yasuda_GameScene` の `BattleManager` に設定した各ギミックを確認する。`6` は第2ドアのルート選択処理を通る。
- 壁の出口から同じワゴンで既存の帰還トンネルに入り、撃破した敵のリザルトを表示。帰着時のタイトル遷移は上記の仕様に更新した。

- 2026-12-11　廊下の窓の稲光は到達距離を11.85 mに制限し、元の明るさを絵の面で計測して投影模様の光量を補正。額縁右外の細い光が消えた。シャンデリア前の36.5 mのトリガーは戦闘カメラを選択し、姿勢のリセットを省いて既存の注視補間へ引き継ぐ。通常速度の乗車動画は Logs/HallTransition/ride.mp4（22秒、30 fps、音声なし）。33 m以降の最大描画フレーム間回転は34.75度から0.99度になった。

- 2026-12-11　廊下の額縁は窓から見た絵の傾きに合わせて照射範囲を調整。通常速度の乗車録画 Logs/PaintingFlash/ride.mp4 で、約3.5秒に人物の左肩と顔の左側が光り、約5.9秒で進行方向に戻ることを確認。発光時に額縁の右外にも細く光がかかる。

- 2026-12-11　廊下最初の窓の稲光を乗車視点で額縁の左側に絞った。通常速度の通し録画は Logs/HallLeft/hallway.mp4（43秒、24 fps、無音）。10秒で発光、12.4秒で進行方向へ復帰、30.8秒で光漏れのない扉を通過、40秒で指揮者戦開始。撮影用コピーではシャンデリアの「落とす」命中処理を呼び出して群れを撃退した。

## 2026-12-11　廊下の額縁へ窓から差す稲光

- Hallway_all/main の Window サブメッシュを計測し、時計の向かいにある最初の窓の中央桟のすぐ室内側 (3.19, 1.64, -34.51) から額縁へ投影するよう変更。15.8 m地点で発光する。
- 廊下序盤の旧戦闘カメラ範囲を無効化し、額縁を見たあとに進行方向へ補間する。画面ありPlay Modeで20.42 mから乗車カメラとの角度差0度を確認。ドア用の28.4 mの雷とカメラ誘導、door003の隙間光の描画・専用素材を撤去した。
- 廊下開始の検証記録は Logs/HallWindow/report.txt。乗車動画は Logs/HallWindow/window-ride.mp4（約12秒、音声なし）。

## 2026-12-11　寝室1戦目から指揮者の引き出し封印までの乗車録画

- 1戦目の2体を倒すと、額縁が見えている間にワゴンの走行距離が増える現象を再現。遮蔽を設定した見送り中だけ乗車ワゴンの更新を停止した。再走では17.004 mで停車し、額縁がベッドに隠れた後、見送り開始から約2.2秒で発進した。
- 通常速度の画面ありPlay Mode。PCの本クライアントのページ・ルーン・矢印入力を自動化し、寝室2戦で青に「におい」、オレンジに「水」、出口に「開ける」、廊下のシャンデリアに「落とす」、指揮者戦の左上・右上・右下に「閉める」を通信発射。3か所の封印成立まで確認。照明を含む連続録画は Logs/HallJourney/verified/hall-journey.mp4（113.2秒、音声なし）。

## 2026-12-11　寝室の額縁の見送りと廊下の見え方

- BedRoomPortraitDirector の任意設定に寝室のベッド9個を指定。乗車カメラから額縁を見通せない状態が0.15秒続いたら通常の見送り終了処理に合流する。検証コピーの1戦目時間切れ後は見送り開始から約1.93秒で再発進した。未指定のシーンは従来の秒数を使う。
- Yasuda_GameScene の撃破テキストプールは、Hamada の DeathTextUI を継承して TMP の初期文字列だけを空にした PooledEncounterText を使用する。生成された3個とも空であることを確認。
- 廊下12 mに残っていた Watanabe 版にない遠方への注視を無効化。シャンデリア戦の注視点を維持し、指揮者戦は左右の棚が入る71 mで停車、走行視点への復帰点も3 m手前へ移した。指揮者戦の左上・右上・右下の照準位置を乗車カメラで計測。
- 廊下15.8 m、曲がり角の壁画に既存の窓枠投影を使った稲光を追加。アニメーションする door003 の外周形状を元に室内光の帯を作り、枠に固定。乗車画像は Logs/HallPolish/clean1.png、clean4.png、boss-clean.png。検証は寝室と廊下を区間別に行い、照明を撮る走行では群れの戦闘をスキップした。

- 2026-12-11　現行の帰還リザルトを6種類の模擬撃破記録で再録画。上画面の見開き解放から吸い込み、寝室到着までを収録（Logs/ResultCapture/guide-result.mp4、24fps、26.75秒、音声なし）。

## 2026-12-11　寝室の見回し停車・額縁の波紋・扉前の時間切れ

- 起床時は正面カメラへの補間が完了するまでワゴンの走行更新を停止する。通常速度の乗車テストでは外部から速度を上書きしても、8.01秒まで走行距離0 m、8.21秒の発進時に正面との角度差0度だった。
- 1戦目は元の波紋を額縁の描画面より手前に生成して再生を先行させる。乗車画面で頭の周囲に波紋を確認した。
- 両戦の時間切れ後はレール距離で発見地点を判定し、反撃終了まで停車する。2戦目で両方を残した実走では43.101 mで2体がワゴンを向き、各1発を投げてから再発進、出口扉前で停車した。検証画像と走行記録は Logs/BedroomThree/final。

## 2026-12-11　鳩時計の注視削除後の寝室から指揮者戦まで

- 保存シーンと一致する検証コピーを通常速度の画面あり Play Mode で再生。PC上の本の入力を自動化し、両戦の青に「におい」、オレンジに「水」、扉に「開ける」、廊下のシャンデリアに「落とす」を通常の通信で発射した。
- 乗車画面の録画で旧鳩時計区間に時計への視点切替がないこと、ベッドの持ち上げ、奥での額縁の消滅、扉前のキャッチボールを確認。ゲーム開始から99秒で廊下に入り、147秒で指揮者戦が開始し、同じワゴンが廊下73.75 mで停車した。録画は Logs/BedroomClockRide/result/bedroom-ride.mp4。

## 2026-12-11　寝室と廊下の統合元を訂正

- 寝室の基準は Arai/Scene/Stage/5_StoryText_2。Watanabe_GameScene からシーン設定を取り込むのは廊下のみ。寝室で個別に依頼された起床・額縁・ベッド・ミニお化け2戦・出口の扉は Yasuda 側の演出として維持する。
- Yasuda_GameScene から寝室の LookZone_Clock とその範囲・注視点、24.75 mで追加の鳩を動かす PlayAnim と対象の ClockBard (4) を削除した。Arai 版にある時計の配置と無効のカメラ設定は維持。修正前後のシーンを照合し、削除したローカルIDへの参照が残っていないこと、廊下の設定に変更がないことを確認した。

## 2026-12-11　寝室の額縁の持ち上げと退場

- 当初 Watanabe_GameScene を根拠に維持した鳩時計の注視は、上記の統合元の訂正で削除済み。
- 魔法の構えで額縁とベッドのオーラを同時に表示する。BedroomPortraitFlight は構え時のベッドの高さを記録し、上がった分だけ額縁を上に傾ける。
- 額縁は奥の終点に残り、ワゴンがベッドの下を通り始めて視線が通ったところで BedroomPortraitFarewell が退場を再生する。寝室の魔法と同じ星粒が広がり、額縁が0.65秒で縮んで消える。ワゴンの進行は待たせない。
- 通常速度の Play Mode で、ベッド静止中の両オーラ、上昇時の額縁の傾き、奥で粒子が見えて額縁が消えるところを乗車視点で確認。記録は Logs/BedroomCastCheck/passage。

## 2026-12-11　寝室の見回しとベッドを浮かせる場面

- 寝室の先頭から開始する場合は、StageSpline の初期化後、ワゴンの最初の走行更新より前に起床演出を開始する。左右の見回しから正面へ戻したあと1.5秒待って加速する。
- 額縁は部屋の中央からベッド手前へ回り込み、ベッドを向いて魔法をかける。額縁を見送る時間を飛行時間に合わせ、ベッドを見る停止点を31.4 mに移動した。注視点は BedRoomPortraitSystem の LookTarget_PortraitAndBed で調整できる。
- 通常速度の Play Mode で、起床時はレール先頭で停止し、正面復帰後にゆっくり発進することを確認。1戦目の時間切れ後、31.4 mでワゴンが止まり、額縁の全体・魔法の光・浮き始めるベッドが乗車視点に同時に映った。額縁の飛行中に家具との交差も検出されなかった。

## 2026-12-11　寝室1戦目の反撃と額縁の飛行

- Yasuda_GameScene の BedroomPortraitPassage が1戦目の完了を待って額縁の移動を開始する。時間切れでは索敵地点に到達してミニお化けが反撃し、戦闘が終了してから額縁が飛ぶ。額縁の停止地点は走行距離で検出する。
- 額縁が前傾したまま左右に少し揺れる。揺れ幅と周波数は BedroomPortraitFlight で、家具を避ける通過点は既存の BedRoomPortraitDirector の Waypoints で調整できる。退出時の終点は閉じた扉の手前に置いた。
- ベッドが上下してから発進を許すまでの待ちを2周期から1周期に変更した。1周期は3.6秒。通過時は従来の位相判定とワゴンの頭上の隙間を確保する処理を使う。
- 通常速度の Play Mode で1戦目を時間切れにし、18.31 mで停止して反撃を受け、戦闘完了後に額縁が飛ぶことを確認。両飛行区間の計480フレームで額縁の外形と室内メッシュに交差はなく、昇降中のベッドについても各フレームの高さで確認した。ベッド前での停車からワゴンが下に入るまでは5.26秒。

## 2026-12-11　額縁・キャッチボールの寝室戦と指揮者戦の復旧

- Yasuda_GameScene の保存されていた寝室設定から、1戦目の額縁前の固定待機と、2戦目の扉前でのキャッチボール（リンゴのボール、投球間隔2.9秒・飛行1秒）を復元。覗き込みは元のカメラ区間・遷移時間を使い、1戦目は額縁から出る側、2戦目は投げ合う2体の中央へ向ける。会話の最後に間を取り、字幕を消してから照準を解禁する。
- BedroomEncounterMarker は各停止地点で1回だけ停車・戦闘を開始する。BedroomPortraitPassage は出口の物理トリガーを通り過ぎた場合も既存の乗換設定で廊下に接続する。廊下では指揮者用の出現・戦闘・停止地点を有効化した。
- StealthAimVignette は寝室2戦と廊下のシャンデリア戦で狙える間だけ自作の SoftEdgePulse を表示する。共有スクリプト・Prefab原本の変更はない。
- 独立した画面ありのゲームと本の Play Mode を通常速度で接続。額縁の波紋、扉前のボールの移動、両戦で青への「におい」・オレンジへの「水」の命中と4体の撃破、ベッド下の通過、扉への「開ける」、シャンデリアへの「落とす」、同じワゴンの廊下73.78mでの停車と指揮者戦の開始を確認した。本のポインター入力を自動化し、通常の通信と弾を使用。録画は Logs/BedroomCombatFix/encounter/bedroom-ride.mp4、記録は同フォルダの ride.txt と tablet.txt。

## 2026-12-11　呪文の本から撃った寝室・廊下の通し確認

- Yasuda_GameScene と BookScene の検証コピーを別々の Unity Editor で通常速度再生。Player 1 の本にポインター入力を送り、ページ選択・ルーン描画・矢印でのリリースからネットワーク経由で発射した。
- 寝室1戦目では照準解禁後も FPSCamera の後方に両方の敵がいた。2戦目でも両方が画面外にいて「におい」の発射先は空。どちらも時間切れで進んだ。撃破ルートは未確認。
- 額縁の飛行、額縁とベッドの紫色の発光、繰り返し昇降したベッドの下を同じ車両で通過する様子を録画。寝室出口で「開ける」が扉を捉え、廊下に切り替わった。「落とす」がシャンデリアを捉えて群れ戦が完了した。
- 廊下から分岐へ進む間に指揮者戦の開始を検出できなかった。現シーンでは ConductorSpawn と ConductorBattle が非アクティブで、HallwaySimultaneousSpawnTrigger の指揮者生成参照も空。録画・発射先と進行ログは Logs/BedroomRideBook/take3 に保存。

## 2026-12-11　寝室の額縁・昇降ベッドと廊下の再統合

- Yasuda_GameScene に、同じブランチのGitHub Desktop保存分から起床・額縁からのミニお化け登場・会話・照準解禁を復元。Arai/Scene/Stage/5_StoryText_2 の寝室・廊下の照明、配置、文章を取り込み、廊下の戦闘レール・出現・巡回・カメラは WatanabeKaito/Scenes/Watanabe_GameScene を優先した。両方の原本は編集していない。
- PassingGhost_Trigger を削除。BedroomPortraitPassage が寝室レールの既存の3地点で額縁移動・魔法・ベッド前停止を順に呼び出す。発火距離は既存の各 Gimmick Point、待つ上下回数と出発の位相は OscillatingBedGate_5 で調整する。
- BedroomPortraitFlight が額縁の飛ぶ向きと詠唱中の持ち上げ姿勢を担当。BedroomLiftAura は額縁・ベッドに同じ紫色の光膜を表示し、BedroomBedClearance は車体が重なる間だけベッドの下降に下限を設ける。
- 検証コピーで通常速度Play Modeを寝室から通し、弱点魔法の着弾、額縁の飛行、ベッド通過、寝室扉での停止、開ける着弾、同じワゴンで廊下の群れ戦開始を確認。別走行で水では扉が開かないこと、両オーラの同時表示、ベッド下端と乗車カメラの最小高低差約0.32 mを確認。魔法は検証用に着弾処理へ入力した。記録は Logs/BedroomHallIntegration/normal-speed.txt、run.txt、paired.png、tight.png。指揮者戦以降は通し再生していない。

## 2026-12-10　分割納品の分岐・共通階段扉

- Yasuda_GameScene に bunki_door、bathroom、odoriba、rouka_door と新版 rasenkaidan の形状を反映。Data/StageDecember に既存の取付座標へ変換したメッシュを保存。共有FBXを上書きせず、分岐扉3枚と各枠を個別に既存のヒンジ・発光対象へ接続した。納品版の扉間を現行配置に合わせ、照準・レール・ルート選択位置は維持。
- 螺旋階段の上中下を新モデルへ更新。踊り場と壁部屋出口では各納品の片開きと鍵パーツを使い、旧階段の二重扉を非表示にした。踊り場のレール入口に既存の入口用内張りと敷居を合わせた。
- Unity検証コピーで既存の分岐確定処理から3扉の80度以上の開扉・ワゴンでの通過を確認。壁戦の停止を検証時だけ省き、廊下の再発進から螺旋階段の開始まで確認。Logs/ThreeDoors/stage-ride.txt と stage-*-*.jpg に記録。実機からの魔法発射・戦闘全体は今回未検証。

## 2026-12-10　吸い込み完了時に本の絵を切り替え

- 通信と本の撮影に要するフレームを見込んで吸い込み終盤に通知し、リザルトの新しい見開きだけモバイル描画を1回で合成する。描画後は本の分割設定を戻す。
- 6種類のPC内通信試験で上下を同一フレームから録画。上側の紙が消えたフレーム（226、237、248、259、270、281）で下側のページIDと出力画像の変化を確認。15fps、Logs/ThreeDoors/GuideReturnArrivalSync.mp4。実機無線の遅延は未検証。

## 2026-12-10　帰還リザルトの拡大と上下同時録画

- 一覧をワゴンの上に寄せ、解放中の見開きだけを手前で拡大してから元の位置に戻す。吸い込み時間は1.15秒から0.72秒に短縮した。
- 6種類の撃破を模擬した検証コピーで上画面と本を同一フレームから960×1080・15fpsで収録。Logs/ThreeDoors/GuideReturnPaired.mp4。各吸い込みの開始間隔は11フレーム、本側の表示確定は各開始の3フレーム後。寝室到着と再スタート時の初期化も確認。実機通信は未確認。

## 2026-12-10　討伐順に光るリザルトと本の同期

- 帰還時に、そのプレイで初めて撃破した順に見開きをまとめて表示する。6種類なら3列2段。順に本の取得シェーダーで光らせ、光が広がった時点で完全版にする。全ページの解放後に同じ順番でワゴンへ吸い込む。
- 各吸い込みの開始時に解放状態を送り、本は撮影した完全版の見開きへ直接切り替える。サーバーは各端末に累積状態を撃破順に送る。途中接続でも同じ順番を再生できる形式。
- 検証コピーで6種の撃破を模擬し、PC内の本と通信。掲載順と異なる順で6種を解放し、トンネル内で本の切り替えが完了することを確認した。録画は Logs/ThreeDoors/GuideReturnOrder.mp4 と GuideTabletOrder.mp4。Android実機は未確認。

## 2026-12-10　帰還トンネルとおばけ大全のリザルト

- Yasuda_GameScene ではポルターガイストの撃破後、最下段から仮のトンネルを走り、Sp_BedRoom の始点で停車する。トンネルは走行用スプラインと1つの内壁メッシュで構成し、撃破した種類数に応じて巡航速度を変える。
- 大全は最初から6種類。既存4種類に壁のおばけとポルターガイストを追加した。壁は火で最後まで押し戻したとき、ポルターガイストは Death に入ったときに記録する。Resources/GuideResultCatalog.asset の各種の Hidden / Complete が仮の差し替え先。既存4ページでは攻略の文とステータスを残して大きい挿絵を隠す。
- トンネル内では撃破した種類を大全順に提示。上画面の紙面を使い回し、挿絵が現れた紙がワゴンへ吸い込まれると、サーバーがその回の解放状態を接続端末へ送信する。本は同じ見開きを短いページ取得演出で差し替える。接続中断に備えて解放状態を再送し、新しいセッションでは解放と撃破の記録をリセットする。
- 検証コピーで壁とボスだけを記録した場合は2種類だけ解放し、寝室前で停車した。6種類を記録するケースと次プレイ開始時の初期化もローカル通信で確認。戦闘は検証用に撃破記録・ボスの被弾を入力。Android実機でのフレームレートと無線での通しプレイは未検証。

## 2026-12-10　画面の縁が柔らかく暗くなる演出プレビュー

- 手描きの参考線に合わせ、広い弧の間に少し尖った先端を残した。内側のぼかし幅を広げ、背景から灰色へ滑らかに移る。Reach は0.492のまま。動画は Logs/ThreeDoors/SoftArchHallRide.mp4。

- Reach を0.82から0.492に変更し、各辺から影が入る距離を前回の60%に設定。中央の輪郭を少し角丸の長方形寄りにした。確認動画は Logs/ThreeDoors/GrayHallRide60.mp4。

- 波の山を丸め、中央側から灰色へ移るぼかし幅を広げた。外縁はピーク時に不透明。揺れの時間係数を0.8に調整。確認動画は Logs/ThreeDoors/RoundedGrayHallRide.mp4。

- 100%不透明版の輪郭を少し外側へ移動。揺れの波形・振れ幅・ぼかし幅を維持して中央の視界を広げた。動画は Logs/ThreeDoors/RimGrayHallRide.mp4。

- Opacity の初期値を1に変更。以前は輪郭と波の係数を不透明度に掛けていた。外側はピーク時にアルファ1に達し、その内側の境界だけをぼかす。灰色の濃淡を色で動かし、輪郭の振れ幅を拡大した。確認動画は Logs/ThreeDoors/OpaqueGrayHallRide.mp4。

- 基本の不透明度を0.90に変更。ピークに達した後は広い灰色の影を土台に残し、内側の輪郭と部分的な濃淡が動く。前回と同じ廊下で一度だけ発動させた後半の比較は DeepGrayHallCompare.jpg、動画は Logs/ThreeDoors/DeepGrayHallRide.mp4。

- 灰色の影が中央寄りまで届くよう Reach の初期値を0.51から0.82に変更。廊下で撮影用の補助光を使い、分岐前より明るい乗車視点で確認した。動画は Logs/ThreeDoors/WideGrayHallRide.mp4、発動前後の比較は WideGrayHallCompare.jpg。

- 灰色版の通常表示の Opacity 初期値を0.58から0.72に調整。更新版の動画は Logs/ThreeDoors/GraySoftEdgeRide72.mp4。

- 縁の色を無彩色のダークグレーに変更。色は背景にアルファ合成し、揺らぎ・広さ・持続時間はピーク維持版と共通。乗車視点の動画は Logs/ThreeDoors/GraySoftEdgeRide.mp4。

- Play Mode の Tools → Yasuda → Preview → Soft Edge Pulse で、影が約0.85秒かけて広がる。最初のピークの強さと広がりを維持したまま、縁の輪郭と部分ごとの濃淡がゆっくり動く。コンテキストメニューの Clear soft edge pulse で解除できる。適用イベントは未定。
- 分岐の停車位置で1回だけ発動する動画は Logs/ThreeDoors/SustainedSoftEdgeRide.mp4。以前の55%に弱まる版は Logs/ThreeDoors/LingeringSoftEdgeRide.mp4。

## 2026-12-10　分岐の発射先表示と壁オバケの入口

- 「開ける」の発射先を記録し、飛行中はその扉と枠を点灯。着弾すると点滅・開扉し、開いた後にワゴンが発進する。
- Yasuda_GameScene の中央扉では敷居の坂と室内床に段差があり、レールも扉の約2 m奥から始まっていた。入口専用の WallEntrance メッシュで床を坂につなぎ、既存のレールと枕木の形状を室内側の端に合わせた。
- 検証コピーの Play Mode で本の入力・ローカル通信から中央扉への発射、飛行中の中央扉と枠の点灯、着弾と乗り入れを確認。Logs/ThreeDoors/WallEntryRide-2.mp4、WallEntranceComparison.jpg。今回の走行確認は中央ルート。

## 2026-12-10　ポルターガイスト戦の階段走行と分岐の停車

- ステルス巡回を終えるとワゴンは2.4m/sで下降を続け、ポルターガイストが吹き抜け側から乗客に向き合う。戦闘が続く間は階段を一周単位で延長し、Death 状態に入ると残りの階段を降りて最下段で停車する。戦闘カメラを前に0.65m、上に0.12m寄せ、撃破後は視線を進行方向に戻す。
- 分岐の扉の前で停車した間は乗車カメラの走行ノイズを止め、発進または分岐退出で復帰する。
- Yasuda_GameScene の Play Mode で分岐停車中のカメラ変位0m、後半戦60秒で約30mの下降を確認。検証入力で被弾回数を設定して Attacked に入り、通常の Death 遷移後に残距離0・速度0で到着した。乗車画像・記録は Logs/ThreeDoors/DescendFight.jpg、DescendFight.txt。

## 2026-12-10　栞を一枚ずつ、上限付きで連続めくり

- 下記のまとめめくりを取りやめ、隣の見開きの撮影・めくり・確定を順に行う。紙を運ぶ時間は初回0.38秒、以降0.035秒ずつ短縮し、最短0.24秒。描画1フレームにつき進行を1/6以内に抑える。各ページの操作制限も毎回確認する。
- Unityの検証コピーでモバイル描画を有効にし、毎フレーム65msの待機を加えて栞ボタンを操作。1→13、13→1、1→2で全見開きが順番に確定し、それぞれの紙の折り返し途中を記録した（Logs/ThreeDoors/SingleTabCheck.txt）。タブレット実機の体感は未確認。

## 2026-12-10　遠い栞のまとめめくり

- 栞までの見開き数を BookFlipView.PlayTurn の leafCount に渡し、紙の束とその栞を通常速度で一度だけめくる。途中に操作を妨げるお邪魔がある場合はその見開きで止まる。
- BookSceneの検証コピーでモバイル描画設定を有効にし、1→13と13→1で12枚、1→2で1枚の折り返し途中の状態および到着ページを確認。記録は Logs/ThreeDoors/BundleCheck.txt。タブレット実機での描画速度・見え方は未確認。

## 2026-12-09　コースター入口と落下後の他室の映り込み

- Yasuda_GameScene の踊り場へ進入すると、その区間に重なっていた廊下メッシュ、廊下の背景スプライト a4、木のテーブル、振り子時計、発光デカールを非表示にする。区間を離れると入場時に有効だったものを復帰する。
- 検証コピーで分岐の左ルートを選び、同じ乗車位置で背景物を個別に切り替えて特定。入口と着地後の比較は Logs/ThreeDoors/CoasterRoomComparison.jpg、表示状態の記録は Logs/ThreeDoors/OverlapAfter/geometry.txt。

## 2026-12-09　コースターの乗車シェイク

- 通常の座席位置に、コースターの走行ノイズと制動・落下・着地の変位をワールド座標で加算。入口と出口は既存の距離ブレンドを使用する。
- Yasuda_GameSceneの検証コピーで走行中の描画カメラの変位、着地1回と衝撃時の沈み込み、ワゴンのローカル位置とスケールの維持を確認。記録は Logs/ThreeDoors/shake-samples.txt と shake-seat.txt。

## 2026-12-09　タブレットの本表示とコースターの座席

- BookScene の表示先を Canvas 全体に合わせ、表紙と栞に必要な余白を確保しながら見開きを拡大した。2880×1800 の Play Mode で紙面幅2689.92 px（93.4%）と栞・切替ボタン14個の配置を確認。物理端末での確認は未実施。
- 統合コースターでのワゴンの位置・スケール補間を削除。ステージの乗車カメラの位置と画角を使い、コースター用の回転・バンク・衝撃だけをブレンドする。検証ログは Logs/ThreeDoors/layout-book.txt と layout-seat.txt。

## 2026-12-09　窓枠の影とステルス中の自動再点灯

- Yasuda_GameScene の廊下28.4 mで乗車視線を右扉に合わせて稲光を発生させる。窓枠投影を狭めて縦横の桟を太くした。乗車録画 Logs/ThreeDoors/WindowShadowRide.mp4 の4.3秒で扉面に十字の影を確認。
- Portrait Stealth の SpiralStealthEncounter に通常の消灯時間（初期4秒）と接近猶予（初期3秒）を追加。消灯の瞬間に猶予を判定し、対象の巡回が終わるまで暗さと停車を維持する。Unity Play Modeで早い消灯から4秒後の再発進と被弾、次の巡回で適時消灯して10.75秒後の安全な自動再発進を確認（Logs/ThreeDoors/TimedLamp.txt）。

## 2026-12-09　分岐左扉の蝶番と廊下の稲光

- 左扉の回転中心を扉板の蝶番側の端に移し、子メッシュの位置を補正した。照準中の最大角度18度を維持し、3扉の揺れを毎秒2.4回から3.8回へ変更。検証用コピーで左ルートの開扉と進入を録画した（Logs/ThreeDoors/FastHinge-3.mp4）。
- Yasuda_GameSceneの分岐手前の廊下に、最初の窓から右扉へ向くスポットライトと窓枠投影を追加。HatakeのLightShaftEmitterを利用。乗車映像（Logs/ThreeDoors/HallFlash.mp4）の約2.2秒から二段階に発光する。乗車位置からは影が扉の一部と周囲の壁・床に見える。

## 2026-12-09　3扉の開閉幅と隙間の部屋表示

- 照準中の開閉幅を6度から18度へ変更。各扉の先に、そのルートの入口付近のメッシュと材質を表示する。照準を移した際は元の扉が閉じるまで表示を維持し、ゲーム進行は従来どおり着弾で確定する。
- Yasuda_GameScene の乗車視点で左→中央→右→中央の照準切替と中央ルートの入室を確認。部屋の表示を同一フレームで切り替えて比較し、中央と右は隙間越しに見え方が変わった。録画は Logs/ThreeDoors/WideRattle-2.mp4。

## 2026-12-09　分岐の扉の照準中の開閉

- 本で狙った扉だけ最大6度・毎秒2.4往復で揺れ、照準を移すと約0.42秒かけて揺れ幅を減らして閉じる。扉の枠は固定。
- Yasuda_GameScene の検証コピーで左→中央→右→中央の照準入力、発射、着弾後の中央ルートへの入室を確認。乗車カメラの3扉の領域を異なる背景色で比較し、照準中に外の背景が露出する差分は検出されなかった。部屋は着弾時に有効化する。Logs/ThreeDoors/Rattle-2.mp4。

## 2026-12-09　壁の部屋から螺旋階段・Hamadaのポルターガイスト戦へ

- Yasuda_GameScene と BackUp の3扉にそれぞれの枠メッシュを割り当て、案内、照準、飛行中の消灯、着弾点滅を扉と同期。乗車視点の左・中央・右すべてで枠の位置と明るさを照合した。
- 本編の壁の部屋では、再発進時に下降スプラインの始点・向きを出口の終点に合わせ、同じワゴンで進入する。単体シーン用の廊下の突き当たりと、階段側で重なっていた扉をこの経路で非表示にした。
- 後半戦は Hamada/Prefabs/Boss/Poltergeist/Poltergeist.prefab のシーンインスタンスを有効化して Encounter を開始。攻撃先はワゴン、戦闘カメラは三つの額縁が画面に収まる位置と画角に設定した。
- 検証コピーで中央扉への「開ける」、壁への火の着弾、撃退後の走行、階段の巡回、三択の正解1枚、未回答の額縁からの被弾、次の出題準備まで確認。動画は Logs/ThreeDoors/WallStairFinal-2.mp4（約1:02で階段、3:14で後半戦、3:26で三択）。実機入力・後半戦の撃破までは未確認。

## 2026-12-09　分岐の3扉の案内・照準・着弾

- Yasuda_GameScene と同じ分岐を持つ BackUp に「開ける」と対応する奥側の扉アニメーターを設定。分岐に入ると画面左→中央→右へ各0.55秒で順に明るくなる。方向入力中は本ごとの照準先、発射後は開ける弾の存続に連動する。着弾した扉は0.38秒軽く点滅してから開き、80度以上開いて停車を確認して発進する。
- Yasuda_GameScene の検証用コピーで分岐入口から本の入力とローカル通信を通して3本録画。点灯の順、照準先1枚の点灯、飛行中の消灯、着弾点滅、扉の角度と入室を各ルートで確認。Logs/ThreeDoors/DoorGlow-3.mp4（左）、DoorGlow-2.mp4（中央）、DoorGlow-1.mp4（右）。実機タブレットでは未確認。

## 2026-12-09　通常巡回の上下の視線追従

- 上下の通過中は額縁を霧の奥の折り返し点まで追い、待機に入ると視線を階段中央に戻す。戻りは額縁周囲の霧の発光強度に合わせて視線を向け始める。深く見下ろすときはカメラを徐々に内側へ寄せる。
- Yasuda_GameScene 検証コピーで入口から94秒録画。下側は約68～73秒で霧へ消え、81秒ごろから下を向き直す。Logs/ThreeDoors/FogTracking.mp4。
## 2026-12-09　額縁の接近に合わせた上下の霧の明かり

- 上下の霧は浮遊中の額縁のワールド位置からの距離で局所的に照らす。折り返し地点で消灯し、乗客に近づくにつれて霧と額縁のライトが徐々に強まる。
- Yasuda_GameScene の検証用コピーで65秒の乗車映像を確認。5～13秒で下側、52～60秒で上側に淡い暖色が現れ、霧から顔が見えてくる。Logs/ThreeDoors/PortraitGlow.mp4。
## 2026-12-09　ステルス巡回の発見から被弾まで

- 通常巡回は開眼後に左右を2往復し、目線が中央に戻った時点で点灯を判定。点灯時は0.45秒で目を赤くし、赤いまま0.5秒待ってから既存の揺れと一時汚れを1回発動する。
- 点灯した Yasuda_GameScene の検証コピーで乗車映像と巡回状態を記録。33秒台で見回し、35秒台で発見、36.5秒で攻撃。冒頭の見回しは攻撃せず退避。録画は Logs/ThreeDoors/Spotted.mp4。
## 2026-12-09　螺旋階段の上側の霧と乗車視点

- 上向きの通過では吹き抜けの上に重ねた霧に肖像画が隠れるまで追う。上から戻るときは霧の明かりと見上げ始めを巡回の同じ進行値に合わせた。
- Yasuda_GameScene の検証用コピーで乗車視点を65秒録画。37～40秒で肖像画が上の霧に消え、48～49秒で再び見上げ、53秒ごろから霧の中に顔が見える。録画は Logs/ThreeDoors/UpperFog.mp4。
## 2026-12-09　肖像画の画面外での折り返しと、入口の停車位置

- 通常巡回は目線から上12 m・下12 mまで移動して折り返す。カメラは通過時には顔を追い、離れると階段中央へ滑らかに戻る。入口の停車位置を30 cm手前の1.95 mに変更し、のぞき込みカメラの最大の乗り出しも20 cm短縮した。
- Yasuda_GameScene の乗車カメラで額縁を含むレンダラーの視錐台判定と録画を確認。上方へ消えて再び映るのは約38～55秒、下方は約66～80秒。冒頭の低い位置での見回しも確認。録画は Logs/ThreeDoors/PassReturn.mp4（1分40秒）。

## 2026-12-09　螺旋階段入口の平場から肖像画を見下ろす導入

- 現行シーンとバックアップの下降スプラインの最初の2ノットを平場上の直線に変更。入口から2.25 mの地点で停車してから乗車視点が下を向く。初回の肖像画は乗客の目線より4.2 m下を中心に浮遊して見回し、霧へ戻る。その後は階段を降り、本番の通過時には乗客の高さで灯りを判定する。
- 現行シーンのPlay Modeで直進区間の高さが一定、見回し中の停車、退避後の再発進、通常巡回での目線の高さへの接近を確認。乗車動画は Logs/ThreeDoors/LandingIntro.mp4（39秒、13〜16秒が見回し）。

## 2026-12-09　壁お化けの顔の反応を着弾に同期

- 火の着弾時に damage の0.167秒地点（顔をそむけ始めたコマ）から再生し、その場で初期ポーズを評価する。検証コピーの戦闘で着弾処理直後に頭部が13.34度回転し、その後も従来の後退と通常動作への復帰を確認。比較画像は Logs/ThreeDoors/WallFaceTurn.jpg。

## 2026-12-09　壁お化けの被弾、螺旋階段の索敵、寝室扉

- 支給パッケージの wall_ghost_damage.fbx を Data/WallRoom に取り込み、WatanabeKaito/Animator/WallGhostAC.controller（作業開始時に原本のローカル差分なし）を同フォルダの WallRoomGhost.controller に複製。専用部屋と分岐Prefabで使用。火が命中すると damage を先頭から再生し、従来の一段ノックバック・のけぞり・シェイクを並行して行う。Play Modeで2.97秒のクリップの全970カーブのパス、再生中の後退、通常動作への復帰を確認。
- 螺旋階段は入口を少し走って見下ろし、肖像画が上昇・開眼・見回し・下降した後に読み書き時間を設ける。続く上下2往復は乗客の高さに達した瞬間のランタンで分岐。消灯時はワゴンを止め、黄色い目で左右を2往復して一拍待ち、通過する。点灯時は乗客を見て目が赤くなり、額縁の威嚇・従来の被弾演出の後に通過する。Play Modeで上下の通過ごとに交互に明暗を切り替え、導入1回、通常の見回し2回、発見2回、2往復後のボス移行を確認。乗車カメラの比較は Logs/ThreeDoors/portrait-comparison.jpg。
- 現在の統合シーンは Yasuda_GameScene（旧 Yasuda_Swarm_GameScene）、旧シーンは Yasuda_GameScene_BackUp。改名前の統合シーン名は旧ゲート自動生成の対象外だった。ゲートPrefabを両シーンへ直接配置し、対象の寝室扉・ワゴン・廊下レールを参照。修正前の現行シーンでも無詠唱では停止。修正後は両方を寝室から走らせ、別種の魔法で開かず5秒以上停車し、照準から「開ける」を実射して廊下へ進むことを確認（Logs/ThreeDoors/revision-integrated.txt、revision-original.txt）。

## 2026-12-09　統合シーンの被弾に垂れる墨を接続

- 本人の了承を得て PlayerController.TakeDamage に DamageTaken 通知を追加。Yasuda_Swarm_GameScene の BattleManager に設定した BookDrippingInk が被弾ごとに乗車画面へ5秒間表示し、同じ一時汚れを接続中の本へ送信する。連続被弾は最後の着弾から演出を再生する。
- Unityの検証コピーで寝室2戦・廊下を時間切れまで走行。ミニお化けの投擲5回と群れの突進1回の被弾、乗車画面の墨8枚の表示と解除、ローカルの本クライアントで通知6回を確認（Logs/ThreeDoors/SwarmDamageCheck.txt）。実機タブレットでの表示は未確認。

## 2026-12-09　統合シーンの寝室・廊下のラフネス比較

- Yasuda_Swarm_GameScene の BedRoom・Hallway 配下の17レンダラーに Materials/SwarmBuilding の9材質を割り当てた。元のMetalness画像のRGBを保持し、アルファに255－Roughnessを格納。URP/LitのSmoothnessは1、参照元はMetallic Mapのアルファ。全9枚で元画像と画素単位で照合し、Yasuda_GameScene と VsSwarmGhostScene から専用材質への参照がないことを確認。
- Unityで保存・再読込後、同じ乗車フレームを左に修正前、右に修正後として収録。寝室先頭から廊下59 mまで、約2分9秒（1600×450、20 fps、音声なし）。Logs/ThreeDoors/SwarmRough.mp4、比較静止画 SwarmRough-comparison.jpg。

## 2026-12-09　Watanabe版の寝室・廊下を統合した別シーン

- Scenes/Yasuda_Swarm_GameScene.unity を追加。Yasuda_GameScene をベースに、VsSwarmGhostScene の寝室・廊下の配置、スプライン、敵の出現位置、見つかった際の反撃、ページ報酬と群れ戦を移した。開始は寝室の先頭、廊下の次はYasuda版の3ドア分岐。スポーン番号はYasuda側に合わせ、Watanabe版の寝室2体目を8、廊下の群れを7に割り当てた。
- Unity検証コピーで寝室のステルス戦2回、廊下の群れの発見・突進・戦闘終了、同じワゴンで Sp_Bunki 到達を確認（Logs/ThreeDoors/SwarmRoute.txt）。シャンデリア撃破ルートと分岐以降は今回の通し確認の対象外。
- 寝室・廊下の有効なレンダラーで使用しているマテリアルのうち、対応する Roughness PNG を特定した9材質を確認。いずれもSmoothnessに利用するテクスチャのアルファが全面255で、デザイナー画像の値を反映していない。床0.842、天井0.14、壁0.5、窓0などの設定値で一様。材質の変更はしていない。対応表は Logs/ThreeDoors/Swarm-roughness.tsv。

## 2026-12-09　階段のステルスボスの登場と開眼

- Yasuda_GameScene の Floating Portrait を額縁ごと1.18倍にした。肖像画の前の暖色の点光源が上昇時に強まり、下の霧へ戻ると弱まる。乗客のランタンとボスの発見判定は従来どおり。
- Yasuda専用のOjisanモデルに EyesClosed を追加。上昇時、乗客の目線より2.8 m下から0.9 m下までの間に金色の両目が細い線から開き、その後の見回しは既存の左右のブレンドシェイプで動く。
- 検証コピーの乗車視点で登場から退避まで27秒を録画。閉眼ウェイトは13秒で100、15秒で43、17秒で0。照らされた顔が霧から上がり、退避で霧に戻る様子を確認（Logs/ThreeDoors/BossRise.mp4）。

## 2026-12-09　分岐選択時の部屋のはみ出し

- Yasuda_GameScene の3つの行き先をレールごと0.90 m奥に配置し、中央の敷居は奥端と傾斜を保って手前側を0.77 m短縮。固定扉と照準の位置、着弾で行き先を有効にするタイミングは維持。
- 乗車視点で扉を閉じたまま各行き先を有効にし、手前に見えるメッシュを色分けして修正前後を比較。3経路ともはみ出しが消えた（Logs/ThreeDoors/Door-overlap-comparison.jpg）。Unity Editor上の BookScene から各ドアへの着弾、開扉、ワゴンでの進入まで録画（Logs/ThreeDoors/ThresholdRide-1.mp4 ～ ThresholdRide-3.mp4）。

## 2026-12-09　本の着弾による3ドア選択・分岐の壁の継ぎ目

- 3つの既存の的はコライダーと着弾イベントだけで、本の照準候補に入っていなかった。専用の BranchDoorTarget を配置し、分岐の選択中だけ照準を有効化。魔法弾の着弾で対応する行先を選び、弾の着弾演出を再生する。Yasuda_GameScene を直接再生した場合も、サーバーの待受開始時に本のセッションを開始する。
- 分岐の固定正面壁と天井・左右の壁の間にあった隙間を Branch_room_5 の固定壁材で覆った。分岐手前と左に曲がる途中の同区間の比較は Logs/ThreeDoors/Branch-wall-comparison.jpg。
- Unity Editorの検証コピーで本編と BookScene をローカル通信させ、指揮者戦から3回走行。本の「開ける」ページにポインター入力を再生し、ルーン描画・ドラッグ・リリースから PLAYER1 の発射と Target1～3 への着弾、各行先への進入を確認。録画は Logs/ThreeDoors/BookRide-1.mp4 ～ BookRide-3.mp4（960×540、24 fps、音声なし）。数字キーやドア選択関数の直接呼び出しは使っていない。Android実機のタッチとWi-Fiは未検証。

## 2026-12-09　指揮者戦から3つの分岐への通し確認

- Yasuda_GameScene の検証コピーを廊下63.8 mから通常速度で3回再生し、上下の引き出しに「閉める」を撃ち、群れにボールを当てた。3回ともゲームの MAESTRO 撃破記録を確認。再発進後は乗車カメラが前を向き、分岐で停車。選択した扉が開き、同じワゴンでそれぞれ小部屋・壁の廊下・踊り場のレールへ進んだ。
- 乗車動画は Logs/ThreeDoors/Concert-1.mp4 ～ Concert-3.mp4（960×540、24 fps、音声なし）。照準と発射はEditorから通常のプレイヤー入力処理へ渡し、分岐選択はPCの数字キーと共通の SetRoute を呼んだ。タブレット通信は検証対象外。

## 2026-12-09　3つの扉からワゴンで直接入る分岐

- Yasuda_GameScene の的とPCの数字1～3を WallRoomBranch.SetRoute に接続。選択と同時に行先の部屋とスプラインを配置し、扉が80度以上開いて停車を確認してから同じワゴンを再発進させる。入口での再配置トリガーを外した。直接Play時の開始を第1の扉の先から選択手前の Sp_Bunki に変更。
- 第1はカギの小部屋、第2は壁オバケの廊下、第3は踊り場へ進む。中央は廊下の開口・敷居と最初のレールを扉に正対させた。分岐入口の黒い霧を解除。第3は Assets/map/bunki/odoriba.fbx の main メッシュ（作業時の原本に未コミット差分なし）を元に Data/LandingEntrance.asset を作成。扉に合わせて入口を切り、元の壁材・床材で外が見える開口を塞いだ。元FBXの参照は他シーンで維持。
- 検証コピーのUnity Play Modeで各的の HitReceiverController.OnHit から選択し、分岐手前から各部屋の走行レールに乗り入れるところまで録画。映像は Logs/ThreeDoors/Door-1.mp4、Door-2.mp4、Door-3.mp4（各19秒、960×540、24 fps）。今回の確認範囲は分岐の乗車視点。タブレットからの射撃、指揮者戦からの通しプレイは今回未実施。

## 2026-12-09　乗車視点でのOjisanの見回し

- ステルスボス専用モデルの瞳を肖像画の手前に移し、暗所でも読める琥珀色の材質を割り当てた。瞳の幅と左右の移動量を増やし、2.4秒の見回し中は左右の端で視線を少し留める。
- Yasuda_GameSceneの検証コピーを階段から再生。乗車カメラで左右の端を向いた別フレームを比較し、額縁内で両目の位置が変わることを確認。記録は Logs/OjisanEyes/Stealth-boss-eyes.mp4（1280×720、30 fps、242フレーム）。

## 2026-12-09　階段のステルスボスをOjisanに差し替え

- Yasuda_GameScene の Floating Portrait に、Assets/Arai/Model/ojisan.fbx（原本の最終変更 02078a6a）を複製した Assets/YasudaHaruto/Data/StealthOjisan.fbx を配置。顔の材質は原本の ojisanTex を参照する。額縁は幅2.29 m、高さ3.12 m。
- 複製モデルのインポート時に瞳の頂点だけを左右にずらすブレンドシェイプを追加し、既存の見回しに連動させた。検証コピーの乗車カメラで肖像画の正面を確認し、左右ともウェイト100に達した。確認画像は Logs/OjisanRide/Ojisan.jpg。

## 2026-12-08　第2分岐から壁の出口までの乗車映像確認

- Yasuda_GameScene の検証コピーで StageSpline を Sp_Bunki 開始、設定速度1、Time.timeScale 1のまま画面ありPlay Modeを実行。分岐で通常の SetRoute(1) を呼び、壁の CenterCollider が選択された状態で PlayerController.FireBullet から「火をつける」を発射。撃退後もワゴンは同じインスタンスで壁レール61.8 mまで走行し、出口扉を通過した。
- 入口に視覚上の問題あり。中央の扉が閉じたままカメラが扉面を通過し、約10秒で正面が廊下の壁に切り替わって見える。約12秒の壁レールへの接続時は視点が連続。Bunki.SetRoute の Door リストを非表示にする行はコメントアウトされている。入口扉の見せ方は未修正。
- 撃退後の再発進時は約1秒でFOV 33度から60度へ連続的に戻り、急な視点切り替えは見られなかった。確認映像・フレーム・イベント記録は Logs/WallRideView。操作は検証用のPC入力で、タブレットのルーン描画は対象外。

## 2026-12-08　指揮者戦後の第2分岐に壁オバケを接続

- Yasuda_GameScene の第1はカギの小部屋用、第2は WallBranchRoom、第3は踊り場。既存の Bunki 選択を読み取り、第2選択時だけ壁の部屋を有効化する。専用シーンの通信・ワゴンは複製せず、本編の CartController と CameraManager を参照する。
- 第2の SwitchPoint から Wagon route の始点に位置・水平接線を合わせた。第1用の物理判定に触れて Sp_Room に戻る現象を再現し、重なる部屋・レールの切替判定と元位置に戻すギミックを第2の間だけ無効化。壁モデルに残っていた旧視点切替用Colliderも本編用Prefabで無効化した。
- 同シーンの検証コピーを分岐開始にして Play Mode で確認。第1・第3を選択した時は壁の部屋が非アクティブ。第2では壁のレール15.4 mで停車し、時間切れの攻撃後と、壁を捕捉してPlayerControllerから火を撃って撃退した場合の両方で再発進した。ワゴンのインスタンスを維持し、扉の開きと扉面を約3.9 m越えた位置までを計測。第1・第3の全行程、実機の本、乗車映像の目視は今回の検証外。出口後の接続先は未指定。
- 組み込み配置と編集先は WallGhostRoomGuide.txt の「Yasuda_GameScene の分岐」を参照。

## 2026-12-08　壁オバケ廊下の継ぎ目と旧背板

- 入口1角・出口2角の計6接続に、床・天井・左右の壁の外側を覆う共用メッシュ HallJoint を配置。移動する壁の子だった旧背板 Wall slab とそのColliderを削除した。
- 検証用Unityで同じカーブ・直線を組み、開口2方向×直線の正逆2方向を各12視点で描画した。裏張り後は検査画像に外側の背景色が映った画素が0。専用シーンの配置6か所と参照を確認。乗車視点での通し再生は未確認。

## 2026-12-08　退避した壁の側面を出口の壁面に合わせる

- 待機ポーズのモデル外縁と出口カーブのメッシュを検証用Unityで計測。Star - retreat destination を Z=33.00 から33.95へ移し、退避時のロウの外縁（主にZ=33.70〜33.85）を出口の壁面（主にZ=33.8付近）に合わせた。乗車視点での通し再生は未確認。

## 2026-12-08　壁オバケの姿を保った退避とロウ色の汚れ

- 撃退・被弾後ともにモデルを引っ込める処理とアニメーション停止を外した。壁戦の汚れには、乗車画面と登録済みの本に共通の Wax Color（初期色 #FAE2B3）を渡す。通常の汚れ通知は従来の形式を維持。
- ゲームスクリプトをコンパイルし、検証用Unityで通常色→ロウ色→通常色の描画を確認。専用シーンでの通し再生と実機通信は未確認。

## 2026-12-08　壁の初動から地響きを開始

- 壁と対面した瞬間は戦闘カメラの常時振動を止め、予告後の最初の前進と同じフレームで開始する。ワゴン再発進時には戦闘カメラの地響きを止める。乗車視点での再生は未確認。

## 2026-12-08　壁オバケ戦の常時振動に対する車体表示の補正

- 専用BattleCameraのNoise段階で生じた位置・回転差を、描画用wagonに反映して乗車視点上の相対位置を保つ。足踏み・被弾はFinalize段階なので補正の対象外。走行用親Transformは操作しない。Unityの参照でコンパイルし、シーン参照と座標変換を検証。乗車視点での体感は未確認。

## 2026-12-08　壁オバケ戦の天井の土煙を常時放出に変更

- 対面開始からワゴン再発進まで、天井の土煙を毎秒3粒ずつ放出する。再発進時は放出を止め、浮いている煙は寿命で消える。放出量は WallGhostPresentation の Ceiling Dust Per Second で調整する。乗車視点での再生は未確認。

## 2026-12-08　壁オバケの踏み込みで天井から降る土煙

- 前進先への到着時に、四辺の土煙・カメラシェイクと同じタイミングでワゴン前方の天井から土煙を落とす。壁オバケの既存の土煙素材を使用し、天井付近から約0.55秒放出する。乗車視点での再生は未確認。

## 2026-12-08　壁オバケ戦の常時揺れと前進時の強調

- 壁オバケ専用シーンのBattleCameraで既存のPerlinノイズを有効化（Amplitude Gain 0.1、Frequency Gain 0.8）。前進先への到着時には、以前の強度0.45の揺れを0.24秒重ねる。乗車視点での体感は未確認。

## 2026-12-08　壁の前進シェイクを3倍に調整

- 前進先に着いた瞬間のシェイク強度を0.45から1.35に変更。持続時間は0.24秒。乗車視点での体感は未確認。

## 2026-12-08　壁の後退シェイクを2倍に調整

- Yasuda_WallGhostRoom の Retreat Shake を従来の既定値0.65から1.3に設定。距離減衰後の強度も各距離で従来の2倍になる。乗車視点での体感は未確認。

## 2026-12-08　前進先への到着に土煙とシェイクを同期

- 壁の位置を更新した直後、移動時間を初めて越えたフレームで四辺の土煙とシェイクを発生させる。1.65秒の踏み込み終了時に重ねて出さない。専用シーンの時間設定で一定・不均一なフレーム間隔による境界判定を確認。乗車視点での再生は未確認。

## 2026-12-08　壁の前進速度を復元

- 1回の前進を以前の約0.27秒（0.8秒の1/3）に戻した。移動時間とモーション時間を分け、前進モーションは1.65秒、0.55倍のまま。前進間隔は3秒。シーン設定を確認、乗車視点は未確認。

## 2026-12-08　壁の四辺の煙と後退中の距離減衰シェイク

- 下辺の既存の煙量は維持し、残り3辺は各8粒の細長い発生範囲に変更。後退中はCameraManagerの既存シェイクを継続的に呼び、元の壁オバケと同じ減衰カーブで乗車カメラとの距離に応じて弱める。実装・Prefab設定を確認。乗車画面での強さは未確認。

## 2026-12-08　壁オバケの後退速度と土煙

- 火の着弾時・攻撃後の後退を1段0.8秒から1.1秒に調整。後退開始と、その後約1段移動するごとに下中央と四隅に土煙を発生させる。実装と専用シーンの設定を確認。乗車視点での再生は未確認。

## 2026-12-08　壁オバケの振り下ろし・後退前の間・足踏み

- Unityで攻撃クリップを30 fpsでサンプリングし、右手の先が床の高さを通る84フレーム（2.8秒）に汚れと揺れを合わせた。検証用Animatorで前進から攻撃に遷移し、60 Hzで着地点を2.817秒、攻撃終了を6.383秒に検出。終了後0.7秒待って後退を開始する。
- 前進1回を1.65秒、前進モーションを0.55倍にし、着地時に下中央と四隅に土煙を発生させる。専用シーンの乗車画面と本を接続した通し再生は未確認。

## 2026-12-08　壁オバケの画角を前進3回ごとに調整

- 対面時のドリー後、照準表示から数えて3回前進するたびに壁の位置に合わせて1.5秒で画角を補間する。WallRoomRide の Advances Per Zoom は2回・3回から選択可能。押し戻しは次回の画角に反映する。乗車視点での再生は未確認。

## 2026-12-08　壁オバケの出口に直線区画を追加・戦闘中の画角固定

- 右折、直線1部屋、左折、直線1部屋、階段の両開き扉の順に配置。更新した8点のスプラインからUnityで表示用レール（61.88 m）を再生成した。
- 対面時のドリーだけを残し、前進・押し戻し時の画角変更を削除。通常速度の乗車視点での通し再生は未確認。

## 2026-12-08　壁オバケの連続カーブ・階段扉・前進間隔

- 専用シーンの出口を奥へ廊下1区画分寄せ、curve_lastを右折・左折の順に連結した。左折直後にrasenkaidan.fbxのdoor15の左右扉を配置。接近で進行方向へ両開きになる。Unityで走行スプライン7点から約56.68 mのレールを再生成した。速度3 m/sでの経路計算では開き始めからワゴン中心が扉を通るまで約1.31秒（全開まで1秒）。乗車視点での通し再生は未確認。
- 前進距離を従来の1/3（約1.31 m）、照準表示後の前進間隔を3秒に変更した。火の押し戻しは従来の1段分。無発射時は12回目（約36秒）で攻撃位置への移動を開始する。

## 2026-12-08　壁オバケと背板の位置合わせ

- Yasuda_WallGhostRoom の wall_ghost_mdl (1) にあった横ずれを取り、モデルの縦中心を背板の高さ2.55 mに合わせた。横・縦を1.06倍にして縁に余白を持たせた。FBXの頂点範囲とシーンのTransformで位置を確認。乗車画面でのアニメーション中の見え方は未確認。

## 2026-12-08　壁オバケ専用シーンの入口と戦闘カメラ

- 入口をnagarouka.fbxのcurve_lastに差し替えた。検証用UnityでメッシュID・寸法・壁面の向きを確認し、開口を入口直線と戦闘廊下に合わせた。出口は横扉と壁の後退路が交差する三差路。
- 専用BattleCameraに既存CameraDollyZoomとワゴン上の基準点を割り当て、対面時は60度から33度へ0.85秒で寄る。3～6段目は接近に応じて元の画角に戻す。シーン参照と設定を確認。変更後の乗車画面での見え方は未確認。

## 2026-12-08　壁オバケの衝撃・着弾後の弾・出口扉寸法

- 壁のけぞり時に弱い0.18秒の揺れ、ワゴンには汚れの発生と同時に強めの0.4秒の揺れを追加。CenterColliderへの着弾を弾本体のHitProcessに返し、ルーン表示・軌跡の終了・弾の破棄を行う。
- 横扉を幅5.08 m、高さ5.01 mにして蝶番を開口の端へ移動。開き切る角度は外側90度。通常速度のPlay Modeで、火の弾が押し戻し直後に消え、各衝撃で戦闘カメラの回転オフセットが発生し、攻撃後に同じワゴンが扉を通過することを確認した。

## 2026-12-08　壁オバケの停車姿勢・視点復帰・出口扉

- 専用シーンで入口カーブ後の直線に停止地点を移し、壁の攻撃位置も調整。復帰ブレンド前に戦闘カメラの向きをリセットしていた処理を外した。出口扉はワゴンの接近で外開きにする。
- 通常速度のPlay Modeで火を2発発射。停車時の廊下との角度差0度、再発進時は扉0度、カメラのブレンド有効、蝶番まで4.97 mで開き始め、外側95度で通過した。レティクルの発射時フェードと最終着弾時の解除は相談の結果保留。

## 2026-12-08　壁オバケの専用シーン

- Yasuda_WallGhostRoom を追加。元の CrushingWallEnemyScene のワゴン・照準・魔法を流用し、straight1 をつないだ廊下に停止・対峙・退場を実装。専用シーンの入口から直接 Play できる。操作方法、モーションの仮実装、後日の本編への移設は WallGhostRoomGuide.txt に記載。本編の接続先は後日指定。
- 通常速度のPlay Modeで、Player 1のローカル通信から火2発を撃って成功する経路と、照準開始から10・20・30・40秒で接近し、攻撃を受ける経路を確認。時間切れ時は乗車画面に一時汚れを表示し、Player 1のクライアントとPlayer 2相当の通信接続で各1回・5秒の通知を受信。どちらも同じワゴンで扉の先の走行距離44 mまで到達。記録は Logs/WallRoom/network-result.txt。

## 2026-12-08　汚れのフェード中の下移動とルーン上のページめくり

- 一時汚れは全体の下移動をフェード終了まで継続。移動量は各素材高の7％。Unityの5秒間の描画は Logs/InkSlide/slide.webp。
- ルーンの初回タッチの受付半径は正規化座標で最大0.04。両端の外で始まるドラッグを既存のページ操作に渡す。独立Unityで13素材の端点48件を受理し、端点付近を除く参照線上の2004点では入力待機のままになることを確認。タブレットでの操作感は未確認。

## 2026-12-08　インクの垂れと下移動を同期

- 下端の伸びと飛沫全体の下移動に同じ補間を使う。5秒設定では0.4〜3.4秒にかけて同時に進み、移動量は各素材の高さの7％。Unity描画で着弾・フェード時の画像が前版と一致し、途中の動きが変わったことを確認した。プレビューは Logs/InkCreep/creep.webp。

## 2026-12-08　被弾インクの落下を弱める

- 下端が伸びたあと、飛沫全体が元の高さの7％だけ下がる。5秒設定では最後の1.6秒間は位置と形を固定してフェードする。本・ゲーム画面共通のシェーダーを変更。
- 独立したUnityで8枚の素材を描画し、終盤は濃さが連続して減り、最後に消えることを確認。プレビューは Logs/InkSettle/settle.webp。

## 2026-12-08　本と乗車画面のインクの着弾

- 一時汚れの飛沫が各画像の中心から広がり、約0.14秒で横115％・縦108％に達してから約0.32秒で元のサイズに落ち着く。以降は従来の粘りのある垂れ方へ続く。
- Unityの独立したUI描画で着弾を20ミリ秒刻みで確認し、被覆面積が一度ピークを越えて元の大きさに戻ること、5秒後に消えることを検証。プレビューは Logs/InkImpact/impact.webp。

## 2026-12-08　本と乗車画面の一時汚れに既存の色付き素材を適用

- BookDrippingInk は通常の汚れと同じ Rub.asset の8枚と配置を使用。付着時は元絵をそのまま表示し、DrippingInk.shader で下端を不均一に引き伸ばし、後半で全体を下へ流す。両画面とデバッグプレビューで同じ表示処理を使用する。
- 独立したUnityのUI描画で5秒分を21段階で確認。最初は元の色付き飛沫、途中は模様ごと垂れ、最後は完全に消える。プレビューは Logs/InkMotion/ink-motion.webp。実機通信での再確認は未実施。

## 2026-12-08　修正後の入口を通常速度の乗車カメラで確認

- 保存版とシーン・入口メッシュが一致するコピーを画面ありPlay Modeで再生。第3分岐からPC側で「開ける」を発射し、同じワゴンで本線を5 m以上進んだ。発射後23.38秒間の乗車画像300枚を記録した。
- 全開の口を正面に捉えた frame176 で、左右ともレールの側面が下顎の縁までカーブしており、以前のように正面を向いた四角い端面は見えない。さらに接近するとワゴン前縁が下顎を隠す。原寸画像は Logs/EntranceRide/Recheck/results/frame176.jpg。

## 2026-12-08　開いた口の下から左右のレールを立ち上げる

- 前回の乗車画像では入口の四角い端面を判別できず、ユーザーの近接画像で見えていることが分かった。入口専用の Mouth Approach Curve の先端を下へ延ばし、下顎に近いところで急に立ち上がり、奥に向かって水平に戻る形に変更した。口の手前に横板の縁が浮いて見えないよう、曲がり始めの枕木を2本取り除いた。
- 保存版の検証コピーで開閉アニメを31段階に分けて左右の端面8頂点が顎内に収まることと、奥の接続高が一致することを確認。全開の口を正面下から近接描画して形状を確認した。今回の修正後は乗車による通し再生は未実施。

## 2026-12-08　コースター入口を乗車視点で試走

- 保存済みの Yasuda_GameScene のコピーを画面ありの Play Mode（通常速度）で起動。第3分岐を選び、入口で停止してから PC 側の発射処理で MouthTarget に「開ける」を撃った。同じワゴンでコースター本線を5 m以上進むところまで確認した。
- 発射から約23秒間の乗車カメラを67枚記録。開口中に左右のレール端が下顎の手前へ突き出す様子は見られず、通過後は奥のレールに続いて見える。顎の真下ではワゴンの前縁が接合部を隠す。

## 2026-12-08　コースター入口のレール端を下顎の内側に配置

- Yasuda_GameScene の Mouth Approach Rail に入口専用メッシュ Mouth Approach Curve を割り当てた。Sp_Odoriba_Jet の下顎の厚みに合わせて左右の端面を配置し、本線より0.82 m低い位置から曲線で上げ、奥の区間は水平につないだ。
- 独立Unityで保存済みシーンと実際の開口アニメーションを読み込み、閉口から全開まで31段階で両端面の計8頂点が下顎の内側にあること、本線への接続高が一致することを確認した。今回の確認はメッシュ形状によるもので、乗車視点での試走は未実施。

## 2026-12-08　コースター入口のレール端、出口の口と乗車ワゴン

- Yasuda_GameScene の Mouth Approach Rail を奥側のレール上面を支点に12度傾けた。入口側の上端は本線より0.645 m低く、奥側は従来の高さ・接続位置。走行スプラインの編集は不要。
- Spider Room Exit の口の上に天井と重なる横板を配置。閉じた上顎から天井までの範囲を幅3 mで検査し、横板の下端はレール基準で2.12 m。
- 終点手前で車体を最大4 m後ろに引く処理を削除し、乗車カメラと同じ補間で車体の位置・縮尺を通常走行時に戻す。Yasuda_GameScene の独立コピーをPlay Modeで落下手前から試走し、出口を抜けた後までの乗車カメラ画像を確認。抜粋は Logs/ExitLipCheck/exit-ride.jpg。入口はメッシュの計測で確認した。

## 2026-12-08　栞の上端の線と目印の縦横比

- 台紙 Icon_Z の上端中央は元PNGでは透明。Unityの繰り返し設定で下端の色が混ざっていたため、端で固定して非圧縮に変更。Unityの同じ描画条件で上端中央のアルファ値が96から0になったことを確認した。
- 線で描くルーンは正方形、お化けの図は実際に切り出す範囲の縦横比で配置する。目印の上にV字の切り欠き分の余白を確保。Unityで再コンパイル済み。タブレット実機での表示は未確認。

## 2026-12-08　Editorのコンパイルエラー CS2001 を解消

- 削除済みの一時検証ファイル DecemberSceneProbe.cs がUnityのコンパイル対象に残っていた。起動中のEditorでアセットを再読み込みし、対象一覧から消えたこと、Editor用アセンブリのビルドと再読み込みが成功したことを確認した。

## 2026-12-08　コースター出口、額縁の巡回、被弾表示、本の栞

- Spider Room Exit の口を部屋側の出口から約0.12 m内側に移し、向きを180度反転。口までの残距離の符号も反転した。着地メッシュの端（ローカルZ=4.4）から出口（Z=0）まで左右のレールを中心から0.98 mにそろえた。
- Yasuda_GameScene の階段モデルにある踏み面と外壁のスロットに、rasen フォルダーの kaidan.mat と wall.mat を指定。追加の一周と継ぎ目も center の材質を継承する。額縁の補助光は強度3.4、範囲7.5 m。
- 額縁は乗客の目線に到着してから点灯を判定し、見回し中も目線の高さを追う。導入時は威嚇のみ。退避は0.4秒で2.8 m/sまで加速する。独立Unityで実際の設定を読み、高低差0 mでの威嚇・巡回時の発見と、出口のレール両側の接続を確認。
- 発見時の汚れを乗車画面にも表示する。Tools/YasudaHaruto/Obstacle Debug Window の「Gameビューで5秒間プレビュー」からPlay Mode中に試せる。本を開いた状態なら紙面に表示する。
- ページ栞は根元の差し込み量を保ち、上へ伸ばした部分にアイコンを収める。大全・呪文の切り替え栞は最初の見開きに付き、紙をめくった量に応じて根元とそのタップ領域が隠れる。ゲーム用・Editor用アセンブリのコンパイルを確認。今回、実際の乗車視点での通し再生とタブレットでの表示確認は未実施。

## 2026-12-07　ステルスボスの接近音量

- 額縁の接近音の再生ゲインを1.0から0.25へ変更。SpiralPortraitのInspectorにあるApproach Volumeで調整できる。

## 2026-12-07　本の被弾時の汚れを元の外観に戻した

- 直前の見た目変更を修正。以前の被弾用シェーダーの4か所の配置、大きさ、輪郭、色、不透明度で表示し、時間に応じて縁を揺らし、にじませながら下へ流す。
- 検証用Unityで6時点を描画。濃い画素の平均高さは序盤の228 pxから終盤に36 pxまで下がり、終了時には0画素。本番シーンでの被弾と実機表示は今回未確認。

## 2026-12-07　本に付くダメージ汚れのにじみと落下

- 両方の本が一時汚れに使う DrippingInk.shader を更新。着墨直後は中央付近に濃い墨が留まり、縁がゆっくり変形してにじむ。下端から筋が伸び、後半に塊が滑り落ちる。演出の進み具合は既存の汚れの表示時間に連動する。
- Unity 6000.3.23f1 の検証用プロジェクトで同じシェーダーを6時点で描画し、序盤の滞留、中盤以降の下方移動、終了時の透明化を確認した。今回は本番シーンでの被弾とタブレット実機での見え方は未確認。

## 2026-12-07　階段走行時の消灯・再点灯と壁の継ぎ目を録画

- Yasuda_GameSceneの検証コピーを実走し、走行距離約99～127 mを乗車視点で録画した。映像の2.0秒・8.0秒に消灯、4.6秒・10.0秒に点灯の呪文を受信処理へ入力し、光量の変化とワゴンの停止・再発進を確認。12.97秒にカメラが最初の補修帯の中央と同じ高さを通過した。
- 同じカメラから1秒間隔で補修帯のすぐ外の目印を別描画し、帯を隠すと最大48,308画素、帯を戻すと全サンプルで0画素だった。録画は Logs/StairRideFilm/Stair-ride.mp4（16.17秒、1280×720、30 fps、音声なし）。実機からの通信はこの録画では検証していない。

## 2026-12-07　ランタンの明暗、栞の連続めくり、捕獲ルーンの点

- 階段の点灯・消灯は光量と画面の暗さを0.65秒で補間し、途中で逆の呪文を受けたら現在の明るさから戻す。ボスの反応とワゴンの発停には、呪文を受けた時点の点灯指示を使う。
- 栞の連続めくりは最初の見開きを従来の速さで送り、以降は一枚ごとに加速する。捕獲ルーンは静止タップの1点を描画・保持し、完成時の筆跡にも含める。
- Unity Play Modeで光量の中間値・反転・消灯と再点灯、TakeRuneの点を押した瞬間と離した後の描画、残りの画を描いての完成を確認。BookSceneで13番の栞へ移動し、1番へ戻る全見開きの確定を記録した。記録は Logs/BookLampCheck/checks.txt。タブレット実機での操作感は未確認。

## 2026-12-07　らせん階段のループ外壁

- Yasuda_GameScene の中央階段は一周の落差が8.195266 m、外壁の高さが7.668199 mで、区画を複製するたびに0.527067 mの隙間が開いていた。追加区画の壁の上端に、元の八面の頂点・法線と壁材を使った16三角形の帯を配置。高さは実際の落差と壁の差から求める。
- 独立したUnityプロジェクトで同じ階段モデルを2区画延長し、各継ぎ目から水平72方向を描画。中央に背景が映ったのは修正前136/144、修正後0/144。Assembly-CSharpのコンパイル成功。Yasuda_GameScene全体の乗車試走は未実施。

## 2026-12-07　階段入口の視線と額縁の浮遊

- 乗車カメラは入口で約1.4秒間目線を保ち、その後約3.4秒かけて吹き抜けを見下ろす。霧から上がる額縁の中心が画面下端を越えたら、約3秒かけて上下の軌道を追う。視線は浮遊の細かな上下動を追わない。
- 額縁の浮遊は静止時に最大±0.28 m、移動時に最大±0.42 m、周期1.85秒に調整。
- Yasuda_GameSceneの乗車カメラをPlay Modeで録画。映像の約17秒で見回し、約19秒で揺れ、約21秒で退避を開始し、約31秒で額縁が霧に隠れる。記録は Logs/StairFilmOutput/Staircase-entrance.mp4（24 fps、839フレーム）。

## 2026-12-07　吹き抜けの霧による遮蔽と入口の正面視点

- 額縁の透明化、巡回中の描画停止、補助光の減光を廃止。乗客の目線から2.5～9 m下の吹き抜けに深いほど濃くなる霧を配置し、奥の階段と額縁を一緒に覆う。入口は水平視線で始まり、最初の3秒で上昇速度を0から0.75 m/sまで上げる。
- Yasuda_GameSceneの独立Play Modeで、開始2秒時の視線が水平、乗客との高低差約5 mで下向き8.6度。退避時の同一フレームで霧だけを切り替えて遮蔽を確認し、下方待機まで5つのRendererが元の不透明材質で描画を継続することを確認した。比較画像は Logs/ShaftFog/Final/4.jpg と 4-without-fog.jpg。

## 2026-12-07　額縁が階段下の霧へ消える退避演出

- 退避時の高低差2.45～7 mで、既存の霧の濃さに合わせて額縁・顔・目の反射の不透明度と補助光を下げ、透明になった後に描画停止。半透明の間は額縁、顔、反射の順で描画し、通常表示では元の材質を使用する。
- Yasuda_GameSceneの検証コピーをUnity Play Modeで再生。入口・通常巡回ともに約4秒で不透明度95%から0%、補助光2.18前後から0まで低下し、全5レンダラーは透明になるまで表示された。乗車画面の経過は Logs/StealthFade/Final/retreat.jpg。

## 2026-12-07　乗車画面で登退場・索敵・暴れを再検証

- 点灯に反応した位置に留まり、目を2往復（2.4秒）させてから一度だけ揺らし、暴れの終了後に下へ退避する。額縁をランダムに40～75度旋回させる処理を削除。入口の上下速度は1 m/s、移動中の浮遊は最大±1.2 m。入口の間だけ乗車カメラを吹き抜け側へ寄せ、手前の縁に隠れていた下方を映す。
- Yasuda_GameSceneの独立コピーをUnity Play Modeで再生。入口の登場・退場で画面上の額縁の上下方向が8回・6回反転。通常の点灯反応と同高度で点けた発見は、各々目の左右±28度を確認した後に揺れ1回。消灯したままの1巡は揺れなし。点灯・消灯は検証側から切り替えた。乗車画面と時系列は Logs/StairReview/Final。

## 2026-12-07　額縁の登退場の浮遊・階段外の画面復帰

- 移動中の浮遊振幅を滑らかに最大±0.9 mへ増やし、導入の移動を毎秒1.4 mに調整。点灯時の反応・同高度の見回りでは従来の振幅に戻す。Editor用コンパイルと巡回5条件の単独テスト成功。
- Yasuda_GameSceneの保存時の霧はオフ、現在の開始スプラインは階段。階段中は点灯しても黒い距離霧があり、消灯時はさらに37%の暗幕がかかる。途中のスプライン変更・Encounterの無効化でも階段カメラ、霧、暗幕、縁効果、ランタン、額縁を解除し、再入場時に再開。報告された場面の画面再現・変更後の見た目は未確認。

## 2026-12-07　階段を下る乗車視点と経路の高さ

- Yasuda_GameScene の下降スプラインをローカルY方向に0.20 m下げた。乗車カメラの水平方向は走行・停車・揺れの間も吹き抜けの固定中心を向き、接近に応じた上下の視線移動を残す。元の経路97ノットから中心への水平距離は5.88～7.20 m。Editor用コンパイル成功。段とワゴンの見た目の隙間はPlay Modeで未確認。

## 2026-12-07　額縁の下方からの登場と点灯時の見回り

- 入口と通常巡回は階段下方から接近し、下方へ退避する。通常は消灯中だけ同高度で索敵。近くの光に反応するとその場のワールド高度で目を左右に2往復させ、建物を一度だけ揺らして退避。同高度で見回っている最中の点灯は発見扱い。入口の点灯時の威嚇は本を汚さない。
- Unity Editor用コンパイル成功。巡回コードの単独検証で常時点灯、消灯、同高度で点灯、退避時に初点灯、反応中の明滅を各2巡回し、反応回数・視線の左右動・乗客移動中の反応高度・下方退避を確認。シーンでの天井や階段との映り方は未確認。

## 2026-12-07　らせん階段で近くの灯りに反応する暴れ

- 通常巡回中、額縁が見えている状態で乗客との高低差4 m以内に灯りがあれば、その巡回で一度だけ額縁が左右どちらかへ身を振り、既存の乗車カメラの揺れと砂埃を出す。入口の威嚇と同高度の索敵は従来どおり。本の汚れは実際の発見時のみ。距離は SpiralPortraitPatrol の Rampage Range で調整できる。
- Unity Editor 用コードのコンパイル成功。巡回コードを単独で進め、常時点灯・暴れ直後の消灯・常時消灯・退避中の近距離再点灯・遠距離のみの点灯で、導入・暴れ・発見の回数を検証。シーン上の見え方は未確認。

- 2026-12-06　Yasuda_GameScene の踊り場43.5 mから通常速度で検証。木の両開き扉の前で本の「開ける」(ID 4) が届いたが照準対象がなく命中せず、レール終端で階段へ遷移。呪文を一度も撃たない別走行でも7.07秒後に同じ遷移を確認。現状はこの扉の命中を階段開始条件にしていない。
- 同じトロッコの階段入口では額縁の全レンダラーが非表示になってから0.34秒後に発進。PC上で接続した本のルーンと発射入力で消灯・点灯を4往復し、発見0回・汚れ0回で150 mに到達、後半ボスの Select 開始を確認。再点灯後の乗車画面には手前の段差が映る。壁が広く映り奥は見通せない区間もある。記録は Logs/LandingFullRide と、無入力の比較走行 Logs/LandingDoorControl。

- らせん階段の霧は、乗車カメラから手前5 mを透明にして奥を線形に暗くする方式へ変更。霧の終端は通常21 m、退避時の目標14 m、変化速度は毎秒1.5 m。走行時は進行方向の少し下を向き、接近時は額縁の巡回高度を追うことで浮遊の上下動が画面に残る。Yasuda_GameScene／BookScene を通常速度でPCローカル接続し、本にルーンを描いて消灯・点灯の受信と停車・再発進を確認。乗車画面で手前の段差と接近中の上下動を確認。記録は Logs/FogRideBook の ride.png・approach.webp・run.txt。

- らせん階段の点灯走行時に黒い霧が最大のまま残っていたため、退避中の額縁が見えている間だけ濃くし、通常走行では密度0.055へ戻す。Yasuda_GameScene の Stealth Lantern は強さ20・範囲20 m。額縁の浮遊は上下各0.5 m／周期2.4秒で SpiralPortrait の Inspector から調整可能。通常速度の Play Mode で発進後の点灯・速度2.4 m/s・霧0.055、接近中の浮遊変位±0.50 mを測定。走行画面は Logs/StairLampSample/ride.png。暗さは残り、階段と壁は暗い輪郭として見える。

- 2026-12-06 らせん階段のビネットを接近音から同じ高さまで増やし、最大は接近0.065／被弾込み0.14へ低減。額縁が遠ざかると黒い霧が濃くなり、高低差7 mで額縁と眼の反射を隠す。入口の自動発進はその約0.35秒後、点灯している場合のみ。通常速度の Play Mode で高低差−7.00 m時の全レンダラー非表示・速度0、その約0.34秒後に速度2.4 m/sを確認。画像と計測は Logs/RetreatView。

## 2026-12-06　らせん階段入口での威嚇と乗車画面の明暗

- 階段の最初の接近は停車したまま額縁が上から降り、乗客に正対して一度揺れと砂埃を出す。汚れ通知は通常巡回で発見された場合のみ。額縁が退避すると、その時点の灯りに従い走行を再開する。下降速度は Floating Portrait の SpiralPortraitPatrol の Intro Speed で調整できる。
- ステルス中は点灯・消灯の呪文でワゴンのランタンと乗車画面の暗さを連動させる。接近すると既存のダメージ演出と同じ縁模様を薄いグレーで表示し、実際の発見時だけ少し強める。後半へ渡す際に縁を元の設定に戻す。
- Yasuda_GameScene の画面あり Play Mode で入口側スプライン末端から検証。導入中の移動0 m、揺れ1回。消灯・点灯の受信処理で暗幕の不透明度37%／0%、点灯中も導入終了まで速度0を確認。終了時は2.4 m/s、次の発見で灰色の縁の強さが0.22から0.46になった。記録は Logs/SpiralIntroCheck。扉への射撃、本からの通信はこの検証には含まない。

## においをかぐ短画の近道判定

- SmellRune の短画を原画の端点と角に合わせ、呪文の始点許容幅を0.075、経路を0.08、終点を0.03に設定。旧設定では正逆の近道と終点付近の微動が成功。変更後の BookScene Play Mode で正逆の直線、終点付近の微動、角までで離す入力を拒否し、原画どおりの2画で発動を確認。Logs/SmellShortValidation.txt。

## 2026-12-06　全13種の原画から独立に採った経路で発動を確認

- BookScene の Play Mode で、全13種の左ページ原画の端点・折り返しを読み取って画面座標へ投影し、ポインターで線をなぞった。Take の中央はタップ。全13種で本側の発動イベントを確認。使用経路は Logs/JumonPageInkRoutes.png、結果は Logs/JumonPageInkValidation.txt。タブレット実機・着弾は未確認。

## 2026-12-06　枕投げと歯磨きの再確認

- 枕投げは新しい見開き画像がないため、元の左ページと手順図を復元し、2画の判定を合わせた。歯磨きは2画目の折り返しを原画に合わせ、開始・経路の許容距離を0.07に調整。
- 全13種の判定点をページ画像と照合し、BookScene の画面座標入力で発動イベントを確認。枕投げ・歯磨きには原画から測った入力点を使用し、歯磨きは短い線の外のタッチで開始しないことも確認。記録は Logs/JumonPrintedValidation.txt。タブレット実機は未確認。

## 2026-12-06　呪文ページの絵となぞり判定を再調整

- 閉めるは現在のページ絵に合わせて中央線なしの2画。元の着弾画像と GUID を復元。落とすを含む添付左ページ12枚は元PNGを使用し、全13種の判定経路を表示済みのルーンに合わせた。枕投げの見開きには既存の素材構成を使用。
- BookScene と BookValidation の本表示側で入力範囲を下に広げ、添付ページのルーン全体を覆う。画像に描かれた始点・終点に判定を配置した。
- Unity の BookScene Play Mode で画面座標のポインター入力を使い、13種すべてをなぞり開始から発動イベントまで確認。着弾・実機は未確認。結果と各見開きの画像は Logs/JumonPointerValidation.txt と Logs/JumonPointer_PD_Jumon_*.png。

## 2026-12-06　呪文素材の差し替え

- 呪文13種の左ページに提供ルーンを配置し、判定経路を画像に合わせた。Close は Close.png、Smell は Jumon_Nose.png と Colon の見開きを使用。Dark は Extinguish から改名し、GUID と魔法・ページ ID 11 を維持。呪文ページの縁を背景へ配置し、点灯・消灯の右ページには既存の階段ヒントを残した。
- Take（ID 12）と Tooth（ID 13）を個別にページ・魔法データベースへ登録。Take の中央の点はタップ。2種のゲーム側の固有効果・弾・着弾素材は未設定。既存魔法の着弾設定は維持。枕投げは提供されたルーンを更新し、右ページは既存画像を使用。
- Unity 外で実行時の判定コードに13種の経路を入力し、正逆両方向で完了から発動操作まで確認。13種のページ・魔法・ルーン・表示アセットの GUID 参照も静的に確認。既存の Unity Editor での Play Mode と実機は未確認。

- ページ栞は高さの半分を紙に重ね、現在の見開きだけ根元まで表示。奥の栞は台紙・画像・ルーンの線とタップ範囲を同じ位置で切る。BookScene の画面あり Play Mode で、見開き8から「臭いをかぐ」の栞の下から25%を押すと本文に当たり、75%を押すと見開き9へ移り、同じ栞が全面表示になることを確認。比較画像は Logs/TabPaperCheck/tabs.jpg。

- BookScene の画面あり Play Mode で「開ける」から「臭いをかぐ」へポインターでドラッグ。栞の根元が紙の上辺に沿って動き、マークごと反転した。途中から右へ戻して離すと見開き8のまま根元座標と向きが元に復帰。確定後は「水をかける」の見開き10から UI レイキャストで左の Smell 栞にタップが当たり、見開き9へ戻った。ゲーム画面と記録は Logs/TabRideCheck。

- 本のページ栞は下端を紙の内側に固定し、紙の折り線が根元に届くと傾いて裏返る。左側では台紙とマークをまとめて鏡像表示し、裏面も選択対象にした。Assembly-CSharp のビルド成功。乗車用ゲームとは別の BookScene で、めくり途中の見え方と裏面のタップは未確認。

- 階段ボスの発見時の砂埃に細かい砂粒を追加。土煙は粒ごとに色・縦横比・向きを変え、落下中に輪郭を崩す。砂粒は土煙より速く落下する。Assembly-CSharp のビルド成功。変更後の乗車画面での見え方は未確認。

- らせん階段の発見演出で、砂埃の初回放出に続いて2.5秒間、毎秒7粒を追加。粒子の寿命を2.9〜3.4秒に延長。発生位置は乗車視点の頭上を追い、放出済みの粒子はワールド空間で落下する。Assembly-CSharp のビルド成功。変更後の乗車画面での見え方は未確認。

- 2026-12-05　額縁に発見されたときの砂埃は、乗車カメラの画角から画面上端を求め、その上方から発生させるよう調整。親子の粒子それぞれを鉛直下向きに放出する。Assembly-CSharp ビルド成功。調整後の乗車画面は未確認。

- 2026-12-05 追試：通常速度の乗車画面とPC上の本を接続し、接近音の再生イベントを合図に本へポインター入力。初回は接近音から2.55秒後に消灯弾を受信し、8.47mで停止して発見・汚れとも0回。遠ざかった後に点灯弾を受信して再発進。2回目は点灯を維持し、見回り開始から1.21秒後に発見、汚れ通知1回。乗車画面の記録は Logs/StealthBookSight/rider.webp、時刻は同フォルダーの run.txt。

## 2026-12-05　らせん階段の接近予告と見回り

- Floating Portrait の SpiralPortraitPatrol で、警告距離11m・鳴動後の最短表示待ち0.8秒・同じ高さでの見回り2.4秒を設定。乗車カメラは遠方では水平に近い目線を保ち、近づく額縁を上下に追う。上から／下からの両接近で警告は各1回。
- 見回りの一往復目（1.2秒）以降の点灯を一度だけ検出する。発見時には従来の両方の本への一時汚れ通知に加え、乗車視点の上下左右の揺れと傾き、頭上からの砂埃を再生。粉塵は既存の EFF_hokori_S01 を使い、この演出の粒子だけ土色と下向きの重力を設定。
- 通常速度の Yasuda_GameScene で、上からの接近は鳴動から画角に入るまで2.81秒、下からは2.71秒。点灯時の発見と砂埃の画面、消灯での通過を Logs/PortraitTiming/Final に記録。点灯状態は検証入力で切り替えた。実機への汚れ送信は今回の再検証対象外。

## 2026-12-05　統合シーンのKeep Out転送を乗車視点で確認

- Yasuda_GameSceneで第3分岐手前から通常速度で再生し、分岐の選択と踊り場でのOpen弾の発射をテスト入力。元コースと出口側で板とレールの配置は一致したが、方角が約72度変わる転送時にトンネルと車体の明暗が跳ぶのを確認した。
- RollerCoasterStageEntryで転送時に主光の方向も出口座標へ合わせ、残り2枚を通る20mで本来の向きへ滑らかに復帰。最終走行で1枚目の衝突・転送前後のGameビューを連続収録し、3枚を突破して同じ車両で蜘蛛の部屋に入り、戦闘を起動せず扉へ進むことを確認。主光の復帰誤差0度。記録は Logs/KeepOutPass/Final（transfer.jpg、into-room.jpg、pass.txt）。

## 2026-12-05　本の分類切り替えとコースター素材

- 通常のBookSceneでは、両プレイヤーが同じ15ページを所持し、呪文11種から開始する。左端の紫／橙の付箋で、その端末だけお化け大全4種／呪文大全11種の先頭に切り替える。チュートリアルは従来のページ構成を使う。
- Resources/BookTabs に提供画像10枚を配置。ページID 1～6・9は専用の絵、その他の呪文とお化けは既存のルーン／挿絵。白い台紙と折り目に合わせた移動を共通で使う。
- Yasuda_GameScene と RollerCoaster に Keep Out の壁3種を配置。各壁は同じFBXの6破片で壊れ、出口側は従来の CopyBoards で複製する。板の隙間から奥が見えるため、転送境界を調整する際は乗車視点で確認する。
- 新wagon.fbxは以前と同じGUID。車体・底面・警告の材質はモデルインポーターで割り当てる。外から見る演出車両では、モデルの前面と床に既存の側板・後板・車輪・ライトを組み合わせ、乗客と軌道はそのまま使用する。
- PC上のBookSceneのPlay Modeで11→4→11ページへの切り替えと先頭の操作ページを確認。単体コースターの終端から試走し3枚とも衝突時に板が消え6破片が出ること、乗車側から文字が読めることを確認。合流までの通し走行と2端末の同時操作は今回の確認範囲外。画像・記録は Logs/BookRideArt。

## 2026-12-05　ステルス前半150 mの無発見通し確認

- StageSpline で Portrait Stealth の先頭から通常速度で開始。PC内の Player 1 の本とゲームを通信接続し、各接近音の約0.5秒後から消灯ページのルーンをポインターで描いて発射。額縁が遠ざかって高低差7 mを超えてから点灯の三画を描いて再発進し、次の警告までに消灯ページを準備した。
- 見回り時の走行距離は17.20、57.39、97.55、137.72 m。4回すべてランタンが消えており、発見判定も本への汚れ通知も0回。133.30秒で150.02 mに達し、139.30秒に後半戦の Select を確認。時系列と画像は Logs/FullStairBook。

## 2026-12-05　階段の警告音から本で消灯するまでの猶予

- StageSpline の開始欄に Portrait Stealth を指定し、オフセット0、通常速度の画面あり Play Mode で2回試走。PC内で本とゲームを通信接続し、接近音の再生開始から0.5秒待って操作を開始。各画を約0.8秒でなぞり、中央下に集まったルーンを上矢印へドラッグして発射した。
- 消灯ページを開いていた場合は音から消灯まで2.265秒、発見範囲に入るまで残り3.235秒。点灯ページから音の後に付箋で消灯ページへ移った場合は3.174秒、残り2.327秒。両方とも被弾0回。
- 待機中に点灯ページを開き、額縁が遠ざかって高低差7 mを超えてから三画を入力。再点灯から額縁が折り返して近づき始めるまで9.469秒・22.704 m、次の接近音まで14.47秒・34.7 m。初見で付箋を探す時間や実機での操作・通信遅延は含まない。画像と時系列は Logs/StairCueBook。

## 2026-12-05　階段のStageSpline開始・巡回調整

- Yasuda_GameScene の StageSpline → Start Spline Controller に Portrait Stealth を指定すると、Start Offset の位置でステルスが開始する。直接開始と踊り場終端からの切替を CartController.CurrentSpline で識別する。
- Floating Portrait の Spiral Portrait Patrol に巡回・見回り・発見判定を分離。高低差を基準に速度1 m/秒で巡回し、上下12 mの折り返しで8秒待つ。接近7 mで一度だけ音を鳴らし、点灯したまま1.5 m以内に近づくと発見。初期値では遠ざかって7 mを抜けてから次の警告まで18秒。
- 通常速度の Play Mode で直接開始（オフセット3 m）、最初の警告5.00秒、次の警告39.42秒を確認。別の試走では Sp_Odoriba の先頭からスタートし、蜘蛛の3弱点へ検証用のヒットを入力。撃破演出後に再発進し、40.47秒で同じトロッコが階段に自動切替、そこから約1秒で2.32 m下降した。開始欄の選択変更は再生中の試走に限定。記録は Logs/StairStart。

## 2026-12-05　PC上の2クライアントでステルス被弾を確認

- Windows版の本を別プロセスで2つ起動し、Player 1・2として同じEditorのゲームサーバーへ接続。額縁による1回の発見で、両クライアントが5秒の汚れを1回ずつ受信。受信時刻の差は約5ミリ秒。
- 汚れの表示中にPlayer 1で「灯りを消す」のルーンをポインターで描き、上矢印から発射。PCサーバーでID 11の受信まで確認。Player 2は大全のページの右端からドラッグし、「タンスのマエストロ」の見開きに切り替わった。受信から消失までPlayer 1は5.017秒、Player 2は5.018秒。各画面の画像とログは Logs/DualInk。
- 現行ビルドは両スロットに呪文と図鑑を合わせた15見開きを読み込む。今回の検証はそれぞれ該当ページを開いて実施した。

## 2026-12-05　通常速度でのステルス通し確認

- 画面ありの Unity Editor で階段入口から再生し、BookScene の Player 1 と上画面をループバックの Unity Transport で接続した。時刻はゲーム開始からの秒数。Time.timeScale は全区間1。
- 本上のポインター入力で消灯の一画を描き、中央下に集まったルーンを上矢印へドラッグして離した。2.38秒にPCがID 11を受信。消灯後は額縁の見回りを無被弾で通過し、額縁との高低差が7 mを超えるまで待機。消灯直後のフレームを含む移動量は約2 cm。
- 点灯のページへ移動し、三画を描いて上矢印から発射。13.28秒にPCがID 8を受信し、再発進した。18.85秒に初被弾の通知を本が受信し、左右のページに汚れが広がり、約2.6秒で滴が下へ伸び、約4.9秒で消えた。
- 以後は点灯のまま走行。再接近で再び発見され、最初を含め5回の受信を記録。150.0083 mで前半が終了し、後半のボスの頭と腕が映り Select に到達。乗車画面と本の画面の確認には1台のPCを使用。画像と時系列は Logs/StealthBookRide。

## 2026-12-05　らせん階段のステルスと後半戦への接続

- Yasuda_GameScene の rasenkaidan → Portrait Stealth → Spiral Stealth Encounter で Travel Distance（初期150 m）と Ink Seconds（初期5秒）を調整する。テスト時は Play Mode のコンポーネントメニュー「階段上から開始」を使える。
- SpiralStairRoute は階段の center と下降スプラインの52〜77番ノットを一周分として延長する。階段モデルや経路を書き換える際は両者の一周の高さと継ぎ目を合わせる。開始後はワゴンのワールド位置の移動量を積算し、設定距離で同じワゴンを停止する。
- 灯りの魔法は既存の CastMagicReceived を通してPCで判定する。頭の額縁は消灯中も巡回する。SpiralPortrait が眼球、浮遊、SixSeven の空間音響を担当し、SpiralStealthView が乗車視点、揺れ、区間限定の黒い霧を担当する。
- 発見時は接続・登録済みの両方の本へ TEMPORARY_INK と表示秒数を送る。BookDrippingInk が本に重ねて描画し、再被弾で表示時間を再開する。PCとタブレットには同じ通信仕様を含むビルドを使用する。
- 後半は Hamada/Scene/TransportServerTestHamada.unity の Poltergeist ルートから専用Prefab SpiralSecondPhase を作成（元シーンは複製時に作業ツリー差分なし）。後半のステート・クイズ設定は元のアセットを参照し、開始位置は停止したワゴンに合わせる。
- Unity Play Mode で消灯中の移動距離0 m、再点灯後150.03 mで停止、後半の Select 到達を確認。本のシーンでは汚れの受信処理から描画・入力透過・約5.00秒で消失までを確認。タブレット2台への同時配信と実機での視認性は未確認。

## 2026-12-04　寝室1戦目の本操作を含む時間計測

- BookScene と Yasuda_GameScene を同じ Editor の通常速度で同時再生。1冊の実際の本を付箋でめくり、ポインター入力でルーンをなぞって矢印で離した。検証時は照準と発射イベントを同じプロセス内で上画面に渡した。タブレット2台・人による読解や声掛けは未計測。
- 最初の見開きから探す試行では弱点確認まで5.76秒、においの発射操作が10.42秒、水が13.21秒。青は既に画面外で、全滅できなかった。大全の最初の見開きから始め、読む・伝える時間を1秒とした試行では、照準を左へ寄せて青に5.34秒で発射・7.45秒で撃破、オレンジに7.46秒で発射・8.80秒で撃破。撃破記録を確認。同じ開始条件でも青への照準がオレンジに残って失敗した試行があった。
- 発見地点は出現の約13.1秒後だが、生きている青は約7秒、オレンジは約8秒で画面左端に達する。初見の調査時間を確保するには、発見地点に加えて注視・配置と照準可能時間を見直す。画像・時系列は Logs/BookEncounterTiming。

## 2026-12-04　寝室1戦目を走行中の弱点調査に変更

- Yasuda_GameScene の寝室レール14で青とオレンジのミニお化けが出現し、27.6に達するまで待機する。大全のミニゴースト右ページに、青にはにおい、オレンジには水が効くことを追記。全滅で撃破記録を付け、間に合わなければ生存者1体の突進と上画面の被弾演出を1回再生。どちらも走行を継続し、タブレットへの汚れ送信は行わない。
- 通常速度の Play Mode で、出現から発見まで約13.1秒。既存の魔法弾を発射して、異なる弱点では倒れないこと、全滅時と1体残した時の撃破記録・被弾演出、両方の走行で従来の2戦目の3体が戦闘を開始することを確認。BookScene は実際の見開きを開き、追記の全文を確認した。記録と画像は Logs/BedroomApproach。

## 2026-12-04　1プレイ分の撃破記録とギミックスプラインの調査

- Yasuda_GameScene の BattleManager に EncounterDefeatRecord を配置。ミニお化けの群れはその戦闘の全員が死亡したときだけ、突撃の群れはシャンデリアで撃破したとき、指揮者は固有の勝利条件を達成したとき、蜘蛛は死亡演出が完了したときに種類を登録する。重複は1件。PC側の結果シーンでも `EncounterDefeatRecord.WasDefeated(ENCOUNTER_SPECIES)` で取得でき、ゲームシーンを新しく読み込むと空になる。
- Unity の Play Mode で実シーンの出現・死亡処理を検証用入力から呼び、2体中1体で時間切れ、3体中2体時点では未記録、全滅で登録、通過時の群れ片付けと撃破の区別、指揮者の勝利、蜘蛛の死亡通知、再ロード後の全種類リセットを確認。操作の通しプレイは含まない。
- 現シーンの配置・距離・イベント・次工程で使える箇所は [トロッコステージ設定ガイド](TROLLEY_STAGE_SETUP.md) 冒頭を参照。接近戦への移行対象は全遭遇。固有条件は今後調整。一時的な視覚汚れと、クリア後の大全イラスト公開は今後実装。

## 2026-12-04　上画面の遭遇とお化け大全のクリア報酬（実装前の仕様メモ）

- 敵は最初はプレイヤーに気づいていない。接近するまでに大全で弱点を調べ、対応する魔法で倒す。時間切れで敵が気づいて攻撃し、本のページに一時的な汚れが付く。汚れは視認性だけに影響し、自動で消える。
- 先に撃破した敵を記録できるようにする。後日届くイラスト差分は、ゲーム開始時には大全の大きなイラストだけを隠し、弱点を調べる情報は読める形で使う。ゲームクリア後に撃破した種類のイラストだけを徐々に表示する。対象戦闘と記録の保持期間は要確認。

## 2026-12-04　「閉める」の終点手前入力を画面ありで確認

- BookScene の「閉める」の見開きで、画面座標を使って実際のポインター入力ハンドラーを操作。3画とも経路長の88%で離し、順向き・逆向きの両方で各画が指を離した時点で成立した。中央の矢印に運んで各1回発射を確認。各画を個別に50%で離すと3回ともミスになり、発射待ちに進まなかった。画像と記録は Logs/CloseRelease に保存。

## 2026-12-04　ルーンの終点手前で指を離した場合の判定

- 一画の経路に沿って85%以上まで進み、終点からの距離がそのルーンの EndTolerance と DistanceTolerance の合計以内なら、指を離した時点で一画を完了する。両端からの入力に対応。入力中断時にはこの補助を適用しない。
- Unity Editorの入力検証で、順方向・逆方向とも直線の93%で離すと成功、55%で離すと失敗することを確認。火のルーンと交差を含む既存の経路判定も通過。実機での書き心地は未確認。

## 2026-12-04　即時発動魔法をつかんだときの弾表示

- 点灯とバリアは各魔法の弾モデルを使用。専用モデルのない消灯は BulletPreviews の Instant Fallback で点灯の弾を共用する。
- BookScene の Play Mode で点灯を検証。中央下で触れて動かさずに待っても弾に変化し、矢印の外で離すと戻り、選び直して上矢印で離すとその場で1回発動した。

## 2026-12-04　指揮者から第3分岐への走行と即時発動呪文の操作

- Yasuda_GameScene の廊下63.8mから通常速度で再生。指揮者を倒し、第3分岐を選び、停止直後に口の扉を狙って「開ける」を撃った。同じトロッコと乗車カメラでコースターへ進入。レール切り替えフレームのカメラ移動は約0.00019m、回転差は0度。画面と走行記録は Logs/ThirdDoorRide に保存。
- 本を組み立てるとき、即時発動型の呪文には上矢印だけで発動を確定する操作を割り当てる。書き終えたルーンは中央下に集まり、上矢印に重ねて離すとその場で発動する。矢印の外で離すと中央下に戻る。BookScene の Play Mode 検証では「明かりをつける」で矢印の表示、選び直し、発動が1回だけであることを確認した。

## 2026-12-04　指揮者撃破後の乗車視点への復帰

- 最新の指揮者戦の画角で、廊下63.8mから等速Play Mode検証。上段・下段へ「閉める」を各1発送り、両方の封印が成立してから群れにボールを2発当てて体力が2→1→0になることを確認した。撃破時にトロッコが再発進し、約0.23秒後から1秒かけて戦闘視点から前向きの乗車視点に移行した。移行完了時のカメラと進行方向の差は0.04度未満で、撃破5秒後まで前進を確認。画像とフレームごとの記録は Logs/ConductorReturn に保存。

## 2026-12-04　指揮者戦の下段引き出しの見え方

- Yasuda_GameScene の指揮者戦専用注視点のローカルYを2.51から1.88に調整。等速の画面ありPlay Modeで廊下63.8mから進み、停止後に上段、下段の順に照準を選択して「閉める」を各1発送った。両方とも着弾後に封印成立。下段の照準中心は画面下端から約3%→16.5%、上段は約30%→41.9%。左端からの位置は上段32.3%、下段69.0%。発射時の画面は Logs/DrawerAim/drawers.jpg。

## 2026-12-04　シャンデリアの落下から指揮者撃破まで

- Yasuda_GameScene の廊下始点から等速の画面ありPlay Modeで連続走行。群れ150体が真下に集まってから、既存の照準と発射処理で「落とす」を1発発射した。落下中の接触で150体の死亡アニメーションが有効になり、約1秒後の62.90m地点で全個体が消えた。この時点では群れの戦闘は継続中で、通過時の終了トリガーより先に撃破できている。
- 同じ走行で指揮者の上段（画面左から32%）、下段（70%、下端から3%）を順に選択し、「閉める」を各1発発射。両方の封印成立を確認し、「ボールを投げる」で群れの体力が0になった。戦闘は開始から9.56秒で終了し、トロッコが停止位置73.74mから75.08mまで進んだ。検証用の発射入力はEditorから行った。画像は Logs/ChandelierRide/check.jpg、走行記録は同フォルダの run.txt。

## 2026-12-04　ミニお化けの撃破、寝室扉の発進、廊下の群れ

- Yasuda_GameScene の発射一覧にミニお化けAの弱点の「におい」弾を登録した。1戦目のBは2戦目と同じ既存のBを使う。元のBは撃破パーティクルの表示位置が未設定で、撃破処理中に例外が出ていた。
- 寝室から等速の画面ありPlay Modeで、ゲーム側の照準・発射処理にEditorから入力。1戦目はにおい・水で2体を2.24秒、2戦目はにおい・水・ボールで3体を5.09秒で撃破。どちらも最後の着弾による死亡と同時に戦闘が終了し、停止していたトロッコの走行距離が再び増加した。
- 寝室扉に「開ける」の弾が命中した時点でFPSCameraへ切り替え、0.55秒で通常速度に戻す。通過時にドアを再び注視するカメラ範囲と、扉の先で速度設定を上書きしていた減速範囲をシーン上で無効化した。命中後の速度は0.07→0.41→0.76→1.00と連続して上昇した。
- Main_Game_Scene_Beta から廊下のシャンデリア、群れの出現・移動レール・戦闘と終了トリガーを復元した。スポーン一覧ではYasuda専用の既存番号を保ち、群れに7を使用。廊下で150体がシャンデリアの下に集まり、通過後は群れの戦闘が終了して指揮者が出現する。

- 指揮者戦では、廊下終盤のレール形状と戦闘カメラの切替・注視点をBetaに合わせた。Betaを比較用に廊下63.8mから再生し、停止後の実際の画面を比較。上段引き出しの照準位置は両方とも画面左から32%、下段は70%。乗車カメラの位置には約10cmの差がある。Yasudaの最終確認は寝室から等速で通し、開始139.3秒に指揮者戦へ移行。ログと画像は Logs/MagicRouteCheck に保存。

## 2026-12-04　寝室から指揮者お化けまでの通常速度検証

- Yasuda_GameScene の StageSpline の開始レールを Sp_Hallway (1) から Sp_BedRoom に変更。Beta と同じく、1戦目に2体目の出現位置と専用スプラインを設定した。画面ありの等速再生で寝室から連続走行し、開始29.5秒に1戦目2体、62.6秒に2戦目3体を確認。両方を15秒の時間切れまで待ち、終了時に戦闘管理上の敵が0体になり、カートが再発進することを確認した。時間切れで残った敵を次戦へ持ち越さないよう、両戦の終了イベントで敵を片付けてから走行を再開する。
- 廊下の始点が寝室扉の停止範囲内だったため、BedroomDoorSpellGate は走行開始時点ですでにその範囲内なら扉を開いて通す。廊下単独開始で呪文を使わず8.1秒で13.84mまで走行。寝室からの通し検証では扉前で停止し、「開ける」の命中イベントをテスト入力して廊下へ進んだ。
- 指揮者戦の上段引き出しが画面左外に出ていたため、この戦闘専用のカメラ注視点を変更。最終走行で上下の引き出しの照準が画面幅の35%と64%付近に入り、群れの突進と再召喚、両引き出しへの「閉める」の命中、ボールによる群れの撃破を確認した。戦闘開始から43.1秒で敵が0体になり、カートが再発進。照準と発射はEditorから既存のゲーム処理に入力した。実行記録は Logs/NormalRouteProbe/bedVerified.txt と hallFinal.txt、比較画像は同フォルダの verified-battles.jpg。

## 2026-12-04　敵に重なるレティクルの不透明度

- 画面ありのPlay Modeで2戦目の直前（Sp_BedRoomの36m）から通常走行し、既存のトリガーでミニお化け3体の出現と戦闘停止を確認。左の紫から右の水色へ照準を切り替えると、大きい明るい輪が移り、他2体の輪は小さく薄くなった。体色・輪郭は判別できるが、暗い顔の表情は読み取りにくい。切替前後の実測アルファは選択0.55、非選択0.1925。比較画像は Logs/GhostAimTrial/comparison.jpg。このときの3倍速走行は、後の再検証で廊下始点だったことが判明した。

- Yasuda_GameScene の TargetLockUICanvas にある3個の LockOnTargetController で Default Color のアルファを0.55に設定。Hamada側の既存処理が選択中は1倍、非選択時は0.35倍を掛けるため、表示時の不透明度は55%と約19%。追加生成分は先頭のレティクルの設定を継承する。シーンの参照先3件と設定値を照合済み。戦闘画面での見え方は未確認。

## 2026-12-04　ルーンの書き順とページめくり

- 「閉める」以外の実データ10種で書き順と各画の方向の全142通りをUnityで検証した。別々の画の端の開始許容範囲が重なる箇所では、両端の中間から各画へ進む38ケースでも、完成した画の番号がすべて意図どおりだった。いずれも基準線に沿った自動入力。
- 矢印の外で離すと、ルーンは離した位置から0.25秒で減速しながら中央下へ戻る。BookSceneのPlay Modeで出発位置、途中位置、到着後の再選択と左方向への発射を確認。

- 画面ありの BookScene で「閉める」を3→2→1画目の順にすべて逆向きに入力し、左の矢印から発射1回を確認。続けて3画目だけを完成させ、未完成の中央線の中ほどから右にスワイプして前の見開きに戻った。両試行のミス通知は0回。入力にはUnityのポインターイベントを使用。

- 未完成の画はどの順番でも、両端のどちらからでもなぞれる。端の許容範囲が重なった場合は、指の軌跡に合う候補を残す。画の途中や余白から始まるタッチはページめくりに渡す。
- BookScene の Play Mode でポインターイベントを使い、「落とす」の線の途中から前のページへめくれることを確認。同じページに戻り、2画目、1画目の順にそれぞれ逆向きになぞって発射待ちまで進んだ。タブレット実機は未確認。

## 2026-12-04　本の矢印で発射方向を選ぶ操作

- 前回の12%拡大後のサイズを基準に、3方向の矢印を縦横ともさらに1.5倍に変更。重なり判定は待機時の寸法に合わせ、選択中は待機時より約12%大きく表示する。今回のサイズ調整後の画面確認は未実施。

- 画面ありの BookScene で「閉める」の3画をポインターイベントで入力。中央下の照明、範囲外で離すと同じルーンが中央下へ戻ること、再選択した左矢印だけが黄色く拡大して動き、離すと発射するところをゲーム画面で確認。確認画像はローカルの Logs/VisualCastTrial/sequence.jpg。

- 方向指定のある呪文は、完成したルーンが中央下へ集まったあと、本の上部にある左・中央・右の矢印へ自由にドラッグする。重なった矢印だけが黄色く拡大して動く。そこで指を離すと発射し、矢印の外で離すと中央下から選び直せる。
- BookScene の Play Mode 自動検証で、上下左右のドラッグ、範囲外で離した後の再操作、3方向への発射、方向指定のない呪文とその場で発動する呪文の動作を確認。タブレット実機での操作感は未確認。

## 2026-12-04　振動装置の個別テスト

- 接続画面の Test Vibration は Android 12 以降で VibratorManager の装置数を表示し、先頭の装置へ300msの振動を1回要求する。旧 OS は従来の方式。Android プレイヤー用コンパイル成功。Xiaomi Pad 6 実機での新方式の結果は未確認。

## 2026-12-04　接続前の振動テスト

- TransportClientTest の Ping ボタンを Test Vibration に変更。押すとゲームと同じ Android API に最大強度・300ms の振動を1回要求し、結果をボタンに表示する。最終画を含む各画は24ms・35%、照準切替は32ms・45%。生成済みの Android マニフェストに VIBRATE あり。実機は ADB 未接続。

## 2026-12-04　ターゲット切替振動・両端末の全ページ・指揮者戦

- Yasuda_GameSceneで照準を上書きするデバッグマウスを無効化。既存TargetSelectorのロックオン切替通知を、サーバーが最後に実際の照準を受けたスロットだけへ送信し、発射・取消・切断で送信先を解除する。2つのローカルUDP端末を接続し、切替時は操作側に1通、同じ相手への操作と照準終了後は0通を確認。AndroidはVIBRATE権限と振動処理が実装済み。ADBの接続端末は0台で、実機の振動は未確認。
- 両スロットは同じ初期ページを使用。カタログから呪文11種とおばけ大全4種を確認し、本編の発射・照準処理を両スロットに開放。接続画面ではPlayer 1／Player 2と表示。チュートリアルの操作担当は従来の割り当てを使用する。
- 指揮者の出現地点・出現距離・停止距離・制限時間をBetaに合わせ、停止イベントからも戦闘開始を呼ぶようYasuda_GameSceneに配線。現行のGimmickSplineBattleを使用する。
- Unity 6000.3.23f1 の独立したPlay Modeで廊下59.5mから通常走行し、実際のトリガーで指揮者が出現し、73.74mで停止して戦闘を開始することを確認。上画面のターゲット一覧に指揮者側が入ることまで確認した。撃破までの通しは未確認。fetch後の追跡先との差は0/0。

## 2026-12-03　ルーンをつかんだ時の魔法弾表示とターゲット振動API

- ルーンをつかんだ時点から約0.18秒かけて魔法弾の表示へ切り替える。照準中は暗幕を保ち、魔法弾は上下左右に追従する。発射方向はX座標で決め、操作の取消時は手描きルーンに戻る。
- 上画面用の既存API BookNetworkServer.NotifyTargetSelected(slot) と、指定のAndroid端末で「方向選択」の振動を鳴らす受信処理を確認。上画面の選択が有効なターゲットに切り替わる時に1回呼ぶ手順を RUNE_SPELL_PRESENTATION.md に記載。上画面の呼び出し配線とAndroid実機の振動は未確認。
- Unity 6000.3.23f1 のBookSceneでRuneSpellValidationを実行し、指を動かす前の変化開始、長押し中の変化完了、上下ドラッグ、X座標での発射、取消時の表示復帰を確認。ログと画像は Temp/RuneSpellValidation。fetch後の追跡先との差は0/0。

## 2026-12-03　ルーン照準の暗幕と上下ドラッグ

- BookSceneのCast Shade設定（0.55）と既存の暗幕シェーダーを再利用。ルーンの集合に合わせて背景を暗くし、発射時に暗幕を閉じる。白い手描きルーンは本の範囲で上下左右に追従し、発射方向とPCへ送る連続照準値はX座標で決める。
- Unity 6000.3.23f1のBookSceneでRuneSpellValidationを実行。画面に暗幕が出ること、ルーンの上下追従、縦だけに動かしたときに照準0.25が変化しないこと、離した位置から左に1回だけ発射することを確認。フォーカス喪失時のドラッグ取消と、その場で発動する魔法も確認。タブレット実機は未確認。検証ログと画面は Temp/RuneSpellValidation。fetch後の追跡先との差は0/0。

## 2026-12-01　落下室を蜘蛛の部屋の壁穴の正面に配置

- 従来の落下経路は廊下モデル Hallway_all.001/main.001 と交差していた。Spider Room Exit.prefab の落下室を壁穴の正面の空きスペースへ移し、着地後の追加カーブとその走行ノットを削除。着地レールから穴までは短い直線でつながる。NoEntryの転送タイミング・走行処理は従来どおり。
- ゲームシーンのメッシュに対し、落下開始から走行終端まで150区間、車体の左右と高さを変えた9本の線で検査。旧配置で検出した屋根との交差は新配置で0件。第3分岐からOpen弾を撃つ画面ありPlay Modeでも、3枚の板、落下中の乗車視点、直線から壁穴への通過、蜘蛛が出現せず同じ車両が扉前47mまで走ることを確認した。画像は作業PCの Logs/DropFit/Play/drop-and-exit.jpg。

## 2026-12-01　NoEntryの板を割る瞬間に出口側の複製区間へ接続

- Yasuda_GameScene の暗転による転送を廃止。Spider Room Exit.prefab に元のNoEntry区間のレール・落下室・着地レールの複製と、蜘蛛の部屋の穴へ向きを変える短いトンネルを配置した。静的メッシュは Data/RollerCoaster/NoEntry Exit Geometry.asset。部屋の中は走行スプラインだけを使用する。
- 各進入時、3枚の板と木片を元データから複製。1枚目との接触フレームに車両と走行スプラインを同じ相対位置へ移す。同じ車両・乗車カメラ・進行距離・演出時計を使い、破壊処理は複製側の板に一度だけ適用する。ブレーキの火花も残り寿命を保って移動。着地後の停止・再発進を経て、出口線から Sp_Odoriba の44mに合流する。
- 元の終端の向きと出口スプライン先頭の向きをそろえ、方角の変更はその先のカーブで行う。元コースの形を変える際は静的メッシュの複製形状と接続位置も合わせて更新する。
- 画面ありのPlay Modeで第3分岐を選び、口の扉へOpen弾を発射して通し走行した。乗車画面の連続フレームで、最初の板の接触・転送・破片の飛散を確認。板の破壊は計3回。同じトロッコが壁穴を通り、蜘蛛を起動せず扉前47mまで進んだ。確認画像は作業PCの Logs/Portal/Verified/ride.jpg。切替フレームでは再生中のAudioSourceがなく、効果音の聴感は未確認。

## 2026-12-01　コースター経由は蜘蛛戦を通過して扉へ

- 従来の37m合流を更新。Spider Room Exit.prefab の可視レール・枕木はトンネル内で終わり、出口から先は走行用スプラインだけを使用する。出口線は通常ルートの蜘蛛の注視・停止トリガーの横を通り、Sp_Odoriba の44m地点で接線を合わせて合流。出口を再配置するときはPrefab終端とStageEntryの Rejoin Distance を一緒に合わせる。
- 画面ありの通常速度Play Modeで分岐手前から2ルートを検証。第3分岐を選び、中央照準のMouthTargetへOpen弾を撃つと口が開き、そのままコースターを完走。蜘蛛を出さずに同じ車両が扉前47mまで進み、出口から市松模様の床に線路が見えないことを確認。
- 通常ルートでは口を撃たずに進み、蜘蛛の出現・停止を確認。既存のデバッグ操作相当で弱点を有効化し、3部位へボール弾を発射。命中・撃破後に同じ車両が再発進し、42m地点を約3m/sで通過。端末入力は使用せず、検証入力でゲームの分岐・発射処理を呼び出した。
- 確認画像は作業PCの Logs/ExitBypass/coaster.jpg と normal.jpg。Play Mode終了時の既知の PlayerController.OnDisable の例外は引き続き発生。

## 2026-12-01　コースター最終落下から蜘蛛の部屋へ合流

- Yasuda_GameScene の RollerCoasterStageEntry に Spider Room Exit.prefab を割り当て。踊り場の紫の壁にある約3m幅の開口部の奥にトンネルを置き、部屋の移動に追従する。出口線の終端は Sp_Odoriba の37mと位置・進行方向を合わせている。線路を編集する際は出口Prefabの終端と Rejoin Distance を一緒に確認する。
- NoEntry突破後の最終落下の残り6mで暗転し、完全に黒いフレームを挟んで同じ車両を出口線に移す。約0.45秒で視界が戻り、2.4m/sで穴を通過して既存の蜘蛛戦に入る。
- コースター側から入ると蜘蛛が画面外の初期姿勢で止まるケースを再現。ゲームシーンの蜘蛛インスタンスのみ Animator の Culling Mode を Always Animate に変更し、登場モーションと弱点の位置を画面外でも更新する。
- 通常速度のPlay ModeでNoEntry手前から最終落下、暗転、穴の通過、既存レールへの合流、38.6m付近の停止、乗車画面正面への蜘蛛の登場まで確認。乗車画面の記録はローカルの Logs/SpiderExit/exit-check.jpg。今回の検証はコース途中からで、蜘蛛の撃破までは含まない。Play Mode終了時に既存のPlayerController.OnDisableでNullReferenceExceptionが出た。

## 2026-12-01　踊り場の通常ルートへ蜘蛛ボスを統合

- Hamada/Scene/SpiderScene.unity と作成時点の Arai/Scene/Stage/4_Bunki.unity を比較し、Yasuda_GameScene の Sp_Odoriba に蜘蛛、スプラインの延長、速度区間、注視点、停止・出現イベントを移植。旧停止地点を置き換え、既存のトロッコ・カメラ・被弾演出を使用。
- Play Modeで踊り場の入口から走行。口の扉を開けずに通常ルートへ進むと38.54m付近で停止し、蜘蛛が天井から乗車視点の正面へ降りることを確認した。3部位の命中時コールバックを検証入力で実行し、死亡アニメーション後に同じトロッコが再発進した。戦闘の実射・実機操作は未確認。元の蜘蛛にはLキーで弱点を有効化する検証操作がある。

## 2026-12-01　役割別の本と水平ドラッグ照準

- 接続画面のPlayer選択と候補行を拡大。Player 1は呪文10種、Player 2はお化け図鑑4種をID順で最初から所持する。割り当ては PlayerSlot.cs の BookRoles.SpellSlot で変更できる。本編のページドロップ・道中取得・取得履歴の通信を終了。旧演出のローカル検証用プレビューは残している。
- 完成したルーンをつかみ、左右に動かして離すと発射。方向選択の矢印・暗幕・操作指示を外した。上画面担当者向けの受信イベントと振動通知API、発射時のイベント順序は RUNE_SPELL_PRESENTATION.md に記載。
- UnityのPlay Modeで本の初期化・ドラッグ・発射・バリアのタップ発動を確認。接続画面から2Pとしてローカル接続し、図鑑ページID 20〜23の4種を確認。2端末の模擬通信で役割別チュートリアルから本編まで完走し、照準0.375の受信と指定した端末だけへの通知を確認。実機振動と上画面の対象選択は未検証。
- 変更直前の作業ファイルは Backups~/Book-before-aim-and-roles-20261201-125710.zip に保存。端末別の確認画像は作業PCの Logs/RoleBooks に保存。

## 2026-12-01　hatakeのブラックライトを調査

- `Assets/hatake/lightEffect` の `BlackLightEmitter` が、UnityのLightに反映する可視光と、`BlackLightFeature` が蛍光シェーダーに渡す紫外線量を別々に計算する。蛍光材質と、既存の不透明面へ投影する `FluorescentDecal` に対応。`PC_Renderer` ではFeatureが有効。
- 保存済みの `Yasuda_GameScene` に `Spot Light`（BLB、400nm、Power 100、Range 10、Lightの影なし）と `Decale`（緑系の蛍光、通常光での表示なし）の設定を確認。今回はコード・設定の静的調査。Play Modeでの発光・遮蔽・端末表示は未確認。
- fetch後、追跡先とのコミット差は0/0。YasudaHaruto・Hamada側の既存作業差分を確認。

## 2026-12-01　魔法ごとの着弾ルーン色

- MagicData の Impact Rune Color で色を設定。10種の既存データに仮色を設定し、Assembly-CSharp のビルドを確認。新規データの初期値は白。
- ユーザー承認のもと、Hamada担当の MagicBulletController → TargetHitUIManager → TargetHitUI に色を受け渡し、フェード中もRGBを保つようにした。
- Yasuda_GameScene の戦闘を画面ありのPlay Modeで確認。1Pのローカル通信から火とボールを順に撃ち、同じ着弾UIが朱色からオレンジに切り替わること、両方とも消える途中でRGBが変わらないことを確認した。画像と実測値は作業PCの Logs/ImpactRunePlay に保存。

## 2026-12-01　ページ番号の書体と影

- BookScene と BookValidation の左右のページ番号に天浜線フォント Ver.3 を指定。提供ZIPと同一の既存OTFを使用。通常表示・ページめくり用の両方で白い数字に右下への影を付けた（色 #974B12、不透明度43%、距離 X=1、Y=-1）。
- Assembly-CSharp のビルド成功。タブレット実機での見え方は未確認。
- BookScene を画面ありの Play Mode（1920×1080）で開き、2・3から4・5へのめくりを撮影。左右の白い数字と右下のオレンジの影を確認。めくり途中も4とその影が紙面の傾きに追従した。画像は作業PCの Logs/PageNumberPreview に保存。

## 2026-12-01　通常速度での「開ける」発射と乗車視点の確認

- 画面ありのPlay Mode（Time.timeScale = 1）で、1Pのローカル通信クライアントから中央に発射。寝室は発射から1.11秒で命中し、扉の開き始めから廊下まで乗車視点が連続した。
- 第3分岐先の踊り場は、停止直後に撃つと4.03秒で命中。口が正面に開き、同じトロッコでコースター入口まで通過した。停止から約2秒待って撃つと、着弾前に5秒タイマーで発進し、切替地点を過ぎてから口が開くため別ルートを進む。この条件を2回再現。
- タブレットでルーンを描く時間は検証に含まない。寝室と踊り場の通過映像は作業PCの Logs/NormalDoorCast/bedroom.webp と Logs/NormalDoorEarly/mouth.webp に保存。

## 2026-12-01　寝室出口と踊り場の開扉視点

- Yasuda_GameScene の既存カメラ設定を調整。寝室では出口の先に注視点を置き、停止時に扉のレティクルが中央付近に入るようにした。通常カメラの高さを戦闘カメラと同じ0.175mに合わせ、開扉後の切り替えで視点が約23cm沈む段差を解消。
- 踊り場は戦闘カメラへ切り替わる前に口の扉（MouthTarget）の注視を開始。画面が一度反対へ振れる動きを修正。停止時の表示座標（左下原点、幅と高さを1とする）は寝室 (0.28, 0.70) → (0.50, 0.54)、踊り場 (0.26, 0.37) → (0.50, 0.50)。
- 画面ありのUnity Play Modeでデモ・チュートリアルから本編、第3分岐、口の扉、コースター終点まで通し再生。第1・第2分岐も各ルートの小部屋を周回。接続・戦闘・開扉・分岐は検証用入力、走行は加速再生。タブレット実機は未確認。

## 2026-11-30　乗車デモと本のチュートリアル（仮）

- PCの入口は Yasuda_RideDemo。2台接続後に乗車・暗転・お化けの接近、左右のめくり練習、ボールと火の2戦、絵本を通って Yasuda_GameScene へ進む。タブレットは既存BookSceneの本とルーン操作を使う。
- 仮舞台と進行、教材設定、端末の達成通知を分離。起動・検証方法、教材を変える場所、ビルド時のシーン設定は同フォルダの TUTORIAL_SETUP.md に記載。
- Unity Play Modeで2台分の通信を模擬し、両スロットに進行が届き、本編への遷移と練習状態の解除まで確認。実機2台でのページめくり、ルーン入力・振動、配布ビルドは未確認。

## 2026-11-30　寝室扉の開き始めからトロッコを発進

- Open弾命中で既存の停止を解除し、扉の開閉進行度を使って0から停止前の速度へSmoothStepで加速。出口の減速区間の開始を43.6mから44.8mへ移し、発進直後の速度上書きを防止。
- Unity Play Modeで通常走行からOpen弾を発射。開扉進行度約25%で0.16m/s、50%で0.51m/s、75%で0.85m/s、全開で1.0m/s。全開までに約0.70m進み、その後0.5m/sまで減速して廊下のレールへ移行。弾の発射は検証用入力。

## 2026-11-30　寝室扉前でカメラが沈む動きを修正

- レール41.3m〜43.5mに戦闘カメラの適用が途切れる区間があり、停止直前に低いFPSCameraを経由し、待機中に高さが約24cm戻っていた。
- Yasuda_GameScene の既存区間終端を44.5mへ延長して次の区間と重ね、扉方向への注視を41.9mから開始。途中の向きリセットを無効化し、注視点のワールド位置を保持。
- Play Modeで寝室戦闘から扉への走行、停止中の乗車画面とレティクル、Open弾による再発進と廊下への移行を確認。停止中は乗車高さを維持。タブレット実機での操作は未確認。ゲーム用スクリプト変更なし。

## 2026-11-30　寝室扉の停止維持と戦闘カメラの復旧

- 寝室出口の減速区間は毎フレーム CartController.Speed を再設定する。扉待ち中は既存 BedroomDoorSpellGate から CartController の走行更新を休止し、開度100%で保存速度と走行更新を復帰させた。
- Yasuda_GameScene のトロッコには BattleCamera が2台あり、管理対象外のPrefab内カメラが優先度11で描画を取っていた。シーンのPrefabオーバーライドでその1台を無効化。既存の CameraManager が操作するシーン側カメラで各注視イベントを反映。
- 起動済みUnityのPlay Modeで通常開始から走行。寝室2戦で管理対象カメラの注視点・向きの切替を確認。扉前でレティクルの選択候補を確認し、停止中7回の測定で座標が一致。火の弾を撃っても閉扉と停止を維持し、Open弾で開扉・再発進・廊下レールへの移行を確認。弾はタブレット入力の代わりに検証用に生成。新規スクリプトなし。

## 2026-11-30　寝室の扉を「開ける」で通過

- Yasuda_GameScene のロード時に BedroomDoorSpellGate を寝室の扉メッシュの中心に配置し、元の DoorAutoOpen の近接起動を止める。編集中のシーンを再保存せず、担当側の Resources Prefab とスクリプトで組み込み。
- トロッコが水平4mまで近づくと口のドアと同じ GimmickSplineStop で停止し、TargetableObject を有効化。HitReceiverController から渡された MagicData が OPEN のときだけ開扉。既存の霧と開扉動作が進み、開度100%で停止前の速度に戻す。
- BookScene の初期ページに Open があり、MagicBulletManager に Open 弾が登録されていること、Prefab の内部参照・スクリプト参照、C#コンパイルを確認。停止位置・乗車視点でのレティクル・実射通過の Play Mode 確認は未実施。

## 2026-11-30　InspectorでAndroid実機の振動を調整

- Resources/BookHapticSettings.asset に5操作別の強さ（0〜100%）と長さ（0〜1000ms）を集約。いずれか0で無効。振幅制御のない端末は端末既定の強さと指定時間で再生する。
- Development BuildをUnityのPlayer Connectionで接続し、設定アセットのInspectorの「接続中の開発ビルドに反映」を押すと、起動中の端末で次の操作から試せる。端末への上書きは起動中のみ。保存した設定は次回のビルドに入る。
- Androidビルド時に生成されるManifestへVIBRATE権限を追加。変更したC#をEditor・Android（開発／通常）条件でコンパイル確認。実機での振動とPlayer Connection経由の反映は未確認。

## 2026-11-30　左右のページめくりとAndroidタブレットの振動

- BookSceneと担当側のBook／BookValidation Prefabで、左右共通のフリック確定速度を2.5から1.8ページ幅/秒へ変更。
- BookHapticsでAndroidの操作別触覚効果を呼ぶ。一画完了、ミス通知、発射方向ロック、発射確定、ページへの汚れ適用に接続。触覚の設定と機種・OSによって体感は異なる。
- Unity付属C#コンパイラでEditor用ランタイム一式とAndroid分岐の振動コードを確認。ADB接続端末は0台。実機での操作感と振動の強さは未確認。

## 2026-11-30　落下室の発光ラインを撤去

直径16mの円形壁から発光ラインの描画処理と専用UVを削除。ソース上で削除を確認。今回のPlay Mode試走は未実施。

## 2026-11-30　横切りの助走と落下室を乗車視点で確認

- 区間9・10の車両は横道の奥で走り始め、レール端まで接線に沿って進入する。交差地点の前後5mで元の軌道と実測位置を比較し、最大差は0.00016m。接近中に乗車視点で見えているときの速度は区間9が17.21m/s、区間10が17.37m/s。
- 直径16mの落下室は乗車視点だと壁面が暗く、曲面が読み取りにくかった。円形壁に6m間隔の細い発光ラインを描画し、手前と奥の円弧が落下中に見えるようにした。
- 開いていた Yasuda_GameScene の画面ありPlay Modeで、通常車両をコースター入口に置き、入口イベントから終点まで走行。並走車以外の5体は進行方向と前向きベクトルが一致し、区間6は元の向きを維持。Gameビュー画像と走行記録は作業PCの Logs/VisibleCrossing に保存。

## 2026-11-30　乗客の向きと円形の落下室

- 並走する区間6の乗客は元の向きを使用。対向・横切りの5台では乗客のモデルを車体正面に揃えた。再進入しても向きが反転しないよう、ローカル回転を絶対値で設定する。
- ゲームシーンの落下室を幅13.5mの角形から直径16mの縦穴に変更。中央は円形断面とし、上下の出入口付近で元の角形通路の縁につなぐ。No Entryの進入路と着地レールは元の配置。
- Unityのシーンプレビューで設定の再適用後、乗客の回転差が走行順に180、180、0、180、180、180度であることを確認。落下室中央から水平360方向へ測った内壁までの距離は7.9904〜7.9999m。入口と出口の開通、開口8隅の一致、落下室以外の元メッシュの頂点・三角形の維持を確認。今回の検証はプレビューで実施。

## 2026-11-30　乗客の色・待機モーションと右回避の接近距離

- 統合コースター入口で `CoasterPassengers` の設定を適用。走行順に水色、オレンジ、濃青、赤、ミント、紫の乗客を配置し、通常のミニお化けと同じ `MiniGhostAC` のループ待機を再生する。右回避の対向車は区間8の基準点から22mを出会いの基準とする。
- 落下室の内幅を9mから13.5mへ拡幅。No Entryの通路と着地の開口、走行軌道は従来の配置。
- 開いていたゲームシーンには未保存の編集があったため、保存済みシーンのプレビューで計測。6色すべてで待機クリップ `ghost_mini_idle_clip` がループし、骨が動くことを確認。区間8の最短中心間距離は約2.70m。両車を幅2.08m・長さ2.30mの長方形として評価した水平面の最小分離幅は約2.8cm。落下室の幅は実測13.50m。今回の確認はプレビューで、通し走行は未実施。

## 2026-11-30　ゲームシーンの右回避の対向車・ミニお化け・落下室

- `Yasuda_GameScene` の区間8で、正面に残る `08 Apparent Forward Route` を逆走する対向車を1台追加。自車は従来どおり右へそれる。乗車演出に登場する6台には MiniGhostB と同じモデル・マテリアルを使い、荷台に1体ずつ配置した。乗客は見た目のみで戦闘の敵数に含まれない。
- 統合版用の `Game Stage Fall Chamber.coastershaft` で落下室の内幅を6mから9mに変更。元の囲いメッシュをインポート時に読み、縦穴の左右壁と開口周囲の面を広げる。No Entry 側の進入路、着地側の開口、レール、落下軌道は元の位置を使用。元の囲いを別構造で作り直した場合は、設定の先頭頂点と12面の並びを確認する。
- Unity 6000.3.23f1 の Play Mode で、ゲームシーンのコースター入口イベントから走行。区間8の対向車との最短中心間距離は約4.1m。乗車視点で接近・右回避・落下を撮影し、6台の乗客と完走を確認。シーン単独起動・バッチ入力に伴う既知の初期化例外を記録した。画像とログは作業PCの `Logs/GameCoaster-*.jpg` と `Logs/GameCoasterVerify.log`。

## 2026-11-30　Yasuda_GameSceneの敵出現を復旧

- ベッド差し替え前の保存内容にも、踊り場スタート、3戦の空の `BattleData.SpawnIds`、未接続の `GimmickSplineBattle` と旧形式の出現テーブルが残っていた。統合前の `Yasuda_GameScene` を参照し、開始地点を `Sp_BedRoom` に戻して、現行シーンにある3戦の出現ID `[0]`、`[1,2,3]`、`[5]` と対応する敵・出現地点・敵用スプラインを復旧した。
- 差し替え直前のシーンと比較し、11個の既存YAML文書の変更と、寝室スプライン・出現管理の参照2件の追加を確認。現行の戦闘ギミックを使用し、報酬ページや統合シーンに存在しない戦闘ギミックの移植は今回の対象外。ベッド・コースターの設定に差分なし。
- Unity 6000.3.23f1の検証コピーで寝室スタート、通常走行で1戦目のミニお化け1体と戦闘開始、時間切れ後の再走行と2戦目のミニお化け3体の出現を確認。3戦目は既存の命中イベントを検証用に呼び、マエストロの生成を確認。入力デバイスのないバッチ環境では分岐のキーボード入力に例外が出るため、分岐からコースターまでの通しは未確認。ログは `Logs/YasudaEnemyRestoreCheck/result.txt`。

## 2026-11-30　寝室の仮ベッドをobject02のベッドに差し替え

- Yasuda_GameSceneのBedRoom内にある `Bed`〜`Bed (6)` の7台へ `Assets/map/object02/bed.fbx` と `bed.mat` を割り当てた。既存のBedプレハブのルートと配置を使い、旧描画を無効化して新しいモデルを各ルートの子に配置。FBXをローカルY軸に90度回してヘッドボード側を揃え、設置面・中心・幅・長さ・高さを旧モデルの外寸に合わせた。
- 起動済みUnity 6000.3.23f1で7台のフィット寸法と接地位置を計測し、寝室の同じアングルで差し替え前後を撮影。既存シーン文書では7台のプレハブインスタンスだけが変わり、新モデル用文書を追加したことを照合。編集モードで確認し、Play Modeでの通しは未実施。画像と計測は `Logs/YasudaBedroomBed`。fetch後の追跡先との差は0/0。

## 2026-11-30　カーブの乗車構図を元のRollerCoasterに合わせる

- 前回はワゴンを入口の視点から換算した固定位置（車体基準で高さ約0.086m、前方約0.301m）へ動かし、カメラはBattleCameraの追従姿勢に小さい位置補正を加えていた。元のRollerCoasterシーンはワゴンの高さ0.65m・前方0.25m・縮尺1.15で、視点は車体に取り付けてバンクを補正する構成。
- 統合版も元と同じワゴンの車体相対位置・縮尺に補間。元と同じCinemachine設定と揺れで車体基準の視点を計算し、GameSceneのBattleCameraの最終状態に位置・姿勢・画角を補間する。乗車中は車体の更新後に同じBrainを更新し、出口で通常の更新方法へ復帰。元の仮想カメラは計算用に使い、撮影はGameSceneのMain Cameraで継続する。照明はステージの設定を使う。
- 起動済みUnity 6000.3.23f1でRollerCoasterとYasuda_GameSceneを試走し、進捗約16%・23%のカーブを撮影。両方でワゴン座標は(0, 0.65, 0.25)、画角はそれぞれ73.797度・73.474度で一致。車体基準の視点実測差は約3cm以内。統合版の乗車状態1231フレームは表示カメラ・仮想カメラの切替0。終点で画角60度と通常ワゴン位置に復帰。照明の明るさは両シーンで異なる。比較画像とログは `Logs/YasudaCoasterParity`。口の命中は検証用に実行し、中盤は3倍速。タブレット実機は未確認。fetch後の追跡先との差は0/0。

## 2026-11-30　コースター出口でカメラとワゴンを復帰

- 試走UIとデバッグ入力をShowDebugControlsに統一。Yasuda_GameSceneの統合走行で左上のCourse sequenceを非表示にした。
- 元のRollerCoasterシーンのRide Wagon Foregroundとカメラの位置関係を使い、同じワゴンモデルの見た目を乗車中だけ補間。通常ワゴンの表示用Transformだけを調整する。カメラとワゴンは入口3mから9mかけて乗車用へ移行し、終点まで残り10mから9mかけて通常へ戻る。終点でカメラ補正を解除する。
- 起動済みUnity 6000.3.23f1のPlay Modeで口の命中イベントを検証用に呼び、乗車から終点まで確認。入口のカメラ補正・ワゴン移動は0。乗車中は補正全量、残り5.43mで補正約49%、残り0.79mで補正0かつワゴンの位置・縮尺は通常値。終点到達、カメラと画角切り替え0、デバッグ表示無効を確認。中盤は3倍速、入口・出口は通常速度。画像と計測は `Logs/YasudaCoasterExit`。タブレットからの実発射は未確認。fetch後の追跡先との差は0/0。

## 2026-11-30　同じBattleCameraにコースターの揺れを合成

- 既存のGimmickSplineCameraShakeは揺れ呼び出しがコメントアウトされている。統合コースターでは既存のSwitchPointから乗車処理を開始し、RollerCoasterCameraMotionの距離・区間・着地判定を使う。Cinemachineの最終段で既存BattleCameraにカメラ位置、走行の小揺れ、バンク、制動時の前傾、板の衝撃、落下、着地の揺れを加える。Main Camera・仮想カメラ・画角・照明の切り替えは行わない。
- 入口から3mは補正ゼロ。そこから9mかけて乗車位置を約35cm上、6cm後ろへなじませる。距離と位置は同じコンポーネントのInspectorで調整できる。
- Unity 6000.3.23f1の描画ありPlayで、標準開始位置から口の命中イベントを検証用に実行して終点まで走行。3m未満の145フレームは補正の重み0。12mで位置補正が全量になり、乗車後1629フレームでカメラと画角の変更0、乗車灯は無効。制動の重み1、落下・着地揺れ最大5.92度、着地1回、完走を確認。13m以降は3倍速、タブレットからの実発射は未確認。記録は `Logs/YasudaCoasterMotion/result.txt`。fetch後の追跡先との差は0/0。

## 2026-11-30　口の前後で同じ視点・照明を使用

- 前回の2秒の乗車視点補間と、Ride Headlight・Ride Near Fill・霧・Volumeの切り替えを統合シーンの進入処理から撤去。Ride HeadlightはLightShaftEmitterの散乱値20を持つスポットライト。口の先のSwitchPointは、通常トロッコの走行とコースの演出だけを起動する。ステージのMain Camera・BattleCameraと照明を使う。
- Rails Before Fallの手前に、元のRailStraightメッシュと同じ材質で3.034mのMouth Approach Railを追加。口の前から有効で、元のレール端に揃えて配置した。
- 起動済みUnity 6000.3.23f1で標準開始位置から口まで走行し、検証用に既存の口の命中イベントを呼び出した。入口の前後で同一Main Camera・同一BattleCamera・画角60度、Ride Headlightは非アクティブ。入口で車体が延長レールの範囲内にあり、口の手前・通過中・通過後の画像でレールが車体下へ続くことを確認。乗車後の1550フレームでカメラと画角の変更0、対向車5台・天井2枚・終点到達を確認。入口後は3倍速。結果と画像は `Logs/YasudaCoasterSameView`。タブレットの実際の発射による通し確認は未実施。

## 2026-11-30　Yasuda_GameSceneのコースター入口を連続化

- 口の先の既存SwitchPointから同じトロッコを接続。走行中の位置・向き・傾きからコースターの最初の曲線を作り、進入速度を引き継いで最初の区間でコースターの速度へなじませる。接続後の走行距離を元のコースの進捗へ換算し、Storyboardの対向車・天井・制動・落下・着地に使用。着地時の位置固定も接続済みスプライン上に変更した。
- Main CameraとAudioListenerを使い続け、同じCinemachine Brainで通常視点から乗車視点へ2秒で補間。照明・霧・ステージ用Volumeも徐々に移行し、統合版は通常トロッコの外観を使用。担当シーンの入口設定で有効化。
- Unity 6000.3.23f1の検証コピーを描画ありでPlay。踊り場の通常開始位置から口の前まで走り、停止後は既存の命中イベントを検証用に実行した。60fps計測で進入フレームは同一Main Camera、視点移動1.02mm、回転差0.0030度、画角差0.0021度、車速は前後とも1.00m/s。入口の前後を描画でも確認し、その後は3倍速の試走で対向車5台、天井2枚、着地1回、終点到達を確認。結果と画像は `Logs/YasudaCoasterEntry`。
- シーン単体起動時に従来のPlayerController.OnEnableとBunki.Updateの例外を記録。ロビーからの通信やタブレットを使った通しプレイは未確認。fetch後の追跡先との差は0/0。

## 2026-11-30　Yasuda_GameSceneのコースター入口を調査

- 作業ツリーの `Yasuda_GameScene.unity` は、`81e4c43` にある `4_Bunki_Integrated.unity` とGit blobおよびGUIDが一致。作業ツリーでは旧統合名のSceneと.metaが削除され、Yasuda名のSceneと.metaに置き換わっている。fetch後の追跡先との差は0/0。通常のBookServerLobbyは引き続きMain_Game_Scene_Betaを参照している。
- 口の先の `RollerCoasterStageEntry.Enter` は通常トロッコを使ったまま専用の描画一式と試走を有効化する。試走開始時に既存カメラ・Cinemachine Brain・AudioListenerを停止して専用カメラへ切り替え、`Restart` で `SetSpline(..., true)` と `ApplyPose` を実行して車体の位置・姿勢と速度を乗車開始値に更新する。照明も乗車開始時に変更される。
- 案は通常トロッコとMain Cameraを走行中も使い、入口の位置・接線・上方向・速度をつないで、ギミックスプラインを演出の起動点にすること。既存の通常分岐用Switchは別スプラインへ移っている間に走行距離と姿勢を更新しないため、この入口の連続走行には接続軌道または連続移行処理が必要。既存のStoryboardから速度曲線・バンク・対向車・板・天井・落下・着地の処理を再利用する。今回は静的調査のみでシーンや実装は未編集。入口前後のフレーム比較と通し試走は未実施。

## 2026-11-29　Gameビューで第3分岐からコースターの終点まで確認

統合シーンの通常の開始地点は踊り場。試走時だけ通常トロッコを分岐手前に配置し、Input System に数字3の入力を送り、第3ルートの前後のスプラインを通過した。最終試走は通常速度。踊り場で停止して正面に照準が出た時に Game ビューへ上矢印を入力し、魔法弾の発射、口の開放、出口への進入、コースター終点への到達を確認した。

修正前はステージの霧や光の設定が乗車視点にもかかり、中央が白く飛んで対向車や警告板が見えなかった。統合版の乗車カメラをステージ用 Volume の対象から外し、乗車中は元シーンと同じ霧色を使用。ダクト内まで届いていたステージの紫色の方向光は乗車時に消し、演出終了処理で状態を復元する。

元シーンと修正版で走行率2%、40%、52%、62%、75%、90%、94%、98%、終点の画像を記録。レール、対向車、警告板、着地後の暗転が見えることを照合した。両シーンともコースター開始から終点まで AudioListener のサンプル出力ピークは0。比較できる効果音は検出されなかった。画像と計測値は作業PCの Logs/visible-*、比較画像は Logs/ride-visual-check.jpg。

## 2026-11-29　口のドア経由の通し試走

第3分岐の終点で通常トロッコが止まっていた。終点の既存イベントから `RollerCoasterStageEntry.EnterLanding` を呼び、同じ車体を `Sp_Odoriba` に引き渡すよう修正した。コースター用カメラに MainCamera タグも設定した。

Unity Editor の描画なし Play Mode で分岐直前から第3ルートを選び、口のドアの停止位置で命中イベントを入力した。踊り場、口のドア、コースター入口、終点まで車体インスタンスが同じことを確認した。60 fps 固定で元シーンと比較し、コースター開始から終了までは両方とも4061フレーム。2回目の天井と1枚目の板は統合版が1フレーム早く、他の計測イベントは一致した。描画・音声と手動照準の確認は残っている。単独起動直後に PlayerController.OnEnable と Bunki.Update の例外を記録した。

## 口のドアを通った通常トロッコでコースターを走行

- `4_Bunki_Integrated` の入口のHitDataで通常トロッコを識別し、既存の乗車シーケンスを起動する。コースター走行とカメラ揺れの参照先を通常車両に統一。専用カメラ、照明、車体手前の表示を通常車両の子にまとめ、入口で表示する。速度・落下・対向車・着地は同じ車両のスプライン上の進行距離に従う。
- シーン内のローカル参照に欠落・重複がなく、走行とカメラの車両参照が一致することを検査。通常車両へ変更後のPlay Mode完走は未確認。

## 分岐後の口のドアとコースターの位置合わせ（2026-11-29）

- `4_Bunki_Integrated` の `MouthTarget` は扉のアニメーションを再生し、`Sp_Odoriba_Jet` への切り替えを有効にする。出口レールは分岐で動く `Room4_Odoriba` の子だが、コースター全体はシーン直下に固定されていた。
- 起動時にコースター全体をワールド位置を保って踊り場の子にする。分岐選択や部屋位置の復帰で出口と乗車コースが同じ量だけ移動する。シーンの参照とイベント経路を静的に確認。分岐操作からドアを開いて乗り込む通しプレイは未確認。

## Araiの4_Bunkiとコースターレールを統合（2026-11-29）

- レール入り版は `origin/MS-168/Feature/Connect` の `Assets/Arai/Scene/Stage/4_Bunki.unity`。`20c810b` の踊り場・分岐を含む `a6a871f` を基に、踊り場アニメーションと発光デカールが加わった先端 `aae49b0` を `Assets/YasudaHaruto/Scenes/4_Bunki_Integrated.unity` へ新規GUIDで複製した。変更版の `OdoribaAnim.anim` と `Animator/Anim.controller`、`Texture/Decale.controller`・`Decale.anim`・参照PNGは `Assets/YasudaHaruto/Data/BunkiIntegration` 内に新規GUIDで複製し、必要な参照だけ付け替えた。
- `Sp_Odoriba_Jet` の乗り換え地点で通常車両を停止し、コースター車両とカメラを起動する。走行前からレールの表示は有効で、試走用のPause・Restart入力と表示は統合シーンで無効。Arai原本、共有シーン、ビルド設定は未編集。
- Unity 6000.3.23f1の独立した検証コピーで、分岐・踊り場・デカールの読み込み、Missing Scriptなし、通常車両の当たり判定からコースター視点に切り替わって実際に発進することを確認。入口のレール位置差は約4cm。通常入口からの通しプレイ、最終区間の出口接続、タブレット通信は未確認。シーン単体起動時に本サーバーとPlayerControllerの初期化順による例外を検出。fetch後の追跡先との差は0/0。

## UnityメニューからPCゲームをやり直す（2026-11-29）

- PC側のUnityでゲームをPlay中に `Tools > YasudaHaruto > Restart PC Game Session` を実行すると、現在のシーンを読み直す。ロビー待機中、Play停止・一時停止中、再ロード中は利用不可。操作入口はEditor専用で、シーンへのボタン配置は不要。
- 通信本体と登録済みのプレイヤー枠を維持し、獲得済みページと詠唱選択状態を初期化。プレイIDを既存の開始通知の直前に配信する。本側は同一プレイへの再接続では状態を維持し、新しいIDを受け取ったときだけBookSceneを読み直す。古いタブレット版で開始通知は受信できるが、本の自動初期化にはタブレット版の更新が必要。通常のPC停止時は切断を通知し、強制終了時は通信のタイムアウト後に既存の再接続が動く。
- Unity Play ModeのローカルUDPで、メニュー実行、PCシーン再ロード、接続維持、同一プレイへの再接続、新サーバーへの自動再接続、実際のBookSceneで取得ページが初期ページに戻ることを確認。PC側はBookServerGameで検証。本番シーンとタブレット実機2台での組み合わせは未確認。fetch後の追跡先との差は0/0。

## PC・タブレットのデバッグ再開方法を調査（2026-11-29）

- 同じ接続先とプレイヤー枠への自動再接続は実装済み。開始通知と取得ページの再配信は現行サーバーのセッションを対象とし、PC側が新しいプレイを始めたことを本側へ伝えて初期化する処理は確認できなかった。
- PC側のデバッグ用「最初からやり直す」操作で、接続を維持してゲームシーンを再ロードし、タブレットの本も初期化する案。PC停止後の復帰には既存の再接続を使い、同じプレイへの再接続と新規プレイをセッションIDで区別する。今回は静的調査のみ。PC停止・起動後の実機挙動は未確認。fetch後の追跡先との差は0/0。

## 付箋をページのめくりに追従させる（2026-11-29）

- 付箋ごとに背からの距離を固定し、左右に移っても同じ距離を保つ。表紙を閉じると本の上端から出る先端だけが見え、開くにつれて絵柄まで見える。クリックすると目的の見開きまで1枚ずつ高速でめくる。
- めくっている付箋は描画中の折り目に合わせて移動・回転する。共有レンダラーの折り目・方向・表紙情報をキャッシュしたリフレクションで読み取る。共有側のフィールド名が変わった場合は固定表示に戻るため、レンダラー更新時に確認する。
- BookSceneのPlay Modeで表紙を閉じたときの隠れ方、往路と復路のめくりへの追従、左右で背からの距離が揃うことを確認。fetch後の追跡先との差は0/0。先行差分を保持。

## 付箋を本の左右のページに配置（2026-11-29）

- 現在の見開きを境に、前のページと現在の付箋は左、後ろのページは右の上端に重ねる。各側はID順で、ページ数が多い場合はその側の幅に収める。表紙はすべて右、裏表紙はすべて左。めくりが確定した時点で左右を更新。
- BookSceneのPlay Modeで表紙0/10、見開き5で5/5、見開き2へ戻って2/8を確認。見開き5はGameビューの画像も確認。発射・汚れ・速度に関する先行差分を保持。Git fetch後の追跡先との差は0/0。

## 本の上にページ移動の付箋を追加（2026-11-28）

- BookSceneで所持ページ順に付箋を表示。呪文はルーンの軌跡、お化けは既存のページ絵の中央を使用。追加取得後は所持一覧に合わせて更新。
- 付箋からは閉じた本を開き、目的の見開きまで順番に早送りする。既存の描画とキャプチャを再利用し、通常めくりは従来設定。ルーン操作やページ編集中、4番目の汚れで移動が止まる場面では受付を制限。
- Unity Play ModeでUIレイキャストとクリックを通し、1→2→3→4→5、4→3→2の順、初回約1.47秒（表紙・撮影を含む）、取得後の付箋一覧更新を確認。タブレット実機は未確認。fetch後のMS-176/Feature/Vibrationと追跡先は0/0、先行差分を保持。

## 汚れを1往復で落とし本のめくりを高速化（2026-11-28）

- BookSceneの汚れ設定Rubの必要距離を短辺4本分から1本分へ変更。残り濃さ15%で消去するため、実効距離は短辺の85%。汚れの中を短辺の約半分ずつ往復する操作を想定。透明部分は擦り距離に含めない。
- BookSceneの自動めくりは0.75秒から0.375秒、ドラッグ解放後の補完速度は4から8ページ幅/秒。手動ドラッグの追従とフリックの入力しきい値は従来設定。
- Unity Play ModeのBookObstacleRuntime COMPLETE。ページ遷移と、追加直後の4番目の汚れが往路では薄くなり、復路で消えてルーン入力が戻ることを合成ポインターで確認。実機の操作感は未確認。Git fetch後のMS-176/Feature/Vibrationと追跡先は0/0。先行のクールダウン削除差分を保持。

## 本の魔法発射後のクールダウンを削除（2026-11-28）

- MS-176/Feature/Vibrationで作業開始時の変更なし。fetch後の追跡先との差は0/0。BookSceneの5秒待機、発射後の暗転、ページへ戻ったときの待機再開を削除。発射確定時に入力を即座に次のルーンへ戻し、発射・即時発動の演出は継続する。関連するInspector設定と参照のない専用シェーダーを整理。
- このPCのUnity 6000.3.23f1をバッチ起動してコンパイル成功。RuneFeedbackで同じ魔法を待ち時間なしで2回発動し、方向別入力も確認。BookSceneのRuneSpell Play ModeはCOMPLETE。合成ポインター入力で発射直後の再入力可、飛行・即時発動の演出、入力ブロック時の動作を確認。タブレット実機での確認は未実施。

## ページを視点の後ろまで通す（2026-11-27）

- 水平取得演出で、接近と吸い込みを重ね、手前の到着点を通過した後も速度を引き継いでカメラの後ろまで飛ばす。紙面全体が視点の後ろへ抜けてから取得する。Beta Play Modeで廊下入口から置きページを回収し、等倍のまま視点を通過してID 1が取得されたことを確認。記録は `Temp/BetaPaperPassThrough`。

## Betaでページをトロッコの本の上に通す（2026-11-27）

- 開いた紙面の下端と波の振幅を考慮し、接近時にトロッコのモデル上端を基準に軌道を持ち上げる。画面下側にも紙の縁の余裕を設け、等倍のまま吸い込む。Beta Play Modeで廊下入口から実際の置きページを近接回収し、取得直前に紙の下端がトロッコの上端より2.5cm上にあることとID 1の取得通知を確認。画像は `Temp/BetaPaperClearance/arrival.png`。

## 廊下のページが遠くから飛んでくるよう調整（2026-11-27）

- Betaの置きページの回収開始距離を4mから5mに変更。水平飛行は開いた地点を基準に進み、接近区間の前半から徐々にカメラ移動へ追従させる。吸い込み点に達した時点で取得。設定とコードを静的に確認し、調整後のPlay Modeは未確認。

## 開き終わった向きのまま飛ぶ（2026-11-27）

- 水平取得演出で、開き切ったフレームから飛行へ移る。飛行中のページ全体の向き補正を外し、開いたときの向きで紙面の波だけを動かす。コード差分を確認し、今回の調整後のPlay Modeは未確認。

## Betaの置きページと吸い込み位置を下げる（2026-11-27）

- 寝室出口の置きページを15cm、敵ドロップの着地点を12cm下げた。吸い込み点を画面下端から30%の高さから27%へ変更。Beta Play Modeで直接ドロップを発生させ、落下距離0.50m、到着高さ27%、ID 3の取得を確認。Gameビューでは紙の中心が本の上に見え、等倍のため手前の縁は本の輪郭に一部重なる。

## 吸い込み中もページを等倍にする（2026-11-27）

- 水平取得演出の縮小を外す。Beta Play ModeでID 3のドロップを直接発生させ、吸い込み中は等倍を維持し、カメラからの奥行きが0.963mから0.500mへ減少して取得された。Gameビューの紙面を確認。記録は `Temp/BetaPaperFullSize`。

## 開き終わりの紙面差し替えを廃止（2026-11-27）

- Beta と `Yasuda_GameScene` の水平取得演出で、開き終わりの BakeMesh とRenderer切り替えを廃止。元の紙面を頂点シェーダーで曲げ、飛行開始時は0.35秒かけて着地点からカメラ追従へつなぐ。紙面用マテリアルは環境光、主光源、弱い補助光でしなりに明暗を付ける。
- Beta Play Modeで検証用のID 3を直接発生させ、落下から飛行まで同じSkinnedMeshRendererを使用、波の適用と取得通知を確認。Gameビューの画像で紙面の描画と明暗を確認。敵撃破からの通しは未検証。結果は `Temp/BetaPaperLighting`。

## 走行中もページが画面手前へ近づくよう修正（2026-11-27）

- 開き終えた地点を飛行開始時のカメラ座標で記録し、カメラ更新後の LateUpdate でページを手前へ補間する。開始時の位置と角度を引き継ぎ、元の大きさで接近してから、画面下寄りへ吸い込む間だけ縮小。吸い込み時は遠近による見かけの拡大も補正する。
- Beta の Play Mode で直接発生させた ID 3 を、トロッコが11.88m走る間に計測。飛行開始時の位置差0.0000m、113サンプルで奥へ戻る動きと吸い込み中の見かけの拡大なし、0.829m前方で等倍、取得通知を確認。画像と計測は `Temp/BetaPagePickupMotion`。敵撃破からの通しは未検証。

## Betaでページの接近と吸い込みを確認（2026-11-27）

- `Assets/Main/Main_Game_Scene_Beta.unity` の RoutePageRewards を水平飛行に切り替え、シーンの描画用 Main Camera を明示参照。画面中央付近へ入り、等倍のままカメラの約0.9m前方まで接近してから、最後の0.9秒で縮みつつ画面下寄りへ吸い込む。
- 起動済みの Unity 6000.3.23f1 で Beta を Play Mode にして、検証用に ID 3 を Drop から発生させた。Gameビュー画像でワゴンより上の紙面を確認。接近時のカメラ奥行き1.547mで縮小率1.000、吸い込み中0.743mで0.634を記録し、PageArrived の ID 3 通知まで確認。実敵の撃破経由とタブレット実機は未検証。計測と画像は `Temp/BetaPagePickupCheck`。

## 紙面をしならせて手元へ吸い込む取得演出（2026-11-27）

- `Yasuda_GameScene` のページは着地後に水平のまま開き、開いた紙面の頂点を動かして波打ちながら接近する。最後の0.55秒で縮み、カメラの0.5m前方の画面下寄りに吸い込まれて取得する。旧シーンの設定は既定値で維持。Play Modeでの見え方は未確認。

## 取得前に開いた紙面を見せる（2026-11-27）

- `Yasuda_GameScene` で到着後の最終姿勢をカメラ前方に0.45秒間保持してからページを取得する。設定と取得処理の順序を静的に確認。Play Modeは未確認。

## ページの到着点をカメラに近づける（2026-11-27）

- `Yasuda_GameScene` の Camera Arrival Distance を0.85mから0.5mへ変更。設定値を確認し、Play Modeでの見え方は未確認。

## ページが縦に起きる速度を調整（2026-11-27）

- 紙面を起こす区間を飛行の最後の0.75秒に設定。距離に応じて回転が急に進む補間をやめ、開き切ってから水平に飛ぶ時間を最低0.15秒確保する。Play Modeは未確認。

## ページを水平に飛ばして手元で起こす（2026-11-27）

- `Yasuda_GameScene` のページは紙面を上にして接近し、開いた後は上下5cmと前後4度で軽く波打つ。カメラ前方0.85mへ向かい、到着点の手前で紙面をカメラへ向けて取得する。設定とコードを静的に確認。Play Modeは未確認。
## BookSceneの旧左ページ暗転を停止（2026-11-26）

- ユーザー報告の発射後に左ページだけ暗くなる表示を調査。BookGameBootstrapがRunePageViewへ左側ルーンImageを渡す旧クールダウン表示と、UpdateBookCooldownDimによる本全体の暗転が併存していた。
- BootstrapのConfigureCooldownImage接続を撤去。本全体の暗転とクールダウンの時間・入力制限は維持。RunePageViewは画像取得コールバックが未設定なら旧演出コンポーネントを生成しない。既存の旧演出クラス・検証用APIは保持し、Scene・Prefabは変更していない。
- 現行RuntimeソースをUnity同梱Roslyn・Bee参照で別出力コンパイル成功（既存警告5件）。Play Mode・実機の表示確認は未実施。Git状態確認は親リポジトリのパス解決エラーで未確認。


## ルーン成功後の魔法プレビュー設定場所を調査（2026-11-26）

- Resources/RuneSpell/BulletPreviews.assetのBulletsへMagicBulletController付きPrefabを登録する構成。各PrefabのMagicData参照がページの魔法と一致したものを選び、直下のVisualだけを複製・撮影して本に表示する。現在の登録はMagicBulletClose／Fire／Ice。INSTANTや未登録・Visualなしは弾プレビューを表示しない。コード・アセット参照の静的調査のみ。実装変更なし。
- Git状態確認・fetch・追跡先比較は親リポジトリパス解決エラーで未確認。


## 寝室出口の置きページを手前から回収（2026-11-26）

- `Yasuda_GameScene` の置きページ（ID 1）の回収開始距離を1.4mから4mへ変更。既存のトロッコの近接判定を使い、4m以内に入ると飛行を開始。取得の確定は到着時。Inspector設定を静的に確認し、Play Modeでの開始位置は未確認。

## ページが開いてから紙面を向ける調整（2026-11-26）

- `Yasuda_GameScene` では、ページがカメラ前方へ移動しながら開き、開き切った後に約0.2秒で紙面をカメラへ向ける。残りの移動で上下に1周期だけ波打ち、片振幅を0.28mから0.05mに縮小。到着時に既存の取得処理を行う。シーン設定と差分を静的に確認し、Play Modeでの見え方は未確認。

## 分岐シーンのページ取得演出調整（2026-11-26）

- ユーザーが敵撃破でのドロップを確認。開く動きと飛行が速く、到着先が視点から外れるとの報告を受け、現行名の `Yasuda_GameScene.unity` で開く速度を0.6倍、飛行を最低3.2秒に設定。到着点は実際のMainCameraの1.65m前方（画面中央より少し下）を毎フレーム追う。
- 道中の近接判定は車両位置を使用。共有コードの既定値で他シーンの従来設定を維持。MainCameraタグとシーンのInspector値を静的に確認。調整後のPlay Modeは未確認。

## Kaito分岐シーンへのページ報酬統合（2026-11-26）

- MS-166/Feature/GetPage の 3c23993 を基点に、`Assets/WatanabeKaito/Scenes/Kaito_BunkiScene.unity` を `Assets/YasudaHaruto/Scenes/Kaito_BunkiScene_PageRewards.unity` に新規GUIDで複製。fetch後の追跡先差分は0/0。複製元と共有設定、既存のhatake差分を保持。
- ミニお化け1戦目の撃破で ID 3、2戦目の3体全滅で ID 6、マエストロ撃破で ID 4。既存の出現・停止・再発進イベントにページ報酬を接続し、B/Cは命中と死亡位置を設定済みの担当側Prefab Variantを参照。時間切れの敵は後続戦闘で再開されないよう、複製側の対象戦闘だけアクティブ一覧から外す。鍵お化けと群れお化けの既存戦闘を維持。
- 寝室出口から廊下へ約5mに ID 1 を配置。取得半径1.4m。敵ドロップは0.42秒の落下後に開きながらトロッコへ飛び、既存のBookNetworkServerへ送信する。Inspectorの設定箇所は PAGE_PICKUP_INTEGRATION.md に記載。
- Scene内の新規参照、報酬ID、停止イベントと複製元の差分なしを静的に確認。Unity 6000.3.23f1 のバッチ起動は終了コード -2147483645 で、詳細ログが出る前に終了。Play Modeでの通し動作とタブレット実機は未確認。

## ノートPCへの引き継ぎ（2026-11-26）

- 本編への統合前に [PAGE_PICKUP_INTEGRATION.md](PAGE_PICKUP_INTEGRATION.md) の「ノートPCで作業を再開する」「本編シーンへ反映するときの確認順」を参照。Git fetch後、MS-166/Feature/GetPageと追跡先は0/0。ページ取得の資産は作業ツリーにあり、ノートPCへ移す際はシーン・コード・Page素材と.metaを含める。今回の変更は資料のみ。

## ページ確認シーンをAlphaの一人称プレイへ差し替え（2026-11-26）

- 前回のPagePickupDemoのパスとGUIDを使い、Main_Game_Scene_Alpha_PageRewardsの作業ツリーを複製して差し替え。Alphaのマップ・トロッコ・一人称カメラ・敵・戦闘停止・戦闘再開・魔法弾を流用。複製元および共有Sceneを編集せず、Git fetch後のブランチと追跡先は0/0。
- 確認シーンのSpaceボタンはMagicBulletManagerの既存弾を近いミニお化けへ発射。Fは走行中に寝室出口手前へ進む確認用操作。報酬判定はPageRewardBattleおよびRoutePageRewardsを使用。到着したページIDを左上に表示。
- 確認シーンだけFPSCameraの高さをPrefab標準の0.273mにし、置きページを廊下約5mの位置に設定。紙面が画面に収まるよう到着点と明るさを調整。接近判定は車両位置、飛行の到着点はカメラ前方。ページ落下の時間とローカル表示は確認シーンの設定。本編側の既定値は以前の動作を維持。PAGE_PICKUP_INTEGRATION.mdを新しい構成へ更新。
- 親Prefabで命中受信が欠けていたB/Cは、MiniGhostB/C_PageRewardsを親にしたPagePickupDemo専用VariantへHitReceiverControllerを追加し、OnMiniGhostHitにつないだ。Play Modeで既存魔法弾を発射して2戦をクリアし、寝室から廊下へ走行してID 3→6→1を取得。別試行でFからID 1のみの取得を確認。一人称Gameビューで撃破後の紙、廊下の置きページ、開きながらの回収を確認。

## ページの落下と道中回収を確認する専用デモ（2026-11-26）

- Main_Game_Scene_AlphaとMain_Game_Scene_Alpha_PageRewardsのScene資産を編集せず、Scenes/PagePickupDemo.unityを追加。ミニお化けAへの練習弾と門を通過するトロッコを別々に操作できる。撃破報酬ID 3と道中ID 1を取得すると画面に表示。
- RoutePageRewardsの共通飛行を使用。デモ専用設定で紙を拡大し、固定カメラに向け、敵の位置から落下して一拍置く。PageArrivedでローカル表示する。本編のDropの即時飛行とBookNetworkServerへの送信は既定値で維持。
- 作業手順、落下と近接判定、検証用設定、本編のInspector参照とID登録をPAGE_PICKUP_INTEGRATION.mdに記載。Git fetch後のブランチと追跡先は0/0。前回分の未コミット資産と既存のhatake差分を保持。
- Unity Play Modeで練習弾から敵の死亡、モデルの関節変化、ID 3の到着、門通過後のID 1の到着を確認。敵を生存させた別試行でもID 1を取得。Gameビューの紙面と2つの取得表示を画像で確認。

## Alpha複製へのページ報酬統合（2026-11-26）

- MS-166/Feature/GetPageのd28539aを基点に、Assets/Main/Main_Game_Scene_Alpha.unityを担当Scenes/Main_Game_Scene_Alpha_PageRewards.unityに複製。複製側で旧形式の敵出現設定を現行のBattleData／EnemySpawnManagerへ移し、開始地点を寝室レールの21.7mに設定。各戦の停止と開始を同じイベントにまとめ、ボス戦後は廊下の停止点から再開する。
- 初期ページはBookSceneのID 2（落とす）と5（ボールを投げる）。複製シーンでは寝室レールから廊下へ移った直後にID 1（閉める）、ミニお化け1戦目の1体撃破でID 3（火をつける）、2戦目の3体全滅でID 6（枕を投げる）、マエストロ撃破でID 4（バリアを張る）。最後に撃破された敵の位置から1枚だけ出す。
- Assets/pageのモデル・テクスチャ・Take 001を使用。道中は1.4m以内への接近で開始。1.3秒の開きながらの直進と0.5秒の上下1周期の後にトロッコへ到着し、既存の獲得通信と本のID順挿入・自動めくり・金色演出につなぐ。
- MiniGhostB/Cの専用Prefab Variantで、元Prefabの死亡パーティクル位置参照漏れを修正。原本はAssets/WatanabeKaito/Prefabs/Enemy/MiniGhost/MiniGhostB.prefabとMiniGhostC.prefab。両 Variant はParticleOffsetTransformの追加・割り当てのみ。コピー元Scene、共有設定、他担当資産への変更なし。
- Unity 6000.3.23f1のPlay Modeで寝室から走行し、撃破処理を検証コードから起動。2戦目の1体だけでは報酬なし、全滅後に報酬あり、道中取得とマエストロ後の走行再開、両プレイヤー枠への実ローカルUDP送信（3→6→1→4、全て演出あり）を確認。別試行で1戦目が時間切れでも報酬が出ず、2戦目へ進むことを確認。タブレット実機2台は未検証。

- BookSceneに残っていたPageDatabaseの参照GUIDでBookPageDatabaseを復旧し、既存ID 1〜7を登録。BookSceneのローカルUDP検証で初期一覧2・5、ID 3の一度だけの挿入、一覧2・3・5とID 3への自動めくりを確認。既存の獲得演出を使用。

## Pageモデルによるページ取得の事前調査（2026-11-25）

- 既存BattlePageDropsは敵ID→PageId、仮の泡の着地／回収、到着時のAcquirePageForBothを実装。保存済みScene／Prefabや実戦からの接続は見つからず、検証メニューからの呼び出しを確認。敵／群れの撃破確定と道中の近接取得に共通の飛行演出が必要。
- Assets/pageにpage_mdl.fbx、page_anim.fbx、page_base.pngあり。Prefab等からのGUID参照は見つからず。Unity上のクリップ再生とトロッコへの飛行は未検証。
- 既存の獲得通信とBookInventoryのID順挿入、対象見開きへの移動・獲得演出を再利用できる見込み。対象Sceneとページ割当、群れの全滅判定、追加演出の詳細は確認待ち。
- Git fetch後、MS-166/Feature/GetPageと追跡先の差分は0/0。Assets/page一式は未追跡、hatakeのnumber.png.metaに既存差分あり。今回は静的調査と本記録のみ更新。

## フォルダ整理：未使用12資産を復元可能な状態で隔離（2026-11-25）

- ユーザー指定：現状をほぼ完成とし、ジェットコースター以外も含め担当フォルダ内の未使用物を整理。対象はAssets/YasudaHarutoのみ。他担当・共有設定・既存差分は維持。
- Unity AssetDatabaseで担当382資産を調査。プロジェクト全体の他担当資産、担当の全7Scene、Resourcesを起点とした依存に加え、Editorツール、C#型依存、反射用型名、文字列パス、Shader.Find、AssetBundle/GUID文字列を確認。未参照候補42点のうち、フォント・本の素材・動的パスで再生成に使うDuctColor等30点は維持。候補が出たことだけを理由に素材を削除しない。
- 旧Prefab4点（BookModelStage/OldBook/SpiderWebSpit/Target）、未使用コード5点（BookTargetMotion/PageNavigationDirection/PageNavigationInput/RuneParticleGraphic/SpiderWebSpitEffect）、SpiderWebSpit.shader、GraySprite/Broken Track Darknessの2材質をBackups~/Unused-20261125-162900へ隔離。全.meta・元の相対パス・GUIDを保存、全24ファイルのSHA256一致を確認。完全削除なし。manifest.jsonとREADME.mdに一覧・復元手順を保存。過去バックアップも維持。
- 調査用YasudaAssetUsageAuditを担当Editor配下へ追加。Temp/YasudaCleanupのexport/verifyリクエストからUnityの依存とGUIDを検証。コード依存の保守的な解析はTemp内のRoslyn補助で実施し、ランタイムには追加しない。
- 起動済みUnityで整理後のRuntime/Editorコンパイル成功（16:29）。残した370資産とGUID、全ネイティブ依存が維持され、新たなシリアライズGUID欠損なし。本のScene/Prefab/魔法通信の参照を保持。本の実機・通信動作の再実行は未実施。
- 整理後に現行コースのPlay Mode検証を実施しCOMPLETE。全11区間、5台の可視/近接通過、滑らかなバンク（最大44.85度/秒）、3枚の破壊/飛散/9.50度の衝撃、落下2.29度/着地7.57度のシェイク、Pause/Resume、着地復帰、ゴール、Restartの全復元がPASS。実行時Errorなし、視点と相手車体の最小余裕0.456m。検証後は編集モード。依存調査・検証結果・実走ログを隔離フォルダへ保存。
- Git状態確認済み。Git全体のdiff --checkは既存RollerCoaster.unityのUnity生成空値行の末尾空白を検出。整理のためのScene再保存・機械的な空白変更はしない。Commit/Push等は禁止方針のまま実行なし。

## 整理前の完成状態：直線入口・落下シェイク・交差の最終調整（2026-11-25）

- 板の直線を延長する際、入口ノットの出る接線だけが変わり入る接線が残っていたことを修正。両接線を同一直線上へ揃え、全11マーカー/遭遇位置/速度キー/落下終端を旧新ノット座標で再対応。入口の接線段差は7.2949度から0度。直線をさらに延長しない。
- 再生成で検出した傾斜する交差室の天井/壁の隙間も修正。床から一律に垂直6m上げるのではなく、各ポートの実際の上端頂点へ壁・屋根を接続。全囲いのRaycast検査がPASS。
- 空中専用シェイクを追加し、落下縦揺れ1.8倍、着地回転8/1.4/2.2度・沈み込み0.3m・継続0.7秒へ。Pause/Restart/EndRideで時計を停止/初期化。板の衝撃と遅延バンクの補間は維持。
- 交差9/10の方向と等速を保ち、1cm刻みの全Mesh OBB検査で最小余裕5cmを狙って個別の先行距離を再調整。最終実走の非接触余裕0.054/0.057m、空中シェイク最大2.29度・着地7.58度。全11区間、5台、板/木片/衝撃、Pause/Restart、着地復帰・ゴールがPASS、実行時Errorなし。調整前のBackups~/Before-smooth-entry-fall-20261125-134528を保持。

## 最新調整：衝突主体の減速・強い衝撃・交差車の余裕を約12cmへ（2026-11-25）
- ユーザー指定：自分でブレーキをかける感覚を弱め、板への衝突で減速する感じに。衝突シェイクをより大げさに。交差トロッコをさらにぎりぎりへ調整。
- BreakthroughSequenceの直線全体にわたる連続減速を廃止。最初の接触前は通常速度のまま、各板の接触後0.9mで速度を18/13/8m/sへ補間し、板の間では速度を保つ。接触直前の基準速度は未接触地点の通常速度から算出し、Pause/RestartやEditorの任意順評価でも時計に依存しない。最終検証の速度低下は22.90→18.00、18.00→13.00、13.00→8.00m/s。停止せずに落下し、以降の重力加速/着地停止は維持。
- 先回りする前傾をやめ、3枚の接触に応じて前傾が増えるContactLeanAtへ変更。落下端での最終22度と空中姿勢への連続性は保つ。突破演出の有効な現行構成では、直線を通じたブレーキ専用の細かい振動も加えず、走行振動と実際の板の衝撃を中心にする。
- 衝突回転の基準pitch6→12度、yaw1.6→3度、roll2.8→5.5度。位置の基準X0.025→0.055m、Y0.075→0.14m、Z0.09→0.18mへ。減衰係数9→7として少し長く余韻を残す。最終実走で回転ベクトル最大9.50度、位置オフセット最大0.161mを計測。滑らかなカーブの遅延追従とは別に加算し、カーブ補間設定は維持。
- 交差9/10は右→左/左→右とほぼ等速を維持。個別の先行距離を、車体全MeshのOBBの最小分離軸余裕0.12mを狙って再計算。最終検査の最小余裕は0.120/0.135m、接触なし。手前からの視認・交差経路・板/直線/囲い/乗車車体の配置は変更しない。専用impact-timingコマンドでは板や生成Meshを再作成せず、先行距離だけを保存する。
- 変更前のSceneと担当コーススクリプトをBackups~/Before-impact-driven-20261125-133545へ保存。Editor内SceneもBefore-impact-timing-scene-*.unityへコピー。AGENTS/本記録とGit status/fetch/追跡先比較実施、追跡先差分なし。既存の本/WagonSetup/hatake/.vs等の変更、生成資産を保持。他担当/共有設定の編集、禁止Git操作なし。
- 起動済みUnityでC#/Editorコンパイル成功。接触前の減速/前傾なし、各板で3m/s以上の速度低下、板の間の一定速度、全体の正速度と減速傾向を静的検査後、全11区間を完走。5台の可視/通過、近接余裕、両天井、カメラ2案/滑らかな補間（44.87度/秒最大）、継ぎ目のない3枚の板/表示切替/飛散、増強した衝撃、木片と衝撃のPause/Resume、落下/着地停止/復帰/再発進、ゴール停止、Restartでの無傷板/文字/破片/衝撃状態の復元がPASS。実行時Errorなし。視点と全相手車両の最小余裕0.449m。
- board-debris-1.pngも目視し、強い衝撃下でも飛散した木片と次の板が見えることを確認。記録はTemp/RollerCoasterStoryboard/result.txtと画像。コードのgit diff --checkはPASS。検証後は編集モード。ユーザー自身の衝突感/ニアミスの最終体感は未確認。

## 最新調整：遅延バンクの補間強化・空間を塞ぐ継ぎ目のない板（2026-11-25）
- ユーザー指定：カーブのカメラは遅れて傾く方式を維持し、一気に傾かず滑らかに。ブレーキ板は衝突前に切れ目を見せず、もう少し空間いっぱいの大きさへ。
- CameraMotionのDELAYED_ROLLは常にSmoothDampAngleで追従し、角度差が小さい場合の直接代入分岐を廃止。Smooth Timeを0.3→0.55秒、最大角速度45度/秒へ設定。長いフレームは補間dtを最大0.05秒に制限して大きな1フレームの傾きを防ぐ。Pause中の時計停止とRestart時の角度/速度の初期化を維持。車体のバンク・経路・速度は変えない。InspectorにBank Max Degrees Per Secondを追加、初期モードはDELAYED_ROLL。
- 板はダクト断面に沿う16角形へ拡大。直径5.44m、中心高さ1.4mで、幅/高さ6mのダクトに対して約91%を塞ぐ。黄黒の外周リングと大きい「NO ENTRY」、木の支柱を保持。衝突前は1枚の閉じた板メッシュIntactVisualだけを表示し、すべての分割片を非表示。衝突した瞬間に無傷メッシュ/文字を消し、同じ輪郭を構成する破片へ切替。
- 分割片は8x8の格子を外周でクリップし、板と同じ輪郭へ組み合わせられる形状として生成。裏面/側面の木地、支柱の飛散、既存の減速/衝撃/落下は維持。Restartで無傷メッシュと文字を戻し、全破片を初期位置/姿勢へ戻して非表示にする。衝突後だけ分割線が現れる。
- 拡大画像の確認で、既定TextMesh材質が奥の板の文字を手前に重ねてしまう表示も検出。担当側Board Text shader（ZTest LEqual）とRollerCoasterBoardTextを追加し、文字へ遮蔽判定を適用。動的Font AtlasはMaterialPropertyBlockとFont.textureRebuiltで同期するため、フォント原本/他担当の文字材質は変更しない。手前の板を突破した後に次の板の文字が見える。
- 担当側のRefine Smooth Camera And Full Boardsメニューでカメラ設定と板だけを再配置。直線を再延長したり、遭遇・囲い・レール・乗車車体を再生成する処理は実行していない。通常の最終演出再生成でも新しいカメラ設定/板を使うよう共通処理化。
- バックアップBackups~/Before-smooth-camera-boards-20261125-131909にScene/スクリプト/板Data、調整前のWarning Board shaderを保存。Editor内SceneもBefore-full-boards-scene-*.unityへコピー。既存の本/乗車車体/WagonSetup/.vs/hatake等の差分を保持。AGENTS/本記録、Git status/fetch/追跡先比較実施、追跡先差分なし。他担当/共有設定の変更、禁止Git操作なし。
- 起動済みUnityでC#/Editor/Shaderコンパイル成功。板の中央から半径2.4m内を0.2m間隔でRaycastし、無傷面に穴がないこと、無傷面の幅/高さ5.3m超、破片が全て非表示であることを検査。文字の深度材質の追加後、最終版でも全11区間を完走しPASS。角速度最大44.81度/秒、実行時Errorなし。
- 3枚の表示切替/画面内の飛散/強い衝突、減速して止まらず落下、木片と衝撃のPause/Resume、着地停止/復帰/再発進、ゴール停止、Restartの無傷面/文字の復元と破片非表示がPASS。既存の5台・左右交互のニアミス・カメラ2案・天井・乗車車体もPASS。視点と相手車両の最小余裕0.459m。no-entry-approach.pngとboard-debris-*.pngを目視し、衝突前の切れ目なし・奥の文字の重複なし・破壊後の次の板の出現を確認。記録はTemp/RollerCoasterStoryboard/result.txt等。コード/Shaderのgit diff --checkはPASS。検証後は編集モード。ユーザー自身の最終体感は未確認。

## 最新実装：左右交互のニアミス・進入禁止板3枚を突破する最終区間（2026-11-25）
- ユーザー指定：交差1台目は右→左、2台目は左→右へ。等速を保ってもう少しぎりぎりに通過。ブレーキ火花を消し、直線を延長、黄黒の進入禁止板を3枚ほど突き破って木片と強いシェイクを見せ、減速するが止まれず落下する演出へ変更。
- 変更前のScene・担当コーススクリプト・生成Data一式をBackups~/Before-breakthrough-20261125-125903へ保存。実EditorのSceneもBefore-breakthrough-scene-*.unityへコピー。WagonSetup/乗車車体のユーザー調整、本の3スクリプト、hatakeのnumber.png.meta、.vs等の既存差分を保持。AGENTS/本記録とGit status/fetch/追跡先を確認、追跡先差分なし。担当外/共有設定の変更、禁止Git操作なし。
- ACTORへReverseCrossingとCrossingLeadMetersを追加。区間9は正順の右→左、区間10は同じ経路を逆順の左→右へ移動し、姿勢も進行方向へ反転。相手経路/交差室/等速の移動割合は保持。各車の全MeshのOBBを0.025m刻みで評価し、最小分離軸余裕0.28mを狙って先行距離を個別調整。最終検証の最小余裕は0.280/0.287m、速度16.96〜17.45/17.04〜17.45m/s。20m手前の遮蔽なしと約22m手前の画面内視認（2台目は左側）もPASS。
- 最後の直線のレール端と、その後の落下/着地/出口全ノットを進行方向へ30m移動。直線側の接線だけを調整し、手前のカーブ/遭遇位置を保持。全長890.695→920.669m（29.974m増）。旧/新Splineのノット座標で11マーカー・遭遇位置・速度カーブのキー・落下終端を再対応し、前後レール/受けレール/囲いを更新。単にNormalized値を流用してタイミングをずらす方式にはしていない。再適用時はStraightExtensionで延長済みと判定し、さらに30m延びない。
- RollerCoasterBreakthroughSequence/専用Editor Setup/Warning Board shaderを担当側へ追加。端の30/20/10m手前へ黄黒の斜線枠と「NO ENTRY」の板を3枚配置。幅2.4m、高さ1.65m、木の支柱付き。各板は18個の塗装板片＋2本の木支柱で構成し、裏面/破断面は木地を表示。突破すると文字を消し、全片を前方/左右/上へ飛ばして回転・重力・減衰を適用、2.4秒後に非表示。実Colliderで車体を止めず、車体先端が板位置へ達する距離判定で一度だけ発火。
- 火花コンポーネントはSceneで無効化。減速開始は端の40m手前。通常の制動に加え、各板の突破から2mで追加抵抗を滑らかに反映し、速度をゼロにせず約8m/sまで落とす。最終走行の各板突破直後は22.03/17.81/12.34m/s。端からの落下は8m/sを初速に高さ差から重力9.81m/s²で加速し上限30m/s。既存の前傾・落下の向き・着地後の停止/復帰/再発進は維持。
- 衝突ごとに約0.4秒の回転振動（基準pitch6度/yaw1.6度/roll2.8度）と最大約9cmの前後・上下・左右オフセットをCameraMotionへ加算。木片と衝突時計はPause中に止め、Restartで全板/文字/全片の位置・姿勢・可視状態と衝突状態を初期化。既存のカメラ水平/遅延モードと区別して加算。
- Editorは現在のSceneを部分更新するApply Breakthrough Finaleを提供。従来の全Build経路からも最新の最終演出を組み込むよう接続。新しいメッシュ/マテリアルは担当Data/RollerCoaster/Breakthroughへ保存し、参照中の生成資産は削除しない。直線延長や生成に失敗した場合の復元用として上記バックアップとSceneコピーを維持。
- 起動済みUnityでC#/Editor/専用Shaderコンパイル成功。初回全走行後に支柱/木地の裏面と飛散後画像を追加し、最終版で再度全11区間を完走。5台の可視/通過、両天井、カメラ2案、交差の方向/接触余裕/ほぼ等速、3枚の破壊/画面内の木片/衝突シェイク、減速の正値と単調性、空中加速、木片/シェイクのPauseと復帰、着地停止/復帰/再発進、ゴール停止、Restartの全復元がPASS。実行時Errorなし。視点と全相手車両の最小余裕0.456m。
- 通常材質のno-entry-approach.png、board-break-1/2/3.png、board-debris-1/2/3.pngを目視確認。木地の裏面と支柱を含む回転破片、次の板の露出、最終落下先のレールを確認。記録はTemp/RollerCoasterStoryboard/result.txt、straight-extension.txt等。コード/Shaderのgit diff --checkはPASS。検証後は編集モード。ユーザー自身の速度感/ニアミス/衝撃の最終体感は未確認。

## 最新調整：交差トロッコをほぼ等速へ・火花を車輪下へ戻す（2026-11-25）
- ユーザー指定：区間9/10の交差トロッコが急加速するので、ある程度等速で進む案または衝突しそうで回避する加速案へ。今回は等速案として反映。火花の不自然な発生位置も修正。
- Storyboard.CrossingParameterAtの交差手前8mからの二次加速を廃止し、40mの自車進行に対して横断経路を一定割合で進む線形式へ。現行区間の自車速度がほぼ一定なので、相手も約17m/sで一定に見える。接触回避のためCrossingLeadは3.4→6mへ設定。開始/終端の停止位置は視認する前/通過後。部屋の広さ、早期視認、横断経路、自車の進路と速度、カメラ2案を維持。
- 火花の発生点を見やすさのためのX±0.86/Y0.85/Z1.8mから、前輪下の接地点付近X±0.88/Y0.04/Z0.65mへ戻した。接地点に戻した最初の設定では車体に隠れることを描画比較で検出したため、発生点は固定し、相対上向き8〜11m/s、外向き0.1〜0.4m/s、後方0.1〜0.5m/sの短い飛散へ調整。自車速度を継承、寿命0.2〜0.3秒、粒径0.018〜0.035m、遮蔽判定は維持。車体上や前方の空中へ発生点を移して見せる方式には戻していない。旧コース用設定は維持。
- 担当内バックアップBackups~/Before-uniform-crossing-20261125-121851に直前のScene/スクリプト一式を保存。現行Sceneとの差分はm_crossingLeadとm_storyboardEmissionOffsetの2行のみであることを確認。生成Mesh・他担当・共有設定・本の既存差分は保持。Git status/fetch/追跡先比較実施、追跡先差分なし、禁止Git操作なし。
- 起動済みUnityでコンパイル成功。短いsparks-previewコマンドを追加して、Sceneの開始位置を編集せずPlay中だけ制動区間へ移動し、接地点からの飛散画像を確認。その後、最終設定で全11区間を通常走行。全5台の可視/通過、両天井、カメラ2案、早期視認、乗車車体、着地停止/復帰/再発進、Pause/Resume、ゴール停止、RestartがPASS、実行時Errorなし。検証後は編集モード。
- 交差9の速度16.94〜17.41m/s、交差10は17.11〜17.42m/sで変動3%未満（実経路の位置差と自車速度から算出）。車体全MeshのOBB検査の最小分離軸余裕は0.965/0.883m。視点と全相手車両の最小余裕0.455m。約22m手前からの画面内視認と20m手前の遮蔽なしもPASS。火花は同一フレームの非表示/片側描画の差分で左右285/54画素（320x180）の発色を確認し、通常画角画像も目視確認。記録はTemp/RollerCoasterStoryboard/result.txt、brake-sparks-visible.png、sparks-preview.txt、sparks-contact-*.png等。コードのgit diff --checkもPASS。ユーザー自身の最終体感は未確認。

## 最新調整：車体とカメラのバンク分離・直進レール・交差の早期視認・火花（2026-11-25）
- ユーザー指定の4項目を現行11区間コースへ反映。開始時にAGENTS/本記録とGit status/fetch/追跡先比較を確認、追跡先差分なし。本の暗転/取得演出の未コミット変更3スクリプトと本記録、hatakeのnumber.png.metaの差分は保持し、今回そこへ追加編集していない（本記録への追記のみ）。禁止Git操作なし。
- CameraMotionへCURVE_CAMERA_MODE（FOLLOW_CART/FIXED_ROLL/DELAYED_ROLL）を追加。連続カーブの車体姿勢と進行方向/ピッチを維持し、カメラのロールだけを水平固定または遅延追従へ分離。初期設定DELAYED_ROLL、追従のSmoothDamp時間0.3秒。連続カーブ入口/出口6mで適用範囲をなじませる。比較2案ではカーブ復帰の専用衝撃/沈み込みを重ねず、通常の走行振動・制動・着地は維持。Pause中は遅延時計停止、Restart/EndRideで基準ローカル回転と補間速度を初期化。再生中の左上「カーブ視点」ボタンで水平固定/遅延を切替可能、Inspectorから従来追従も選べる。体感の最終選択はユーザー未確認。
- 区間8のApparent Forward Routeは生成範囲を開始0/終点0（全長）へ変更し、直進できそうなレールを途切れなく表示。重複する08 Broken Rail Far Sideは当該Sceneから除去。自車の右折Splineは変更しない。再生成コードも連続レールを作るよう統一。
- 区間9/10の交差室は入口を交差地点8m手前→26m手前、出口8→10m先へ。左右の分岐ポートは経路距離3/29→1/31mへ広げ、囲いを再生成。部屋の生成はステージングで成功後に入れ替え、失敗時に現在の背景を消さない。交差車のSpan20→30m、28m手前から移動開始、8m手前以降は連続速度の二次式で加速。中央通過の先行距離CrossingLeadを2.1→3.4mへ設定し、早期視認中の移動と交差直前の車体余裕を両立。既存の2台の正面遭遇・並走・天井・全走行速度を維持。
- 現行ワゴンの火花は左右X±0.86/Y0.85/Z1.8mへ配置し、車体の縁の外側へ。相対速度は後方3〜5m/sと外向き0.9〜1.7m/s、上向き2〜3.2m/s。現行ワゴン用粒径0.018〜0.035m、寿命0.14〜0.24秒で小さく見せる。前方速度を継承するため後方へ飛び去りすぎず、遮蔽判定は有効なまま。旧コース用の位置/粒径/寿命は維持。初回画像の火花が大きめだったので、最終版は粒径/高さ/寿命を抑えて再検証した。
- 担当内バックアップ：Backups~/Before-camera-crossing-20261125-120012に調整前Scene/スクリプト/生成Data一式を保存。実際のEditor内SceneもBefore-presentation-scene-*.unityへコピー。元素材/他担当/共有設定は変更しない。レールMesh1個、囲いMesh1個、天井Mesh2個を新規生成し、既存参照資産は削除しない。
- 起動済みUnityでC#/Editorコンパイル成功後、現行検証を2回実行。最終版で全11区間完走、5台の可視/通過、両天井、乗車用車体、カメラ水平/遅延の実走中比較、着地停止/復帰/再発進、Pause/Resume、ゴール停止、RestartがPASS。実行時Errorなし。視点と相手車両の最小余裕0.461m。交差車と自車全MeshのOBBを0.05m刻みで追加検査し、最小分離軸余裕は区間9が1.189m、区間10が1.102m、接触なし。
- 交差地点20m手前から相手への視線が囲いMeshに遮られないことをRaycastで検査。実走の画像とViewportで区間9は21.95m、区間10は21.93m手前から視認。火花の有無を同一フレームで片側ずつ描画比較し、車体に隠れず発色する画素を左右74/75個（320x180）確認、通常画角の画像も目視確認。正面レール全長/重複なし、全コースの囲いRaycast検査もPASS。記録はTemp/RollerCoasterStoryboard/result.txt、curve-camera-level/delayed.png、crossing-early-09/10.png、brake-sparks-visible.png等。git diff --check（今回のコード）PASS。検証後は編集モード。ユーザー自身の最終体感は未確認。

## 実装：本のクールダウン暗転とページ獲得演出（2026-11-25）
- クールダウン中は現行のルーン画像演出に加え、`BookGameBootstrap` が `BookFlipView.FadeDim` で本全体を暗くする。暗転量0.6、出入り0.15秒。終了時、閉じたときやBootstrap停止時に元の暗転量へ戻す。暗転量はInspectorで調整可能。
- 新規報酬を表示するときは追加見開きの左右を白紙で撮影し、めくり後に見開き中央から `BookPageState.PlayAcquire` の光を広げて両ページを表示する。撮影結果を演出中に合成へ反映し、終了後に追加を確定する。中断時は白紙状態を解除し、非表示で同期する報酬には演出を適用しない。
- Unityのコンパイル設定を使用したC#別出力コンパイルとGit diff --checkが成功。同じプロジェクトを開いたUnityが稼働中で、別プロセスの起動は終了コード1で中断。作業中のEditorは切り替えず、BookSceneのPlay Modeと端末での確認は未実施。hatake原本・Scene・共有設定は未編集。作業前からの `Assets/hatake/common/texture/number.png.meta` の差分は保持。

## 調査：hatakeの本全体の暗転とページ獲得演出（2026-11-25）
- 本の暗転は `hatake.BookFlipView.SetDim` / `FadeDim` と合成シェーダーの `_Dim`。hatakeのデモではスポット演出に使用。現行ルーンのクールダウンは `RuneTraceController` から残量を通知し、`RunePageView` が色付きルーン画像の明るさを更新している。
- ページ獲得演出は `hatake.BookPageState.PlayAcquire` と `BookPageView` / `BookPageOverlay.shader`。現行のページ付与は表示・所持の確定後に `YasudaBookViewController.PlayAcquisitionEffect` で本の表示色を金色に補間する。現行の本表示が使用する `BookFlipView` と撮影用 `BookPageView` は流用候補。獲得対象の左右と表示開始タイミングは組み込み時に確認する。
- コードとSceneの静的調査のみ。演出の組み込み・Play Mode確認は未実施。Git fetchと追跡先比較を実施し0/0。既存差分は `Assets/hatake/common/texture/number.png.meta`。

## 最新調整：カーブ復帰の揺れ軽減・使用コードの可読性整理（2026-11-25）
- 現状確認：現行RollerCoasterはRollerCoasterStoryboardが11区間の速度・車体姿勢・5台の遭遇・2枚の天井・最終落下後の停止再発進を制御。旧SpeedProfileだけを調整しても現行の復帰演出には反映されない。ユーザーの既存Scene差分（乗車用ワゴン・ライト・位置/参照変更）と.vs変更を保持。
- カーブ復帰：StoryboardのBank Snap Metersを2→2.6mへ変更し、バンクから戻る時間を少し長くした。Bank Return Strengthを追加（初期値0.65、Inspector調整可）し、復帰直後の回転振動と視点の沈み込みを従来の65%へ。レールのバンク角・経路・速度・ブレーキ/着地振動は維持。現行Sceneは既存差分に対してm_bankSnapMetersの1行だけを変更。
- ユーザー指定の範囲はAssets/YasudaHaruto内の使用中スクリプトすべて（本を含む）。全152本を調査し、Scene/Prefab/assetのGUID参照・他担当コードからの型参照・依存関係と保守用Editorツールを合わせて149本を対象に、146本を整形/説明補足。参照のないPageNavigationDirection、PageNavigationInput、RuneParticleGraphicの3本は除外、残る3本は既に整形済みで変更不要。既存の検証/再生成ツールも読みやすく整理したが、再生成コマンドは実行していない。
- 圧縮されていた複数文/ブロックを展開し、インデント、演算子周辺の空白、メソッド/設定グループの間隔を整理。既存の数式/引数の改行は保持。役割の説明と、ページ変更候補を表示成功後に確定する理由、ルーン軌跡のコピー、演出時計・姿勢・車体表示・カーブ復帰の扱いをコメントで補足。UTF-8/Shift-JIS、既存コメント、型名・フィールド名・公開API・meta/GUIDを保持。
- 検証：Roslynで全152本の整形前後のC#トークンをEditor定義あり/なしの両方で比較し、Storyboardと専用検証コード以外の150本は一致。既存コメント/文字コードの復元一致、metaのバイト一致、作業前Sceneとの差分が上記1行のみであることを確認。スクリプトのgit diff --checkもPASS。Sceneにある末尾空白2件は作業前からの既存差分なので保持。
- 起動済みUnityで最終版のAssembly-CSharp/Editorを11:32:41/43にコンパイル成功後、現行Storyboardのplay検証を実施。全11区間、全5台の可視/通過、両天井、乗車用ワゴン表示、復帰振動、着地停止/視点復帰/再発進、Pause/Resume、ゴール停止、RestartがPASS、実行時Errorなし。復帰回転振動最大1.512度、沈み込み最大0.0339m、姿勢変化最大5.652度/検査サンプル。視点と相手車両の最小余裕0.458m。記録はTemp/RollerCoasterStoryboard/result.txtと画像。検証後は編集モード。本側のPlay/端末間通信の再試験およびユーザー自身の揺れの最終体感は未確認。
- 作業前のスクリプト一式（meta含む）と既存差分込みSceneをBackups~/Before-readability-20261125-112542へコピー。整形前スナップショットもBackups~/Readability-*へ保存。Git status/fetch/追跡先比較実施、追跡先との差分なし。担当外/共有設定の編集、Commit/Push等の禁止Git操作はなし。

## 最新調整：wagonをさらに35cm手前へ（2026-11-24）
- ユーザー指定でRide Wagon ForegroundのlocalPositionを(0,0.51,0.85)→(0,0.51,0.5)へ変更。さらにカメラ側へ35cm移動。高さ0.51とscale1.15は維持。Sceneと再配置コードを反映。
- Unityの乗車画面tuning-0.pngで通常の前向き視点を確認。ワゴンの前面が画面下へ続き、車体の下から床が見える隙間を解消。前方の線路は判別可能。カメラのnear clip等のユーザー設定は変えていない。
- 最終Playで全11区間完走、下部のwagon表示、5台の可視・通過、天井、カーブ復帰衝撃、着地停止／視点復帰／発進、Pause/Resume、ゴール停止、Restart、実行時Errorなし。result.txtに記録。既存の本／PageView等の変更と担当外は保持。Git fetch成功、追跡先0/0、Commit／Push等なし。

## 最新調整：wagonを少し手前・上へ（2026-11-24）
- ユーザー指定でRide Wagon ForegroundのlocalPositionを(0,0.46,0.95)→(0,0.51,0.85)へ変更。カメラ側へ10cm、上へ5cm移動。scale=1.15は維持。SceneとRollerCoasterWagonSetupの再配置値を一致させた。
- 保存値を静的確認。位置だけの微調整のため今回はPlay Modeの再試走はしていない。その他の車体・カメラ演出・速度・コースと既存の未コミット変更は保持。Git fetch成功、追跡先0/0。Commit／Push等なし。

## 最新実装：wagonの乗車視点用車体を表示（2026-11-24）
- ユーザーの「wagon」という回答からAssets/map/wagon/wagon.fbxを特定。前の作業中メモの元モデル確認待ちは解消。元モデルは幅約1.1m／高さ約0.36m／奥行約0.62m、Renderer1個・材質wagon1／Warningの乗車視点用パーツだった。
- RollerCoaster SceneのTrial Cart配下へRide Wagon Foregroundを追加し、wagon.fbxをPrefab接続で使用。親のlocalPosition=(0,0.46,0.95)、scale=1.15。元モデルのmain.mat／warning.matを割り当て、画面下の左右の縁と前面が見えるように配置。FBX／原本Material／Import設定は変更していない。
- TrialRideのm_foregroundVisualに専用rootを指定。自車Rendererをlayer2へ隠す処理から、このroot配下だけを除外する。表示部には既存のUIレイヤー5を使用し、走行用LightのcullingMaskから5を除外、専用の弱いPoint Light（0.08、range2.5、影なし）を追加。ProjectSettingsのレイヤー設定は変更しない。車体自身の影は無効、Colliderは付けない。
- カメラに完全固定せずCart側へ取り付けたため、カメラの揺れ・ガタンという復帰衝撃・ブレーキ振動・着地の沈みと車体の縁の相対運動が見える。通常の自車本体は非表示のまま。速度やレール・囲い・遭遇タイミングを変えない。
- 専用Editor補助RollerCoasterWagonSetupを追加。Tools > Roller Coaster > Add Wagon Ride Foregroundで再配置可能。位置・大きさはSceneのRide Wagon Foreground、表示参照はTrial Ride > Foreground Visualで調整する。固定検証コマンドwagon／wagon-inspectも追加。
- 別出力C#／Unity内コンパイル成功（既存World未使用警告のみ）。最終Playで画面下にwagonが見え、カメラのマスクで隠れないことを確認。全11区間完走、5台の可視・通過、両天井開放、カーブ出口の衝撃、着地停止／視点復帰／発進、Pause/Resume、ゴール停止、Restart、実行時Errorなし。視点と相手車両の最短距離0.449m。
- 記録：Temp/RollerCoasterStoryboard/result.txt、tuning-0.png／tuning-3.png／landing-recovered.png等。wagon-inspect.txt／wagon-preview.pngは素材調査用。既存の本／PageView・他のコース変更と担当外は保持。Commit／Push等なし。体感や最終的な表示量のユーザー確認は未実施。

## 作業中：乗車視点に見える車体パーツの接続（2026-11-24）
- ユーザーは通常ゲーム画面でカメラ近くに配置する、視界に映る部分だけの乗り物モデルをRollerCoasterへ接続したいと依頼。
- 現在のTrialRide.Startは自車配下のRendererを全てlayer2へ退避してカメラから除外していた。m_foregroundVisual参照と表示除外の例外処理、Editor用SetForegroundVisualを追加し、指定した車体パーツだけ表示できる準備をした。まだモデルを割り当てていないため、見た目の接続は未完了。
- 調査：Arai/Prefabs/Stage/TrokkoController.prefabのTrokkoはCubeの仮車体。Main_Game_Scene_AlphaではそのTrokkoを非アクティブにしている。HamadaのFPSCamera／Main Camera／BattleCameraとPlayerManagerにも専用の部分車体モデルは見つからず。Arai/Sugu_Kesu/Camera.prefabのrolley (1)は古いテスト用Cube構成。原本は変更していない。
- 元モデルを取り違えないため、ユーザーへシーン名・オブジェクト名またはPrefabの場所を非同期質問中。回答後に既存パーツを担当側Sceneへ接続し、画面下の占有範囲、傾斜／急復帰／落下／着地での見え方をPlay確認する。現段階では既存Prefabを勝手に置き換えていない。
- C#別出力コンパイル成功（既存World未使用警告のみ）。今回のPlay検証は未実施。Git fetch成功、追跡先0/0、Commit／Push等なし。既存の本／PageView・コースの未コミット変更を保持。

## 最新変更：レール追従カメラとカーブ出口の急復帰（2026-11-24）
- ユーザー承認：カメラをレールの傾きに追従させ、傾斜が収まったところでガタンと素早く戻す。高速降下後は速さより対向車・切れ目・ブレーキの判別を優先して減速する。
- 車体／カメラの基準姿勢をSplineの接線＋upへ変更。前の外側28度の独自傾き・ぐらつき・カーブ山抽出は廃止。通常はレールと同じバンクにし、後半もレール自体の小さな傾きへ追従する。
- 序盤の大バンク（20度超）から傾斜5度未満へ抜ける出口を検出し、その直前8m相当の姿勢を一瞬保持。出口から2m相当（速度により約0.1秒）でレール側の姿勢へ素早く復帰する。復帰直後の5m相当に短い回転衝撃と最大約9cmの沈みを重ね、ガタンという戻りを見せる。Bank Hold Meters／Bank Snap Metersで調整可能。音は今回追加していない。
- 復帰と衝撃は進行距離に同期。Pause中は進まず、Restartで検出キャッシュをリセットする。着地衝撃／ブレーキ振動とは別にCameraMotionへ加算。片輪支点補正は通常のレール追従中は0、復帰演出でレールと姿勢がずれる間だけ適用される。
- Cruise Scale=0.9→0.8で降下後を前回から約11％減速（初回の急降下と着地後の低速発進は保持）。対向車の実速度がおおむね従来通りになるようOncoming Rate=0.36→0.405へ補償。Crossing Lead=2.1は保持。切れ目付近の低速区間も倍率0.8を適用し、先の状況を見る時間を増やす。
- Editorの固定検証コマンドtuneを追加。現在のSceneの姿勢／速度設定だけを更新して保存し、レール・Spline・囲い・車両モデルは再生成しない。旧の大きな未参照Meshを新たに作らない。
- 確認：別出力C#コンパイル成功（既存World未使用警告のみ）。静的検証で実レールのバンクへの追従、急復帰の角度変化と短い衝撃を確認。Unity最終Playで全11区間完走、復帰衝撃が実走中に発生、全5台の可視・通過、両天井開放、着地停止／視点復帰／発進、Pause/Resume、ゴール停止、Restart、実行時Errorなし。視点と相手車両の箱の最短距離0.456m。円筒・囲いの閉鎖・切れ目の視認と黒い板の不存在も維持。
- 記録：Temp/RollerCoasterStoryboard/result.txt、tuning-3.pngなど。既存の本／PageView・車両変更、担当外・共有設定は保持。Git fetch成功、追跡先0/0、Commit／Push等なし。体感の最終確認はユーザー未実施。

## 最新修正：⑧の黒い板を撤去・序盤限定の耐える傾き（2026-11-24）
- ユーザー再指摘の69％地点の大きな黒い面は、接続の穴ではなく、過去に切れ目を強調する目的で配置した08 Dark Gap Under Broken Track（黒いCube）だった。前回はこれを残して幾何の接続補完だけを行ったため、画像の黒い部分は解消していなかった。今回Sceneから除去し、全体生成コードからも作成を削除。囲いの紫色の床を見せる。線路の切れ目自体は保持する。
- 傾きの範囲を②の急降下後〜④の最初の対向車の前（急降下直後の連続カーブ）だけへ限定。その他の区間の特別な傾きは0。前回の全コースのカーブ抽出をやめた。
- Outward Lean Degreesは14→28。各傾きの窓は前後8→12m相当、山の間隔は34m相当以上。急なカーブで曲がり切れず耐えるイメージで、長い区間ずっと傾けず、戻る時間を残す。傾いている間だけ最大約1.6度の小さな揺り戻しを加える。揺れは進行同期なのでPause中に進まずRestartでリセットされる。片側の車輪支点の補正と線路形状は維持。
- 対向車Oncoming Rateを0.30→0.36（前回から約20％増）へ変更。Cruise Scale=0.9、⑨⑩のCrossing Lead=2.1、他の演出は維持。現在Sceneと全体再生成時の既定値を反映。
- 確認：別出力C#コンパイル成功（既存World未使用警告のみ）。序盤で角度が増え短時間で回復すること、④以降に特別な傾きがないこと、黒い板の不存在、円筒断面、囲いの斜め方向を含む閉鎖を検証。Unityで全11区間完走、全5台の可視・通過、両天井開放、着地停止／視点復帰／再発進、Pause/Resume、ゴール停止、Restart、実行時Errorなし。最短視点距離0.554m。
- Temp/RollerCoasterStoryboard/tuning-6.pngを69％地点で再撮影し、ユーザー画像の大きな黒い面が消えて紫色の床になったことを目視確認。tuning-3.pngは序盤の傾きが最大になる位置で撮影するよう変更。結果はresult.txt。先行記録の「隙間解消」と今回の黒い板除去は別の修正として扱う。
- 担当外・共有設定、既存の本／PageView・車両モデルの変更は保持。古い未参照生成Meshは全依存資産を保護して整理。Git fetch成功、追跡先0/0、Commit／Push等なし。ユーザーによる体感の最終確認は未実施。

## 最新調整：接続の隙間・巡航速度・短い傾き・天井曲面（2026-11-24）
- ユーザーの⑧分岐と⑪着地先の画像を基に修正。円筒→四角の補間開始を接続端から1.25m内側へ移し、既存の1m重ね部分で断面が四角のまま開口と一致するようにした。Pipeの距離サンプルへ接続面の位置を明示追加。落下シャフトの前後に側面／床／上面の接続板を追加し、傾斜した開口との隙間を塞いだ。側面の奥側を3cm逃がし、元の壁との重複によるちらつきを防ぐ。
- 初回急降下の加速は保持し、底を過ぎた16m相当でCruise Scale=0.9へ移行。以降の速度を約10％下げる。着地後の停止と低速発進は保持。
- ③で長く52度傾ける演出を廃止。走行Splineの水平曲率からカーブの山を抽出し、山同士を26m相当以上離し、各山の前後8m相当だけ最大14度の短い傾きを出して戻す。通常の車体は水平上方向を基準とし、線路の強いバンクへずっと追従しない。接地側の車輪を支点とする位置補正は維持。線路モデル／Spline自体は変更していない。
- ④⑤の対向車は進行係数0.22→0.30。自車10％減速込みの実移動は従来比約23％増が目安で、画角に入ることをPlay確認。遭遇時の基準距離6.3と⑨⑩のCrossing Lead=2.1は維持。
- ⑦⑧の張り出しを9m長・深さ3.5mの半楕円曲線へ変更。厚み0.8→0.12m、収納量3.9m。縁の大きな小口の出っ張りを減らし、基準断面で最低部をレールから約0.78m（従来約1m）へ下げた。背景と同じ材質を使用し、可動天井周辺の四角い空間へ収納する。囲いの長手分割は0.25mへ細かくした。
- 調整場所：Trial RideのStoryboard > Outward Lean Degrees=14／Cruise Scale=0.9／Oncoming Rate=0.3。現在Sceneと再生成時の既定値を反映。既存の本／PageView／車両の変更、元ダクトモデルと共有設定は保持。
- 確認：別出力C#コンパイル成功（既存World未使用警告のみ）。Unityで小さく分離した傾きと回復、円筒断面、4,001点のSpline frame、990地点で横・下・斜め前方上下の囲いray、切れ目の視認を確認。最終Playで全11区間完走、5台の可視・通過、両天井開放、着地停止／視点復帰／発進、Pause/Resume、ゴール停止、Restart、実行時Errorなし。対向車等の箱と視点の最短距離0.700m。
- 記録：Temp/RollerCoasterStoryboard/result.txt、tuning-6.png（68％地点）、landing-recovered.png、ceiling-7-approach.png。全依存資産を保護して古い未参照生成Meshだけ整理。Git fetch成功、追跡先0/0、Commit／Push等なし。体感の最終確認はユーザー未実施。

## 最新変更：円筒ダクトを通常区間の主形状に採用（2026-11-24）
- ユーザー指定：円筒形ダクト素材を主に使い、構造上隙間が生まれる箇所を四角形で補う。以前の画像①〜⑪版はSource Ductのテクスチャ／材質を使っていたが、通路断面そのものは四角だった。この点を訂正し、形状も元モデルに合わせた。
- 原本Assets/map/duct/duct.fbxのduct_straightから開口断面（位置／UV）を抽出し、周方向32分割で通常通路・カーブへ掃引する生成へ変更。原本FBX／Material／Import設定は変更しない。幅6m／高さ6mを維持し、モデル断面を正規化して通路寸法へ合わせる。直線モデルを曲線にそのまま重ねて並べず、断面を使った連続メッシュとして生成する。
- 分岐・並走・横断の広い空間と上下を接続する落下シャフトは四角い構造で保持。通常パイプの端4mで円筒から四角へ補間し、開口を同じ位置へつなぐ。可動天井の周囲も四角へ滑らかに変化させ、既存の張り出しと収納を維持する。
- Tools > Roller Coaster > Rebuild Image Course Duct Enclosureを追加。現在のSpline・レール・速度・車両モデル・イベントの調整を保持して囲いと天井だけを再生成できる。画像コース全体の生成メニューでも円筒断面を使用する。StoryboardのConfigureCeilingsはEditor専用。
- 今回は起動中のRollerCoaster Sceneで囲いのみ再生成して保存。ユーザーの既存変更（本／PageView、現在の車両など）を保持。⑨⑩のCrossing Lead=2.1も維持した。他担当・共有設定は変更せず、Commit／Push等なし。
- 確認：別出力C#コンパイル成功（既存World未使用警告のみ）。Unityで円筒断面への斜めray検査、4,001点のSpline frame、990地点の壁／床の閉鎖、⑧の切れ目への視線を確認。最終Playで全11区間完走、5台の可視・通過、両天井開放、着地停止／視点復帰／再発進、Pause/Resume、ゴール停止、Restart、実行時Errorなし。視点と相手車両の箱の最短距離0.925m。
- 記録：Temp/RollerCoasterStoryboard/result.txt、section-02.png（円筒通路）、section-04.png（四角い分岐）、ceiling-7-approach.pngなど。旧囲いの未参照生成Meshは全プロジェクトの資産依存関係を保護して整理する。ユーザーの体感の最終確認は未実施。

## 最新調整：後半の横断車に少し余裕を追加（2026-11-24）
- ユーザー指定「後半の横から来る車両がぎりぎりすぎるので、ほんの少し調整」を反映。⑨⑩共通のStoryboard.Crossing Leadを1.8→2.1へ変更し、前を横断するタイミングだけを少し早めた。現在Sceneの保存値と再生成時の既定値を一致させた。
- 横断線32mの評価式では、非クランプ区間の同一進行位置で相手車両が約0.96m先に進む調整。自車の速度、コース、④⑤の対向車、他の演出は変更しない。
- 保存値と対象2台の共通制御を静的確認。今回はPlay Modeの体感確認は未実施。既存の本／PageView等の未コミット変更と前回整理の削除を保持。Commit／Push等なし。

## 最新整理：未参照のコース資産と旧バックアップを削除（2026-11-22）
- ユーザーが現在のコースを「結構いい感じ」と確認し、未使用素材・重いバックアップの削除を依頼。担当側Data/RollerCoasterの候補238資産について、Assets全体とProjectSettingsのGUID参照を調査。候補間の参照も伝播して、非アクティブな旧構成・他Scene／Prefabから参照される資産を保持した。
- 未参照の試作Mesh201個・Material4個（計205資産）と対応meta、旧ZIPバックアップ3個と古い復元manifest／RESTOREを削除。空き容量は合計1,617.58MiB（約1.58GiB）。図の参考PNG2枚は軽量なため保持。過去記録のバックアップパスは作業履歴であり、現在は復元用ZIPを保持していない。
- 再生成に使うRailStraight、DuctStraight、DuctColor1〜5、現在の背景・車両・火花・カメラ素材と、参照のある旧生成物は保持。原本モデル・他担当・共有設定は変更せず、RollerCoaster Sceneも今回変更していない。
- StoryboardBuilder.FinalizeOutputは削除済みバックアップのmanifestへの依存を除去。全Scene／Prefab／資産の依存関係を保護し、専用フォルダの未参照生成Meshだけを整理する方式へ変更した。再生成に旧バックアップは不要。
- 削除後に205資産のGUIDをプロジェクト全体で再検索して残存参照なし。C#別出力コンパイル成功（既存World未使用警告のみ）。BookSceneのSHA256は従来と同じ7664EF1E4BB97B022C19FEF637D8CBA2D30C01C0FB9A9CA34FD4918F36A40963。今回は参照検査とコンパイルで確認し、Play Modeの再試走は実施していない。
- 削除一覧・参照監査：Temp/RollerCoasterCleanup/audit.json、deleted.json。Git fetch成功、追跡先差分0/0。Commit／Push等は実施していない。Library等のUnityキャッシュと担当外の素材には手を加えていない。

## 最新調整：片輪浮き・天井の張り出し・着地後の視点（2026-11-22）
- ③のSpline位置／接線は維持し、大カーブのレールのバンクを11/21の内側48度へ戻した。車体だけ外側へ傾け、接地側の車輪位置（中心から0.72m）を支点に回転と位置を補正する。レール自体を車体に合わせて外側へ傾けない。
- ④⑤の対向車は走行開始時から枝線の奥に配置する。進行途中にSetActiveで突然現れることを避け、接近速度／すれ違いタイミングは保持。⑤も遠いうちから配置済みとなる。
- ⑦⑧は背景と同じPalette[0]の材質／距離に沿うUVへ変更。固定天井は残し、その下へ約2.6m張り出す滑らかな曲面を作成。曲面の境界頂点を共有して内部の小口面が縞として見える問題を除去した。最大の張り出し付近へ迫ってから上へ引っ込み、固定天井の上へ収納される（Lead 7m、開放完了1m手前）。
- ⑧の見せ線路は本線と重なって始まる追加線路をやめ、本線の8m先を枝の始点にして、生成開始3.5m／終了10mの短い枝にした。手前は一本、右へ曲がり始める箇所で正面の切れた枝と分かれる。奥の線路は元の材質へ戻し、白い専用材質を使わない。
- ⑪は空中で視点を戻さず前傾を維持。着地してから0.55秒で視点を復帰し、復帰後さらに0.65秒静止。その後、既存の低速発進へ移る。Landing Recovery Secondsで復帰時間を調整できる。Pause中は復帰・停止時計も止まる。
- 変更前バックアップ：Assets/YasudaHaruto/Backups~/Storyboard-before-wheel-ceiling-20261122.zip。既存バックアップ／既存の未コミット変更も保持。
- 検証：別出力C#コンパイル成功（既存World未使用警告のみ）、起動済みUnityで全11区間完走。車体だけの外側傾斜・車輪支点補正、4,001点のSpline frame、囲いの壁／床、⑧の切れ目への視線、全5台の可視・通過、両天井開放、着地後に視点復帰しても速度0のままであること、Pause/Resume、再発進、ゴール停止、Restart、実行時Errorなしを確認。最短視点距離0.648m。Temp/RollerCoasterStoryboard/result.txt／ceiling-7-approach.png／section-08.png／landing-hold.png／landing-recovered.pngに記録。途中のコード再読み込みで中断した試走は採用せず、編集モードで読み込み直した後の完走を最終記録とした。
- 担当外・共有設定は未変更。BookSceneのSHA256は従来と同じ7664EF1E4BB97B022C19FEF637D8CBA2D30C01C0FB9A9CA34FD4918F36A40963。Git fetch成功、追跡先差分0/0。Commit／Push等なし。ユーザーによる体感の最終判断と本番ステージ統合は未実施。

## 最新調整：①〜⑪の体感・接近・着地（2026-11-22）
- ①は水平の助走12mから急な上りへ入る55ノット／約890.71mの経路へ更新。最初から上を向いた開始を避ける。頂点停止なし。②は落差に応じた平方根の速度計算で3→36へ徐々に加速する。
- ③は最大52度の外側への車体傾き。大カーブの線路も外側へ傾け、反対向きのレールが視界へ食い込まないようにする。④⑤の対向車の接近係数を9→6.3m、⑨⑩の横断先行距離を5→1.8mへ短縮。視点の接触を避けつつ接近させる。⑥は左へ最大26度ゆっくり視線を向けて戻す。
- ⑦⑧は両面描画の専用材質と厚み0.8mの可動天井を使う。⑧の可動天井は分岐の13〜22m手前へ独立配置し、分岐全体を巨大な天井板で覆わない。正面の見せ線路は10mで切れ、20mから奥の線路。暗い穴と専用照明、奥の線路の専用材質で切れ目を強調。右折前に直線約12mを追加し、前後の速度を16まで緩めて見る時間を確保。
- ⑪は縁の18m手前から22度まで前傾し、その姿勢を引き継いで落下。ブレーキ火花を前方から上／手前へ飛ばす。着地点の7m手前から受けレールを敷き、後ろの車輪も線路上へ着地。着地後0.65秒停止し、0.45から2.4へ2.5秒でゆっくり発進する。着地後停止なしという旧仕様を最新指定で置き換えた。
- 調整はTrial RideのStoryboard：Outward Lean Degrees／Parallel Look Degrees／Oncoming Approach／Crossing Lead／Brake Pitch／Landing Stop Seconds／Landing Launch Seconds。水平助走で露出した旧Cubeは削除せず非表示。自車のモデルは乗車カメラから除外し、他車は表示する。
- 最終検証：起動済みUnityで全11区間を完走。C#／両面天井Shaderコンパイル、4,001点のSpline frame、990地点の壁／床、右折前の切れ目への視線、5台の可視・通過、2枚の天井開放を確認。視点と相手車両の保守的箱の最短距離0.779m。着地停止・Pause/Resume・再発進・ゴール停止・Restart・実行時Errorなし。記録はTemp/RollerCoasterStoryboard/result.txt、各PNG。BookSceneのSHA256は作業前と同じ7664EF1E4BB97B022C19FEF637D8CBA2D30C01C0FB9A9CA34FD4918F36A40963。担当外と共有設定は変更していない。Git追跡先差分0/0、Commit／Push等なし。体感の最終判断と本番ステージ統合は未実施。
- 今回の変更前バックアップ：Assets/YasudaHaruto/Backups~/Storyboard-before-tuning-20261122.zip（Scene／Scripts／各meta）。全面再構成前のバックアップも保持。

## 最終作業：画像①〜⑪の新コース・起伏・演出を実装（2026-11-21）
- ユーザー回答で確定：③は大きく曲がりながら下る。④〜⑩も一定にせず高さ／勾配／坂の長さに緩急をつける。④右回避／⑤左回避、⑧は正面の途切れた線路を見せて連続する右ルートへ回避。①頂点は停止なし。⑪ブレーキが効かず落下、着地後は停止せず低速でゴール。寸法は仮値で実装することを承認済み。
- 既存のRollerCoaster Scene／GUIDとMain Camera／Cubeを保持し、走行Splineを画像俯瞰のS字・大カーブに沿う52ノット／874.471mへ再構成。①頂点22m→②底-14m、③下降から④-44mへ。④〜⑩の節目は-44/-49/-45/-44/-40/-48/-43mで中間にも起伏。③バンク最大48度、後半最大12度。⑪離陸-38m／着地-74m、その後約19mを低速で上って-71mへゴール。
- 新規RollerCoasterStoryboardで区間速度とイベントを進行同期。2台の対向車／1台の左側並走／2台の右→左横断、2か所の上がる天井、⑧の見せ線路の切れ目と右の走行ルート、⑪の火花・振動を接続。旧SpeedProfileは無効化し、旧遭遇／囲いは非アクティブで保持。元のArai CartController／線路生成／Hamadaカメラ揺れと現在のダクト材質・照明を再利用。旧コースの復元用ZIPは変更せず保持。
- TrialRideはStoryboardがある場合に新速度／姿勢を優先。入口3、急降下36、カーブ31、後半22〜29、⑪は速度29を保ったまま重力相当で加速落下、着地直後2.4、ゴールで自動停止。停止時計・旧落下ため処理は使用しない。並走時に最大18度左を見る。ブレーキ火花／カメラ振動は速度低下とは分離。
- 独自Editor生成で通常通路／分岐室／並走空間／横断開口／落下通路を接続。通路間の内壁が車両を隠さない形へ修正。段差・バンクでも通れる床高さ、微小な接続抜け、⑧の分岐の内壁干渉を検出して修正。Source Duct Shaderの距離／周方向に沿うUVと接線を生成。囲いを世界の上下に保ち、③の車体の傾きを視覚的に確認できる。
- 新コース再生成：Tools > Roller Coaster > Build Image Course 1-11、またはCourse Inspectorの画像①〜⑪専用ボタン。速度／イベント設定はTrial RideのStoryboard。Scene上のラベルも①〜⑪へ変更。旧生成ボタンを新構成で表示しないようにし、誤って旧レイアウトへ戻らないようにした。SETUP／DESIGN冒頭へ最新仕様と操作を追記。
- 別出力C#コンパイル成功（既存の未使用ローカル関数Worldの警告1件）。起動済みUnity内コンパイル成功。全経路4,001点のSpline frame、11区間の順序、高低差、990地点の壁／床の閉鎖と視点直近への干渉、頂点停止なし／着地直後低速、ブレーキ速度維持と落下加速を検証。
- 最終実Play Modeで全区間完走。全5台のイベントが発生・通過しカメラ画角に入ること、天井2か所が開くこと、全11区間の乗車画像、ゴール停止／Restart時のイベントリセット、実行時Errorなしを確認。対向車等の保守的箱とカメラの最短距離2.319m。③のバンク、⑥の別通路へ行く並走車、⑧の線路切れ、⑨／⑩の横断の瞬間を画像で目視。編集モードへ復帰。
- 検証記録はTemp/RollerCoasterStoryboard/build.txt、final-play.txt、section-01〜11.png、crossing-09/10.png。試作中の中間Mesh84個だけを整理し、バックアップ時点の資産と最終Sceneの依存資産は保持。新規保存Meshは本線・枝線9個と囲い／天井3個。バックアップはAssets/YasudaHaruto/Backups~/RollerCoaster-before-redesign-20261121-004654/RollerCoaster-snapshot.zip、398ファイルSHA256検証済み。
- 開始時の通常プロセス照会が既存Unityを表示しなかったため、バッチ起動はプロジェクトを開く前に終了。権限付き照会で起動済みUnityを確認し、以降は既存ウィンドウと固定コマンドのEditor検証窓口で作業した。前回記録の「Unityプロセスなし」はこの照会制限による誤認であり、今回訂正する。
- 他担当コード・原本モデル／Material・共有設定は未変更。BookSceneもGit差分なし、現在SHA256=7664EF1E4BB97B022C19FEF637D8CBA2D30C01C0FB9A9CA34FD4918F36A40963。以前の別作業で更新済みのため11/17の旧ハッシュを今回の基準に使わない。禁止Git操作なし。
- 最終statusで変更は担当側のコース資産／コード／メモ／バックアップのみ。diff --check成功、追跡先0/0。新コース専用Inspectorと①〜⑪ラベルをUnityで表示確認。Editorの検証窓口には要求ファイル書き込み中の一時的な共有違反を待機して再試行する処理も追加。
- 本番ステージとの接続、最終モデルと音、速度・演出タイミングのユーザーによる体感調整は未実施。現状は仮寸法で全11区間を試せる構成。

## 最終作業：新コース画像の確認と変更前バックアップ（2026-11-21）
- ユーザー依頼により、現状／ルール確認とバックアップを実施。新コースの実装は画像の高低差・停止等の回答待ちで未着手。Scene・コード・生成資産は今回変更していない。
- Git開始時clean。status／fetch成功、追跡先0/0。Unityプロセスなし。保存Sceneの実値はらせん1周、下降速度36、らせんバンク40度／帰路22度、落差36m、落下36m、最初の頂点停止0、着地停止1.2秒／発進0.6／加速4.5秒。以前の記録との差を確認し、保存済み実ファイルをバックアップ対象とした。Playでの現状確認は未実施。
- バックアップ：Assets/YasudaHaruto/Backups~/RollerCoaster-before-redesign-20261121-004654/RollerCoaster-snapshot.zip。Sceneと.meta、RollerCoaster用Scripts／Data／Prefabs一式と.meta、専用Shader3種と.meta、設計／セットアップ／管理メモを398ファイル収録。元サイズ1,253,376,337bytes、ZIP147,287,670bytes。manifest.jsonの全エントリに対して展開ストリームのSHA256とサイズを照合成功。RESTORE.txtに復元手順。共有原本・Packages／ProjectSettingsなどは含まないため同じプロジェクト内の復元用。Unityに読み込まれないBackups~配下。
- 受領した配置図と①〜⑪説明画像も同バックアップのreferencesへ複製保存。DESIGN冒頭に11区間の読み取りと未確定点を記録。
- ユーザーへ3点質問中：従来らせん／山を置換して②〜⑩をほぼ同じ高さにするか、④右／⑤左と⑧の線路切れ回避の解釈、①頂点停止なし／⑪着地後停止なし・仮寸法でよいか。回答後に設計を確定して実装へ進む。禁止Git操作なし。

## 最終作業：本のノンブルとページ追加設定の棚卸し（2026-11-20）

- ユーザー確定：初期・獲得ページのPageId昇順を維持。固定ページを含めて最初の紙面から1始まりで通し番号を表示し、表紙・裏表紙の内側は対象外。
- YasudaBookViewControllerのページ撮影にノンブルを追加。通常の見開き、めくり中の元ページ、取り消し後、閉じた状態での撮影、追加候補の撮影で番号を揃える。左右外側の下角へ表示し、入力を遮らない。番号は現在の紙面順に従う。
- 追加キューが参照していないMaxPendingRequestsとそのInspector値を削除。MaxGamePageCountは初期構成のチェックに使われ、追加時の上限としては機能していない。PageIdは通信・DB・重複防止・並び順に使用中。
- 整理候補：PageDataの旧InsertType（END／AFTER_CURRENT／RANDOM）と、その設定を使う旧検証。交換・辞退・削除の互換API、NEEDS_SELECTION、旧交換UI、旧検証は一体で扱う。交換UIはBookSceneに非アクティブ参照とBookValidation.prefabに参照がある。BookRaycastTest／DebugRuneTraceView／BookNetworkTestUIは検証Prefab、BookFlipCoordinateTestはBookSceneと検証Prefabから参照される。今回はこれらの候補を記録し、Scene／Prefabの編集やファイル削除は未実施。
- Unity 6000.3.23f1のRoslynでRuntime全体を作業領域へ別出力コンパイル成功（警告3件）。Unity Play Mode・描画確認は未実施。ローカル追跡参照との比較は0/0。Gitの作業ツリー調査は親リポジトリへのアクセス制限、fetchはFETCH_HEADの書き込み制限により未確認。


## 最終作業：右の奥の遮蔽を強め、対向車のすれ違いを接近（2026-11-17）
- 最新ユーザー指定を実装しRollerCoaster Scene保存。1回目の右進行ルートだけ囲いの開始を分岐の実距離6m先へ寄せ、局所幅4.8→3.6mへ絞る（分岐+2〜5mで補間、+18〜24mで復元）。左の枝のSpline・囲いの接続位置12m／幅4.8mを維持。主線Splineと自車の速度設定は変更しない。
- 分岐手前5mの視点から右レールの12m先が壁に隠れることをrayで確認。左右線路は常時表示し、滑らかな接線接続と曲がった先の通路を保持。右へ進んでから自然に奥が開ける。生成囲い23,944頂点。UVは実距離基準のため幅を絞っても引き延ばさない。
- 2か所とも対向車の開始12→9m／停止6→2.5mへ変更。速度3.2m/sと35m／20mの起動先行距離は維持。開始8mの試作ではタイミングによって視点接触が出たため、9mで余裕を確保。車体後部の重なり許容というユーザー指定に合わせ、旧中心間2.3m制限を廃止し、実Playのカメラ位置が対向車の保守的箱領域（幅2／高さ2.4／長さ2.4m）へ入らず距離0.2m超を保つ検証へ変更。静的な全組合せ距離は時間を無視した参考値として記録。
- 別出力C#／Unity内コンパイル成功。両枝常時表示・先頭接線一致、主線198点で床隠れなし、両枝奥4方向と右12m先の遮蔽、囲い3,904rayと落下通路の幅／下層天井遮蔽を確認。
- 最終実Play Modeで全コース完走、2か所の回避、最短中心間1.973m／2.445m、保守的対向車箱とカメラの最短距離0.908m、対向車速度最大3.246m/s。頂点減速停止、着地停止と0.600からの加速、Pause/Resume、縦揺れ、着地衝撃一回、落下方位維持（最大角度差0.1813度）、出口停止、Restart、実行時Errorなしを確認。更新されたencounter-1-0.png／encounter-1-1.pngで右奥の遮蔽と目の前まで来る対向車を目視。編集モードへ復帰。
- 記録：Temp/RollerCoasterCourseValidation/close-pass-build.txt、Temp/RollerCoasterTrialValidation/close-pass-play.txt。SETUP／DESIGNの冒頭に最新値を追記。別PC・別FPSでの体感、本番ステージ統合、最終モデルは未確認／未実施。
- 既存の本・Rune・通信と.vs変更を保持。他担当コード／共有設定は変更せず、禁止Git操作なし。

## 最終作業：手描き図の滑らかなY分岐と左右の奥を隠す囲い（2026-11-17）
- 最新の手描き俯瞰図を反映。左右のレールは同じ点・同じ接線から滑らかに分岐し、曲がった先は図の赤／青の範囲に相当する囲いの奥へ続く。左右の線路は常時表示。2か所（らせん開始前の左脅威→右回避、落下前の右脅威→左回避）を維持。
- 対向車側Spline先頭のBezierKnot.Rotationをidentityにして明示的な接線を設定。従来はAutoSmoothで作られた回転を残したまま異なる座標系のTangentOutを代入しており、分岐始点が折れたり交差気味に見える原因になっていた。先頭の接線一致dot>0.999を両方で確認。枝の制御点を緩い90度カーブへ変更。
- 囲いの接続は開口ごとの外周順を保持する方式へ変更。凸包だと曲がった進入路で開口の端が内側へ落ちて塞がるため、左右の分岐内側のくぼみと3開口を保持。枝側通路の接続位置12m。現在の下り／らせんと自車Splineを変更せず収まったため、追加直線は不要。対向車の開始12m／停止6m、速度3.2m/s。各EncounterのInspectorで調整可能。
- C#別出力／Unity内コンパイル成功。両接線一致、両枝常時表示・接続、停止域全体での最短中心距離2.783m／3.821m、分岐主線198点の床隠れなしを確認。分岐手前5mから左右それぞれの奥へrayを飛ばして全4方向の遮蔽確認。3,904囲いray、落下通路の幅／下層天井の上面遮蔽を確認。囲い23,672頂点。
- 最終Play Modeで2回の接近／回避と出口まで完走。実最短距離4.072m、対向車速度最大3.216m/s。Pause/Resume、頂点減速停止、着地停止と0.600からの再加速、縦揺れと着地衝撃一回、落下視線維持（最大更新間角度差0.2238度）、出口停止、Restart、実行時Errorなし。更新後のencounter-1-0.png／encounter-2-0.pngを乗車視点で目視確認。編集モードへ復帰。
- 記録：Temp/RollerCoasterCourseValidation/smooth-forks-build.txt、Temp/RollerCoasterTrialValidation/smooth-forks-play.txt。SETUP／DESIGN冒頭へ最新調整を追記。対向車のモデルは仮、本番統合や最終的な体感調整は引き続き未実施。
- 今回の変更は担当領域のRollerCoaster用コード／Scene／生成資産／メモのみ。既存の本・通信・Runeと.vsの未コミット変更を保持。Commit等の禁止Git操作なし。

## 最終作業：対向トロッコを前半2か所へ再構成（2026-11-17）
- 最新ユーザー指定を実装・RollerCoaster Scene保存。1回目は最初のらせん開始直前（ノット4）で左の対向車を右へ回避。2回目はらせん終端〜落下直前（36〜37）で右の対向車を左へ回避。従来の着地後の演出と、ぎりぎりで右線路を表示する方式は廃止。左右両レールは常時接続・表示、対向車の枝は再合流しない。
- RollerCoasterEncounterを2インスタンス対応にし、RollerCoasterEncounterSequenceとTwoEncounterSetupを追加。Course Baselineを保存し、旧下層回避のノット41〜44を復元。落下開始以降を水平左4mへ移動して2回目の実回避を作り、落下の高さと帰路の図形を保持。対向車は実距離3.2m/s、10m先から4m先まで接近、先行起動距離35m／20m。Pause中は停止。モデルは仮。
- 原本HamadaのRotationExtensionへ最大15度の短い視線誘導を接続（1回目左／2回目右、回避中に正面へ戻す）。車体は走行Splineへ追従。Camera MotionのEncounter Look Degreesで調整／0で無効化可能。既存縦揺れ・着地揺れ・速度プロファイルを保持。
- 囲いを3開口の分岐空間へ変更し、両枝と主線を常時開口接続。床がレールにかぶる問題を画像確認して修正。コンパクトな落下通路と下層への接続、配色・UVスクロールを保持。廃止したRollerCoasterRightTrackSetupと.metaを除去。
- 別出力C#コンパイルとUnity内コンパイル成功。両分岐の接続・常時表示、対向車停止域全体との最短中心距離2.890m／3.265m、分岐の主線198点で床によるレール隠れなし、囲い3,904rayと落下通路の適正幅／下層天井の上面遮蔽を確認。コースVerify成功：73ノット／404.520m、線路なし落下212.715〜249.729m、全経路3,001点frame、元図の帰路の5区間・高低差を保持。
- 最終実Play Modeで2演出の接近・回避・通過、常時線路表示、全経路完走を確認。実最短距離4.378m、対向車速度ピーク3.215m/s。頂点減速停止、着地停止と0.600からの再加速、Pause/Resume、縦揺れ、着地衝撃一回、落下視線維持（最大更新間角度差0.2683度）、出口停止、Restart、実行時Errorなし。各演出の乗車画像を目視して左右の配置と床修正を確認。編集モードへ復帰。
- 検証記録：Temp/RollerCoasterCourseValidation/two-encounters-build.txt、Temp/RollerCoasterTrialValidation/two-encounters-play.txt、同encounter-1-0/1/2.pngとencounter-2-0/1/2.png。SETUP／DESIGNの冒頭に最新仕様と再生成の注意を追記。過去記録の単発・下層・線路の隠蔽表示は現行仕様ではない。
- 他担当コード・共有設定・BookSceneは今回未変更。BookScene SHA256=509ADABD49B02D51E1A0B90F179F5BEF1689A2CD3693E72AAA82F8CB00A22710。既存の未コミット変更を保持。最終status、diff --check、追跡先比較0/0確認。禁止Git操作なし。本番統合、最終モデル・演出の体感仕上げ、入口出口とワープの確定は未実施。
## 閉じた落下通路・左だけに見せる右回避・減速と下り縦揺れ（2026-11-17）
- 最新のユーザー画像と追加指示を反映。「広い部屋を落ちる」のではなく囲われた縦通路を落ち、下の天井上面は見せない。接近時は左にだけ行けそうに見せ、対向車直前に隠れた右へ回避する。左に目立つ青い箱を置く表現を廃止。前回確定の左非合流・自車は直進気味・右から既存アップダウンへ接続は維持。
- 囲い内に幅6.8mの縦通路・天井・正面の出口壁を追加。出口壁の向こうに下の通路の天井をつなぎ、落下中に屋根上面を見下ろさない形へ変更。中間地点の横方向距離2.5〜4.5m／前方2〜8mと、下の天井上面への遮蔽を検証。旧大部屋は外壁として残すが乗車視点は内側通路で囲う。
- 左のSplineを入口近くで強く左へ曲げ、奥を隠す通路壁を分岐から約6mまで手前へ延長。左内壁を周囲と同じ緑Materialへ揃え、室内で重なる青い通路天井は生成しない。右は出口壁から続く内壁と鼻先で隠し、通過後に開ける形へ変更。
- 壁だけでは右奥の線路が一部見えたため、右回避区間のMeshをConcealed Right Trackへ分離。通常AfterFall Meshは区間前後を結合し、右区間はBegin+0.002（約0.8m先）で表示。走行Splineは変えず演出上の見え方を制御する。Restartで再度伏せ、編集モードでは全レール表示に戻る。回避経路と囲いの更新ボタンで分離表示も再設定。
- 対向車はApproach Start=0.42／End=0.12／Lead=0.04／Arrival Ratio=0。短い移動区間を長めの補間で進め、急加速するSmoothStepをやめた。進行同期とPause/Restart対応は維持。仮モデルは継続。
- 専用Noiseの上下Yを共通元2.4倍、縦回転Xを1.5倍へ増加。Airborne Strength=0.3。さらに独自CinemachineExtensionで上下PositionCorrectionだけを増幅し、下りは傾斜に応じて最大1.5倍、落下は1.25倍。横揺れ・車体姿勢は増幅しない。着地縦衝撃3.5度は維持。共通NoiseやHamada原本は未変更。
- C#別出力／Unityコンパイル成功。囲い23,068頂点。3,904本の囲いray、左の初期遮蔽と曲がり角の奥の遮蔽、接近中の右線路遮蔽と壁通過後の開放、対向車の前方視認、左非合流、落下通路の幅と下の天井上面の遮蔽を確認。Course Verifyも成功し73ノット／409.209m、落下211.651〜248.664m、線路前126,582頂点・後の通常Mesh80,118頂点＋右回避の別Mesh。図の高低差と3,001点frameを維持。
- 最終実Play Modeで全経路完走し、右線路が接近中に隠れて曲がる時に表示されること、対向車接近（視認区間の速度最大3.825m/s、最短距離3.413m）、下り／落下の上下だけの増幅、着地衝撃一回、頂点停止、着地停止と低速発進、Pause/Resume、落下視線維持（最大更新間角度差0.2238度）、出口停止、Restart、実行時Errorなしを確認。画像で左の道だけが続く見え方・青い箱の解消・下の屋根が見えない落下を目視。Scene保存、編集モードへ復帰。
- 記録: Temp/RollerCoasterCourseValidation/compact-shaft-build.txt、同compact-shaft-route-verify.txt、Temp/RollerCoasterTrialValidation/compact-shaft-play.txt、compact-shaft-fall.png、blind-right-approach.png。SETUPと設計メモ更新済み。
- Book/Network/Runeと.vsの別作業変更を保持し未変更。他担当コード・原本素材・共有設定も未変更。BookScene SHA256は509ADABD49B02D51E1A0B90F179F5BEF1689A2CD3693E72AAA82F8CB00A22710で不変。開始時status/fetch/追跡先比較、終了時status/diff --check/追跡先比較成功、0/0。禁止Git操作なし。
## 縦揺れ・背景の黒帯とUV・広い落下室・独立した左ルートへ修正（2026-11-17）
- ユーザーへ先に確認し、「左ルートは再合流させず別方向へ、自車は右回避後に既存アップダウン／出口」「車体は直進気味で左の線路と見せ方で誘導」を確定。旧合流する実装から修正してRollerCoasterシーン保存。
- 既存6D Wobbleを担当側RideVerticalNoise.assetへ複製。Position NoiseのY Amplitudeを1.8倍（0.35→0.63等）、Orientation NoiseのXを1.25倍に変更し、SceneのPerlinへ接続。Hamada VHShakeのverticalIntensityへ渡すLanding Pitchを2.5→3.5度。原本CameraShake／共通Noiseは未変更。
- 囲いの断面ごとの法線分断、壁の実寸を無視したUV、旧Materialの視差／法線マップと裏面の陰影を見直した。各壁の同位置の法線を平均化し、実際の壁の曲線長に沿う実寸UVへ変更。専用URP Shaderを追加し、簡易陰影（明度0.8以上）で黒い帯と近接歪みを抑える。通常の4.8m断面は維持。
- Shader内で色ごとのAtlas範囲を反復・反転してUVスクロール。Scroll Velocity=(0.012,0.004) cycles/sec、Tile Meters=3。元画像の緑領域に混ざっていた余白を避ける範囲へ変更。原本Textureは未変更、毎フレームのMaterial書き換えなし。DuctColor1〜5から速度・模様寸法を調整可能。
- 落下室を分岐まで延ばし、横と前を拡張。中間地点の前方12m超・左右各5m超を検査。床は着地位置の約0.7m下、着地後の部分には低い天井を追加。落下時の前傾／方位・線路なし区間は維持。最終囲い22,224頂点。
- 自車の41番ノットまでを直進気味にし、42番で右3m、その後は既存44番へつなぐ。左の見かけの線路は別のSplineで左へ30m伸ばし、右ルートと再合流しない。左壁に開口を作って曲がった専用通路・終端壁を接続し、対向車の登場元を隠す。Approach End=0.17、Arrival Ratio=0.1へ調整し、右へ大きく向く前に正面左から対向車が迫る見せ方へ変更。Inspectorの再生成ボタンもこの形を生成する。
- 起動済みUnityはユーザーのPlay一時停止状態だったため編集モードへ戻して反映。別出力C#コンパイル、Unityコンパイル、Shaderエラーなし。3,904本の囲いray、最初の対向車の遮蔽／回避前の視認、正面45度以内・10m以内の接近、左の非合流、静的最短距離4.357mを検証。既存Course Verifyも成功（73ノット／409.209m、落下211.651〜248.664m、線路前126,582／後96,000頂点、3,001点frameと図の高低差を維持）。
- 最終Play Modeで全経路完走、実行時Errorなし。対向車接近／右通過（最短4.357m）、強化した揺れ（最大観測回転補正3.413度）、着地衝撃一回、頂点停止、着地停止と速度0.600からの発進、Pause/Resume、落下方位維持（最大更新間角度差0.1813度）、出口停止、Restart確認。降下・落下・隠れた左通路・出現時の画像を保存して、黒帯と画像余白の改善、広がった落下室、切り返し前の正面左に見える対向車を目視確認。編集モードへ復帰。
- 記録: Temp/RollerCoasterCourseValidation/presentation-rework-build.txt、同presentation-rework-route-verify.txt、Temp/RollerCoasterTrialValidation/presentation-rework-play.txt、presentation-descent.png／presentation-fall.png／presentation-hidden-left.png／presentation-left-reveal.png。SETUP／設計メモへ設定方法を追記。対向車は引き続き仮モデル、本番接続や最終演出の仕上げは未実施。
- 今回開始時にBook/Network/Rune関連コードと.vsの別作業変更が存在したため保持し、一切変更していない。他担当コード・原本素材・共有設定も未変更。BookScene SHA256は509ADABD49B02D51E1A0B90F179F5BEF1689A2CD3693E72AAA82F8CB00A22710で不変。Git開始時status/fetch/追跡先比較、終了時status/diff --check/追跡先比較成功、現在ブランチ0/0。禁止Git操作なし。
## 方向選択開始・終了のPC通知（2026-11-17）

- ユーザー確定に基づき、ルーン成功時にCastSelectionChanged(true)、方向選択の失敗／ページ終了／入力禁止時にfalseを通知。BookGameBootstrapから新規CAST_SELECTION（11、状態1byte）を既存ReliableSequenced経路で送信。送信開始失敗時はBootstrap.Updateで最新状態を再試行する。
- PCはBookNetworkServer.CastSelectionChanged(PLAYER_SLOT, bool)で受信し、IsPlayerSelectingCast(slot)で現在値を参照できる。Scene内の参照アダプターも既存Owner方式へ転送。発射時は既存CAST_MAGIC受信からfalseへ解除するため追加の終了パケットなし。切断時も該当プレイヤーを解除。重複した同状態はイベントを再発行しない。
- PC側の演出への接続は行っていない。利用側はCastSelectionChangedを購読し、必要なら購読直後にIsPlayerSelectingCastで現在値を取得する。クライアントとPCの両方の更新が必要。
- Unity 6000.3.23f1のRoslyn・既存参照設定で現行Runtime全体の別出力コンパイル成功（既存警告3件）。diff --check成功。Play Mode・端末間通信は今回未確認。既存RollerCoaster変更、他担当コード、Scene・共有設定を保持。

## 方向選択状態のPC通知に向けた現状調査（2026-11-17）

- 現行RuneTraceControllerはなぞり成功でWAITING_CAST_RELEASEへ進み、集合演出・元の指の解放後に方向操作が可能になる。方向選択の開始を通知する通信はない。TraceFailedはなぞり失敗と方向選択失敗を共用しているため、段階を区別する必要がある。
- 発射はCastConfirmed→RuneTraceInteraction→CastMagicCommand→SendCastSkill→CAST_MAGIC→BookNetworkServer.CastMagicReceived。PLAYER_SLOT・魔法ID・方向を受け取り、ReliableSequencedを使用済み。発射成功による方向選択終了はこの既存受信を利用できる。
- 開始の通知タイミング、PC側での用途、ページ変更・入力禁止・切断時の解除方針を確認してから実装する。今回は調査と記録のみ。現在MS-153/Feature/RollerCoasterはfetch後追跡先0/0。既存RollerCoaster関連の未コミット変更を保持。Play Mode・実通信確認なし。

## 滑らかな囲い・落下空間・対向車の右回避演出を実装（2026-11-17）
- ユーザーの「それで実装して」を受け、担当側で実装してRollerCoasterシーン保存。RollerCoasterSmoothEnclosureBuilderで0.25m間隔の連続断面から壁／天井／床を生成し、23,072頂点へ自動細分化。原本FBX・Texture・Materialの手動編集は不要。固定Seedと既存5枠Paletteの緑／青／桃色模様を維持。通常部分の隙間をなくした。
- 落下部分は、幅を持つ一定断面を急角度へ無理に曲げると内側が潰れるため、入口／出口で同一断面へ接続する閉じた縦長空間にした。落下中も囲いがあり、線路なしの落下は維持。コースの入口と出口は開口。囲いは通常4.8m角で、遭遇区間だけ広くする。Smooth切替・Mesh Stepと再生成ボタンをInspectorへ追加。Colliderは本番へ追加しない。
- RollerCoasterEncounterとEditorセットアップを追加。演出位置は着地後の最初の平坦区間。左へ続く見かけの線路と対向トロッコを配置し、自車は右へ3m膨らんで帰路へ戻る固定経路。実分岐切替・プレイヤー入力は使わない。41〜44番ノットを更新対象とし、区間外の手編集を保持。対向車は自車の進行に同期して接近し、Pause/Restartに対応。仮の車体／車輪／発光ヘッドライト／乗員を作成し、参照先差し替えに対応。
- 対向車接近のBegin/Peak/End、Approach End、Right OffsetをInspectorで調整できる。Right Offset変更後の「回避経路と囲いを更新」を追加。Original Left Routeは基準として保持し、囲い生成時は現走行経路の演出区間だけを基準形状に戻した一時Guideを使う。全コース再生成後には演出経路を再適用する必要がある。
- 別出力コンパイル・Unity内コンパイル成功。3,904本の壁／天井／床rayで落下を含む囲いの抜けと視点直近の壁干渉を検証。2,001点の接近シミュレーションで最短距離3.036mを確認。既存コースVerifyも成功し、73ノット／404.429m、落下211.651〜248.664m、線路前126,582／後93,108頂点。経路3,001点frame、図の高低差と境界、前半の線路なし落下を保持。
- 最終実Play Modeで全経路完走。対向車の接近／右回避／通過、実最短距離3.036m、頂点減速停止、着地停止と速度0.600からの再加速、Pause/Resume、Hamada揺れと着地衝撃一回、落下方位維持（最大更新間角度差0.5189度）、出口停止、Restart、実行時Errorなしを確認。接近・回避の乗車画像を記録して目視し、対向車が正面から接近して左をすれ違い、自車が右へ進む見え方を確認。編集モードへ復帰。
- 記録はTemp/RollerCoasterCourseValidation/smooth-encounter-build.txt、Temp/RollerCoasterTrialValidation/smooth-encounter-play.txt、同encounter-0/1/2.png。Setupと設計メモ更新済み。最終キャラクターモデル／音／演出位置と見せ方の仕上げ・本番ステージ接続は未実施。動画の再生確認はできておらず、ユーザーの画像と説明に基づく実装。
- 他担当コード・原本モデル・共有設定は未変更。BookScene SHA256は509ADABD49B02D51E1A0B90F179F5BEF1689A2CD3693E72AAA82F8CB00A22710で不変。既存未コミット変更を保持。開始時status/fetch/追跡先比較、終了時status/diff --check/追跡先比較成功、現在ブランチ0/0。禁止Git操作なし。
## 囲いの連続Mesh化と対向トロッコ演出の相談（2026-11-17）
- ユーザーから、外が見えない大きめの囲い／落下区間にも囲い／配色を維持できるなら滑らかなSpline Mesh化を希望。今回は現行コードと既存切替機能を調査した設計相談で、Scene・生成物・実装は変更していない。
- 現行囲いは変形しない筒を重ねる方式で、継ぎ目が残る。担当側RailMeshBuilder.Subdivideは長手方向の自動分割に対応しており、囲いにも応用可能。原本モデルの手動高密度化は必須ではない。連続断面での接続、内側表示、落下でのframeの反転・潰れ、色境界の一致は実装後に検証が必要。
- 対向トロッコが同じ線路を接近し、衝突直前に自車の経路を別ルートへ切り替えて回避する演出として理解。既存Arai/GimmickSplineSwitchPointがCartController.SetSplineを呼ぶ仕組みを確認。現在TrialRideはCourseの経路へ毎フレーム姿勢を戻すため、切替機能を置くだけでは接続できず、試走側の経路管理も調整が必要。囲いの分岐は通常の筒を重ねるだけだと壁が進路を塞ぐので専用接続空間が必要。
- 指定YouTubeは短縮URL／通常URLとも取得失敗。該当映像の細部は未確認。回避の位置・左右／上下・自動か入力かは未確定。説明に基づく実装案として回答。
- 開始時status/fetch/追跡先比較成功、現在ブランチ0/0。既存未コミット変更を保持。禁止Git操作なし。
## 囲いの固定配色配置と頂点減速・着地後加速（2026-11-17）
- ユーザー依頼を実装。RollerCoasterEnclosuresとEditor配置補助を追加し、RollerCoaster Course/Track Enclosuresへ168個配置してScene保存。既存duct_lane.fbxのduct_straightを担当側へ抽出し、全個体で同じMeshを共有。頂点は曲げず、幅／高さ4.8m、中心高さ1.8m、間隔2.2m、重なり1.4mで配置。落下区間は空け、入口／出口端は境界接線に合わせる。
- 元Atlasの緑・青・桃色の模様を専用MaterialのTexture Scale/Offsetで使い分ける5枠Palette。固定Seed=173、1〜3個のまとまりとシャッフル袋で偏りを抑える。毎回の再生で配色は変化しない。元FBX／Texture／Material／Importerは未変更。Generate対象の専用rootだけを置換し、Undo対応。Splineや設定変更後はInspectorの「囲いを再配置」を押す。
- SpeedProfileへCrest Approach Speed=0.65とCrest Launch Seconds=1.3を追加。入口速度6から頂点へ向けてSmoothStep減速し、頂点で既存0.7秒停止後、0から1.3秒で入口速度へ発進して下りの加速につなぐ。着地は停止1.2秒を維持し、発進速度2.5→0.6、加速時間3→4.5秒へ変更。Pause中は停止／加速時計を止める。コース形状・下り等の速度は維持。
- 別出力コンパイル成功。Unityで固定配色の再現性、全Palette使用、共有Mesh、経路3,001点のレール左右端／視点の囲い内収容を確認。継ぎ目と配色を走行画面で確認し、最終構成で全経路Play Mode試走に成功。頂点直前1未満への単調減速、頂点停止、着地停止、速度0.600から段階加速、Pause/Resume、落下の視線維持（最大更新間角度差0.4298度）、着地衝撃一回、出口停止、Restartを確認。実行時Errorなし。ログはTemp/RollerCoasterCourseValidation/enclosures-easing-build.txtとTemp/RollerCoasterTrialValidation/enclosures-easing-play.txt。
- 元Sceneの既存ブロック変更はCourseの子追加用TransformとSpeedProfile設定だけ。Main Camera／Cube／既存Cartインスタンスのブロックを保持。BookScene SHA256は509ADABD49B02D51E1A0B90F179F5BEF1689A2CD3693E72AAA82F8CB00A22710で不変。他担当コード・共有設定は未変更。既存未コミット変更を保持。開始時status/fetch/追跡先比較成功（0/0）。Git禁止操作なし。
- 囲いは直線モデルを重ねる方式で、曲がり角の段差は残る。密閉した壁の継ぎ目、最終照明、Collider、本番統合は未実施。設定・使い方をROLLER_COASTER_SETUP.mdと設計メモに追記。
## 既存Hamada機能による走行・着地カメラ揺れ（2026-11-17）
- RollerCoasterCameraMotionを担当側へ追加。Hamada/CameraShakeのSetRateOnTrolleyShakeとVHShake、CinemachineRotationExtension、既存6D Wobble Noiseを直接利用。他担当の原本コード・Prefabは変更していない。
- 速度に応じた小さな走行振動、上り／下りと傾斜変化による補正、停止時の滑らかな減衰、空中のレール振動抑制を接続。着地境界で一回だけ0.5秒、縦2.5度／横・ロール0.45度の減衰揺れ。Trial RideのCamera Motionから調整可能。
- 試走CameraにCinemachineBrain、車体配下に独立VirtualCameraを追加。車体姿勢補正の後にManualUpdateし、試走中の他Camera/Brainは一時無効化・終了時復元。Sceneを保存済み。コース形状・速度設定は維持。
- 別出力コンパイル成功。Unityで純粋な速度／坂／空中／停止の揺れ計算と参照接続を検証。実Play Modeで全経路を完走し、Cinemachineへ揺れ出力（rate最大1.000、回転補正最大2.229度）、着地衝撃一回、停止後速度2.500で発進、Pause/Resume、速度2.500〜28.000、落下方位維持（最大更新間角度差0.3753度）、出口停止、Restart、実行時Errorなしを確認。編集モードへ復帰。ログはTempのcamera-motion-build.txt / camera-motion-play.txt。
- 本番へ経路・速度・停止設定は再利用できるが、TrialRide全体は試走用。既存入口出口への接続、Stop/Battle/Rangeと速度所有権の調整、既存CameraManagerへの接続が必要。未統合・本番未検証。手順と制約をROLLER_COASTER_SETUP.mdへ追記。
- BookSceneのSHA256は509ADABD49B02D51E1A0B90F179F5BEF1689A2CD3693E72AAA82F8CB00A22710で不変。既存未コミット変更を保持。Git追跡先とのコミット差0/0、禁止Git操作なし。

## 着地停止と発進・急降下延長・らせん縮小・高低差調整（2026-11-17）
- ユーザーの4点の依頼を実装。着地後1.2秒停止、速度2.5から3秒で平坦速度10へ発進。急降下は水平長36→48m／落差24→36m／目標速度20→28。らせんは2周のまま半径18→12mから11.5→8.5mへ縮小し、新外側を旧内側12m以下とした。帰路の図形は維持し、First Hill Height 3.5→7.5m／Second 2.5→5.5m／Exit Drop 4→7.5m。
- Speed ProfileへLanding Stop Seconds／Landing Start Speed／Landing Acceleration Secondsと着地停止・発進の状態を追加。既存CartController.SetSplineで着地位置へ固定し、SetSpeedで停止・低速発進。落下速度24を平坦へ引き継がず、3秒の補間終了後に平坦速度へ滑らかにつなぐ。Pause中は停止・発進時計を止め、再開時に現在の発進速度を保持。Restartでリセット、着地より先からの開始では着地停止をスキップ。
- 起動済みUnityで現在の他設定を維持しつつ指定項目を反映してコース／線路を再生成・保存。図の俯瞰6境界と5区間の高低差方向、全経路3,001点frame、落下カメラ2,001点を再検証。急降下実距離43.563→60.434m、らせん190.665→128.785mで延長／短縮を確認。全体73ノット／403.456m、線路なし落下区間211.651〜248.665m、前126,582／後92,520頂点。
- 別出力コンパイル成功。実Play Modeの全経路試走で、頂点停止、着地停止、着地停止中のPause／Resumeと位置保持、速度2.500での低速発進、区間速度2.500〜28.000、落下カメラ方位維持（最大観測更新間角度差0.4073度）、出口到達・停止、Restartを確認してTrial Ride COMPLETE。実行時Error／例外なし。検証後は編集モードへ戻した。記録はTemp/RollerCoasterCourseValidation/ride-tuning-build.txtとTemp/RollerCoasterTrialValidation/landing-tuning-play.txt。
- 元のMain Camera／CartのPrefabインスタンス／Cubeの保存ブロックは変更なし。BookSceneのSHA256は509ADABD49B02D51E1A0B90F179F5BEF1689A2CD3693E72AAA82F8CB00A22710で不変。元モデル・他担当コード・共有設定は未変更。既存未コミット変更を保持。開始時status／fetch／追跡先比較、終了時status／diff --check／追跡先比較成功、コミット差0／0。禁止Git操作なし。

## 拡大図に沿った帰路・高低差と区間速度（2026-11-17）
- ユーザー指摘により、前回の「平坦な折り返しの後に山2つ」という解釈を修正。最新拡大図は右下の黒（平坦）→大きな赤（上りカーブ）→青（大カーブの下り）→左側の小さな赤（上り）→最後の青（下り）。この順で中心線と高さを同時に生成する5区間へ変更した。
- 図の6つの境界座標とBezier制御点を基準に作成し、Return Width 85m／Return Depth 58mで大きさを調整。First Hill Height 3.5m／Second Hill Height 2.5m、最後のExit Drop 4m。旧Flat Length／Hill Half Length／Return Radius／Angle／Sway／Exit Lengthは保存値を保持するが現行生成に使わずInspectorから非表示。ReturnSectionKnotsに5区間の6境界を保存し、Scene選択時に黒／赤／青／赤／青の線と名称を表示。
- 入口〜落下終端の0〜40番ノットは完全保持。落下設定4m前進／36m下降、空中区間256.525〜293.529mは維持。現在73ノット／443.815m、線路の前153,324／後89,904頂点。RollerCoasterシーンと試走構成を保存。
- 新規RollerCoasterSpeedProfileを担当側へ追加し、既存CartController.SetSpeedで区間速度を制御。目標値は入口6／直線下降20／らせん16／落下24／黒10／赤7／青16／赤8／青18。各値間をSmoothStep補間し、最初の頂点で0.7秒停止して発進する。停止時間0で無効。Pause中は停止時計も停止し、Restartで初期化、頂点より先から開始すれば停止をスキップ。区間速度を無効にすると従来Speed=12による一定速度へ戻る。元のRange／Stop衝突イベントへの接続や物理加速ではなく、他担当コード／Prefab原本は未変更。
- 別出力コンパイル成功。起動済みUnity内で俯瞰の6境界座標一致、5区間各200点の上り／下り／平坦の向き、接線の接続、前半ノット保持、全経路3,001点frame、落下部分にMeshなしを確認してCourse COMPLETE。帰路を拡大したSceneビューで図との対応を目視確認。
- 区間速度有効の実Play Modeで全経路を試走し、頂点停止、Pause／Resume、加減速、落下カメラ、出口停止、Restartを確認してTrial Ride COMPLETE。実行時Error／例外なし。実テレメトリで正の速度6〜23.994を確認。検証コードの正速度最小値がdomain reload後に0初期化される問題はInfinity初期値へ修正し、最終コンパイル成功。これは測定コードのみの修正であり、加減速は実ログと区間目標の両方で確認。ログはTemp/RollerCoasterCourseValidation/diagram-build.txtとTemp/RollerCoasterTrialValidation/diagram-speed-play.txt。
- 既存Main Camera／CartのPrefabインスタンス／Cubeの保存ブロックは開始時から不変。BookSceneのSHA256は509ADABD49B02D51E1A0B90F179F5BEF1689A2CD3693E72AAA82F8CB00A22710。元モデル・他担当コード・共有設定は未変更。既存の未コミット線路試作・資料を保持。開始時status／fetch／追跡先比較、終了時status／diff --check／追跡先比較は成功、コミット差0／0。編集モード・通常レイアウトへ戻しTrial Rideの速度設定を表示して引き継いだ。禁止Git操作なし。

## 緩やかな帰路と落下カメラの修正（2026-11-17）
- ユーザー指定の俯瞰図に合わせ帰路の半径12→26m、左右の振れ3→1mに変更。起動済みUnityの未保存編集を維持し、入口〜落下終端の0〜40番ノット完全一致を確認。落下の前進4m／落差36mは維持。現在55ノット／454.838m、線路の前半153,324／後半96,462頂点。RollerCoasterシーンを保存。
- 落下視線の原因は試走側の姿勢計算。鉛直に近いSpline接線の水平成分が落下途中で逆転する区間を確認（2,001点検査中694点で逆方向）。従来の水平接線へのLookRotationと、急角度の接線へ戻す補間が急回転を発生させていた。
- RollerCoasterTrialRideへ離陸／着地姿勢と離陸方位のキャッシュを追加。落下中の水平接線を使わず、離陸姿勢→前傾15度→着地姿勢をSmoothStepで補間。区間外では引き続き接線とupに合わせる。経路の空間形状や他担当コードは変更していない。
- 追加／変更コードの別出力コンパイル成功。起動済みUnity内で帰路生成、前半ノット保持、3,001点の経路frame、落下前後2,001点の視線の方位維持と連続性を検証。Quaternion.Angleの微小角丸めを避けるため、検査の微小角測定を相対Quaternionのatan2へ変更し、Unity内でも再検査に成功（最大隣接角0.0473度）。最終の俯瞰表示で緩い帰路を目視確認し、Courseを選択した編集モードで引き継いだ。
- 修正後の全経路を実Play Modeで再試走。落下中に実Cameraの水平方位が反転しないことと観測更新間の角度差を確認し、最大0.2094度。Pause／Resume、出口到達・停止、Restart、実行時例外／Errorなしを確認してTrial Ride COMPLETE。走行画面を目視し、検証後は編集モードへ復帰。ログはTemp/RollerCoasterTrialValidation/stable-camera-play.txtとTemp/RollerCoasterCourseValidation/gentle-build.txt。
- ユーザー質問へ、走行は既存CartController使用済み、速度は仮の一定値、カメラは追加した試走用と説明。既存のGimmickSpeedChanger／Range／Stop、HamadaのCinemachine／CameraManager／視線・揺れは本番へ利用可能だが未接続。試走車のKinematic／カメラ有効化／姿勢補正と既存構成の接続を整理する必要がある。今回既存カメラへ切り替えたとは扱わない。
- 既存の未コミット線路試作・資料とユーザー編集を保持。元Prefab／素材／他担当コード／共有設定は未変更。BookSceneのSHA256は509ADABD49B02D51E1A0B90F179F5BEF1689A2CD3693E72AAA82F8CB00A22710で不変。既存Main CameraとCubeの保存ブロックも不変。開始時status／fetch／追跡先比較成功、終了時status／diff --check／追跡先比較も成功しコミット差0／0。禁止Git操作なし。

## 落下後の帰路修正とPlay Mode試走（2026-11-17）
- ユーザー指定で落下後を「少し曲がりつつ入口側へ戻る」配置に変更し、その後トロッコ試走を接続。起動済みUnityのRollerCoasterシーンには未保存マークがあり、落下が前進4m／落差36mへ変更済みであることを目視・実データで確認。保存済みSceneへ戻さず、現在の設定と実ノットを引き継いだ。
- 帰路は平坦12mから半径12m／180度で左へ回り込み、左右の振れ3m設定と2つの山を通って入口側へ向く。Return Radius／Angle／SwayとHillStartKnotを追加。帰路適用時は入口〜落下終端の0〜40番ノットを完全一致で保持し、帰路のみを変更。現在55ノット／411.638m、落下区間は実距離256.525〜293.529m。線路は前153,324／後70,632頂点。将来の入口／出口接続とワープは未確定。
- 担当側RollerCoasterTrialRideとEditorセットアップ／検証を追加。Arai/TrokkoController.prefabをSceneへインスタンス配置し既存CartControllerをSetSpline／SetSpeedで起動。インスタンスだけRigidbodyをKinematic化し、既存FPSCameraを非アクティブ、箱表示の底面を経路高さへ合わせた。元Prefab・他担当コードは未変更。新アダプターはこの試走車両の回転Lerp遅延をLateUpdateで補正し、落下中は若干の前傾（15度）へブレンドする。
- Trial Rideの乗車カメラ・確認用Directional Light・Pause／Resume／Restart・出口停止を接続。Play中だけ同じSceneの既存カメラとAudioListenerを一時無効にして終了時に復元する。元のMain CameraとCubeの保存ブロックは今回開始時から不変。速度12、開始進捗0が仮設定。Spaceまたは画面ボタンで停止／再開、Rで開始位置へ戻る。頂点での演出停止／急発進、坂での加減速、実車輪合わせは未実施。
- 追加コードの別出力コンパイル成功、起動済みUnity内の実行も成功。帰路の入口側への向き、前半ノット保持、両区間の同経路共有、線路なし落下、全経路3,001点の位置／接線／upを確認してCourse COMPLETE。RollerCoasterシーンを保存。
- Play Modeで実際に入口→らせん→落下→帰路の山→出口まで走行し、Pauseによる進捗固定とResume、出口の位置誤差0.01m以内と停止、Restartで入口復帰を確認してTrial Ride COMPLETE。実行中の例外／Errorなし。乗車画面を目視し、検証後は編集モード・通常レイアウトへ戻してTrial Rideを選択。最終のテスト用状態初期化追記はコンパイルで確認。ログはTemp/RollerCoasterTrialValidation、今回の作成記録／前の実データはTemp/RollerCoasterCourseValidation。
- 既存の生成MeshはUndo／ユーザー編集のため保持し、自動整理しない。BookSceneのSHA256は509ADABD49B02D51E1A0B90F179F5BEF1689A2CD3693E72AAA82F8CB00A22710で不変。他担当コード／原本Prefab／素材／共有設定の編集なし。開始時status／fetch／追跡先比較成功、コミット差0／0。禁止Git操作なし。

## RollerCoasterシーンの仮コース作成（2026-11-16）
- ユーザー確定：入口で若干上って下の線路を隠し、下る直前に少し停止して急発進する狙い。落下中の車体は若干前傾。入口／出口のモデル位置は未確定、ワープは保留。最新方針は「まずスプライン形、その後カメラ・ギミック・スピード調整」のため、今回は形を先行した。
- 担当側RollerCoasterCourseとEditor生成／検証を追加。ユーザー作成済みScenes/RollerCoaster.unityへRollerCoaster Courseを追加して保存。既存Main Camera／Cube／環境設定のYAMLブロックはSceneRootsへの追加以外すべて作業前と一致。Scene GUIDも維持。
- 仮寸法：入口14mで2m上り、直線下降36mで24m下降、時計回り2周のらせんは半径18→12m／落差28m、落下前進8m／落差12m、平坦12m、半山長14mの山2つ（高さ3.5m／2.5m）、出口10m。経路長351.336m、47ノットの開いたSpline1本。入口／出口は仮位置で後から調整する。
- Ride Splineの先頭Splineを共有し、既存SplineController2にも参照を設定。落下前は0〜256.525m、落下後は271.784m〜終点の2つのRailSplineMeshを生成。約15.259mの空中経路には線路なし。生成Meshは153,324／47,616頂点、担当側Generated配下へ追加。停止・速度・カメラ・ワープ・車体前傾・実Cart試走は未接続。Araiの現行TrokkoControllerの表示はCubeの仮モデルで、実車輪の位置合わせは未実施。
- Inspectorから設計値による形と線路の再生成、または手編集したSplineを維持する線路のみの再生成に対応。後者は既存ノットの移動／ハンドル編集向けで追加・削除・並べ替えは対象外。落下境界はノット番号。接線は各接続で非ゼロかつ同方向とし、らせん半径変化の始終端を滑らかにした。全体再生成は2つの線路を先に計算してから反映する。
- 起動済みUnity 6000.3.23f1内で作成・検証。1本の経路共有、上り／直線下降、縮小する時計回り2周と連続下降、接線連続、落下区間の線路欠落、全経路3,001点の位置／接線／up、平坦と山2つ、資産参照を確認してCourse COMPLETE。別のPreviewSceneに複製して、線路のみ再生成で手編集保持、一括Undo／Redo、不正値で既存出力保持、元Mesh非変更も通過。検証専用Meshを削除し、Sceneビューで形を目視確認。追加Editorコードの別出力コンパイルも成功。ログと経路JSONはTemp/RollerCoasterCourseValidation。
- 検証要求をコード再読込前に送ってUnknown course requestとなった一度の実行は無変更。再読込後に再実行し通過。既存Unityをそのまま利用し、別Unityプロセスは起動していない。Unity UIは通常レイアウトに戻してCourseを選択。Play Mode／乗車視点は未実施。
- 他担当コード・原本Prefab／モデル・共有設定を編集していない。BookSceneのSHA256は509ADABD49B02D51E1A0B90F179F5BEF1689A2CD3693E72AAA82F8CB00A22710。開始時Git status／fetch／追跡先比較成功、コミット差0／0。終了時status／diff --check／追跡先比較も成功し、差分は担当側のみ。既存の線路試作・資料変更とユーザー作成RollerCoasterシーンを保持。禁止Git操作なし。

## 線路スプラインメッシュの初期実装（2026-11-16）
- ユーザー承認によりScripts/RollerCoasterへRailSplineMeshとEditor生成／サンプル作成／検証を追加。既存SplineContainerの先頭Splineを共有し、素材を長手方向に細分化・変形・反復配置。末尾切り詰め、生成区間、横／高さ調整、法線・接線・UV・頂点カラー・サブメッシュ維持に対応。実距離は生成内部だけで扱い、既存の走行／ギミック距離は変更しない。
- 実FBXのrail_straightだけをEditorの読取専用MeshData APIで抽出。担当側Data/RollerCoaster/RailStraight.assetと生成Mesh、Prefabs/RollerCoaster/RailSplineSample.prefabを作成。素材実寸は約2.527×0.220×3.034m。両端断面は一致。サンプルのYオフセット約-0.110222mは素材上端を経路へ合わせる仮設定。
- 再生成・保存ボタンとUndo／Redoを実装。生成前の計算が成功してから管理中の子階層だけを置換。Meshは毎回新規資産とし、過去出力はUndoとPrefab複製のため保持する。囲い、Collider、ゲーム中の再生成は追加しない。手順と制限をROLLER_COASTER_SETUP.mdへ記載。
- 追加コードの別出力コンパイル成功。Unity 6000.3.23f1内で実素材、カーブ／坂、頂点／法線／UV／マテリアル、断面一致、実距離指定と末尾、Transform、失敗時保持、手置き物保持、Undo／Redo、元Importer不変を検証しRail Spline COMPLETE。最初のUndo検証で参照復元の問題を発見し、破棄前の完全スナップショットへ修正後に通過。別起動でPrefab／生成Meshの読込も確認。
- 元マテリアルで全景／カーブ拡大を描画し目視確認。ログ・PNGはTemp/RailSplineValidation。描画バッチが画像出力後に終了待ちとなり、コマンドラインで今回の専用プロセスと確認して終了した。最終の資産保存処理は他のdirty資産を保存しないSaveAssetIfDirtyへ限定し、追加コードを再コンパイル済み。
- 実CartのPlay Mode走行と車輪の高さ／姿勢合わせ、既存ステージへの配置は未実施。次は複製した確認用構成で同じSplineを走る車体を合わせる。既存Scene・Prefab・素材原本・他担当コード・共有設定は編集していない。BookSceneのSHA256は509ADABD49B02D51E1A0B90F179F5BEF1689A2CD3693E72AAA82F8CB00A22710で前記録と一致。
- Git status／fetchは制限環境内で親HujiTVへのパス解決エラーとなったが、許可された環境で再実行して成功。MS-153/Feature/RollerCoasterは追跡先とコミット差0／0。未コミット変更は担当側資料と今回の新規RollerCoaster資産のみ。同期・Commit等の禁止Git操作なし。検証用Unityプロセスの終了も確認。

## 囲いの配置方針と線路生成の着手条件（2026-11-16）
- ユーザー指定により、囲いは曲げず、線路を囲えるよう少し大きめに配置する方針へ変更。ROLLER_COASTER_DESIGN.md冒頭へ旧案より優先する最新方針を追記。
- 線路生成は素材の軸・寸法・端面・走行基準高さを確認してから小規模試作へ進む案を整理。囲いの配置方法や演出全体の確定は初期試作を妨げない。今回は資料更新のみで生成コードは未実装。
- Git statusは親HujiTVへのパス解決エラーで失敗。差分・同期状況は未確認。Unity操作、Scene／Prefab／素材／他担当コードの変更なし。

## ジェットコースター設計の引き継ぎ確認（2026-11-15）
- AGENTS.md、ROLLER_COASTER_DESIGN.md、既存トロッコ設定ガイドと現行SplineController2／CartControllerを再確認。既存SplineContainerを共有し、素材を細分化・変形して線路と囲いを別レイヤー生成する設計段階。生成機能の実装は今回行っていない。
- 使用素材はAssets/map/bunki/duct_lane.fbxのrail_straight／duct_straightまで記録済み。次はUnity上の向き・寸法・断面・内面表示を確認し、軸／基準点／区間長を確定する。Unity操作・Play Mode確認なし。
- Git status／fetch／追跡先比較を試みたが、親リポジトリHujiTVへのパス解決エラーで失敗。ローカル資料の存在は確認できるが、未コミット差分・リモート反映・他PCへの共有状況は未確認。コード・Scene・Prefab・素材は変更していない。

## 魔法の発動方式を方向指定から分離（2026-11-11）

- MagicDataにMAGIC_CAST_TYPE（PROJECTILE=0 / INSTANT=1）とCastTypeを追加。InspectorのCast Typeから選択する。MAGIC_AIM_TYPEとは独立し、既存アセットは未設定時PROJECTILEとして従来の挙動を維持する。既存魔法の分類は推測で変更していない。
- 本側のRuneSpellEffectでCastTypeを参照。PROJECTILEは既存の弾プレビュー・飛翔を維持。INSTANTは弾プレビューを生成せず、ドラッグ中もルーンを発射位置に留め、確定時に0.25秒で拡大・フェードする。クールダウン終了による描画リセットでも発動中の演出を維持する。
- スワイプ操作と魔法ID・方向の送信は共通。明かり等のゲーム内効果自体は追加していない。PC側の受信・HamadaのMagicBulletManagerによる弾生成分岐は今回未変更。PC側で分類を利用する場合はMagicData.CastTypeを参照して連携する必要がある。
- Verify Rune Spell In Current Sceneに、INSTANTの設定取得、弾なし・移動なし・飛翔なし、リセット時の演出維持、演出終了の検証を追加。
- Unity同梱Roslyn・Bee参照による別出力Runtime/Editorコンパイル成功（既存Runtime警告3件）。Play Mode検証メニュー実行・目視・実機は未実施。Git終了確認は親パス解決エラーにより未完了。Scene・Prefab・他担当コードは未変更。

## 方向指定なしの魔法も上スワイプで発動（2026-11-11）

- AGENTS.mdと本記録を確認。NONEの魔法はルーン完成時の即発動を廃止し、完成演出→指を離す→上矢印へのスワイプで発動する。3方向魔法の操作は維持。
- NONEでは中央（上）の矢印のみ表示し、左右の選択・確定を拒否する。演出は上方向へ発射し、CastConfirmedと通信へ渡す方向は従来のNONEを維持。クールダウンはスワイプ確定時から開始。
- RuneSpellValidationとRuneFeedbackValidationの即発動前提を更新。上矢印のみの表示、左右拒否、単発通知、NONE維持の確認を追加。
- Unity同梱RoslynとBee参照で現行Runtime・Editorソースの別出力コンパイル成功（Runtimeは既存警告3件）。Unityが無視する末尾~のバックアップは検証ソースから除外。Play Modeでの検証メニュー実行、目視、Android実機・通信は未確認。
- 開始時のGit status/fetch/追跡先比較は成功し、追跡先との差分なし。既存変更はAssets/hatake/common/texture/number.png.metaのみ。終了時のGit差分確認は親リポジトリのパス解決／アクセス拒否で失敗。既存変更・Scene・Prefab・共有設定は変更していない。


## 左右の矢印と弾の軌道を一致（2026-11-10）

- 矢印の表示位置から発射起点への軸を求め、矢印の向き、ドラッグ中の投影、発射後の本側の弾プレビューに使用する。矢印の中心位置と送信する方向区分は従来どおり。
- BookSceneのPlay Mode検証が完走。左右の矢印の向きと、ドラッグ中・発射後の弾が同じ軸に揃うことを確認。

## ウサギの耳を目安にした矢印配置（2026-11-10）

- 火のページの参考画像を再確認し、左右の矢印を見開き幅の4.2％分ずつ外へ、見開き高さの4.5％分だけ下へ補正。中央の矢印、発射角度、入力判定は従来どおり。参考画像と配置値を照合。今回のPlay Mode目視は未実施。

## 黄色背景と手描きルーンの比率調整（2026-11-10）

- 左右の矢印を各射出軸上でさらに外へ移動。黄色背景を見開き高さの39％→36％へ縮小。手描きルーンは線の外接範囲の長辺が黄色背景の見える高さの約75％になるよう調整した。
- 素材の透過画素と配置・拡大率の計算を確認。今回のPlay Mode目視は未実施。

## 矢印の間隔と案内文字の微調整（2026-11-10）

- 左右の矢印を各射出軸に沿って外へ移動し、3方向の間隔を拡大。案内文字は見開き高さの2.5％分だけ下へ移動。黄色背景の描画サイズは見開き高さの39％。設定を静的確認し、今回のPlay Mode目視は未実施。

## 参考画像に合わせた発射ガイドの配置調整（2026-11-10）

- 3方向の矢印を20％縮小。黄色背景とルーン・発射起点を見開き下端から31％→39％へ移し、案内文字も上へ移動しながら黄色背景との間隔を広げた。
- 弾Prefabプレビューの表示幅・高さを3倍に調整。BookSceneの保存値と表示倍率を静的確認。今回のPlay Mode・Android実機の目視は未実施。

## 発射後の暗転解除をフェード化（2026-11-10）

- 方向確定と同時に弾を発射し、暗幕・黄色背景・案内文字は0.18秒のイージングでフェードアウト。フェード中の入力ブロックを解除する。
- BookSceneのPlay Mode検証が完走。発射直後に暗幕が残り、入力を遮らず、フェード終了時に非表示になることを確認。

## 完成ルーンの移動速度調整（2026-11-10）

- BookSceneと設定の初期値で、完成から中央下への到着を0.90秒から0.75秒へ短縮し、ユーザー指定で0.50秒に再調整。Float Durationは0.20秒、Gather Durationは0.30秒。保存値と到着時間の計算を確認。今回のPlay Modeでの体感確認は未実施。

## ルーン完成時の円形暗転（2026-11-10）

- 暗転を強め、見開き中央に柔らかな円形の明るさを残しながら周囲を暗くするビネットを追加。既存の暗転フェードに合わせて適用する。
- BookSceneのPlay Mode検証が完走し、火のページで円形の明暗と黄色背景・ルーン・矢印の表示をGame画面で確認。Android実機未確認。

## 黄色背景での方向固定解除（2026-11-10）

- 一度黄色背景の外へ進んだ後は、背景画像の高さの40％を半径とする範囲へ戻ると方向固定を解除。範囲内を移動している間は再固定せず、外へ出る方向で選び直す。初回の方向選択は従来の入力範囲を使う。
- BookSceneのPlay Mode検証が完走。黄色背景内の中心から離れた位置で解除し、別の矢印を選べることを確認。

## ドラッグ中の発射方向固定（2026-11-10）

- 一度選んだ矢印を指が中央下の発射点付近（開始判定半径の半分）に戻るまで固定する。弾は選択軸上を進み、方向変更は発射点へ戻ってから行う。発射の最小距離は選択軸上の移動量で判定する。
- BookSceneのPlay Mode検証が完走。中央を選んだ後に左へ指をずらしても固定されること、発射点へ戻って左を選び直せること、横にずらした位置で指を離しても固定方向へ発射することを確認。Android実機未確認。

## 発射前の弾を矢印の軸に沿わせる調整（2026-11-10）

- ドラッグ量を選択中の矢印の軸に投影し、中央は真上、左右は各斜め方向へ移動。指の横ブレは弾の位置に反映しない。方向プレビューは短いドラッグから行い、発射確定には既存の最小距離を使用。
- BookSceneの火ページでPlay Mode検証が完走。中央の横ブレ除去、左右の軸上移動、3方向の発射を確認。Android実機は未確認。

## 方向ガイドの間隔とルーンから弾への変化（2026-11-10）

- 矢印を約10％縮小し、3方向の外側へ移動。連番27枚の透過画素を確認し、末端が最も長いフレームでも黄色背景の外に出る距離へ調整した。
- 方向入力待ちと押しただけの状態では縮んだ手描きルーンを維持。ドラッグ開始後に0.18秒のイージングでルーンを縮小・フェードし、弾Prefabの表示へクロスフェードする。変化後は指の位置に追従し、方向確定時は離した座標から飛ぶ。
- BookSceneの火ページでPlay Mode検証が完走。待機、押下、変化途中、弾の座標追従、3方向の発射、失敗時の線の消去を確認。最後の矢印の余白調整は連番の画素範囲に基づく計算確認。Android実機未確認。

## 本の魔法発射演出の位置・合成と失敗線の修正（2026-11-10）

- 参照動画の1.25秒フレームを見直し、お手本右下の番号3との位置関係に合わせ、発射点を見開き下端から25％→31％へ変更。BookSceneの保存値も更新。矢印の根元は黄色背景の上縁付近に配置し、案内文字の位置・サイズも調整。
- 黄色背景の拡縮を停止。描画済みの本テクスチャの対応座標をサンプリングし、暗さを残した紙面にOverlay合成する。
- 失敗通知時に手描きストロークを破棄し、撮影前にCanvasメッシュを更新する。Unity 6000.3.23f1で保存済みBookSceneを開き直し、火のページのVerify Rune Spell In Current Sceneが完走。方向選択と、指を離す前の失敗画面に手描き線がないことをGame画面で確認。Android実機は未確認。

## 本の魔法発射演出の実装（2026-11-10）

- 添付PNG29枚をResources/RuneSpellへ原本のまま取り込み、元ファイルとのSHA-256一致とUnityの.meta生成を確認。矢印は上向き連番27枚を24 fpsで再生し、既存の判定角度で左右中央へ回転。方向入力待ちから表示し、スワイプ中は判定した方向だけ黄色にする。
- 成功時の手描き線を白い線のスナップショットとして表示し、イージングと弧で縮小しながら中央下へ移動。暗幕をフェードインし、黄色素材をスクリーン合成して紙面を透かす。到着前後に案内文字を表示する。既存の方向判定・発射通知・クールダウンを使用。
- BulletPreviews.asset に登録した実弾PrefabのVisual子階層を専用カメラで256×256のRenderTextureへ描画する。対象はClose／Fire／Ice。未登録時は縮小した手描きルーンを表示。共有Scene・Prefab・ProjectSettingsへの実装変更なし。
- Unity 6000.3.23f1の既存BookSceneで Verify Rune Spell In Current Scene が完走。素材27枚のSprite読み込み、手描き線の縮小移動、CloseのPrefab表示、矢印のアニメと色、3方向の単発通知、解除条件、即時発動を検証。入力は合成ポインター、目視はGame画面のスクリーンショット。Fire／Iceの画面表示、Android実機およびPCとの実通信は未確認。

## 本の魔法発射演出の素材・現行構成確認（2026-11-10）

- 添付の4秒動画をフレーム抽出して確認。なぞり線が形を保って少し浮き、縮みながら中央下へ移動する。暗転した本に黄色の光を重ね、案内文字と3方向の矢印を表示。入力中は選んだ方向の矢印が黄色に変わる。素材は Text_Hanatsu.png、Zyumon_Z.png、上向き矢印の連番27枚（024〜050）。同じ連番を回転して3方向へ利用できる。
- MS-133/Fix/BookShotAnimation に切り替え後、BookSceneの初期ページとMagicData、MagicBulletManager.prefabの参照を再確認。初期4ページのうち、弾を使う魔法はClose・Fire・Iceで、登録済みのMagicBulletClose／Fire／Iceを参照できる。Open・検証用魔法にはマネージャーPrefab上の対応弾登録がない。
- 本側は引き続きRuneSpellEffectの粒子収束とRuneCastOverlayの方向選択を使用し、静止矢印は押下中に表示する。この時点では素材取り込み前。実装・検証結果は上段を参照。
- Git fetch後、追跡先とのコミット差分・確定ファイル差分なし。開始時からの.vs配下2ファイル、BookTexture_A.renderTexture、number.png.metaのローカル変更を保持。

## BookScene のターゲット演出（2026-11-04）

- 参考動画の白い渦に合わせ、作業中に保存された BookScene の `TargetCircle/visual` に `ターゲット_064.png` と BookTarget マテリアルを割り当てた。2層の UV 歪みと加算合成で、輪郭の揺れと白い発光を表示する。
- BookTargetMotion は有効化時に2倍から0.6秒で縮め、4秒周期の時計回り回転をイージングする。歪み・流速・発光はマテリアル、縮小・回転はコンポーネントで調整できる。親の配置は保存時の X=-20.9 を維持。
- Unity 6000.3.23f1 の別プロジェクトで D3D12 シェーダーパスのコンパイル、Sprite のローカル ID と4頂点メッシュを確認。C# の単体コンパイルと Scene の参照も確認。BookScene の Play Mode 表示と Android 実機は未確認。
- Git fetch と追跡先比較を実施し、開始時点で追跡先とのコミット・ファイル差分なし。既存の未コミット変更と作業中に保存された TargetCircle の構成を維持。

## トロッコステージ設定ガイド（2026-11-04）
- TROLLEY_STAGE_SETUP.md に、Arai のスプライン・分岐・停止・速度変更、Hamada の衝突イベント・カメラ、戦闘開始から再発進までの設定手順をまとめた。
- Main_Game_Scene_Alpha、Arai の分岐サンプルと Stage Prefab、関連 C# の静的調査。Unity Play Mode は未確認。今回の変更は資料と作業記録。
- Git fetch と追跡先比較を実施。現在のブランチと追跡先のコミット・ファイル差分はなく、作業開始時に共有設定・本関連アセット・本記録などに既存の未コミット変更があった。

## 泡の仮Prefabと獲得プレビュー（2026-11-04）
- BookSceneを開き、Play Modeに入る前に Tools > YasudaHaruto > Preview Page Drop and Acquisition を選ぶ。Gameビュー右上に仮Prefabの落下と回収、本側にID 5への自動めくりと獲得演出が出る構成。ID 5の泡を2つ落とし、実際のローカルUDP接続を通して本が1回だけ追加・表示することを確認する。結果は右上とConsoleに表示。
- PreviewPageBubble.prefabは仮の透明球・紙片・インク線で構成。検証用ステージ・カメラ・サーバー・クライアントはPlay Mode中に生成する。既存のScene、敵、戦闘管理の保存データは編集していない。ローカルUDP 7777を使うため、同じPCでゲームサーバーを起動中なら停止してから試す。
- プレビューコード単体のEditor向けC#コンパイル成功。UnityバッチはPlay Mode開始前に終了コード1で停止したため、PrefabのUnity上でのインポート、Gameビューの表示とE2E動作は未確認。

## ページドロップ・獲得基盤（2026-11-04）
- Assets/YasudaHaruto内にBattlePageDropsを追加。PC側のオブジェクトに付けて、撃破確定時にReportEnemyDefeated(enemyId, worldPosition)、戦闘から次へ進む時にCollectBattleDrops(cartTarget)を呼ぶ。後者は最後の泡の落下を待って一斉回収する。敵／戦闘コードと保存済みScene・Prefabへの配線は未変更。
- InspectorのAssignmentsで敵IDからPageIdを割り当てる。MiniGhost_A/B/CはID 5が初期値。Bubble Prefab、Bubble Material、Ground Layersは任意。Prefab未指定時は透明球と紙片の仮表示。Play ModeでPreview Cart Targetを指定し、コンポーネントの「Preview / Drop Page Bubbles」「Preview / Collect Page Bubbles」で手動検証できる。両者への送信を試す場合はBookNetworkServerでゲーム開始済みの状態にする。
- PCは到着したページをセッション内にID単位で保持し、両プレイヤーへ送信。後から接続したプレイヤーには過去分を演出なしで送る。クライアントはScene初期化前の受信も保持する。履歴はPC側サーバーの稼働中のみ保持。
- 本は所持ページだけをID順に表示。追加先へ自動めくりし、表示時に短い金色の演出を再生。重複は初期所持も含めて拒否し、削除／入れ替え／辞退処理は停止。旧検証用の呼び出し口はコンパイル互換のため残しており、旧仕様を検証するメニューは現仕様の確認には使えない。
- Unity同梱RoslynとBeeの参照設定でRuntimeの別出力コンパイル成功（既存警告3件）。Play Mode、仮素材の見え方、PCとタブレット2台の通信・再接続は未確認。Git statusで担当フォルダ内の変更のみ確認。

## 敵撃破によるページドロップの現状確認（2026-11-04）
- 保存済みコードとSceneを静的調査。BattleManagerはアクティブ敵0件と制限時間切れを同じ終了イベントに流す。MiniGhostの個別時間切れからBeginDyingを呼ぶ箇所は現行ではコメントアウトされている。SwarmGhostはEnemyBaseを継承せず独自のDieを持つ。
- BookSceneの初期見開きはID 2・3・4。現在参照するTestPageDatabaseの登録はID 2・3・4・5（TestPage 3）で、初期所持を重複扱いにすると現登録で新規候補はID 5のみ。現行の所持追加は同種複数所持を許容する。SendAddPageの戦闘側呼び出しは未接続。
- 現在のBookServerLobbyはBookServerGameを指定する。保存済みBookServerGameにはBattleManager／CartControllerの直接記述が見つからず、Main_Game_Scene_Alphaで両方の配置を確認。統合先、対象敵・固定ページ割り当て、時間切れと重複／未接続時の扱いは確認待ち。
- ゲームコード・Scene・Prefabの変更、Unity実行なし。調査開始時のGit statusはクリーン。fetchと追跡先との比較を実施し、コミット・ファイル差分なし。

## ワンボタンのサーバー探索・接続（2026-11-03）
- ユーザー指示：タブレット先起動／PCサーバー後起動で、毎回IPを入力せずボタン1回で探索・接続したい。BookConnectionUIの既存接続ボタンを、IP未編集時は新しく4秒探索→発見IPへ選択中Playerで接続する処理へ変更。起動時の探索は従来どおりIP補完のみ。探索終了後も同じボタンで再探索できる。
- ボタンのTMP表示をFind Server & Connectへ変更。IPを編集した場合は探索・自動接続予約を止め、Connect to entered IPとして手入力先へ接続する。OnSearchServerButtonPressedは補完専用のまま維持。登録・PC開始待ち・Scene遷移の既存処理は維持。Scene配線変更なし、元CP932文字コードを保持。
- 現行RuntimeソースをUnity同版Roslyn／Bee参照設定で別出力コンパイル成功、既存警告3件。初回は古いrspの移動済みソース参照で失敗したため一覧を現行へ再生成、Unityが無視する末尾~バックアップを除外して成功。Unity Play Mode、ボタンの目視、PC／Android実通信は未確認。クライアントAPK再ビルドが必要。同一ネットワークのServer1台想定、探索UDP7776／本通信7777は従来どおり。

## 次期ゲーム連携の現状確認（2026-11-03）
- ユーザー指示：本シェーダー／Android負荷対策はいったん保留。敵撃破によるページドロップ・獲得、敵のお邪魔行動、途中の通信対応を進める前の現状調査を実施。今回の変更は本記録のみ。
- ページ：BookInventory／BookGameControllerに追加・削除・同種複数所持・満杯時の入れ替え／辞退が実装済み。BookSceneは初期3見開き、上限8、受信待ち最大16。SendAddPage→ADD_PAGE→BookGameBootstrap→BookPageRequestQueueの受信経路も存在する。Assets内C#検索でSendAddPageの外部呼出しは見つからず、敵撃破→ドロップ生成→回収→獲得先決定の連携は未実装と判断。PageFactoryがページのMagicDataを発動コマンドへ接続するため、魔法ページ追加の基盤は再利用できる。
- お邪魔：4枠状態、左右擦り／スクラッチ、4番枠の通常操作制限、見開きごとの保持、通信受信・めくり中予約は実装済み。SendObstacleの実呼出しはServer.UpdateのSpaceキー→PLAYER1／種類1のみ確認。敵の攻撃からの送信、対象選択・頻度等の管理は未接続。仮素材・画面Overlay表示、解除通知／再接続同期なしという制約も残る。
- 通信：登録承認／拒否、開始通知、Serverロビー、Scene跨ぎ維持、自動再接続、自動探索のコードが存在。古いSERVER_DISCOVERY.mdの「登録承認なし」は後続SERVER_LOBBY.mdの実装で更新済み。ロビー追加後のPlay Mode統合検証・実機検証は過去記録で未完了。共有EditorBuildSettingsはClient起点とBookSceneのみ有効で、Server用Scene追加は未反映（個別Build Profileは今回未確認）。
- 獲得通信はPageIdのみで要求ID・適用確認・切断中保存・再接続時の所持同期がない。Clientイベント購読前の受信保持もない。ドロップ回収の重複・取りこぼし防止には獲得イベントの設計が必要。SendAddPageはEndSend結果を戻り値へ反映しておらず、trueを本への獲得成立として扱わない。
- 推奨順：獲得先／回収方式／ドロップ内容を設計→既存ページ管理へ接続→敵のお邪魔発生と対象管理→ロビー検証と獲得通信の確認応答・再接続対応。MiniGhostは時間経過でもBeginDyingへ進むため、Destroyや死亡演出だけを撃破報酬の条件にしない。他メンバーの敵コード／共有資産の変更範囲は実装案で明示する。
- 確認は保存済みコード・Scene・資料の静的調査のみ。今回Unity起動／Play Mode／実機検証なし。Gitは通常権限で親パス解決失敗後、承認付きstatus・fetch・追跡先比較に成功。MS-88/Feature/USBTransmissionは調査開始時クリーン、追跡先からの追加コミット・ファイル差分なし。履歴操作は行っていない。

## Android本表示の負荷調査・実装保留（2026-11-02）
- ユーザー指示により今回は調査と解決案のみ。コード・Scene・Material・共有設定は変更していない。実機の本画面はユーザーが開き、ADBで読み取り計測を行った。
- Mi A3/Adreno610/OpenGLESで通常ページを表示した最新60フレームの平均1455.93ms（0.687FPS、最小766.22ms、最大1800.06ms）。同時期のUnityMainは0〜2%、UnityGfxDeviceWは0〜1%で、CPU計算過多よりGPU/描画ドライバー側の完了待ちを強く示唆。GPU個別パスの時間は未取得で、本合成/Bloom/撮影の寄与割合やドライバー固有問題は未確定。
- 撮影A/Bは現状800×450だが、本合成の出力高さ1000と毎フレーム処理は残る。URP Render Scaleを下げても自前合成RTの寸法は連動しない。紙のにじみ6追加サンプル、手続きノイズによる凹凸等、Bloom6段（最大11 Blit）、通常時にも継続する撮影が有力候補。燃焼粒子や暗転ぼかしを通常時にも常時実行と誤認しない。
- PSS約211MiB、SwapPSS6KB。低メモリ通知はあるが強制終了/GCが主因との証拠なし。GPU稼働率ノードはアクセス拒否、温度HALは未準備で温度要因は未判定。
- 提案：同条件で単純合成/Bloom停止/撮影停止/合成解像度だけの変更を個別比較。その結果に応じ、静的な紙質の事前生成・再利用、表示変更時だけ更新、紙質のテクスチャ化、通常と重い演出のシェーダー分離、Bloom削減を優先。文字の撮影解像度を一律に下げる案は後回し。まだ未実装。
- 詳細・採取データは作業用フォルダーのandroid-book-performance-investigation.md、android-book-latency.txt、android-book-cpu.txt、android-book-screen.png。Git確認/fetch/差分は既存の親パス解決エラーで失敗。履歴変更は行っていない。

## Android本表示の暫定軽量化（2026-11-02）
- 切り戻し済み：ユーザーが別の手法で対応中のため、追加したBookAndroidBuildQuality.csと.metaを撤去。Androidビルド時の軽量設定上書きを停止した。既存のシェーダーコンパイル対策と他の変更は維持。以下は撤去前の作業記録。
- ユーザー報告：ShaderCache再生成後はAndroid実機で本が表示されたが、非常に重く操作できない。静的調査ではBookFlipViewが高さ1000の合成を毎フレーム実施し、Bloom最大11 Blit、暗転ぼかし5 Blit、紙の凹凸・インクにじみ処理を追加していた。GPU/CPUフレーム時間の実測は未実施で、支配的ボトルネックの確定とは区別する。
- 担当側EditorにBookAndroidBuildQualityを追加。AndroidビルドのAssets/YasudaHaruto配下のSceneコピーだけに適用し、専用ControllerのFlipView出力高さを最大500へ制限、Bloom・暗転ぼかし・PaperBump・InkBleedを無効化する。Materialはビルド用に複製し、元Material・保存済みScene・Prefab・hatake原本・共有設定には変更しない。撮影元の解像度やページめくり・入力・通信は変更していない。
- Unity同梱Roslynと現行Runtime DLL/Unity参照を使った別出力C#コンパイルは成功。ビルドScene処理の実行・端末FPS・画質・操作性は未確認。次はClean Build後にEditor.logの「Book Android quality:」で適用を確認し、実機で操作と文字の可読性を確認する。切り戻しはこのEditorスクリプトと.metaの撤去後にClean Buildする。
- 端末ログにAPP_CMD_LOW_MEMORYがあったが、最新終了履歴はUSER REQUESTED/remove task（PSS279MB/RSS369MB）で、OSのメモリ不足強制終了とは確認されていない。
- Git status/fetch/追跡先差分は既存の親リポジトリパス解決エラーで失敗。既存変更を維持し、Commit/Push/ブランチ操作は行っていない。

## フチ撤去後も続く表示揺れの履歴調査（2026-11-02）
- ユーザーから切り戻し後も揺れが続くとの報告。読み取り専用のGit履歴・差分調査を実施。YasudaBookViewController.csとBookScene.unityにはHEADとの差分なし。フチ追加・撮影ポストプロセス上書きは撤去済みで、UnityのRuntime DLLの更新日時も切り戻し後だった。
- 有力な原因候補：058b5b1（2026-10-27 21:00、Multi Resolution対応 ベース1/2 TAA）でPC_RPAssetのm_RenderScaleが1→0.5、m_UpscalingFilterが0→4へ変更。ローカルURPソースで4=STPを確認。10/29のDevelop統合履歴より前の共有描画変更で、フチ導入より前から現構成に含まれる。
- 現在のEditor品質はPC（index1）、GraphicsSettingsとPC品質設定は該当PC_RPAssetを使用。本の撮影カメラは既定Renderer・ポストプロセス有効。連続撮影は20b538dd（10/21）からの処理。URPローカルソースはSTP時に投影へjitterを適用し、STP/TAAがpostProcessEnabledに依存することを確認。
- 前回の撮影ポストプロセス無効化はSTP停止と半解像度設定の残留を同時に起こすため、画素変動停止と可読性低下の両方を説明できる。前回の「ポストプロセスが原因」という説明は具体性が不足していた。共有設定の当該コミットを隔離したA/B実行は未実施なので、発症コミットの確定とは区別する。
- 今回は調査のみ。ゲームコード・Scene・共有URP設定は未変更。次に検証するなら本撮影だけ等倍・時間方向の拡大なしの描画経路を用意し、同条件で可読性と揺れを比較する。ゲーム全体の描画設定を無断で変更しない。

## フチ導入前の描画処理へ復帰（2026-11-02）
- ユーザーからポストプロセス無効化後の画質低下・文字の読みにくさ・フチが本に収まらないとの報告。ユーザーが許可した切り戻しを選択し、このチャットで追加したフチ表示と撮影カメラのポストプロセス上書きを撤去。
- YasudaBookViewControllerの通常・ライブ・取消・一覧更新の全撮影経路を元のBookPageView.ShowPage直接呼出しへ復帰。BookGameControllerのRegisterPageFrames呼出し2箇所を除去。撮影解像度・画像Importer・Scene・Prefab・hatake原本・共有設定には変更なし。
- BookPageFrameSettings.cs、Resources/BookPageFrameSettings.asset、Editor/BookFrameValidation.csと各.metaは、作業フォルダーframe-rollback/archivedへ退避。フチ画像などユーザーが追加した画像素材は保持。修正前の担当側2スクリプトもframe-rollbackへバックアップ。
- Runtime別出力コンパイル成功（既存警告3件）。切り戻し後のPlay Mode・実機画質は未確認。過去の画素一致検証は撮影の静止性のみを確認したもので、可読性・画質維持を保証していなかった。フチを再実装する場合は元の画質を基準にし、画像が見開き用か／紙の有効表示領域とUVの対応を先に確認する。

## 開いたページの表示揺れ調査・対処（2026-11-02）
- ユーザー報告：本を開いた後も操作せずに画像がガクガクする。既存BookSceneのPlay ModeでUI座標を採取し、本文RectTransformの移動は検出しなかった。
- 撮影元RenderTexture（600x600）のGPU読み戻しを比較。撮影カメラのURPポストプロセス有効時は静止ページでも毎回約4.1〜5.0万画素が変化し、RGBの差が8を超える画素も約2800〜5800あった。元・ライブ撮影CameraのrenderPostProcessingを無効化すると5回の採取で差分0。比較ログは作業フォルダーframe-validation/capture-comparison.txtへ保存。
- YasudaBookViewController.Awakeで撮影カメラのrenderPostProcessingをfalseに設定。ライブ撮影リグ複製より前に適用し、両方へ反映。Sceneアセット・hatakeコード・共有URP設定・フチの表示処理は未変更。本の合成シェーダーによる紙質・めくり・発光は維持。ポストプロセス内の個別の原因エフェクトまでは未特定。
- Editor検証メニューVerify Page Frame Stabilityを追加。Play Modeで見開き1を開き、撮影カメラの設定・UI座標・静止テクスチャの5回の一致を検証する。診断用の自動実行と一時設定切替は最終版から除去。
- Runtime別出力コンパイル成功（既存警告3件）。修正後にUnityのToolsメニューからVerify Page Frame Stabilityを実行し、FRAME STABILITY PASSを確認。フチ付き見開き1で5回すべて撮影画素差分0、通常・ライブ両Cameraのポストプロセス無効とUI座標の安定を検証。Play Modeを終了し、Scene保存はしていない。Git操作は行わず、既存の未コミット作業を保持。Android・別PCでの再現確認は未実施。

## ページ種別ごとの下地込みフチ（2026-11-02）
- ユーザー指示により暗転対応を後回しにし、本文より後ろへ下地込みフチを描画する処理を追加。担当側YasudaBookViewControllerとBookGameControllerのみ接続変更。hatake原本・Scene・Prefab・シェーダーは未変更。
- BookPageFrameSettingsを追加し、Resources/BookPageFrameSettings.assetへ魔法用Jumon_Huti、攻略用Obake_HutiをTexture2Dとして設定。横長の見開き画像という前提で、左ページはUVの左半分、右ページは右半分を表示。画像交換は共通設定assetで行える。View Controller側の設定参照で上書き可能。
- 判定元はPageData.PageType。見開きの並びに合わせて左右の種類を保持し、同じBookPageDataを異なる種類で共有しても混同しない。追加・入替候補は撮影完了時に種類一覧も確定する。固定ページ・表紙内側・OBSTACLEには専用フチを付けない。
- 撮影用BookPageView直下の最初の子へRawImageを配置し、本文の後ろ／親の紙色より前へ描画。入力判定を無効化し、ページ内容の画像インデックスへ混入させない。通常・元ページのライブ撮影・めくり先・めくり取消・一覧更新の撮影経路へ適用。
- Unity 6000.3.23f1同梱Roslynと既存Bee応答ファイルによるRuntime別出力コンパイル成功。既存警告3件。Play Mode、見開き画像の左右分割の目視、ページめくり・追加入替の実操作は未確認。暗転からフチを除外する処理は未実装。

## フチ画像の表示設計相談（2026-11-02）
- コード静的調査のみ。BookPageViewのUIを撮影し、YasudaBookViewControllerが現見開き・旧見開きのRenderTextureを管理する構成を確認。BookFlipComposite.shaderは合成後にBookApplyDimを適用するため、撮影元でフチのMaterialを分けるだけではこの暗転を除外できない。
- 提案：ページ種別ごとの共通フチ設定を用意し、撮影元で本文・ゲーム状態用暗転・フチの順に合成する。ゲーム状態の暗転を撮影前へ移せる場合は既存めくり経路を再利用可能。合成後暗転を維持する場合はフチ専用テクスチャ／マスクと同じめくりUVでの処理が必要。紙の折り影・遮蔽とゲーム状態の暗転は仕様を分ける。
- ゲームコード・Scene・Prefab・画像設定は未変更。Unity実行・表示検証は未実施。既存の未コミット変更を保持。Git status/fetch/追跡先比較を実施し、追跡先との確定差分なし。

## 現在の状態
新しい本モデルへの統合完了。
ルーン入力・ページめくり・魔法通信は動作確認済み。
※動作確認の根拠は下記記録を参照。魔法通信はユーザーがテスト済みで問題なしと再確認しており、追加の再テストは不要。

$12026-10-29：お邪魔4枠の初期実装。左右擦り・スクラッチ、枠保持、4番枠の操作制限、付与通信と予約を追加。Editor／現行SceneのPlay Mode検証と既存RuneFeedbackは通過。完成素材、実機通信、物理操作は未確認。詳細は末尾とBOOK_OBSTACLE_IMPLEMENTATION.mdを参照。

## 次のタスク
- ページ追加・削除の統合
- 不要コードの調査・削除
- ルーン描画中エフェクト
- 射出方向選択演出

## 注意点
- hatake配下は原則変更禁止
- チーム共通Scene・Prefabの変更は相談
- 他メンバーのコード変更は事前相談
- Commit / Pushはユーザーが実施
- Pull / Merge / Rebase / Stash / Reset / ブランチ操作もCodexは実行しない
- 新しい会話でも最初にこのファイルと同階層のAGENTS.mdを読む。新規会話へ両パスの読込指示を渡す（自動読込に依存しない）。

## 調査結果（2026-10-21）

### 開発環境とGit
- Unity 6000.3.23f1を指定。同版Editorのローカル実行ファイルも確認した。
- URP 17.3.0 / Input System 1.20.0 / Transport 2.7.4 / Test Framework 1.6.0をmanifestで確認。
- Build SettingsはTransportClientTest、BookSceneの順で有効。TransportServerTestも存在するがビルド一覧には含まれない。
- Gitの管理ディレクトリは親のHujiTV/.git。通常実行は親へのアクセスで失敗したため、承認付き実行でstatus・fetch・リモート差分を確認した。
- ブランチ：MS-63/Feature/BookViewSystem。HEAD：0599d35。fetch後の追跡先origin/MS-63/Feature/BookViewSystemとコミット差分なし。
- 調査開始時点で既存変更あり：.vs配下、Assets/Settingsの3アセット、TestPage.asset、BookScene.unity、BookPageAreaDetector.cs、hatakeのBookFlipView.cs・BookPageView.cs・number.png.meta。
- BookGameBootstrap、BookGameController、BookFlipCoordinateMapper、BookFlipCoordinateTest、BookGameDragInputと各.metaは開始時点で未追跡。Codexの作成物ではない。既存変更は保持した。

### 構成と修正候補
1. ページ追加・削除の統合：BookGameControllerは初期配列からPageInstanceを生成し、見開き番号から配列位置を求める固定構成。BookNetworkClient.AddPageReceivedの購読は旧BookTestBootstrapにあり、新BookGameBootstrapにはない。BookPageServiceも旧BookModel依存。表示と論理状態を同時に更新する連携の設計が必要。
2. ページの単位確認：hatake.BookControllerにはAddPage / RemovePage、InsertLeaf、InsertSpreadPages、BurnSpread等がある。新構成は固定ページと通常見開きの左右を前提とするため、単ページAPIをそのまま呼ぶと整合性を崩す懸念がある。既存公開APIで接続可能か先に検討し、hatake変更が必要なら相談する。
3. 通信初期化：BookGameBootstrap.StartでBookNetworkClient.Instanceを一度取得する。未生成時はnetworkServiceがnullのままとなる。CastMagicCommandは通信結果を使わないため、起動順・未接続時の表示・再接続時の挙動を確認する。
4. 初期化失敗後の入力：BookGameBootstrapはGameControllerの初期化成功より先に入力を初期化する。設定不備時の操作可否を確認する。
5. 入力と終了処理：BookGameDragInputの無効化、ページ変更、ルーンチャージ中の操作について、状態の復帰と入力競合をPlay Modeで確認する。現時点では不具合断定ではない。

### 削除候補（削除未承認・未実施）
- MagicSystem.cs：クラス本体がコメントアウトされている。ただしGUIDがTransportServerTestに残るため、Scene上の状態を確認してから判断する。
- OldBook.prefab：Assets内のunity / prefab / assetのGUID検索では参照を検出しなかった。文字列・実行時ロードや利用予定は未確認。
- 旧BookModel / BookController / BookDisplayController / BookTestBootstrap一式：新構成への移行完了後の候補。旧BootstrapとDisplayはBookSceneとHamada/Scene/BookSceneHamadaから参照されており、現時点で削除しない。通常C#クラスはGUID参照がなくても使用される。
- BookRaycastTest、BookFlipCoordinateTest、RuneTestBootstrap、RuneRealtimeEvaluationTest、DebugRuneTraceView等の検証系：BookSceneに参照が残る。一部はHamada側Sceneにも参照あり。参照の有無と有効状態・検証用途を分けて確認する。
- GUID検索は静的な一次調査であり、未使用の証明ではない。他メンバーのScene変更が必要な場合は事前相談する。

### 推奨作業順序
1. ユーザー自身が既存未コミット変更を確認・整理し、現在の動作基準を確定する。CodexはGit履歴操作をしない。
2. BookSceneのInspector参照・旧新コンポーネントの有効状態を確認し、接続→本を開く→ルーン入力→方向選択→魔法送信→ページめくりを再確認する。
3. ページの追加・削除仕様（対象、挿入位置、上限、固定ページ保護、表示中ページ削除時、通信形式）を決め、新表示と論理状態の連携を設計する。
4. 承認された範囲でページ追加・削除を統合し、ページ操作中・切断時・再接続時を検証する。
5. 新旧参照を再調査し、チームへ影響を確認してから不要コードの削除を判断する。
6. ルーン描画中エフェクト、射出方向選択演出を追加する。

## 最終作業
日付：2026-10-28
変更内容：MagicDataへ[SerializeField] private Texture2D m_impactRuneTextureと読取専用ImpactRuneTextureを追加。InspectorのImpact Rune Textureへ魔法ごとの固定画像を1枚設定できる。
確認結果：フィールド・APIと利用箇所を静的確認。既存のID・型・狙い方・通信形式は維持。Git fetch後、追跡先とのコミット・ファイル差分なし。Unityコンパイル・Inspector・Play Mode検証は未実施。
未完了事項：各MagicDataへの画像割り当て。着弾表示側での参照・未設定時の演出省略と、弾・命中コードへの接続。既存画像の用途を決め打ちせず、今回assetへの自動割り当てはしていない。

### 前回作業（クールダウン）
変更内容：RuneCooldownImageCoordinatesを追加し、バッチ化前の画像内の高さ0〜1をUV1へ渡す方式へ変更。シェーダーから画像ローカルRectとCanvas頂点座標の混在計算を除去。
確認結果：Verify Rune FeedbackがCOMPLETE。専用PreviewSceneに移動・拡大・左上pivotのWorld Space Canvas/Imageを作り、Camera.RenderのGPU読み戻しで回復高さ25%・50%・75%がそれぞれ0.25・0.5・0.75になることを確認。既存回帰検証も通過。Scene保存・再読み込みなし。
未完了事項：ユーザーの実操作とAndroidでの再確認。透明余白による見え始めの差は現仕様として残す。領域全体の暗幕方式は未実装。

## 動作確認記録（2026-10-21）
- 起動中のUnity 6000.3.23f1のBookSceneでPlay Modeへ進め、本の見開き表示を確認。新規バッチコンパイルや実機ビルドは未実施。
- 今回の実行に対応するConsole / Editor.logにBookGameBootstrapの「初期化完了」を確認。
- 実行中のログにSpread=1（Test01）→2（Fixed）→1、後に0（Fixed）を確認。画面でも2/3の通常見開きと、表紙内側/1の固定見開きを確認。
- ルーンはCHARGING→Cast Confirmed / Direction=CENTER→Cooldown Started / 1.0s→Cooldown Finishedのログを確認。ただし手動入力が検出されたため、自動操作単独での再現成功とは区別する。左右上下の方向入力・失敗からの復帰は今回未確認。
- 保存済みScene上で旧BookTestBootstrapのGameObjectは非アクティブ、新BookGameBootstrap / BookGameControllerはアクティブ。Hierarchy表示とも整合する。
- BookScene単独起動ではBookNetworkClientの直接配置は確認されず、通信接続を通っていない。発動確定ログは通信成功の証拠ではない。通常はTransportClientTestの接続UIからBookSceneへ遷移する構成。
- ConsoleにSerializedObjectNotCreatableException（Object at index 0 is null）とMissingReferenceException（GameObjectInspector.m_Targets）の2件を確認。表示された箇所はUnityEditor側。原因・ゲーム処理への影響は未確定。
- urp_ReflProbes_*、_AdditionalShadowParamsの配列サイズ超過警告が大量に発生。ログにはUnity再起動による配列再生成の案内がある。設定変更や再起動は行っていない。
- 画面操作はcomputer-useスキルで実施。マウスドラッグの期待動作を自動操作だけで確実には再現できておらず、ゲームの不具合とは断定していない。
- 後続のユーザー回答：通信は同一PCのUnity Editorサーバー＋クライアントexeでテスト済み、問題なし。通信の再テストは行わない。

## ページ追加・削除の統合案（2026-10-21、未実装）

### 管理する単位と責務
- PageData / PageInstanceの1件を「ゲーム用の1見開き」とする。表示はLeftVisualDataとRightVisualDataの2件で1組。追加・削除は必ずこの組単位で行う。
- 先頭の表紙内側枠・最初の固定ページ・最後の固定ページを保護する。ゲーム用見開き数Nに対し表示ページ数は3+2N、ゲーム見開きiの左表示indexは2+2i、Spreadはi+1という対応を維持する。
- BookGameControllerが可変長のPageInstance一覧とCurrentPageを管理し、表示位置はhatake.BookControllerのCurrentSpreadを参照する。旧BookModelの現在位置を並行して進める構成にはしない。
- PageDataは種類の定義。追加された個体はPageInstanceで識別する。同一PageIdの複数所持を許可する場合、削除対象をPageIdだけで特定しない。
- PageDatabase / PageFactory / 既存のADD_PAGE受信は再利用する。旧BookPageServiceは旧BookModelと他Sceneの利用を保持し、新構成用のサービス（仮称BookGamePageService）を別に用意する案を推奨する。

### 追加処理
1. BookGameBootstrapでAddPageReceivedを購読し、新サービスへ渡す。OnDestroyで購読解除する。初期化前に受けた要求の扱いも定める。
2. PageDatabaseでIDを解決し、左右表示データ・挿入位置を検証する。0・不明ID・Database内の重複IDは拒否する。所持ページの同種重複は許可する。上限到達時は即拒否せず、下記の入れ替え選択へ進む。
3. 本の開閉・めくり・描画・チャージ・ページ編集状態を確認する。操作中や本が閉じている場合は有界FIFOで保留し、通常状態かつ本が開いた後に順に処理する案。要求は「受付・保留・完了・拒否」を区別し、既存APIのboolを完了扱いしない。上限・対象は実行時にも再検証する。
4. 挿入先を確定してPageInstanceを生成し、変更予定を保持する。表示APIが拒否した場合は一覧を変更しない。
5. 演出中は現在のInteractionを終了し、入力を止める。PageInsertedは表示ページごとに2回通知されるため、通知1回を1見開きの完了にしない。
6. 表示データ更新後のSpreadShownを完了境界とし、左右ペア・件数・予定位置を照合して論理一覧を1回だけ確定し、その後にCurrentPageを再計算・Interaction開始する。既存OnSpreadShownへ先に流さず、この順序をController内で統一する。

### 挿入位置の制約と選択肢
- ユーザー方針：RANDOMは廃止し、END / AFTER_CURRENTを残す。ENDは最後の固定ページの直前、AFTER_CURRENTは現在のゲーム見開きの直後とする案。固定見開き表示時のAFTER_CURRENTは先頭側なら0、末尾側ならNとする案だが要確定。
- RANDOM廃止の実装時はenumの既存数値（END=0 / AFTER_CURRENT=1）を維持する。既存Guide / Obstacle等のm_insertType=2を列挙して移行先を決め、勝手にENDへ読み替えない。今回はコードやアセットを変更しない。
- 現在のhatake.InsertSpreadPagesは「表示中の見開きの前」にしか挿入できず、末尾・現在の次・ランダムの任意位置指定はできない。InsertLeafは左右ペアを分割するため、この統合には用いない。
- 推奨：既存の挿入位置を維持するなら、hatake担当へ「指定したゲーム見開き境界への2ページ一括挿入」「現在の見開きをどう維持するか」「完了・中断通知」を相談する。APIの追加・変更はまだ行わない。
- hatake変更なしで試作する案：現在位置への挿入に仕様を限定すれば公開APIを利用できる。ただし既存InsertTypeの意味が変わるため、ユーザーの仕様判断が必要。
- 別案として挿入先へ自動移動してから既存APIを呼ぶことは検討可能。ただし閉じた本が開く、閲覧位置が変わる等の見える挙動が増えるため、黙って採用しない。単ページの削除・再追加による全体再構築やprivateフィールド操作も採用しない。

### 削除処理
- 削除契機を2系統に分ける。上限を超える追加時には不要な所持ページを選択して削除する。お邪魔ページのアクションによる削除は候補であり、条件は未定。現段階でアクション成功と自動削除を結び付けない。
- BurnSpreadは表示中の見開きが対象。選択UIで非表示の所持ページを選べるようにするには、選択先を表示して削除する流れか、非表示位置の削除APIが必要。上限時削除は第二段階へ先送りせず初期統合の対象とする。先頭・末尾の固定見開きは選択・削除対象から除外する。
- 削除開始前にInteractionを終了し、対象PageInstanceと表示位置を保存する。PageRemovedは通常2回（右index→左index）通知される。完了SpreadShownで一覧を1件削除してから、新しい表示ページのInteractionを開始する。
- 現行BurnSpreadは通常のゲーム見開き削除後に「同じSpread位置の次の見開き」を表示する。最後のゲーム見開きを消すと末尾固定ページが表示される。旧BookModelの「前のゲームページを優先」と挙動が異なるため、仕様として確認する。
- 現行BOOK_MESSAGE_TYPEには削除メッセージがない。今回の選択削除のためだけにサーバー発の削除メッセージは増やさない。サーバー側も所持一覧を管理する仕様が必要になった場合は別途同期方法を決める。

### 上限・同種所持・入れ替え（ユーザー回答反映）
- 上限値は後から変更できるよう一か所で管理する。推奨はYasudaHaruto配下のBookInventorySettings（仮称ScriptableObject）にMaxGamePageCountを置き、Bootstrapから管理側へ渡す構成。初期数値は未指定であり、10に固定しない。
- 上限の単位はゲーム用見開き数とし、固定ページを含めない案。同種ページも1個体につき1件として数える。定義IDが同じでも異なるPageInstanceを生成し、削除選択は個体を対象にする。
- 上限を超える追加要求は新規分を保留し、所持ページの削除選択を開始する。選択中の新しい要求は順番待ちとし、複数の選択画面を同時に開かない。
- 推奨フロー：追加要求→容量判定→満杯なら所持ページを選択→対象と追加予定を事前検証→削除完了→追加完了。単に1件削除できた時点で入れ替え成功とは扱わない。
- 削除後に追加が失敗した場合、削除だけが残らないよう復元または一括置換APIでの処理を設計する。現行表示APIは複数操作をまとめて成功・失敗させる契約を持たないため、hatakeへの相談項目に含める。
- 選択キャンセル時は既存ページを維持し、新規ページの入手を辞退する案。キャンセル可能か・新規分も選択対象にするかは未確定。
- 上限設定はまず開始時に読み込む案。プレイ中の引き下げ・既存所持数が設定超過の場合に自動削除はしない。実行中変更が必要なら不足枠数に応じた整理フローを別途決める。

### 操作競合・中断への対応
- BookGameDragInputにも共通の編集ガードを設け、ページドラッグ・ルーン入力・発動を演出中に開始できないようにする。終了イベントでのみ復帰する。
- hatake.BookFlipKeyboardActionsのL/Iキーはゲーム側一覧を通らず直接編集する。通常操作では同じ窓口へ接続するか、ページ編集キーだけを無効化する必要がある。該当Scene / Prefab設定の変更も実装前に相談する。
- ページ変更通知が予定外の場合、左右データから種類を推測して同種個体を自動再生成しない。不整合を報告して入力を停止する。
- Scene終了・無効化・演出中断で完了通知が来ない場合を考慮する。表示データが変わっていないなら未確定要求を破棄し、変わっているなら実データと照合して回復する。完了確認なしに入力だけ復帰させない。公開APIには専用の編集中断通知がないため、ライフサイクル確認またはAPI相談が必要。
- 保留要求の最大件数・待ち時間・切断時破棄の扱いは未確定。無制限にためない。同じPageIdの連続受信を無条件に重複除去しない。

### 変更候補と影響範囲
- Assets/YasudaHaruto/Scripts/Book/BookGameController.cs：可変長一覧、編集受付と完了確定、固定ページ保護、CurrentPageの更新。
- Assets/YasudaHaruto/Scripts/Book/BookGameBootstrap.cs：Database等の組立、受信購読・解除、終了時の保留処理。
- Assets/YasudaHaruto/Scripts/Book/Input/BookGameDragInput.cs：編集ガードとの連携。
- Assets/YasudaHaruto/Scripts/Pageに新構成用サービス：ID解決、挿入方針、保留管理。具体的なクラス分割は実装時に最小化する。
- BookScene / 関連Prefab：Database・上限参照、L/Iデバッグ編集設定。変更前に相談する。
- hatake.BookController：既存挿入方針を保持する場合のAPI拡張相談先。他メンバー領域のため変更未承認。
- 旧BookModel / BookPageService / BookTestBootstrapは今回の統合段階では削除・置換しない。

### データ上の事前確認
- TestPageDatabaseは現在TestPage、TestPage 1、TestPage 2、TestPage 3の4件を登録している。Guide / Obstacle用アセットは含まれていないため、利用するなら登録と左右表示参照の確認が必要。
- TestPage 3とTestGuidePageはどちらもPageId=5。ただし現在のDatabaseには後者が未登録で、Database内の重複ではない。両方登録する場合はID整理が必要。今回はアセットを変更していない。

### 実装前に確定する仕様
1. 確定方針：ランダム追加は廃止。上限値は変更可能な設定で管理。同じページの複数所持を許可。上限超過時は不要な所持ページを選択して削除する。
2. 未確定：追加後・削除後の閲覧位置、満杯時の選択UI・キャンセル可否。上限の初期値は後から設定できるため、設計を進めるための必須回答にはしない。
3. 未確定：お邪魔ページのアクション削除の成立条件。通常魔法は使用で消えると仮定しない。未定の条件と独立した削除要求の入口を設ける案。

### 推奨実装・検証順
1. 上記仕様を確定し、必要ならhatake担当へAPI相談。変更するScene / Prefabも提示する。
2. 上限設定、可変長一覧と固定ページ保護、編集状態を整え、まず1件の追加・削除を表示と論理の両方で一致させる。
3. ADD_PAGE受信を新構成へ接続し、保留・拒否・上限・同種複数を確認する。既存の魔法通信自体の再検証は求めない。
4. 上限時の選択削除と新規追加、キャンセル、同種ページの個体選択、削除後の追加失敗を確認する。さらに0→1件、1→0件、先頭・中間・末尾、固定ページ、本が閉じた状態、描画・チャージ・めくり中の受信、連続受信、無効化中断を確認する。各操作後に3+2Nと左右のGUID対応、CurrentPage、イベント購読数を確認する。
5. 新構成の安定後に旧コードの削除可否を別途判断する。

## 専用Controllerと選択画面の具体案（2026-10-21、未実装）

本節は前節の「hatakeへAPI拡張を相談する」案を具体化した最新案。ユーザーはhatake原本の変更前に相談すること、変更範囲が大きく設計上有利なら担当フォルダへの複製・調整を検討することを指定。今回は管理資料だけを更新し、複製や実装は行っていない。

### 推奨する複製範囲
- hatake.BookController（調査時820行）を基に、Assets/YasudaHaruto/Scripts/Book/Presentation/YasudaBookViewController.cs（仮称）を作る。既存BookGameControllerと名前・責務を区別する。
- 元Controllerはsealedで、実行時ページ一覧や編集処理はprivate。継承や外側からのラッパーだけでは任意位置編集を追加できない。反射でprivate状態を書き換える方式は使わない。
- hatake.BookFlipView / BookPageView / BookModelView、BookPageData / BookSpreadData / BookData、既存Material・Shaderは参照して再利用する。調査した表示側にはController型への実装上の直接依存が見当たらず、Controllerだけを分けられる見込み。ただし複製後のコンパイルと表示確認は必要。
- 担当コードのBookGameController、BookGameDragInput、BookFlipCoordinateMapperのController参照を専用型へ接続する。依存を減らすためだけの大規模なインターフェース化は初回に行わない。
- hatake.BookFlipDragInput / BookFlipKeyboardActionsは元Controller型を参照するため、専用構成ではそのまま接続できない。ドラッグは既存BookGameDragInputを使い、L/I編集キーは接続しない。開閉等で必要な確認操作だけ担当側に用意する。
- 元Prefabを直接変更せず、担当用の独立Prefabと検証Sceneで配線する案。Prefab Variantは基底のController型が異なるため、初期移行では独立コピーを推奨。コピー時には新GUIDを用い、内部の旧Controller参照・実行時Live Rig複製への参照も点検する。本番BookSceneへの切替は変更内容を提示して相談する。
- 複製元は未コミット変更も含む現在の作業ツリーを基準にする。HEADだけを出自として記録せず、複製時点の元ファイルのハッシュと取り込んだ差分も記録する。元の修正を自動反映せず、必要な修正だけ比較して取り込む。複製にはこの維持コストがある。

### 専用版で必要な操作契約（仮称）
| 操作 | 入力 | 保証する内容 |
| --- | --- | --- |
| InsertGameSpread | ゲーム一覧の挿入境界、左右表示データ、編集ID | 2ページを一括挿入。先頭・末尾固定ページを保護。任意の末尾／現在の次に対応 |
| RemoveGameSpread | ゲーム一覧の対象位置、編集ID | 非表示位置も対象にできる。左右を一括削除 |
| ReplaceGameSpread | 削除対象位置、削除後一覧での挿入境界、新しい左右表示データ、編集ID | 満杯時の入れ替え全体を一操作として扱い、途中で容量を超えない |
| EditCompleted / EditCancelled / EditFailed | 編集ID、結果、確定後の表示位置 | 受付と完了を区別し、論理一覧を一度だけ更新できる |

- APIは表示を担当し、PageId解決・上限・所持個体の判断はゲーム管理側が担当する。原本のAddPage / RemovePageを外部から自由に呼ぶ構成にはしない。
- 全入力・参照・編集可否を先に検証し、変更予定の表示一覧と描画を準備する。演出成功後、ページ一覧と現在位置をyieldを挟まず確定し、EditCompleted→SpreadShownの順で通知する。ゲーム側はEditCompletedで一覧を確定してからSpreadShownで操作を再開する。
- 無効化などで確定前に中断したら旧一覧・旧表示を保持／復元し、取消結果を残す。通知先も無効化される場合に備え、再有効化時に最終編集結果を照会できるようにする。不可逆な副作用を演出開始時に実行しない。
- 非表示位置の編集は閲覧中のページ個体を維持する案。表示中の見開きが入れ替わる場合だけ入手演出を見せる。遠くのページを編集するために勝手にめくる処理は入れない。
- 原本の編集処理だけを抜き出すと撮影・表紙・Live Rig等の依存が残る。初回はControllerの動作を維持して複製し、任意位置編集と結果通知を加える。その後、必要性が明らかな部分だけ分割する。

### 上限時のページ選択画面
画面案（既存ゲーム画面に重ねるuGUI。実装技術を画面に表示しない）：

```text
ページがいっぱいです                        所持 8 / 8
新しく手に入れたページ：[画像] 名前・種類
手放すページを1つ選んでください

[所持1：画像・名前] [所持2：画像・名前] [所持3：画像・名前]
[所持4：画像・名前] [所持5：画像・名前] [所持6：画像・名前]
                         （件数に応じてスクロール）

選択中：[画像] 名前・種類・所持位置
[このページと入れ替える]              [今回は受け取らない]
```

- 同種ページは個別に表示し、所持順と選択枠で区別する。内部のPageIdや編集IDは画面に出さない。固定ページは一覧に含めない。
- 最初は未選択。選択するとプレビューと強調枠を表示し、確定ボタンを有効にする。カード選択だけでは削除しない。
- 「今回は受け取らない」は保留中の新規1件を辞退し、所持内容を維持する推奨案。逃げ道のない強制削除を避けるため採用を提案しているが、ユーザー確定仕様ではない。
- 選択中は本の通常入力・ルーン・発動を止める。演出中は二重確定を止め、完了後に画面を閉じる。新しい要求がある場合は次の要求を順に評価する。
- 確定時に対象PageInstanceがまだ存在することを再確認する。一覧のindexだけを保存して削除しない。選択中に上限や所持数が変わった場合は再評価し、必要のなくなった削除は実行しない。
- 画面は専用Canvasに置き、本の撮影用CanvasやページのLive Rigには入れない。撮影用RenderTextureへ選択UIが映り込まない構成にする。

### 閲覧位置と入れ替え位置の推奨ルール
- 通常追加：現在閲覧中のページを維持する。入手した名前を短く表示する。
- 満杯時：選択開始時の閲覧ページ個体をAFTER_CURRENTの基準として保存する。選択プレビュー操作で挿入先が変わらないようにする。
- 削除対象が基準ページ自身の場合は、元の基準位置へ新規ページを置く。基準より前を削除した場合は削除後の位置に補正する。ENDなら常に末尾固定ページの直前。
- 閲覧ページが削除対象なら新規ページを表示し、それ以外は元の閲覧ページを維持する。単独削除は次のゲーム見開き、なければ前、ゲーム見開きが0なら先頭固定見開きへ移る案。
- 上記は実装を具体化するための推奨値。お邪魔ページのアクション条件は未定のまま、将来RemoveGameSpreadを呼べる入口だけ分離しておく。

### 直近の実装順
1. 専用Controllerの複製と担当専用の検証Scene / Prefabを用意し、既存の開閉・めくり・ルーン連携を維持する。
2. 設定・所持一覧・任意位置編集・完了／中断通知を実装する。
3. 上限時の選択UIと一括入れ替え、受取辞退を接続する。
4. 通常追加、満杯、同種複数、連続入手、入れ替え中断を確認する。ゲームコード実装・Scene作成は今回未実施。
5. 結果と移行差分を提示し、本番Sceneへの配線変更を相談する。hatake原本が必要になった場合も変更前に相談する。

# Controller複製の出自（2026-10-21）

複製時HEADはc9ffca30221316fe8de7a36a84ea500346cda915、作業開始時はクリーン。以前の調査時に存在した変更はユーザー側で確定済みの状態だった。UTF-8以外の元コードはCP932で読み、新規コピーだけUTF-8へ変換。
- Assets/hatake/book/scripts/BookController.cs → Assets/YasudaHaruto/Scripts/Book/Validation/YasudaBookViewController.cs / 元SHA256: 6F10FB222E2CCAF422C2C71265927544FDA5DD6F8117DD1338180779E5C58FC7 / 元文字コード: UTF-8
- Assets/YasudaHaruto/Scripts/Book/BookGameController.cs → Assets/YasudaHaruto/Scripts/Book/Validation/BookGameController.cs / 元SHA256: 84D4EF19332F20E9B8331418988787170963A30EB4CD0FEA20B8D84F45C83815 / 元文字コード: CP932
- Assets/YasudaHaruto/Scripts/Book/BookGameBootstrap.cs → Assets/YasudaHaruto/Scripts/Book/Validation/BookGameBootstrap.cs / 元SHA256: 51E4D21701AEA505823ECDD401912BD49A1B3FDE1C2AB1ECF5CE17D15587620A / 元文字コード: CP932
- Assets/YasudaHaruto/Scripts/Book/Input/BookGameDragInput.cs → Assets/YasudaHaruto/Scripts/Book/Validation/BookGameDragInput.cs / 元SHA256: ABE1B7344410CEC9F52712B00B98018F444F1BEFE96353E32ADA4300962CAC38 / 元文字コード: CP932
- Assets/YasudaHaruto/Scripts/Book/Input/BookFlipCoordinateMapper.cs → Assets/YasudaHaruto/Scripts/Book/Validation/BookFlipCoordinateMapper.cs / 元SHA256: 6030D72C00E531DCBAD0511DF537980DD9A6C220B318B54022872B20C0FA93BA / 元文字コード: CP932
- Assets/YasudaHaruto/Scripts/Book/Input/BookPageAreaDetector.cs → Assets/YasudaHaruto/Scripts/Book/Validation/BookPageAreaDetector.cs / 元SHA256: 16580CBB6FC557F5314127508D90035CB464FD503D8903F4F511E66B4BBB5F27 / 元文字コード: CP932
- Assets/YasudaHaruto/Scripts/Book/Input/BookFlipCoordinateTest.cs → Assets/YasudaHaruto/Scripts/Book/Validation/BookFlipCoordinateTest.cs / 元SHA256: 3222691F8AE8F280A3F0358714664CF7CBC9557C90304A239F086161D18343D9 / 元文字コード: UTF-8

## 専用構成の作成結果（2026-10-21）
- 実体はAssets/YasudaHaruto/Scripts/Book/Validation。名前空間はYasudaHaruto.BookValidation。YasudaBookViewControllerはhatake版を複製し、型名・名前空間・usingだけを調整した。表示アルゴリズムは維持。
- BookGameController / BookGameBootstrap / BookGameDragInput / BookFlipCoordinateMapper / BookPageAreaDetector / BookFlipCoordinateTestも同じ名前空間へ複製。元Sceneの型参照を壊さないため、今回は担当側の元スクリプトも変更していない。恒久的な全コード二重管理を目的とせず、本番移行時に必要な整理範囲を判断する。
- BookValidation.prefabは検証に必要なカメラ・EventSystem・本のCanvas・起動処理を含む、Scene全体相当の検証用セット。本単体の汎用Prefabではない。別Sceneへ入れる場合はカメラ・EventSystemの重複に注意する。
- hatake.BookFlipView / BookPageView / BookModelView / データ・Material・Shaderを共有参照。元のhatake.BookFlipKeyboardActionsとBookFlipDragInputは専用コピー内で無効化し、旧Controller参照を解除。C/L/I等の旧キーボード操作は専用版では未接続。
- Unityメニュー Tools > YasudaHaruto > Verify Existing Book Validation で再確認可能。Sceneを再生成せず専用Sceneを開いてPlay Mode検証し、終了する。未保存Sceneがあれば処理を拒否する。Prepare and Verify Book Validationは初回専用で、既存Prefabを上書きしない。
- 検証PASS：専用Controller生成、初期RenderTexture、開く要求、通常見開きの選択、ルーンCanBeginStroke、末尾固定ページでCurrentPageなし、前へ戻ると操作復帰、閉じる要求、閉じると操作終了、再度開く要求、再開時に操作復帰（計11項目）。
- 実際のマウスなぞり・ドラッグや方向発動をこの検証で再現したわけではない。通信はユーザー確認済みのため再テストしていない。Build Settings・Packages・ProjectSettingsは変更していない。
- 初回コンパイル時のnamespaceとRequireComponent属性の配置誤りは修正済み。その後Unityが専用コードをコンパイルし、検証完了まで実行した。

## 所持一覧・追加削除の実装（2026-10-21）
- 対象はScripts/Book/Validationと専用Prefabのみ。hatake原本・既存BookScene・元のBookGame系は変更していない。
- BookInventorySettings.assetでMax Game Page CountとMax Pending Requestsを管理する。初期値は仮に8見開き／待機16件。Inspectorで変更し、次回開始時に反映する。固定ページは上限に含めない。設定未接続・初期所持数の上限超過は初期化を拒否する。
- BookGameController.Pagesは読取専用の個体一覧。RequestAdd(PageData)、Remove(PageInstance)、ReplacePending(PageInstance)、DeclinePending()が操作入口。満杯時はPAGE_ADD_RESULT.NEEDS_SELECTIONを返し、PendingPageを保持してReplacementRequestedを通知する。
- ENDとAFTER_CURRENTだけを受理する。共有PageDataのenumにあるRANDOMは既存Scene互換のため残したが、専用構成ではInvalidとして拒否する。旧アセットの指定変更は行っていない。
- 同じPageDataでもPageInstanceを都度生成する。所持していない古い個体による削除は拒否する。追加時は閲覧中の個体を維持し、その個体を入れ替えた場合だけ新しい個体を表示する。現在の次への入れ替えでは削除によるindex移動を補正する。
- 表示側TryApplyInventoryが変更後の一覧をコピーして別RenderTextureへ撮影し、その後に表示一覧と論理一覧をyieldなしで確定する。入れ替えは削除→追加の2操作ではなく、所持件数を保った一操作。演出を待つ処理は現段階では追加しておらず、表示は撮影完了時に切り替わる。
- 表示側を確定前に無効化した場合は未確定変更を取り消す。再有効化時に旧一覧を再撮影する。InventoryEditFinished(bool)は成功・取消を通知する。ゲーム側を無効化している間はInteractionを開始しない。
- 通常操作中・閉じた本・描画やチャージ中の受信はBootstrapの有界FIFOで待機する。満杯の保留1件を解決するまで次の要求は進めない。上限を超える待機要求は警告付きで拒否する。通信プロトコル・送受信パケットは変更せず、既存ADD_PAGEイベントの購読・解除を接続した。通信実行の再検証は行っていない。
- 選択中・編集処理中は専用BookGameDragInputからの新しい操作を止める。現在の選択入口はAPI／Editor検証から利用できるが、実ユーザー向けの選択画面はまだない。現段階の専用Sceneでは満杯になった場合、APIで入れ替えか辞退を呼ぶ必要がある。
- 次は専用Canvasへ所持ページ選択・確定・受取辞退のUIを接続する。お邪魔ページのアクション条件は仮定せず、将来Removeを呼べる構造だけ用意した。
- 最終Play Mode検証はCOMPLETEで終了。通常操作に加え、重複追加、上限到達、辞退、表示中／非表示個体の入れ替え、古い個体の拒否、中断取消し、全削除、空からの追加、END追加、RANDOM拒否を検証。各段階で件数・左右表示・固定ページを照合し、合計181回のassertionがPASSした（181種類の独立テストという意味ではない）。結果はBookValidationResults.txt。git diff --checkも問題なし。

## 簡易ページ選択UI（2026-10-21）
- ユーザー指定：画面案が未確定なので軽く分かりやすく、後から変更しやすくする。独立したBookPageReplacementUI.prefabを専用BookValidation.prefabへ接続した。既存BookSceneとhatake原本は変更していない。
- 構成：入手ページ名・種類、所持数／上限、スクロール可能な所持一覧、選択内容、「このページと入れ替える」「今回は受け取らない」。画像・演出・追加パッケージは使っていない。
- 所持一覧の行は同種でも1個体ずつ表示し、所持順の番号を付ける。未選択では確定不可。行選択だけでは削除せず、確定後は二重操作を止め、成功後に画面を閉じる。辞退では既存所持を維持する。
- UI/BookPageReplacementPanel.csは画面の状態とController呼出し、UI/BookPageChoiceRow.csは行表示のみを担当。実際の入れ替えは既存のBookGameControllerに集約。UIを差し替えても所持管理の変更は不要。
- レイアウト・文言・文字サイズ・色・余白はBookPageReplacementUI.prefab上の通常uGUIで編集できる。RowTemplateの色・Text・LayoutElementで一覧の見た目を変更する。コードでのUI生成はEditor初回作成だけで、既存Prefabがある場合は再生成しない。
- 選択UIは撮影用Canvasの外に独立したScreen Space Overlay Canvasを置き、背景を暗くして操作を遮る。ページのRenderTextureやLive Rigには含めない。
- 仮フォントはOSの日本語フォントを起動時に使用し、Windows Editorで日本語表示を確認。配布先のOSに依存しない表示にする場合は、PanelコンポーネントのFontへプロジェクトの日本語Fontを指定する。OSフォント自体はリポジトリへコピーしていない。
- Unityメニュー Tools > YasudaHaruto > Preview Page Selection で専用Sceneを起動し、所持を満杯にして選択画面を表示できる。プレビューはPlay Modeのまま停止するため、確認後はPlayを止める。実データや設定値は変更しない。
- 再有効化時は保留があれば表示し直す。Controllerから直接辞退した場合もReplacementDismissed通知で閉じる。イベントとボタンの購読は有効化／無効化に合わせて解除する。
- 最終UI検証はCOMPLETE。表示前の未描画フレームにRaycastを検証していた初回の失敗は、描画を待ってから検証するよう修正して解消した。実際のEventSystem.RaycastAllで最前面が所持行であること、行と確定／辞退ボタンのイベントから所持管理までつながることを確認した。OSの物理マウス入力の独立再現とは区別する。Play Modeは終了済み。

## 既存BookSceneへの組み込み準備（2026-10-21）
- ユーザーが選択UIの確認完了を報告し、次段階へ進むよう指示。UI確認は完了扱いとする。
- 元BookSceneを別名のBookIntegrationCandidate.unityとして複製し、7スクリプトを専用名前空間版へ差し替え、上限設定・PageDatabase・独立UI Prefabを接続した。元のカメラ・本・Canvas・オブジェクト配置をそのまま基準にし、検証Scene全体のPrefabで置き換える構成にはしない。
- 候補Sceneでは旧hatake.BookFlipDragInput / BookFlipKeyboardActionsを無効化して型の異なるController参照を解除。座標確認用BookFlipCoordinateTestも無効化。非アクティブの旧検証オブジェクトと既存コードファイルは削除していない。
- 生成用メニュー：Tools > YasudaHaruto > Prepare Integration Candidate。既存候補の上書きや未保存Sceneの破棄はしない。検証用メニュー：Verify Integration Candidate。
- 元BookSceneの生成前後SHA256は889C979BFEB26C0498336CDA0EAB28FAAE71426E514176A7D0704D0C21219E46で同一。hatake原本・TransportClientTest・Build Settings・Packagesは未変更。
- 本反映の予定範囲はAssets/YasudaHaruto/Scenes/BookScene.unityのみ。候補と同じ参照変更・UI追加・検証入力無効化を、元SceneのGUIDを維持して反映する。Assets/YasudaHaruto/Scenes/BookScene.unity.metaは変更しない。
- TransportClientTestは現在BookSceneを名前指定でロードするため、Scene名とGUIDを維持すれば接続コードやBuild Settingsの変更は不要。候補Scene自体はビルド一覧へ登録していない。既存の通信テストはユーザー確認済みで再要求しない。
- 既存Scene変更はAGENTS.mdの事前相談ルールに従い、検証結果と変更範囲を示してユーザーへ確認してから実施する。まだ反映していない。

## BookSceneへの反映（2026-10-21）
- ユーザーが「命名規則が元のコードと一致してれば反映して大丈夫」と承認。クラス・メソッド・プロパティのPascalCase、インスタンスフィールドm_、staticフィールドs_を照合した。
- 専用版の追加結果enumは既存のPAGE_TYPE等へ合わせ、PageAddResult.csにPAGE_ADD_RESULT（ACCEPTED / NEEDS_SELECTION / BUSY / INVALID）を定義。Bootstrapと検証コードの参照も統一した。複製版を元コードから区別する名前空間とYasudaBookViewControllerのクラス名は維持し、既存のSerializeField名は変更していない。
- 候補Sceneで確認した構成をBookScene.unityへ反映。専用Controller・入力・座標変換・起動処理へ参照を切り替え、上限設定とPageDatabase、独立選択UIを接続した。
- 旧hatakeのキーボード編集・ドラッグ入力はScene内で無効のまま保持し、型が異なるControllerへの参照を解除。座標ログ用の確認コンポーネントも無効化。非アクティブの旧BookTestBootstrapと旧AreaDetectorの接続は元の型・参照を保持した。既存コードやオブジェクトの削除は行っていない。
- BookScene.unity.metaは未変更。GUIDはc3904b8ed0c72474b9dc8ae4925a86c9。接続Sceneは引き続きBookSceneをロードする。TransportClientTest・EditorBuildSettings・元7スクリプトのハッシュも変わっていない。
- Tools > YasudaHaruto > Verify Integrated Book Sceneで反映後のBookSceneを検証できる。Apply Reviewed Book Integrationは元Sceneの既知ハッシュを確認する一回限りの移行補助で、反映済みSceneには再適用できない。
- Validationフォルダ／BookValidation名前空間は移行元の名称として残っているが、本番BookSceneはそこにある専用版を使用する。元のグローバル名前空間版は他Sceneとの互換性のため保持する。
- 最終版のBookSceneでも検証はCOMPLETE、Play Mode終了済み。既存の開閉・ページ移動・ルーン待ち状態、追加・個体指定削除・重複所持・上限・選択UI・入れ替え・辞退・中断取消し・全削除・再追加を確認。通信再テストと物理ポインターなぞりは含めていない。Unityが追加したUI参照の空value行の末尾空白のみ整形した（意味上の変更なし）。

## 不要コードの整理調査（2026-10-21）

今回は静的調査と記録のみ。削除、ゲームロジック変更、Scene・Prefabの再保存は行っていない。以下のパスはAssets/YasudaHaruto/基準。

### 最初の削除候補（Scene変更を伴わない3ファイル）
| 対象 | 根拠・注意 |
| --- | --- |
| Scripts/Page/DebugPageInteraction.cs | 型名の呼出し・GUID参照が見つからない旧デバッグ用IPageInteraction実装。 |
| Scripts/Network/TransportClientTest.cs | 型名の呼出し・GUID参照が見つからない旧通信サンプル。実際の接続はBookNetworkClientを使用。 |
| Scripts/Network/TransportServerTest.cs | 型名の呼出し・GUID参照が見つからない旧通信サンプル。実際のサーバーはBookNetworkServerを使用。 |

同名のScenes/TransportClientTest.unity、Scenes/TransportServerTest.unityは削除対象ではない。前者はBuild Settingsの起点、後者はユーザーのEditorサーバーテストに利用する。削除時は各.csに対応する.metaも一緒に扱う。

### 次の整理候補（依存する移行補助もまとめて調整）
- 旧グローバル版のScripts/Book/BookGameBootstrap.cs、BookGameController.cs、Input/BookGameDragInput.cs、Input/BookFlipCoordinateTest.csはScene・PrefabからのGUID参照なし。旧Bootstrapから旧Controller・旧Dragへの参照はあるため、一群として扱う。Validation配下の同名専用版は本番で使用中のため残す。
- Validation/Editor/BookIntegrationPreparation.csには上記旧ファイルのパスと候補生成・一回限りの反映処理が残る。旧4ファイルを削除する際は、この移行補助とBookValidationSetupの候補専用メニューも併せて整理する。
- Scenes/BookIntegrationCandidate.unityは本反映前の候補。AssetsのGUID参照はないが、Editorメニューに明示パス参照があるため、その処理と一緒に整理する。
- Prefabs/OldBook.prefabはGUID参照が見つからない。手動配置用の保管物かどうかは静的参照だけでは確定しないため、旧モデルを保存する意図がないことを確認してから削除する候補。

### 残すもの・事前相談が必要なもの
- Scripts/Book/Validation配下の専用Controller・入力・設定・選択UIは現在のBookSceneが使用する。フォルダ名だけで削除しない。
- Scenes/BookValidation.unity、Prefabs/BookValidation.prefab、Editorの統合済みScene検証・UI生成処理は回帰確認用として当面残す。検証結果txtも直近の確認証跡として残す。
- 旧BookTestBootstrap、BookDisplayController、BookInputRouter、BookNetworkTestUI、RuneTraceTestBootstrap（ファイル名RuneTestBootstrap.cs）、DebugRuneTraceViewはAssets/Hamada/Scene/BookSceneHamada.unityから参照される。担当フォルダ内でも無断削除しない。関連するBookController、BookModel等も依存関係があるため保留。
- 旧Input/BookFlipCoordinateMapper.csも旧BookPageAreaDetectorから型参照されるため、単独削除しない。BookSceneに残した非アクティブな旧構成は別段階で整理する。
- Input/BookInputState.csはBOOK_INPUT_STATE enumを定義し、専用版でも使用中。MonoBehaviourのGUID参照だけで不要と判断しない。
- Validation/BookFlipCoordinateTest.csは無効化済みでもScene・Prefabにコンポーネント参照がある。削除する場合は参照を先に除く必要がある。
- Magic/MagicSystem.csは全体がコメント化されているが、TransportServerTest.unityにGUIDが残る。サーバーSceneの古いコンポーネント整理と併せて別途確認する。
- hatake原本は整理対象外。共有PAGE_INSERT_TYPE.RANDOMも既存アセット互換のため残し、専用版で拒否する現在の実装を維持する。

### 推奨順序と検証
1. 上記3ファイルと各.metaを最初の小さな削除単位にする（ユーザー承認後）。
2. UnityコンパイルとVerify Integrated Book Sceneを確認する。通信コードの変更はなく、通信再テストは現時点では要求しない。
3. 旧4ファイル・候補Scene・一回限りの移行メニューをまとめて整理し、統合済みSceneの検証機能は残す。
4. OldBookの保管意図を確認する。他メンバーの参照を含む旧Book系は、影響範囲を相談してから整理する。

調査の限界：テキストとして保存された参照とC#記述を調べた結果であり、未保存のEditor状態・外部ツールからの利用までは保証しない。今回の調査だけを新たな実行確認とは扱わない。

## 承認済み3ファイルの削除（2026-10-21）
- ユーザー承認に基づきScripts/Page/DebugPageInteraction.cs、Scripts/Network/TransportClientTest.cs、Scripts/Network/TransportServerTest.csと各.metaを削除した。同名の通信Sceneは維持。
- 削除直前のGUID検索と削除後の型名・GUID検索で、AssetsのC#・Scene・Prefab・assetに残存参照がないことを確認。
- 旧Book系の削除も新構成への切り替え完了を条件に了承された。ただしAssets/Hamada/Scene/BookSceneHamada.unityでは旧BookTestBootstrapがm_IsActive: 1で、旧BookDisplayController等への接続も残る。Yasuda側の新BookSceneの動作確認はHamada側の移行完了を意味しないため、参照中の旧Book系とHamada Sceneは今回変更していない。
- 次の順序：Hamada側を新構成へ切り替え、動作確認後、Yasuda側の非アクティブな旧構成と検証Prefabの参照を整理してから旧コードを削除する。BOOK_INPUT_STATE等の共用型は残す。
- Unity 6000.3.23f1のバッチコンパイルを試みたが、プロジェクトパス確認直後にreturn code 1で終了し、コンパイル完了を確認できなかった。ログに具体的な原因の記載なし。Play Mode再検証は未実施。次回Editorでのコンパイル確認が必要。
- Gitのstatus・fetch・追跡先差分を確認し、コミット差分なし。禁止されたGit操作は行っていない。

## 旧Book構成の削除（2026-10-21）
- 現在のブランチはMS-73/Fix/DeleteOldBook。開始時クリーン、fetch後の追跡先とのコミット差分なし。前節のHamada側参照は過去の状態で、今回Assets全体を再調査するとBookSceneHamadaは存在しなかった。
- 削除した16スクリプト（すべてScripts/基準、各.metaも削除）：Book/BookTestBootstrap.cs、Book/BookController.cs、Book/BookModel.cs、Book/BookDisplayController.cs、Book/BookGameBootstrap.cs、Book/BookGameController.cs、Book/Input/BookInputRouter.cs、Book/Input/MouseBookPointerInput.cs、Book/Input/IBookPointerInput.cs、Book/Input/BookPointerData.cs、Book/Input/BookGameDragInput.cs、Book/Input/BookFlipCoordinateTest.cs、Book/Input/BookFlipCoordinateMapper.cs、Book/Input/BookPageAreaDetector.cs、Page/BookPageService.cs、Rune/Runtime/RuneTestBootstrap.cs。
- これらを参照するコンポーネントはBookScene内の6件、BookValidation.prefab内の5件を除去。階層を辿って非アクティブであることを確認した。コンポーネント一覧からも除き、残存するローカル参照はnull化。ゲームオブジェクトやTransformは配置維持のため残した。
- 移行済みのScenes/BookIntegrationCandidate.unityとValidation/Editor/BookIntegrationPreparation.csも各.metaと共に削除。BookValidationSetupのVerifyCandidateメニューを除去。統合済みBookSceneの検証・専用検証Scene・選択UIプレビューは維持。
- 現在使われるValidation配下の専用ランタイム、共用BookInputController・BOOK_INPUT_STATE・CastSwipeDetector・PageFactory等は維持。hatake・HamadaのコードとBuild Settingsは変更していない。
- Unityバッチコンパイル成功（終了コード0）。今回Play Modeは実施していない。前回のバッチ起動失敗とは別の最新結果。

## MagicDataの着弾ルーン画像設計（2026-10-21）

### 確定した要件と現在の構成
- ユーザー確定：着弾形状は「魔法ごとに決まったルーン画像、MagicDataに1枚」。実際になぞった軌跡を再現する仕様ではない。
- 現在PageDataはInteraction.RuneDataとAction.MagicDataを別に参照する。同一MagicDataに異なるRuneDataを使う既存ページがある。この構成は維持し、MagicDataから特定RuneDataへの参照を強制しない。
- RuneDataは編集・判定用の線とルールを管理する。本のRunePageViewもTraceDataの線を描画する。RuneDataには画像参照はない。RuneEditorWindowの取り込み画像はEditor側の作業用フィールド。
- HamadaのMagicBulletControllerはMagicData参照を既に保持する。HitSenderControllerも弾から同じMagicDataを取得するが、現在のHitDataへはMagicType等しか渡していない。着弾エフェクト本体はコメント段階。

### 推奨する保存場所とAPI（2026-10-28にフィールド・プロパティのみ実装済み）
- Assets/YasudaHaruto/Scripts/Magic/MagicData.csへ[SerializeField] private Texture2D m_impactRuneTextureと読取専用ImpactRuneTextureプロパティを追加する案。
- 魔法ごとのMagicDataアセット上で1回だけ画像を指定する。PNG等の実体はAssets/YasudaHaruto/Data/Runes/Images等に置き、参照として設定する。画像の実ファイルは複製しない。
- Texture2Dを推奨するのは、着弾用のMaterial・Particle・Decalへテクスチャとして渡しやすく、Sprite AtlasのUV切り出しに依存しないため。白い形状＋透明背景を基本にし、色や発光・拡大・フェードはエフェクト側で扱う。
- PageData、RuneData、弾Prefab、個別Materialへ同じ画像のInspector設定を追加しない。他の画面でも必要ならMagicData.ImpactRuneTextureを読み、RawImage等へ一時的に反映する。画像の唯一の設定元はMagicData。
- ルーンの判定用線データと着弾画像は用途の異なる情報。今の要件では別々に編集できる。ただし線を変えると画像も自動で変わる仕組みではない。将来一致を自動保証したい場合は、指定したRuneDataからEditorで画像を生成する機能を別途検討する。

### 着弾時の利用経路
1. MagicId受信 → 既存MagicDatabase.Find → MagicData。
2. 発射時に、そのMagicDataを弾へ参照として渡す。
3. 衝突・命中成立時に、MagicDataと命中位置・面の向きを汎用エフェクト表示処理へ渡す。
4. 表示側がImpactRuneTextureを読み、表示インスタンスのMaterialPropertyBlock等で設定して再生する。共有Materialのテクスチャを直接上書きしない。プール利用時は画像・表示状態を毎回更新する。
- 現在MagicBulletManagerはDisplayNameでPrefabを探し、弾はPrefab側のMagicDataを読む。接続時はMagicIdまたはアセット参照で対応を確認し、発射要求のMagicDataを確実に渡す案を相談する。現状の文字列照合のまま画像だけ追加すると取り違えの余地がある。
- 画像そのものを通信しない。クライアント／サーバーが同じMagicId→MagicData対応を持ち、既存MagicIdで解決する。受信側にも該当画像アセットが含まれる必要がある。
- 未設定時はルーン画像の演出だけを省略し、通常の命中処理は継続。設定漏れはEditor検証で検出する案。連続OnStayで何度も生成しないよう、命中イベントで1回再生する。
- Hamada側の弾・命中コードは今回未変更。実装時は他メンバー変更のルールに従い、上記の変更範囲を相談する。

### 実装の推奨順序
1. MagicDataに画像フィールドを追加し、対象MagicDataへ1枚ずつ設定。既存の魔法ID・ルーン判定・通信形式は維持する。
2. 担当フォルダ内に、MagicData・位置・向きを受け取る汎用ルーン着弾表示を作る。
3. Hamada側との接続範囲を相談し、発射時のMagicDataの引き渡しと命中イベントへ接続する。
4. 魔法A/Bの切り替え、同じ魔法を異なるルーンページから発動、画像未設定、連続命中・プール再利用を確認する。

追加確認：Assets・Packages・Library/PackageCacheのGUIDを照合し、BookSceneの73件、BookValidation.prefabの74件のスクリプト参照がすべて解決することを確認。git diff --checkも問題なし。

## ルーン描画フィードバックと失敗演出（2026-10-22）
- ユーザー要件：正確な線は緑、見本から離れるほど赤。失敗時は全画面に軽い黒幕を置き、ルーン領域へ少し大きな赤い×を表示。
- RuneTraceRealtimeEvaluatorにNormalizedDeviationを追加。従来の投影処理が求める見本からの距離をDistanceToleranceで正規化し、区間内の最大値を色へ渡す。許容距離・開始点・終了点・進行判定は変更していない。正確な位置は0、失敗距離は1。
- 任意のIRuneTraceFeedbackViewを経由してRunePageViewへ逸脱量を通知。RuneLineGraphicは点ごとの頂点色に対応し、既存の色なし呼出しも維持。描画済みの位置の色は残し、見本へ戻ると新しく描く部分は緑へ戻る。完成済みストロークの色も保持。
- RuneTraceControllerは無効な開始位置・描画中の逸脱を検出した時点で失敗演出を呼ぶ。途中で指を離した場合・発動方向入力失敗も対象。指を離す際の二重通知を抑制し、既存の再試行へ戻る。TraceFailedの通知も同じ失敗につき1回に統一。
- RuneFailureOverlayを実行時に独立したScreen Space Overlay Canvasとして作成。全画面の黒Imageと、その上の赤い×を表示する。黒幕は透明度0.35、表示0.7秒、末尾0.15秒でフェード。Time.unscaledDeltaTimeで進行し、表示中は新規UI入力を遮る。画面の解像度・ルーンの画面位置は表示中も再計算する。
- ×は初期状態では2本のuGUI Imageで構成するため外部画像アセット不要。RunePageViewのFailure Cross Spriteへ任意の画像を指定すれば差し替え可能。サイズはルーン領域の短辺を基準に1.15倍。黒幕濃度・色・×の色・大きさ・時間・線色・色変化カーブはRunePageViewのInspectorで調整できる。
- BookFlipCoordinateMapperにキャプチャ領域→左ページCrop→本の表示UV→画面の逆変換を追加。BootstrapからDragInput経由で投影関数を渡すため、既存Scene・Prefabの参照追加や再保存は不要。失敗表示をRenderTextureの中へ入れない。
- 再試行のBeginTraceでは直前の失敗演出を消さず、キャンセル・ページの終了・View無効化時には消す。View破棄時は生成したOverlayも破棄する。

### 今回の確認と既存変更の保持
- 開始時点で.vs、3つのTestPageアセット、BookScene、URPProjectSettingsに既存変更あり。Book_Test・PageView/Images・複数のPageView・ClearnRune/FireRune/WaterRune等も未追跡だった。これらを今回の実装で編集・破棄していない。
- git status・fetch・追跡先コミット差分確認を実施。ブランチはMS-73/Fix/DeleteOldBook、コミット差分なし。禁止されたGit操作は行っていない。
- 制限内のGet-Processでは既存Unityが検出できず、バッチ起動が終了コード1で失敗。標準エラーで同一プロジェクトのEditorが起動済みと判明後は追加起動を止め、computer-useスキルで既存Editorを使用した。バッチ起動失敗をコンパイルエラーとは扱わない。
- Tools > YasudaHaruto > Verify Rune Feedbackは最終版でCOMPLETE。距離0・許容距離の半分・許容超過、失敗即時通知、指を離した際の重複抑止、無効開始、途中終了、正確な完走による発動クールダウン、キャンセル、緑と赤の頂点色の保持、全画面の暗幕アンカー、再試行中の演出維持を検証した。初回の検証用リフレクションのオーバーロード指定不足は修正し、再実行で解消済み。
- BookSceneをPlay Modeにし、Preview Rune Failure (Play Mode)で開いた本に失敗演出を表示。黒幕がゲーム画面全体を覆い、赤い×が左ページのルーン領域に少し大きく重なることを目視確認。解除すると元の明るさへ戻った。Play Modeは終了済み。物理マウスで全ストロークをなぞる体感テストとは区別する。
- 上記PreviewはPlay Mode中に実行し、本を開いて演出表示を一時停止する確認用メニュー。表示直後に描画が未更新の場合はStepを1回進める。確認後はPlayを停止する。Sceneやアセットを保存する処理はない。
- BookSceneの作業前後SHA256は3F8690673527FE31ED5E7582A53D1886EA11409109A22A371F30569723DB6F44で同一。URPProjectSettingsもC317FE22B9488785C0611F0642429922E5D324430D929BFFB41648130F30C218で同一。
- 全体のgit diff --checkは既存BookScene.unityの2362行目の末尾空白を検出。ユーザーの既存Scene変更を保持するため触っていない。今回のスクリプトと管理資料だけを対象にしたチェックは別途実施。

## なぞり線全体の色同期へ変更（2026-10-22）
- ユーザーの指定により、描いた位置ごとに色を保存する方式を変更。現在の逸脱量で、完成済みの画を含むなぞり線全体を同じ色へ更新する。
- RunePageViewの点別色リストを取り除き、RuneLineGraphic.colorを更新する。危険になると全体が赤へ寄り、正確な位置へ戻ると描画済みの線も全体が緑へ戻る。画を終えても色を固定せず、次の画の逸脱量で全体を更新する。
- 見本線と失敗時の暗幕・×、既存の判定条件は維持する。
- Verify Rune Feedbackの描画検証は、全頂点が同じ色であること、完成済みの画と現在の画が一緒に赤くなること、追加描画なしでも全体が緑へ戻ることを確認する内容へ変更。
- 最新のVerify Rune FeedbackはCOMPLETE。完成済みと描画中の全頂点が同じ色になること、赤から緑へ戻ることを確認。今回Play Modeは起動せず、Sceneは未保存。既存の失敗演出の検証もPASS。

## 指離し後の中央下スワイプ発動（2026-10-22）
- ユーザー要件：ルーン完成後は一度指を離す。その後、本の中央より下の円だけ明るくして他を暗くし、円から3方向へスワイプする。円外で触っても反応させず、円を緩やかに拡縮して誘導する。
- RuneTraceControllerにWAITING_CAST_RELEASEとWAITING_CAST_STARTを追加（既存enum値を維持するため末尾に追加）。方向指定ありのルーン完了→指離し待ち→EndStrokeで開始待ち→TryBeginCastでCHARGING→既存ConfirmCast→クールダウンへ遷移。完了した指を離さず動かしても発動できない。方向指定なしのMAGIC_AIM_TYPE.NONEは従来通り自動発動。
- BookGameDragInputは方向待機中の通常PointerDown・ページめくり開始を拒否する。既存のルーン終端からのスワイプ判定を除き、最後のPointerUpはEndStrokeだけへ渡す。専用Overlayの円内PointerDownだけがTryBeginCastを呼ぶ。
- RuneCastOverlayはScreen Space Overlay Canvasで全画面入力を捕捉する。円外で押してから円内へドラッグしても開始しない。開始したポインターIDだけを受け付け、他の指や二重PointerUpを無視。開始後の指離し時に既存CastSwipeDetectorで距離・上方向・角度を判定する。短すぎる／方向範囲外なら従来の失敗表示とルーン再試行へ戻す。待機タイムアウトは設けない。
- RuneCastGuideGraphicは透明な円形部分を残して周囲を暗くするuGUIメッシュと、上／左上／右上の矢印を描く。円の縁を金色にし、ゆっくり拡縮させる。スワイプ中に方向が有効になった矢印は緑になる。判定角度はCastSwipeDetectorの設定から取得し、ガイドと判定がずれないようにした。
- 初期設定はBookGameDragInput InspectorのCast Guide：Cast Origin=(0.5,0.25)、Cast Radius=本の高さの0.08、Cast Shade=0.55、Cast Pulse Speed=1Hz、Cast Pulse Amount=0.08。Originは本の左下を(0,0)、右上を(1,1)とした値。表示出力UVと本の座標の変換を使い、実際の本の位置・サイズへ追従する。円の入力半径は一定で、脈動で判定が揺れないようにした。
- ページ操作・入手ページ処理は既存の入力可能条件でも方向待ち状態を受理しないため、待機中の所持変更を進めない。外部からページ終了・キャンセルが起きた場合や入力コンポーネントの無効化時はガイドを消す。フォーカスを失った場合は保持中のスワイプだけ解除し、円内でやり直せる状態へ戻す。生成したOverlayは入力コンポーネント破棄時に破棄する。
- 担当側の専用入力、RuneTraceController、CastSwipeDetector、検証メニューと新規2スクリプトのみ変更。hatake・他メンバーのコード、Scene・Prefab・既存アセット・通信形式は変更していない。BookSceneのSHA256は3F8690673527FE31ED5E7582A53D1886EA11409109A22A371F30569723DB6F44を維持。
- Verify Rune FeedbackはCOMPLETE。元の線色・失敗表示の検証に加えて、ルーン完了後の指離し要求、指離し前の発動拒否、円外PointerDownからの侵入拒否、LEFT/CENTER/RIGHTの発動、二重PointerUp防止、短いスワイプ失敗、フォーカス相当の復帰、キャンセルを検証した。
- BookSceneのPlay Modeでは、確認メニューで完了状態を模擬して円・3方向矢印・暗転・円の拡縮を目視確認。円外のクリックでは待機を維持、円内タップでは既存の短いスワイプ失敗処理へ届くことを確認。OS操作によるドラッグ発動は再現できておらず、3方向発動はイベント／Controllerの自動検証による確認。実際のルーンをなぞるところからの一連の操作確認とは区別する。Play Modeは終了済み。
- Tools > YasudaHaruto > Preview Cast Guide (Play Mode)は本を開いたPlay Modeで実行する確認用。実行時のControllerを完成後の状態へ変更するが、Scene・アセットへ保存しない。確認後はPlayを停止する。
- Git status・fetch・追跡先コミット差分を確認。HEADと追跡先の差分なし。fetchで別メンバーの新リモートブランチを取得したが、ローカルブランチ操作や同期はしていない。

## ルーン完成時の拡大フェードと矢印の太さ（2026-10-22）
- ユーザー確認済み：画像は「今なぞったルーンの形」をそのまま使う。拡大しながら薄くなって消える演出とする。
- 最後のストロークがリアルタイム判定で完了し、View.EndStrokeで全線が揃った時点にIRuneTraceFeedbackView.PlayCompletionを一度だけ通知する。指を離す前に再生するが、既存の指離し待ち・中央下スワイプ・自動発動の状態遷移や成功条件は変更しない。ルーン途中の1画完了や、完成後のPointerUpでは再生し直さない。
- RunePageViewにCompletion Duration（初期0.65秒）とCompletion End Scale（初期1.4倍）を追加。完成済みプレイヤーストロークをコピーし、現在の線色で独立したScreen Space Overlayへ重ねる。PNG・Sprite・MagicDataへの画像登録は不要で、元の線は残る。
- RuneCompletionOverlayはコピーした線の外接範囲の中心を軸にSmoothStepで拡大し、同時にalphaを0へ下げる。実時間で進行する。入力Raycastを無効とし、GraphicRaycasterも付けないため、完成後の指離しと発動ガイドを遮らない。ガイドより手前、失敗の暗幕・×より奥に表示する。
- 演出の開始時に入力点をコピーするので、元のストローク一覧の更新に影響されない。元のRuneLineGraphicの実際のRectを既存のMapperで画面へ投影し、AspectRatioFitterによる領域変更に対応。線幅も元の表示サイズに合わせる。画面位置は演出中も追従する。
- 再試行・失敗・キャンセル・View無効化で演出を消し、View破棄時は生成Overlayも破棄する。専用画像や新しいMaterialを持たせる二重管理は追加していない。
- 3方向の矢印の幅は円半径に対して0.065から0.1へ変更（約1.54倍）。BookGameDragInputのCast Arrow Widthで0.02〜0.2へ調整可能。矢印の角度・長さ・判定条件は維持。
- Verify Rune Feedbackは最終版でCOMPLETE。ルーン途中では再生しない、最後の画で一度だけ再生、指離しで再生し直さない、拡大途中でscale>1かつalpha低下、最後にalpha=0、入力を遮らない、失敗時に残らないことを検証。従来の線全体の色変化・失敗・3方向発動の検証も通過。
- Tools > YasudaHaruto > Preview Rune Completion (Play Mode)は、開いているルーンの見本線を入力済み線として模擬し、演出の途中を確認するメニュー。表示を一時停止するため、Stepを1回進めて確認後はPlayを止める。実際のなぞり操作の代替証拠とはしない。
- 今回のBookScene上の目視確認は上記プレビューによるもの。重なったルーンが拡大し、薄くなって消え、元の線が残ることを確認した。Play Modeは終了済み。
- 開始時からユーザーによる未保存のScene変更があったため、Sceneの再保存・再読み込みはせずに検証した。既存のReferenceRuneGraphic等のInspector設定は触っていない。BookSceneの保存済みファイルSHA256は3F8690673527FE31ED5E7582A53D1886EA11409109A22A371F30569723DB6F44を維持。
- Git status・fetch・追跡先とのコミット差分を確認、差分なし。禁止Git操作なし。今回のスクリプトを対象にgit diff --checkを実施し、問題なし。

## テスト補助コードの整理（2026-10-22）
- ユーザー指示に基づき、Assets/YasudaHaruto内のテスト・デバッグ・Editor補助のC#参照とAssets全体のGUID参照を再確認。
- 削除：BookReplacementUIBuilder.csと.meta。すでにBookPageReplacementUI.prefabが作成・調整済みのため、初回のUI自動生成処理は役目を終えた。
- BookValidationSetupからPrepare and Verify Book Validation、Preview Page Selection、ConfigureInventoryを削除。検証前に設定assetを作成したり、検証Prefabを書き換えて保存する処理を除去。検証は既存の設定・Prefabをそのまま使う。
- RuneFeedbackValidationからPreview Rune Completion / Preview Rune Failure / Preview Cast Guideと、それら専用の期限・EditorApplication.update処理を削除。内部状態のリフレクション書き換えや一時停止を伴う演出確認用の補助は残さない。
- 残すEditorメニューはVerify Existing Book Validation、Verify Integrated Book Scene、Verify Rune Feedbackの3つ。既存動作を確かめる回帰検証コードは削除していない。
- 過去のプレビュー専用分岐・SessionState・別レポート選択も削除。BookValidationPreview.txt等の過去レポートは確認証跡として保持する。管理資料の過去記録にある生成・Previewメニューは現在は利用できない。
- 参照が残るため保持した旧デバッグコード：BookRaycastTest、Validation/BookFlipCoordinateTest、RuneRealtimeEvaluationTest、DebugRuneTraceView、BookNetworkTestUI。いずれもBookScene.unityとBookValidation.prefabにGUID参照がある。コードだけを消すとMissing Scriptになる。BookNetworkTestUIにはボタンから呼ぶ公開メソッドもあり、コンポーネントだけでなくUnityEventも整理する必要がある。
- 現在のUnityにはユーザーの未保存Scene変更があるため、今回そのSceneの再読み込み・保存・ディスク上の配線変更はしていない。旧デバッグ5件は、未保存変更を保持した状態でScene・Prefabの参照を外す工程と一緒に扱う。現行ランタイムを含むValidationフォルダの一括削除もしない。
- 削除したクラス・メニューへのC#残存参照なし。既存Unityでコンパイル後、Verify Rune FeedbackはCOMPLETE。Toolsメニューが検証3項目になったことも確認した。統合済みSceneの検証は未保存Sceneを開き直すため、今回は実行していない。
- BookSceneの保存済みファイルSHA256は3F8690673527FE31ED5E7582A53D1886EA11409109A22A371F30569723DB6F44で同一。実行時コード・Scene・Prefab・他メンバーコードは今回未変更。
- Git status・fetch・追跡先差分確認済み、追跡先とコミット差分なし。禁止Git操作なし。新しいDevelop等のリモート追跡情報だけ取得した。

## 太いなぞり線の描画改善（2026-10-22）
- 原因：入力点間ごとに独立した四角形を描くため、太線で継ぎ目の隙間・重なりと角張った端が目立っていた。
- 隣り合う線分の断面を共有し、角の継ぎ目を接続。鋭い角の突出を制限し、ほぼ180度の折り返しは区切って丸い端でつなぐ。同じ座標の連続点は描画時のみ読み飛ばす。
- 線の両端を半円にし、輪郭に約1出力ピクセル分の透明な帯を追加。RuneLineGraphicのEdge Softness（初期1、0.25〜3）で調整可能。既存Line Widthと参照は維持。共通描画なので見本線と完成時のコピーにも適用される。
- RuneData・入力点・距離の成功失敗判定を変更しない。線色はRGBを全体同期し、輪郭だけalphaを0へ下げる。追加の画像・Materialは不要。
- 既存Verify Rune Feedbackの色検証をRGB同期と透明な輪郭の検証に更新。幅28の線で重複点・急角度・折り返しを含むメッシュの有限性と入力点の保持も確認。Unityのコンパイル後にCOMPLETEを確認。
- 今回はPlay Modeで実際になぞる目視確認は未実施。ユーザーの未保存Scene状態を保持し、他メンバーのコード・Scene・Prefab・ProjectSettingsは編集していない。

## ルーン画像取り込みの改善（2026-10-27）
- ユーザー指定の基準画像：Data/Runes/Images/Runa_Fire.png、Runa_Water.png、Runa_Clean.png。いずれも512×512、alpha範囲0〜255。色付きルーンを主対象とし、交差は直進方向をつないで「＋」を2画にする方針で承認済み。
- RuneImagePreprocessor：透明画素を含む画像はRGBの明るさではなくalphaで二値化。Thresholdを上げるほど薄い部分も含む（alpha > 1 - Threshold）。完全不透明画像は従来の明るさ判定を維持。画像アセットのImport Settingsは変更しない。
- RuneStrokeExtractor：直交接続がある場所の斜めショートカットを除き、実際の接続数で経路を分割。分岐点では短い接線方向が向かい合う経路（dot < -0.85）を優先結合する。離れた線同士は結合しない。端点のない閉じた輪も第二走査で抽出。画順・開始方向は画像から確定できないため、既存の手動編集を残す。
- RuneEditorWindow：同じSkeletonの二重抽出を解消。Min Stroke Lengthを追加（初期0.01、範囲0〜0.05、画像の0〜1座標の経路長）。必要な短線が消える場合は0へ下げられる。Simplify Toleranceは従来通り点数の調整。
- 単独C#検証：Unityの数値型等の代替を使い、実際の変更ソースを実行。「＋」が2画、閉ループが1画、単純化後も輪が残る、透明な黒を除外して不透明な黄色を取り込む検証がPASS。
- 同じ単独環境でThreshold=0.3、Simplify Tolerance=0.002、Min Stroke Length=0.01：Fireは抽出7→採用7画/140点、Waterは9→8画/102点、Cleanは16→11画/110点。処理は各約0.08〜0.12秒だったが、Unity Editorの実測値ではない。形状の正しさ・筆順の保証ではない。
- HEADの変更前ソースも同じ画像・Thresholdで比較：FireとCleanは抽出0画、Waterは133画。旧コードの色判定では入力形状自体が異なるため、この比較から速度向上率は算出しない。旧処理には短線フィルターがない。
- Unity 6000.3.23f1のManaged DLLと既存Assembly-CSharp.dllを参照し、ルーンEditorフォルダの全C#を一時net9.0プロジェクトでコンパイル。警告0・エラー0。Unity自身のインポート・ドメインリロード・Editor操作の確認とは区別する。
- 変更は担当内Editorスクリプト3件と管理資料のみ。各.metaとCP932文字コードを維持。Scene・Prefab・RuneData・hatake原本・通信・プレイ中のなぞり判定は変更していない。EditorでAnalyze Image→プレビュー→必要なら短線除去調整→Apply→Bakeの確認は未実施。

## ルーン編集UIの追加と確認（2026-10-27）
- RuneEditorWindowへDraw / Select・Deleteの切替、キャンバスの線選択と水色強調、選択削除・行ごとのDelete・Deleteキー、元画像の下書き表示と不透明度調整を追加。適用後は解析プレビューを隠し、元画像と編集済み線を見分けられるようにした。Undo/Redo・モード変更・フォーカス喪失時の描画キャンセルも接続。
- 手描き追加と最後の線削除でもTraceDataを無効にし、編集後のBakeを必須にした。既存の結合・分割・反転・並べ替えを維持。
- Verify Rune Editingを追加。一時RuneDataで選択・削除・Undo/Redo・描画追加・座標・キャンセル等14項目がUnityバッチ検証でPASS。既存RuneDataは変更しない。前回のUI操作でUnity全体を閉じてしまった事実と、その後プロジェクトを開き直したことをユーザーへ報告済み。未保存のウィンドウ状態の復元は未確認。
- 後続のユーザー回答：「オッケーめっちゃよくなった」。編集機能のユーザー確認済みとして記録。

## クールダウンの円形ワイプ表示（2026-10-27）
- ユーザー指定：発動後は書いたルーンを消し、時計回りに消えていく円形タイマーへ変更。
- IRuneCooldownViewを任意の表示通知先として追加。RuneTraceControllerのクールダウン開始時に残量1、既存Tickで残り時間の割合を通知する。入力待機・成功条件・発動タイミング・通信・待ち時間・Time.deltaTimeは維持。方向なし魔法の指離し待ち中も従来通り時間を進めない。
- RunePageViewはクールダウン時に見本と描画済み線、完成時のコピー演出を消す。playerGraphicのRect内にRuneCooldownGraphicを実行時生成し、本の撮影Canvas内で表示する。終了後のBeginTraceでリングを隠し、見本を戻す。Cancel/Clear・OnDisableでも隠す。
- RuneCooldownGraphicは画像不要のuGUIリング。12時から時計回りに欠ける。初期色は金色、Cooldown Diameter=0.28（描画領域の短辺に対する直径割合）、内径/外径比0.76。色と直径はRunePageViewのInspectorで調整可能。raycastTarget=falseで入力を遮らない。生成物はViewの子として破棄される。
- 既存Unityを開いたままコンパイルし、Tools > YasudaHaruto > Verify Rune Feedbackを実行。最終結果はRuneFeedback COMPLETE。開始時の全円、指離し待機中の停止、残量0.75への同期、終了時の入力復帰、描画線の消去、1/4経過時の右上1/4消去、残量0の空メッシュ、再開・キャンセル・無効化通知での非表示を追加検証。無効化はEdit Mode検証なのでOnDisableを明示呼出ししており、Play Modeの物理操作による検証とは区別する。
- 初回の検証コードではOnPopulateMeshの反射呼出しが継承先の同名メソッドと衝突し失敗。DeclaredOnly指定で修正。Edit Modeでenabled変更時にランタイムOnDisableが走るとの仮定も修正し、最終検証は従来の線色・失敗・完成演出・3方向発動を含めて通過した。
- Scene・Prefab・既存RuneData・他メンバー領域・共有設定は未変更。開始時からあったClearnRune/FireRune/WaterRune.assetのユーザー変更を保持。既存Unityの再起動・Scene保存・Play Mode起動は今回していない。実際の発動時の見た目・サイズは未確認。git diff --checkは問題なし。

## 通信復旧・USB接続の調査（2026-10-27）
- AGENTS.md、PROJECT_STATUS.md全文、BOOK_INTERACTION_DESIGN.mdと現行通信コードを確認。新しい調査・段階的設計案はNETWORK_RECOVERY_DESIGN.mdを参照する。
- ユーザー回答：WindowsゲームPC＋Androidタブレット、Unity Transportを使用。現在はWi-Fiと思われるが通信経路は未確定。
- 自動再試行なし、本Scene遷移後の再接続UIなし、登録承認なし、古いプレイヤー枠が再登録を拒否し得る点を確認。実機で切断原因を再現したわけではない。
- 推奨順：現行UDPで同じ接続先へ自動再接続→登録承認・セッション復旧→接続先自動発見。USBはテザリングによるIP通信が候補。adbの標準forward/reverseを現行UDPへそのまま使わない。
- 今回は調査と設計資料のみ更新し、ゲームコード・Scene・Prefab・共有設定は未変更。USB対応・抜き差し・複数台動作は実機未確認。次は第1段階の再接続処理を実装し、登録承認と切断中操作の扱いを順に詰める。
- 開始時の既存未コミット・未追跡変更を保持。親Gitアクセスは通常権限で失敗したが、承認付きでstatus・fetch・追跡先比較を完了。HEADと追跡先は0/0、追跡先とのファイル差分なし。禁止されたGit操作は未実施。

## 自動再接続の第1段階（2026-10-27）
- ユーザーは切断中にページめくりだけ可能、接続成功まで継続、途中のルーン／発動待ちは取消、開始済みクールダウン・所持・閲覧位置は維持する方針を承認。
- BookNetworkClientで接続先とプレイヤー枠を保持し、1→2→4→8秒（以後8秒）の待機で再試行。接続タイムアウトは従来の5秒設定。待機とタイムアウトはunscaled time。明示Disconnectと破棄で停止。無効なプレイヤー枠も拒否する。
- BookGameBootstrapから通信状態を入力へ通知。RuneTraceControllerで描画・発動開始・確定を止め、途中のルーンをリセット。入力中のポインターと占有を解除し、ページ操作を残す。開始済みクールダウンは切断で失わず、RuneTraceInteractionがページを離れた間の経過も保持する。
- BookConnectionStatusViewを実行時生成し、再接続中／未接続を表示。入力を遮らず、接続で消える。Scene・Prefabの参照追加は不要。OS日本語フォント方式で、Androidの表示は未確認。
- 既存Unityが別権限のプロセスとして起動していたため、通常権限のプロセス確認では見えなかった。バッチ起動直前の承認付き再確認で検出し、別Unityは起動せず、既存Editorのメニューから検証した。Editorの再起動・Scene保存・再読み込み操作はしていない（Play Mode終了時のUnity自身による復元は発生）。
- Verify Network Recoveryを追加。最終実行でNetworkRecovery COMPLETE、従来のRuneFeedbackもCOMPLETE。ローカルUDPの後起動・切断・再接続・同じPLAYER2登録・Scene維持・明示停止、timeScale=0、描画取消・別ページからの入力再開防止・クールダウン保持、表示とRaycast非干渉を検証。結果抜粋はNetworkRecoveryResults.txt。
- バックオフの最初の1秒は実時間で測定。2/4/8秒と上限は切断ハンドラーを明示呼出しし、次の試行時刻を照合した。実機Wi-Fi断や本の物理ドラッグの実証とは区別する。Play Modeは終了済み。
- サーバー・メッセージ形式は変更せず、登録承認と古い枠の即時引継ぎは次段階。Transportが切断を検出するまでの時間は既存設定のまま。IP変更への自動追従、Android実機確認、USBは未実施。
- 既存変更を保持し、既存CP932/UTF-8文字コードと.metaを維持。Scene・Prefab・hatake・他メンバー領域・共有設定は未変更。Git fetchと追跡先比較は0/0、禁止Git操作なし。

## ページ編集・文字・紙質の調査（2026-10-28）
- PAGE_AUTHORING_REVIEW.mdを追加。表示用BookDataと管理用Initial Pagesの重複設定が必要な現行コードを確認。実行時の追加削除は管理側から表示一覧を生成済みのため、初期化も同じ方向へ統一する案を推奨。
- 既存UnityのPageView_05.assetではImagesのPosition/Size欄を確認。画像の生成物は表示ごとに破棄・再配置され、asset編集の即時プレビューは未実装。入力不能の再現・保存反映テストはしていない。
- 文字は同じ撮影CanvasにTMPを追加可能な構成だが、現ページデータ／表示器に文字用機能なし。ユーザー追加のANYAfont SDFはStaticで190文字、漢字0文字。実際のページへの組み込み・Android表示は未確認。
- 紙質は共有BookFlip.matとBookFlipComposite.shader / BookFlipLook.cgincのプロシージャル紙粒子・凹凸・にじみ。PaperGrain=0.08、PaperBump=0.22、InkBleed=0.45。画像ごとの設定ではなくページ全体に適用される。
- 今回は資料のみ更新。hatake原本・Scene・Prefab・Material・フォント・既存の未追跡画像を変更しない。Unityは未保存BookSceneのまま、再起動・保存・再読み込み・Play Modeを実行していない。

## 色付きルーンのクールダウン演出（2026-10-28）
- ユーザー確認済み：対象はなぞり線ではなくページの色付きルーン画像。発動時にふわっと光り、残像が少し上へ抜けて消え、元画像が暗くなる。その後、下から元の明るさへ回復し、全体が明るくなると再使用可能。従来の円形タイマーを置換する。
- RuneCooldownImageFeedbackとResources/RuneCooldownImage.shaderを追加。既存Imageへ実行時の専用Materialを適用し、色付き画像のalpha形状を保ってRGBを暗くする。高さはImageのローカルRectから取得するので画像UVやアトラス内の位置に依存しない。回復境界は高さの約3%でなじませる。
- 放出時はSmoothStepで0.4秒かけて暗くし、途中で白寄りの光を加える。同じ既存Spriteの残像を一時生成し、画像高さの0.12倍だけ上昇してフェード。Raycastは無効、同じ撮影Canvas・Layerに載せ、既存の紙質・めくり表示を通す。
- RunePageViewのCooldown FeedbackでCooldown Brightness（初期0.28、暗い部分の明るさ）、Cooldown Release Duration（初期0.4秒）、Cooldown Release Rise（初期0.12、高さ比）を調整可能。
- PageInteractionData.Rune Image Indexは左表示ページのImagesの0始まりindex。初期値-1は末尾画像。現在のPageView_07 / 09 / 11は全て末尾が色付きルーンであることを確認。将来画像を後ろへ追加した場合はindexを明示指定する。Sprite自体はBookPageDataの既存設定だけを使い、RuneDataやMagicDataへ二重登録しない。
- 担当側YasudaBookViewControllerが現在の左ページの画像データと生成ImageのSprite／位置／サイズを照合し、BookGameController→BootstrapのコールバックでRunePageViewへ渡す。hatake原本・共有BookPageView・既存ページassetは変更しない。対象画像がない場合でもクールダウン計時は継続する。
- 新規発動時だけ任意のIRuneCooldownReleaseViewで放出演出を通知。ページ再入場のResumeCooldownは残量に対応した暗さを直接表示し、放出を繰り返さない。元の計時、指離し待機、所持ごとのクールダウン保持、切断中の扱いは維持する。
- 終了・Clear・キャンセル・無効化・破棄で元のMaterial参照へ戻し、残像と専用Materialを解放する。元画像を削除／置換せず、なぞり線と完成コピーは従来のクールダウン開始時と同様に消す。
- 旧RuneCooldownGraphic.csと.metaはC#・Scene・Prefab・assetに参照がないことを確認し削除。円形タイマーは生成しない。
- Verify Rune Feedbackを更新しCOMPLETE。緑赤・失敗・完成・3方向発動等の既存検証に加え、暗転前の連続性、光、残像上昇、Raycast非干渉、回復率同期、元Material復元、復帰時の放出抑止、画像なし、3ページの生成Imageとの結び付けを検証。GPUで白い画像の下半分が明るく上半分が暗いことを読み戻して確認。
- Temp/RuneCooldownPreview.pngは現在のシェーダーとRuna_Clean画像による5段階の比較。左から通常／放出中の光／暗い状態／半分回復／回復完了。画像を目視確認した。本の紙質を含む最終合成や物理スワイプによる一連の操作の実証とは区別する。
- 初回の検証コードは既存echo変数と名前が衝突しコンパイル失敗。releaseEchoへ変更し、最終版でコンパイル・回帰検証を通過。既存Unityを使い、追加Editorの起動・Scene保存・再読み込み・Play Mode実行はしていない。
- 保存済みBookSceneのSHA256は12F754CE7DB72C81ADF1C6DFD37E1C660050049C278AE2573941708EA3D1302Eで作業前後同一。開始時のPageView_10・Scene・number.png.meta変更と未追跡フォント・画像を保持。Git status・fetch・追跡先コミット比較で差分なし、禁止Git操作なし。

## クールダウン回復ペースの調整（2026-10-28）
- ユーザー報告：下側の回復が遅く、終盤の上側が一気に進む。全体が平均して上がるよう調整する。
- 調査：残量から高さへの変換自体は直線だったが、1秒のクールダウンに0.4秒の放出・暗転が重なっていた。前半の回復が光に覆われる要因がある。報告された実機症状を自動操作で再現したものではない。
- IRuneCooldownReleaseViewで全クールダウン秒数を受け取り、暗転・残像時間をmin(Cooldown Release Duration, 全クールダウンの10%)に制限。1秒なら0.1秒。低い秒数にも対応するため描画側の最小放出時間を0.05から0.001秒へ変更。実際の使用可能になる時刻は変えない。
- シェーダーは未回復部分の暗転・光を先に計算し、回復した部分は最後に元色へ戻す。回復済み領域へ放出光が重なって白くなることを抑える。回復高さは1-残量の直線のままで、加速・減速カーブは追加しない。
- Verify Rune Feedbackは最終版でCOMPLETE。32行のGPU描画を読み戻し、25%・50%・75%で明るい行が8・16・24行（許容1行）になることを確認。放出中の半分回復でも、下の元色(R=0.2)と上の放出光(R約0.831)が分離することを確認。既存の終了・復帰・入力・ページ画像参照等も通過。
- 途中の追加検証は光が全領域へ重なる状態を検出して失敗し、シェーダーの合成順修正後に通過。既存Editorで明示的にRefreshして検証した。Scene保存・再読み込み・Play Mode起動・他メンバーコード変更はしていない。
- 保存済みBookSceneのSHA256は12F754CE7DB72C81ADF1C6DFD37E1C660050049C278AE2573941708EA3D1302Eを維持。現在の未保存Scene変更も保持。Git status・fetch・追跡先比較を実施しコミット差分なし。禁止Git操作なし。

## UI座標の混在による回復高さの修正（2026-10-28）
- ユーザー再報告：画像の約7割から上が急に明るくなる。画像ごとの開始差と透明部分の扱い、四角い描画エリア全体を使う案を質問。
- 従来の計算は1-残り時間比を回復率とし、画素の画像内高さと比較して下を元色・上を暗色にする方式。alphaは変更せず、ImageのRect全体（透明な余白込み）を基準にしていた。余白の量による見え始めの差はある。
- 問題点：シェーダー入力v.vertexはuGUIのバッチ化でCanvas側へ変換され得るのに、_RectYは元のImageローカルRectのままだった。異なる座標空間を混ぜたため、配置によって画像内高さの範囲がずれる。前回の単独GL四角形テストでは実際のCanvas配置を再現できず、この問題を検出できていなかった。放出演出だけの調整では未解消とのユーザー報告を優先する。
- RuneCooldownImageCoordinates : BaseMeshEffectで、UIのバッチ化前に各頂点の画像内高さ0〜1をuv1.xへ格納。撮影Canvasに実行時のみTexCoord1チャネルを追加し、シェーダーはその値を補間して使う。画像の配置・拡大・pivotに依存しない。_RectYプロパティと実行時設定を除去。alpha余白を切り詰める処理は追加していない。
- 座標用コンポーネントはクールダウン中の既存Imageに一時追加し、Hide時に無効化・破棄。Scene・Prefabへ保存しない。CanvasのTexCoord1は実行時Canvasに残すが、共有asset・Sceneを書き換えない。残像はRecovery=0として放出光を保持する。
- 新規の実Canvas検証：Editorの専用PreviewSceneでWorld Space Canvas、pivot(0,1)、位置(-40,90)、サイズ(80,120)、scale(1.2,0.8)のImageを撮影。256×256のRenderTextureを読み戻し、回復率0.25/0.5/0.75に対し明るい高さの実測比が0.25/0.5/0.75になることを確認。75%でも上25%は暗いまま。終了後にPreviewSceneと生成物を破棄し、既存Sceneは保存・再読み込みしない。
- 既存のGL単独テストもUV1を明示して更新。Verify Rune Feedbackは最終版でCOMPLETE、画像参照・復元・放出・既存入力等の検証も通過。実際のゲーム操作とAndroid実機での確認とは区別する。
- ユーザー提案の四角い画像方式は、ルーン描画エリア全体へ半透明の暗幕を重ね、下から消す形なら可能。透明画像だけでは下のルーンの明るさは変わらない。背景・余白にも暗幕がかかる別の見た目になるため、今回は座標修正を先に実施しており、その方式への切替はしていない。
- 保存済みBookSceneのSHA256は12F754CE7DB72C81ADF1C6DFD37E1C660050049C278AE2573941708EA3D1302Eを維持。現在の未保存Scene変更と既存ユーザー変更を保持。Git status/fetch/追跡先コミット比較で差分なし。禁止Git操作なし。

## お邪魔アクション設計の現状調査（2026-10-28）
- AGENTS.md、PROJECT_STATUS.md、BOOK_INTERACTION_DESIGN.mdと現行のページ・入力・通信・表示コードを静的確認。
- PageInstanceはPageDataとIPageInteractionを保持するが、お邪魔状態・所持個体の通信IDはない。PageDataは左右の見開き単位、PageIdは種類ID。PAGE_TYPE.OBSTACLEや既存Noise除去は、今回の既存ページへの状態付与と区別する。
- BookGameDragInputはルーン／ページめくりの入力占有を管理。お邪魔解除の入力配送は未実装。BookNetworkServer.SendAddPageからクライアント受信へ至る経路はあるが、お邪魔専用メッセージはない。
- 仮案：種類IDから効果を生成し、PageInstanceに実行中効果を保持。基底クラスで開始・入力・更新・終了を揃え、派生側で解除判定を担当。状態と表示寿命を分離する。本全体の使用済み効果はページ効果と対象範囲を分ける。
- 未確定：付与対象（閲覧中／任意個体、左右片側／見開き）、同時付与、めくり可否、解除通知・再接続同期、べとべとの全体解除／部分除去。ユーザーと相談して確定する。画像生成・コード実装は未着手。
- ゲームコード・Scene・Prefabは変更せず、既存変更を保持。今回は実機・Play Mode検証なし。

## お邪魔4枠方式の仕様合意（2026-10-28）
- BOOK_INTERACTION_DESIGN.md末尾に4枠方式の確定仕様と推奨構成を追記。旧単一効果案より優先する。
- 見開きごとに4枠、複数枠付与・個別解除、空き番号順／不足分は古い枠から上書き、上書き進捗リセット、空きの詰め直しなし、ページ移動後も状態保持を合意。
- 4番枠だけが通常アクション・めくりを禁止する。4番枠解除で再開し、1〜3番枠の残存は再開を妨げないことをユーザー最終確認。
- 今回は設計資料のみ更新。コード・素材生成・Unity検証は未実施。通信復旧・入力中の付与・固定ページの扱い等は未確定として資料へ分離。

## お邪魔4枠の初期実装（2026-10-29）
- 合意した方針で実装を開始。PageInstanceごとにPageObstacleStateを持ち、各枠に独立したObstacleInstance／解除処理を保持。空き番号順・不足分の古い枠上書き・全枠置換・進捗リセット・解除後の詰め直しなしに対応。
- 左右擦りとスクラッチを実装。スクラッチは64×64の除去形状を保持し、透明余白を必要面積から除外。高速移動は線分で処理し、除去済み領域の再加算なし。スクラッチ素材はRead/Write Enabled必須。
- BookGameDragInputへ解除入力を接続。4番枠中は通常ルーンとめくりを禁止。描画／発動待ちは取消し、開始済みクールダウンは維持。上書きされた枠への古い解除入力は引き継がない。
- APPLY_OBSTACLE=6（uintイベントID＋byte種類ID）、BookNetworkServer.SendObstacleを追加。既存通信値は維持。受信の重複除外、めくり中の順序付き予約、固定ページ／表紙での破棄を実装。再接続時は未適用予約と比較基準を破棄し、付与済み状態は維持。送信保存・再送・解除通知・状態同期は未実装。
- 設定空時にResources/BookObstaclesのRub(ID1/1枠)、Ink(ID2/2枠)を使う。仮表示は色付き四角形。表示はScreen Space Overlayで、めくり中は非表示。本の紙質や曲面・めくりへの汚れ合成と完成素材は未対応。
- BookObstacle COMPLETE。枠割当・独立解除・上書き・古い入力による誤解除防止・4番枠制限・見開き独立・左右反転・スクラッチ形状保持／透明余白をEditorで確認。
- BookObstacleRuntime COMPLETE。現在のBookSceneを保存／差し替えせずPlay Modeで、パケット解析→付与、重複無視、ページ状態保持、めくり中複数予約の完了後適用、入力禁止／復帰、描画取消、クールダウン維持、4つの表示生成を検証。入力状態の一部は反射で設定した検証で、物理操作の実証とは区別する。
- 既存Verify Rune FeedbackもCOMPLETE。初回の追加検証コードでDataStreamWriterをIDisposable扱いしてコンパイル失敗。NativeArrayを所有する形式へ修正後、Unityでコンパイルと上記検証を通過。
- 操作を伴う目視確認では表紙の表示まで確認。自動ドラッグで表紙から進められず、お邪魔を物理的に擦る体感確認は未完了。最終のPlay Modeは終了済み。実PC／Android通信とAndroid描画は未確認。
- 敵側の呼び出し追加は他メンバー領域のため未変更。利用方法・通信・制限・検証メニューはBOOK_OBSTACLE_IMPLEMENTATION.mdを参照。
- 開始時のAGENTS.md・設計資料・PROJECT_STATUS.md・BookScene・MagicData・.vsの既存変更を保持。Scene・Prefab・hatake原本・共有設定は未変更。確認時点の保存済みScene SHA256は479FB93964D78D196200B4EF0C6ADBAFBA08691FA593CFC98BBB59082D4B0009。
- Git status/fetch/追跡先比較を実施し、現在ブランチMS-82/Feature/BookObstacleは追跡先とのコミット差分なし。禁止Git操作は未実施。
- 最終調整：表示メッシュは解除進捗が変わったときだけ再構築し、右指定範囲をページ内へ制限。Previewメニューに最初の通常見開きを開く処理とFill Four Slotsを追加。最終ランタイム／EditorコードはUnityの参照設定による別出力コンパイルも成功。これら最終調整後の物理操作・目視確認は未実施。

## Book管理再設計に向けた現状調査（2026-10-29）
- ユーザー依頼はまず現状確認。ゲームコード・Scene・Prefab・hatake原本は変更せず、静的調査のみ実施。今回のUnityコンパイル・Play Mode・実機確認は未実施。
- 現行BookSceneはBookGameBootstrap → BookGameController → YasudaBookViewController → hatake.BookFlipView / BookPageViewの構成。YasudaBookViewControllerは既にhatake.BookControllerの専用複製。BookSceneのm_modelViewは未設定、Flip View・表紙内側・Live Turning Pagesは有効。BookValidation.prefabにも専用Controllerがあり、Book.prefab / OldBook.prefabとhatakeのBookRenderTestは元Controllerを参照している。資産全体を一括置換する前提にはしない。
- 初期一覧はBookGameController.Initial Pagesと表示用BookDataで二重設定。表示側AwakeがBookDataを読み、管理側Initializeが固定ページ・左右参照・件数を照合する。追加・削除・入れ替え時は逆に管理側Applyが表示用一覧を組み、TryApplyInventoryの完了で論理一覧を確定する。初期化と更新でデータの流れが異なる。
- PageData / PageInstanceはゲーム用1見開き、BookPageDataは片側1枚。現在の対応は表示枚数3+2N、ゲーム見開きi→表示Spread i+1、左index 2+2i。左右や固定ページの計算は管理・表示の境界で扱うべき。
- YasudaBookViewControllerは約900行。撮影、RenderTexture切替、表紙、めくり、ライブ撮影、一覧編集、燃焼／復活、旧Noise除去、Rune画像取得が同居。AddPage / RemovePage / BurnLeaf / InsertLeaf / BurnSpread等、管理側PageInstance一覧を更新しない公開編集経路も残る。現行専用ControllerへのこれらAPIの外部C#呼出しは今回の検索では検出しなかったが、削除前にはUnityEvent・Prefab・実行時参照も確認が必要。
- 操作可否はBookGameController.Ready / IsInputBlocked、BookGameDragInputのGESTURE、BookInputController、RuneTraceController、BookObstacleController.Ready / BlocksActions、表示側IsBusyとFlipView.IsTurningへ分散。入力側もFlipView.BeginDrag等を直接呼ぶ。状態を単一enumへ押し込むより、操作ごとの可否判定の窓口と中断・完了通知を揃える案を推奨。
- Bootstrapは初期化に加えて通信購読、ページ要求キュー、ルーン更新、お邪魔生成・接続状態反映を担う。ネットワークClientはStartで一度取得する構成。起動順に関する実行時不具合は今回未検証。
- Rune画像は専用Controllerが生成ImageをSprite・位置・サイズで照合して取得する。BookPageViewは画像を再生成し、生成Imageをindexで返す公開契約がない。専用PageViewを作るなら画像参照を安定して取得できるようにする価値がある。
- 複製候補：撮影・表紙・めくりの連携部分、必要ならBookPageViewとBookFlipView。BookFlipViewはShader / Material / cgincと併せて依存確認が必要。BookData / BookSpreadDataはゲーム側を一覧の正にすれば不要化できる見込み。BookPageDataは既存asset参照維持のため当初再利用する案。BookModelView、元入力、デバッグ入力、旧Noise管理は現行Sceneの用途と必要性を確認して選別する。以上は提案であり新しい複製・移行は未実施。
- 推奨する次の設計：所持・現在ページを所有する管理、描画とめくりを受け持つ表示、操作可否と入力振分け、通信要求の受付を分離。初期化も編集も同じ管理一覧から表示を生成。既存PageInstance・RuneTraceInteraction・クールダウン・お邪魔状態は移行時に保持する。固定ページ、めくり取消、編集中断、上限入れ替え、切断時の入力制限を回帰確認対象とする。
- Git：通常権限は親HujiTV管理ディレクトリへのアクセスで失敗。承認付きstatus/fetch/追跡先比較は成功。MS-82/Feature/BookObstacleは追跡先とコミット・確定ファイル差分なし。既存の未コミット／未追跡のお邪魔実装、BookScene、管理資料、MagicData、.vs変更を保持。履歴操作なし。

## Book管理の再構成（2026-10-29、実装済み）
- ユーザーから再設計・実装の指示を受け、担当側の専用構成へ適用。詳細と設定手順はBOOK_MANAGEMENT_DESIGN.md。過去の「初期BookDataとInitial Pagesの両方を揃える」という記録は、今回以降の専用版には適用しない。
- BookInventoryを新設。所持見開き一覧、追加・削除・入れ替え候補と表示投影を分離。初期表示も編集も同じBuildVisualPagesで作り、専用表示側のBookData参照と初期照合処理を除去。固定ページとInitial Pagesのみで初期化できる。
- BookGameControllerは現在個体・Interaction・編集受付／確定・選択・操作可否を担当。表示完了通知でInteractionを再開し、撮影途中の再開を防止。初期化完了前の入力を禁止し、CanNavigate / CanRemoveObstaclesを共通化。
- 既存専用複製YasudaBookViewControllerを再構成。管理を迂回する独立ページ編集・見開きセット管理・旧Noise除去を除去。撮影・表紙・めくり・ライブ撮影は維持。ドラッグのBegin / Update / Endは表示側経由に統一。約900行から約560行へ縮小。
- BookPageRequestQueueを新設。Bootstrapに同居していたID解決・有界FIFO・保留処理を分離。Bootstrapの必須参照検証と、管理初期化成功後の入力接続を追加。既存の通信形式と起動時Client取得方式は維持。
- 現行BookSceneを保存・差し替えずVerify Book Management In Current Sceneを実行しBookManagement COMPLETE。初期3見開きの投影、上限8までの追加、現在個体保持、満杯選択と辞退、閲覧個体の入れ替え、古い個体の拒否、削除、編集中断・復帰、開閉を確認。新規検証コードはEditor配下。
- 既存Verify Book Obstacles In Current SceneもBookObstacleRuntime COMPLETE。4番枠制限／解除、途中描画取消、開始済みクールダウン保持、めくり予約、個体状態保持を確認。Verify Rune FeedbackもRuneFeedback COMPLETE。物理ドラッグ操作・Android・実PC間通信の実証とは区別する。
- Unityの参照設定を使い、Temp/BookRefactorValidationへ別出力のランタイム／Editorコンパイルも成功。最初の補助Python実行で既定CP932読込エラー、Editor用rsp追記で改行不足があり、UTF-8明示と改行修正後に通過。ゲームコードの最終コンパイルエラーなし。
- hatake原本・Scene・Prefab・共有設定・既存アセットは変更なし。保存済みBookScene SHA256は479FB93964D78D196200B4EF0C6ADBAFBA08691FA593CFC98BBB59082D4B0009で同一。既存のお邪魔実装等の未コミット変更を維持。Play Mode終了済み。Git履歴操作なし。diff --checkで出たScene末尾空白は今回未変更の既存差分。
- 継続上の前提：低レベルのBookFlipView / BookPageView / BookPageDataとShader等は原本参照で再利用。ルーン画像は既存の生成Image照合方式。旧Book.prefab / OldBook.prefab等の元Controller構成とBookDataアセットは保持。新専用PageViewや全表示部品の複製は行っていない。

## ルーン粒子・直接方向指定演出（2026-10-29、実装済み）
- ユーザー合意：なぞった線のみを粒子化し、少し上昇して中央下へ集合。色は印刷ルーン画像から取得。中心の弾と周囲を漂う粒を重ね、指を離してから弾を触る→少し追従するドラッグ→指を離した瞬間に発射。中央下の明るい領域を維持。集合0.9秒程度を初期値とし各数値をInspector調整可能。方向指定中だけ魔法風の画像矢印を表示。
- RuneSpellEffect / RuneParticleGraphic / RuneSpellSettings / RuneSpellPalette / IRuneCastPresentationを追加。Dissolving Rune、Spell Core、Orbiting Motes、Spell Trailの4 ParticleSystemをuGUIで合成。書いた線を長さ基準で均等サンプリングし、浮上と曲線収束、待機、追従、3方向への発射を実装。Screen Space Overlay表示で、本の紙質・曲面への合成ではない。
- 色は既存のRune Image Indexで指定されたSpriteからGPUで32×32読み戻し、白い紙・黒い線を除いた有彩色を抽出。元アセットのRead/Write設定・画像・MagicDataへ重複設定を追加しない。無彩色／画像なしにはFallback Colorを使用。
- RunePageViewへ専用表示接続を追加。BookGameBootstrap→BookGameDragInput.ConfigureSpellPresentationで既存Sceneへ自動接続。RuneTraceControllerは集合完了までTryBeginCastを拒否し、確定時に粒子発射→既存クールダウン／CastConfirmedへ進む。方向指定なしの魔法は即発動のまま。切断・4番枠による入力禁止・失敗・ページ終了で未発射表示を解除。フォーカス喪失では保持操作だけ取消。
- 調整場所：BookGameDragInputのSpell Particle Presentation → Spell Settings。Float / Gather Duration、Float Height、Trace Particle Count / Size、Core Size、Orbit関連、Drag Follow / Limit、Flight Duration、Trail数、Arrow Sprite / Length / Idle Alpha。既存Cast Guideの位置・半径・暗さ設定は維持。旧Arrow Widthは互換フィールドとして残るが、画像矢印の大きさは新Arrow Lengthで調整。
- 組み込みimage_genで透過の白金の魔法風矢印を生成。Resources/RuneSpell/MagicAimArrow.pngへコピーし、RuneSpellAssetImporterで当該新規PNGをSprite設定。既存メッシュ矢印をImageへ置換。素材パス・生成プロンプト・設定・構成・検証はRUNE_SPELL_PRESENTATION.md。
- Unityの参照設定を使う別出力ランタイム／Editorコンパイルが成功。最終版は既存Unityでコンパイルし、新規Verify Rune Spell In Current SceneがRuneSpell COMPLETE。非Readable画像の色取得、粒子化と線の消去、集合前ガード、Coreと周囲粒、次フレーム保持と48頂点、直接追従、3方向の1回発射、即時クールダウン、尾、フォーカス取消・入力禁止時消去・方向指定なしを確認。入力は合成ポインターイベント、描画は実Game画面を使用。
- Temp/RuneSpellValidationに結果と段階別の実画面PNGを保存。浮上・中央下の弾・方向指定中の画像矢印・発射を目視確認。初期版はCanvasRenderer不足で粒子が描画されず、RequireComponent追加後に表示成功。検証コードの曖昧なGetMethodもDeclaredOnly指定で修正し、最終検証を通過。
- 既存Verify Rune FeedbackはRuneFeedback COMPLETE、Verify Book Obstacles In Current SceneはBookObstacleRuntime COMPLETE。物理ドラッグの体感・Android実機・実PC間通信は今回未確認。最終Play Modeは終了済み。Unityは開始時からWindows対象であり、Codexによるプラットフォーム切替は行っていない。
- Scene・Prefab・hatake原本・共有設定は未変更。開始時からあったFireMagic / IceMagic、PageView_07 / 08、TestPage群、MagicType、Close / Open関連新規データ、number.png.meta等の既存ユーザー変更を保持。BookScene保存済みSHA256は479FB93964D78D196200B4EF0C6ADBAFBA08691FA593CFC98BBB59082D4B0009で同一。Git status/fetch/追跡先比較を実施し追跡先とのコミット差分なし。Git履歴操作なし。

## イベント魔法の受信設計調査（2026-11-01）
- ユーザー依頼により静的調査。MAGIC_TYPE.EVENTとEVENT_MAGIC_TYPE.NONE / OPEN / CLOSE、MagicData.EventMagicTypeは定義済みだが、弾のCreateHitDataはMagicTypeだけを転記し、HitDataにイベント種別の保持がない。
- 現行はBulletHitSenderController → HitReceiverController → UnityEvent<HitData>。IHitableは既存だが送信側は具象HitReceiverControllerを取得する。EnemyBaseとの共通継承は不要。
- 提案：既存の命中受付を利用し、イベント種別を命中データへ運び、対象側のIEventMagicReceiver.TryReceiveEventMagicで受理判定と固有アクションを担当。敵の継承構造を維持し、必要なら独立受信コンポーネントで構成する。未実装。
- 子Colliderからの受信先解決、同一命中の重複実行防止、NONE・非対応種別・既に遷移済みの扱いを実装時に確認する。既存SendExitがOnStayを呼ぶ点も発見したが未変更。
- ゲームコード・Scene・Prefabは変更なし。Unity実行・コンパイル・Play Mode確認は未実施。Git status/fetch/追跡先比較を実施し、作業開始時の未コミット変更なし、追跡先とのコミット差分・確定ファイル差分なし。管理資料のみ追記。
## イベント魔法受信インターフェース追加（2026-11-01）
- ユーザー承認によりScripts/Magic/IEventMagicReceiver.csと.metaのみ追加。TryReceiveEventMagic(EVENT_MAGIC_TYPE eventMagicType)のbool戻り値は、対応する魔法を受理してアクションを実行したかを表す。
- 既存HitData・命中経路・敵・オブジェクトへの実装や接続は変更していない。既存enumとの型名・公開メソッド命名を静的確認。Unityコンパイル・Play Mode検証は未実施。
## Server自動探索の段階追加（2026-11-02）
- ユーザー指示によりGit操作は一切実施しない。コード・Scene・GUID参照を静的調査後、担当フォルダのみ変更。Scene／Prefab／共有設定／他メンバーコードは未変更。
- 現行はClientのScene跨ぎ維持・再接続が実装済み。PageChangedとPlayer別BookInputState／MagicSystemという過去会話の構成とは異なる。魔法はCAST_MAGICのSkillId＋方向でイベント配送。Vector2は送受信済みだがServerの保存先は全Player共通。
- ServerDiscoveryProtocol／Client／Responderを追加。UDP7776で4秒探索し、BookConnectionUIが発見IPを補完。手入力編集中は保持。Manual IPと既存Connect操作は維持。Serverは7777待受成功後に応答開始。Client本体の接続・再試行処理は変更していない。
- Unity同版Roslynと既存Bee参照設定で別出力コンパイル成功。既存警告3件。Unity Play Mode・実UDP探索・別PC／Android／USBテザリングは未確認。詳細な調査結果・設計・確認手順はSERVER_DISCOVERY.md。
- 次段階：登録承認／拒否応答を導入して重複Slot拒否時の再試行を制御。その後に再接続状態同期・Player別データを検討。USB専用Transportは未追加。
## Server待機画面・開始通知・Scene跨ぎ維持（2026-11-02）
- ユーザー確定：1台でも開始可能。ゲーム中の新規接続・再接続もBookSceneへ進める。正式MainゲームSceneは直接編集せず、担当フォルダへコピーして使用する。
- BookServerLobbyを新規作成し、Main/Main_Game_SceneからBookServerGameを新GUIDで完全コピー。コピー元・元Prefab・共有設定は未変更。コピー元／先のSHA256は0863D87D4E24E353E765ECFCC536AEC9BCCFF07B19256CD4512FFA2EA721E7E7。Git操作はユーザー指示により一切していない。
- BookNetworkServerを永続化し、後続Sceneの既存Server参照は通信本体への転送窓口として維持。BookServerGameFlowが1台以上の登録とSceneロード完了を確認して開始する。BookServerLobbyUIはPlayer1／2登録状態と開始ボタンを実行時生成。
- REGISTRATION_ACCEPTED=7、REGISTRATION_REJECTED=8、GAME_STARTED=9を追加（旧0〜6維持）。Clientは登録承認後にCONNECTED、拒否時は自動再試行停止。接続画面は開始通知まで待機し、通知受信後BookSceneへ遷移。開始後の登録にも開始通知を送る。ゲーム前のCAST_MAGICはServer側で抑止。
- Runtime／Editorの別出力コンパイル成功、既存Runtime警告3件。Unityバッチは検証コード開始前に終了コード1で停止し原因未特定。Play Mode・UI目視・Android実機は未確認。ServerLobbyValidationの専用統合検証と既存NetworkRecoveryValidationの登録応答対応を追加。
- 起動方法・PC／タブレット別Build Profile設定・確認手順・検証の未確認範囲はSERVER_LOBBY.md。共有Build Settingsは未変更。PC側ではBookServerLobbyとBookServerGameをScene Listへ追加してビルドする。
- ゲーム終了／ロビー復帰／セッションリセットは未実装。正式Sceneへの統合と実機確認が残る。

## AndroidシェーダーのDevelop履歴比較（2026-11-02）
- ユーザー依頼は調査のみ。ゲームコード・Scene・Prefab・共有設定・元ShaderCacheは変更していない。Git fetch・履歴確認のみ実施、履歴変更操作なし。作業終了前のstatusは既存ブランチMS-88/Feature/USBTransmission、未コミット変更なし（本記録追記前）。
- Androidは9/3初期設定からVulkan＋OpenGLES3、Auto OFF。最近Vulkan必須へ変わった履歴はない。現行4f95829で11/2にGLES3のみへ変更。fetch後origin/Develop 95c241fは従来設定。Git記録のUnity6000.3.23f1／URP17.3.0も初期から同一。
- 外部ShaderProbeへGit原本を取り出し、同一Unity・Android・Tier2・キーワードなしで比較。10/27 Developマージd730e2e（PR#62、変更本体fda5d2f）の第1親はVulkan成功・生成GLES構文検証成功、マージ後は2905行u_xlat10_1未宣言エラーを再現。11/2 f360183のsampler2D_float変更後は両方成功。GLESはUnityのSuccessだけでは不正GLSLを検出できず、抽出GLSLをNDK glslcで別途検証。Fragment指定0バイトのSuccessは証拠に含めない。
- コンパイル不具合の導入境界は10/27マージへ絞れた。float/intの演算不一致ではなく精度を扱うGLSL変換不整合。変更内の単一行の特定、現在の重さとの因果、旧APKの実行APIは未確認。現行コードのVulkan/GLES実機比較は未実施・設定変更もなし。
- 詳細・生データは外部成果物ルート C:/Users/ths30546/.codex/visualizations/2026/11/02/01a19b7c-e5ee-7a51-9572-bcb6ef59b35a/vulkan-merge-investigation.md およびShaderProbe/RegressionResultsに保存。
- 11/3追加確認：現在の本シェーダーにskip_optimizations、Vulkan専用条件、exclude/only_renderers等の指定は見つからない。現在保存済みソースについて「Vulkan時の最適化無効化が重さの原因」とする証拠はない。端末のAPKと保存済みソースの一致は未確認。sampler2D_floatは精度指定であり、紙質・にじみ・Bloom等の効果を追加する修正ではないが、精度変更の実機性能影響は未測定。コード上の描画負荷と異常な実機フレーム時間の主原因は区別し、Android/API/ドライバー特有の影響も未確定として扱う。今回も実装・設定変更なし。

## 元コード無変更の実機GPU比較（2026-11-03）
- 外部EGL/GLES計測プログラムをNDKで作成しMi A3の/data/local/tmpへ配置。元アプリは一時HOMEへ退避、終了後既存Activityを前面に復帰。ゲームコード・Scene・Material・共有設定・元ShaderCache・APKは変更なし。元アプリはユーザーによる今日00:28更新のもの。
- 現行アプリ単独の本画面は最新60間隔平均408.885ms（2.446FPS）。UnityMain/Gfxは約1.5〜2.5%、CPU余裕あり。前回11/2測定とはAPK・条件が異なり、短縮理由は未確定。
- 生成GLSLをUnity外で同条件比較（1600×1000 RGBA16F、2×2合成テクスチャ、通常紙2面、7回中央値、glFinish完了待ち込み）。10/27前336.7ms、現行341.8ms、局所halfのみ340.6msで同程度。現行のにじみOFF291.8ms、凹凸OFF297.7ms、紙の主要効果OFF256.2ms。800×500では88.8ms、単純表示3.8ms。
- 基準でもFxMode=0のところ、外部GLSLでconst 0へ変えると165.9ms、さらにめくり等の静止条件もconst化すると129.6ms。未使用機能を含む大きなシェーダーと端末GL最適化の相互作用を示唆。内部のレジスター割当等は未測定。Vulkanで同じ計測はしておらず、OpenGLESだけの問題／旧APKが軽かった理由は未確定。
- 合成単体に大きな負荷を再現できたが、Unity外の合成入力・時計計測でありゲーム全体のパス時間と同一視しない。実装提案はAPI比較、効果別バリアントの隔離検証、合成解像度調整。未実装。詳細と測定条件は外部成果物android-gpu-isolation-results.md、gpu-probe/summary.jsonに保存。

## 燃焼・復活描画の一時除外スイッチ（2026-11-03）
- ユーザー承認でhatake/book/shader/BookFlipEffects.cgincのみ実装変更。BOOK_DISABLE_PAGE_EFFECTSを1とし、_FxModeをコンパイル時定数0に置換。全プラットフォームで燃焼・復活の見た目を一時的に除外する。ゲーム側のイベント・待機時間・ページ切替処理は維持。
- 戻し方：同ファイルの #define BOOK_DISABLE_PAGE_EFFECTS 1 を0へ変更し、再インポート／再ビルド。演出コードは削除していない。Scene・Material・共有設定は変更なし。開始時からのBookServerGame.unityと.utmp/configure_fingerprint.binの変更は保持。
- 外部ShaderProbeのDisableEffectsProbeでAndroid Vulkanコンパイル成功、生成OpenGLES GLSLのNDK glslc構文検証成功・未宣言変数なし。生成GLSLからuniform _FxModeが除去されたことも確認。既存の未初期化警告は残る。APKの再ビルド・インストール・ゲーム全体の実機性能比較は今回未実施。

## 旧モデルFPSと次の軽量化調査（2026-11-03）
- ユーザー報告：除外版で少し改善したがモデル方式より重い。旧APKは残っていないと思うとの回答。Desktop/MS_ANDOROID_TEST/Test.apkは11/3 00:46更新、他に見つかったゲームAPKも現行Gradle出力。旧FPSの実測値は取得できておらず、当時の構成を別プロジェクトへ復元して再計測が必要。復元・旧版ビルドは今回未実施。
- 10/20方式変更直前のBookModelViewは3Dモデル＋めくりアニメーション、BookModelAtlasは領域ごとのテクスチャ参照が中心。現行の手続き的な本合成とは異なる。旧方式でもモデル撮影カメラはあり、無負荷ではない。
- 現行の実際のHLSL除外スイッチから生成したGLSLを外部実機ベンチで追加比較：1600×1000で中央値164.379ms、800×500で36.509ms（同じ紙効果）。ゲーム全体のFPSではない。800×500かつ紙主要効果OFFは35〜76msと変動し、追加効果は未確定。
- 次の提案は合成解像度の調整を最優先、次いで通常／めくり／演出のバリアント分離、Bloomのみ停止の寄与測定。解像度縮小はにじみ・文字の鮮明さと比較する。今回コード・Scene・設定は追加変更なし。現在の元アプリは測定時に終了しており、新しいAPKの実FPSは未取得。

## なぞり線の表示復旧（2026-11-05）
- ユーザー報告：他担当のシェーダー軽量化で重さが改善。今回の許可範囲は描いた線の表示復旧。位置調整とフチの機能は、表示を確認した後に進める。最新はMS-119/Feature/RoomGhost / b20af58、9d7afc3由来の分割パス・紙質LUT・めくりキャッシュ等を維持。
- 現行BookSceneのRuneArea / PlayerRuneGraphic / 撮影ページはLayer8（BookModel）、撮影CameraのCulling Maskは256で対象に含まれる。レイヤー変更は不要。入力先はBookGameBootstrapのm_runeTraceView。Live Turn用の複製にもRunePageViewがあるため、検証でFindFirstObjectByTypeだけを使うと入力先と異なる複製を取得する場合がある。
- 原因を外部コピーの実BookSceneで再現。線メッシュ82頂点、撮影RTに約20,700画素の緑線が入るが、最終出力の線0画素・RenderCount増加0。BookFlipViewの静止時キャッシュはRTの同一性とcontentVersion等で判断し、RuneLineGraphicの変更がMarkDirtyへ接続されていなかった。
- 担当側のBookRuneCaptureRefreshを追加し、BookGameBootstrap.Startで入力先RunePageViewと専用BookViewへ接続。線Graphicの頂点／Material変更を保留し、現在の撮影RTへのカメラ描画終了後にMarkDirtyを1回通知する。URPはendCameraRendering、Built-inはCamera.onPostRenderに対応。無効化時はコールバックを解除。毎フレーム無条件に本を再描画する方式へ戻していない。
- 外部コピーのUnity6000.3.23f1 / Windows D3D11 / Play Modeで修正前後を比較。PC設定・モバイル設定とも、修正後は1回の変更通知で最終画像に線を確認（4,515 / 4,846画素）。消去も確認。更新停止後30フレームの追加再描画0回。保存画像を目視確認。元のShader・Scene・Prefab・レイヤー設定は未変更。検証側はカメラを明示描画し、実際の入力先Viewへ線を渡す再現テストであり、物理的なマウス／タッチ入力やAndroid実機の確認とは区別する。
- 外部検証成果物：C:/Users/ths30546/.codex/visualizations/2026/11/02/01a19b7c-e5ee-7a51-9572-bcb6ef59b35a/trace-before-results.json、trace-after-results.json、trace-after-output-mobile.png、trace-before.log / trace-after.log。最初の補助検証のGetMesh呼び出しと対象View取得を修正後、上記の比較を実施した。
- 開始時からのMobile_Renderer.asset、UniversalRenderPipelineGlobalSettings.asset、number.png.meta、.utmp配下の変更は保持。今回の変更は担当側Bootstrap、新規更新通知スクリプトと.meta、本記録のみ。次はユーザーによるBookSceneでの実操作確認。その後に位置調整・フチの仕様／実装へ進む。
- ユーザー実操作で線の表示を確認。その後のOnPostRender引数エラーを修正。Unityの引数なしメッセージOnPostRenderと、Camera.onPostRenderイベント用のCamera引数付きハンドラーが同名だったため、後者をHandleCameraRenderedへ改名し、購読・解除・URP側からの呼び出しも更新。Camera引数と再描画通知の動作は維持。参照の静的確認を実施し、この改名後のUnity再生確認は未実施。位置・フチは未変更。

## お邪魔を汚れ1種類へ絞る現状調査・設計案（2026-11-11）
- ユーザー依頼により現行コードを確認。4枠管理、Rub／Scratch派生、方式enum、種類辞書、Rub／Inkアセットが残る。Rubは初期8段階で全体が薄くなる。BookSceneはResourcesの2種をロードする設定。ServerにSpace→PLAYER1／ID1の確認用送信が存在する。
- BOOK_INTERACTION_DESIGN.md末尾に単一汚れへの簡素化案を追記。方式基底・派生・種類検索・除去マスクをなくし、各枠が清掃進捗を直接保持する案。4枠、操作制限、入力所有権、通信の重複防止と予約は維持する前提。
- 通信byteの種類IDを枠数へ黙って読み替えず、既存固定ID1による互換維持を先行する案。擦り方向・滑らかな薄化・複数枠付与の継続は未確定。
- 今回は資料のみ更新。既存の魔法発動方式・方向入力等の未コミット変更を保持し、ゲームコード・Scene・Prefab・アセットを変更していない。Unity実行・コンパイル・実機確認は未実施。
- Git status/fetch/追跡先コミット比較を実施。MS-133/Fix/BookShotAnimationは追跡先との差分なし。禁止Git操作なし。

## インク汚れ1種類・連続距離解除の実装（2026-11-11）
- ユーザー確定の4枠・複数枠付与を維持。左右往復回数／スクラッチの汎用方式を廃止し、各枠のObstacleInstanceで方向を問わない距離と進捗を直接保持する方式へ変更。
- 縦横で同じ画面移動距離が同じ進捗になるよう、表示の短辺で両軸を正規化。手ぶれ・押し直しの座標差・キャンセル後の移動は加算しない。全体alphaを連続的に減らし、表示は4頂点へ簡素化。
- 単一のObstacleData設定へ統一。種類ID／方式enum／辞書／基底派生／64×64除去マスクを撤去。旧RubアセットGUIDを維持して使用し、Inkアセットは旧GUID保護のため残すが種類として読み込まない。
- 新SendDirt(playerSlot,slotCount)とAPPLY_DIRT=10を追加。旧メッセージ6を無断で読み替えず、ID1／2のみ1枠／2枠の同じ汚れへ互換変換する。旧SendObstacleは互換窓口。ServerのSpace確認送信も新APIを使用。敵側の接続追加は未実施。
- imagegenスキル・built-in image_genで黒いインク飛沫を生成しResources/BookObstacles/InkSplat.pngへ保存・設定済み。alphaを保持し、Read/Write不要。プロンプト・設定・手順はBOOK_OBSTACLE_IMPLEMENTATION.mdへ記録。
- 別出力Runtime／Editorコンパイル成功（既存警告3件）。同じプロジェクトのUnityが起動していないことを確認後、Unity6000.3.23f1バッチ検証でBookObstacle COMPLETE／BookObstacleRuntime COMPLETE。透過画像の透明角と不透明中心、方向不変の距離、連続alpha、枠の個別解除、上書き、4番枠の制限／復帰、予約受信を検証。
- Play Modeでは合成ポインターの縦ドラッグで進捗増加し、4番枠だけを擦り切って他枠を残したまま通常入力が復帰することを確認。初回のメッシュ検証は反射の同名メソッドが曖昧で失敗し、DeclaredOnly指定で修正後に全検証を通過。
- バッチScreenCaptureでは画面PNGを取得できず、本全体での最終目視は未確認。元PNGの見た目・透過とUnityへの接続は確認済み。Android物理タッチ・実PC間通信は未実施。
- 元Scene／Prefab／hatake原本／共有設定を編集していない。保存済みBookSceneのSHA256は作業前後795B63625E14E7A34891FEC0E93419AAB31AFDDDEBE58CD563472894560A190Cで同一。開始時の魔法発動方式・ルーン演出等のユーザー変更を保持。バッチは終了済み。
- 開始時のGit status／fetch／追跡先比較は成功。終了時は通常権限の親Gitアクセスが失敗したため承認付きでstatus／diffを確認。禁止Git操作なし。

## お邪魔デバッグ画面（2026-11-11）
- Tools > YasudaHaruto > Obstacle Debug Windowを追加。Play Modeで1〜4枠を選んで現在の本へ汚れを直接追加できる。表紙・固定ページなら最初の通常見開きを開いて適用する既存Preview処理を共用。
- 各枠の清掃進捗と4番枠による操作制限を表示。初期化中・めくり中・編集中・一時停止中は追加ボタンを無効化。通信接続は不要。
- 既存Preview ObstacleにはThree Stainsを追加。単一汚れの既存付与処理を利用し、通信イベントIDには触れない。
- Unity同梱Roslyn・既存Bee参照でEditorソースの別出力コンパイル成功。初回は前回のTemp応答ファイルが消えていたため、現行Bee応答ファイルから再構成して確認した。今回のウィンドウ目視・Play Modeボタン操作は未実施。Scene・Prefab・ゲーム側処理は未変更。

## 通常見開きでデバッグ追加できない問題の修正（2026-11-11）
- 原因：デバッグ画面とPreviewがbootstrap.GetComponent<BookGameController>()を使い、同じGameObjectにあると誤って仮定していた。現行BookSceneのBootstrapは別GameObjectの管理コンポーネントをm_gameControllerで参照しているためnullになり、ボタン無効／無言returnになっていた。
- BootstrapのGameController／ObstacleController参照を公開し、画面とPreviewが実際の初期化先を使うよう修正。追加不可時の説明も参照未設定・初期化・一時停止等へ分けた。
- 現行BookSceneの既存UnityでVerify Book Obstacles In Current Sceneを実行。別GameObject間の参照一致、実際のPreview(2)による通常見開きへの2枠追加を新規確認し、BookObstacleRuntime COMPLETE。既存の通信解析・4番枠制限・個別擦り解除も通過。
- Runtime／Editor別出力コンパイル成功（既存警告3件）。Sceneの保存・差し替えなし。検証後のPlay Mode終了を画面で確認。既存変更を保持。

## 汚れの配置拡大とTools整理（2026-11-11）
- ユーザーがお邪魔デバッグの実操作成功を確認。その後の指定により、1枠目を右ページ領域の右上、2枠目を中央左、3枠目を右下へ固定配置。横帯／付与順による位置ずらしを廃止し、各矩形を拡大。2列間に隙間を置き、拡大しても解除の当たり判定が重ならない構成。4番枠も左ページ内で少し拡大。画像の縦横比を維持。
- 担当側ToolsのVerify系10件をメニューから削除。Obstacle Debug Windowと重複するPreview Obstacleの4件も削除。残る担当メニューはObstacle Debug Window、Preview Page Drop and Acquisition、Tools/Rune Editor。
- 内部検証メソッドは再検証用に保持し、MenuItem登録のみ撤去。ゲームの操作画面・Scene・Prefab・他メンバーのメニューには変更なし。
- Runtime／Editor別出力コンパイル成功（既存警告3件）。残存MenuItemを静的確認。今回の配置のPlay Mode目視とメニューのUI確認は未実施。
- 開始時のGit status／fetch／追跡先比較を実施。追跡先とのコミット差分なし。既存ユーザー変更を保持し、禁止Git操作なし。

## 汚れの外へ出た後の擦り再開（2026-11-11）
- ユーザー報告：左クリック保持中に汚れの外へ出ると、戻っても消せない。原因はMovePointerの範囲外判定でCancelPointerを呼び、操作対象まで破棄していたこと。
- 範囲外では入力所有権と元の汚れを保持し、距離計測のみ停止する。再入場ではその位置へ起点を置き直してから擦りを再開。外側の経路や再入場時の座標差は清掃に加算しない。指離し・上書き・フォーカス喪失等の取消は従来どおり。
- Runtime／Editor別出力コンパイル成功（既存警告3件）。既存Unityで非表示の回帰検証を実行し、外側移動で進捗不変・再入場時のジャンプ加算なし・押し直さず清掃再開・4番枠解除後の復帰を合成ポインターで確認。BookObstacleRuntime COMPLETE。Verifyメニューは再追加していない。
- Scene・Prefab・他担当コードは未変更。既存変更を保持。実マウス／Androidタッチでの体感確認は未実施。利用ガイドの範囲外操作説明も更新。

## 汚れをページRenderTextureへ移行（2026-11-11）
- ユーザー報告：1〜3枠の汚れがめくり開始で消える。Screen Space OverlayをReady=falseで隠す旧方式が原因。
- 汚れGraphicを本の撮影用BookPageViewの子へ移し、紙面と同じRenderTextureへ描画する方式に変更。Live Turn撮影の複製にも元のPageInstanceを割り当て、元ページ・移動先・めくり取消・閉じた撮影で状態を取り違えないよう専用Viewへ撮影直前フックを追加。
- ページ追加中は候補一覧に基づく状態を撮影し、論理一覧の確定後は候補参照を解除。元のLive Turnは既存一覧から解決する。
- 汚れの配置・縦横比・薄化・4番枠制限を維持。左右Cropに対応したGraphic→画面投影で入力矩形を取得する。状態はPageInstanceに保持し、表示用ページの使い回しで他の見開きへ混入しない。
- Graphic.Bindが実際の変更を返し、変更のあったCameraの撮影完了後だけFlipView.MarkDirtyを通知する。常時の無条件再描画は追加していない。紙面Graphicは1枠4頂点を維持。
- Runtime／Editor別出力コンパイル成功（既存警告3件）。既存Unityで非表示の回帰検証を実行しBookObstacleRuntime COMPLETE。通常撮影とめくり用撮影の両方でRTのインク中心の黒い画素を読み戻し、元の3汚れ維持／移動先の汚れなし、帰還後の4枠操作、擦りによる薄化、再入場・解除を確認。Verifyメニューは復活させていない。
- Scene・Prefab・hatake原本・共有設定は未変更。保存済みBookScene SHA256は795B63625E14E7A34891FEC0E93419AAB31AFDDDEBE58CD563472894560A190Cで同一。既存変更を保持。Android実機・物理ドラッグの体感は未確認。
- Git status／fetch／追跡先比較と差分整形確認を実施。禁止Git操作なし。開始時に保持されていたメニュー削除・魔法演出等の変更を維持。

## なぞり中の描画更新の調査・分離案（2026-11-11）
- ユーザー依頼はまず現状と実装案の検討。コード・Scene・Prefab・設定を変更せず静的調査。Android実測・新規計測コードの追加はしていない。
- AddPoint→RunePageView.UpdateCurrentStroke→RuneLineGraphic.SetStrokes→Dirty購読→撮影Camera完了→BookRuneCaptureRefresh.MarkDirty→BookFlipView.NeedsRedraw／本合成という経路を確認。0.005未満の点は無視し、撮影ごとに通知を集約。通知だけ止めると11/5の線が表示されない問題へ戻る。
- 保存済み撮影RTは1600×900。Cameraは撮影後も有効。本合成は変更時更新、Idle Refresh=0だが連続する線の変更で更新要求が継続する。GPU・Camera・CPU／GCの寄与は未測定。点列コピー／一時RuneStrokeDataの生成も候補。
- 推奨案は動的な手描き線だけ画面側の独立Canvasへ分離。元の座標基準・判定を残し、お手本と汚れは本RTに維持。線には紙質・にじみ等が自動適用されなくなる。完成／発射演出は既に別Canvasであり接続可能。
- 線専用RTと最後の透明合成、更新頻度制限の代案も比較。まず線由来の本合成を外し、残るCamera負荷と実機CPU/GPUを比較してから必要時撮影へ進む案。クールダウンのMaterial変化は頂点Dirtyと別なのでCamera停止だけを先行させない。
- 詳細、トレードオフ、めくり開始時の線の扱い、検証基準はRUNE_TRACE_RENDER_REVIEW.md。今回は資料のみ追加／追記。Git status/fetch/追跡先比較が成功し、作業開始時の未コミット変更なし。禁止Git操作なし。


## 手描き線を独立Canvasへ分離（2026-11-11）
- ユーザー承認により、BookGameBootstrapがRunePageViewへ画面側の手描きCanvasを設定。元のPlayerGraphicは空のまま座標・線幅の基準として保持し、入力座標・判定・お手本・汚れの本RT表示を維持する。Scene・Prefab・hatake原本は変更していない。
- なぞりの点列・逸脱色を独立Graphicだけへ送る。本が利用不可／めくり中／フォーカス喪失中は非表示。失敗・完成・取消・ページ退出の既存Clearとコンポーネント無効化で手描き線を消去し、完成時は既存の魔法演出へ引き継ぐ。線には本の紙質・陰影・Bloomを適用しない。
- Runtime／Editor別出力コンパイル成功（既存警告3件）。既存Unityの現在のBookSceneで非表示のRuneSpellValidationを実行し、元GraphicへのDirty通知なし、元メッシュが空／独立メッシュあり、描画フレームをまたいでもBookFlipView.RenderCount増加なし、非表示・失敗・取消・完成時の消去を確認。画面キャプチャで左紙面上の独立線を確認。
- 既存の完成／移動／3方向発射／入力制限／失敗／上方向のみ／即時発動も通過しRuneSpell COMPLETE。検証末尾に残っていた古いm_upOnlyArrows参照を現行m_arrowsへ修正。Toolsメニューは追加していない。
- Android実機の速度・GPU負荷比較は未実施。撮影Camera自体の継続描画や既存の点列コピーは今回の対象外であり残る。線由来の本再合成を分離した結果として評価する。
- BookScene保存済みSHA256は795B63625E14E7A34891FEC0E93419AAB31AFDDDEBE58CD563472894560A190Cで不変。Play Mode終了を確認。Git status/fetch/追跡先比較を実施しコミット差分なし。調査資料と既存追記を保持し、禁止Git操作なし。

## ルーンの点配置編集・現状調査（2026-11-11）
- ユーザー要望：手ぶれのない判定用ルーンを、チェックポイントを置いて結ぶ操作で作成したい。今回は現状の静的調査と追加方針の整理。ゲームコード・エディターコード・既存ルーン資産は変更していない。
- RuneEditorWindowはDraw／Select・Delete、下絵表示、画像抽出、画順変更・反転・分割・結合、Bake／Testを備えるが、クリックによる折れ線作成や頂点移動・追加・削除は未実装。
- AuthoringDataは正規化座標のRuneStrokeData点列、BakeはRunePathUtility.Resampleで判定用TraceDataへ変換。判定は始終点・線分への距離・進行順を使用するため、点配置は制作操作として追加でき、チェックポイント通過判定を新設する必要はない。
- 推奨：既存窓へPointsツールを追加し、クリック順に直線接続・明示的に一筆確定、頂点移動／削除／線分への挿入、任意グリッド吸着、Undo／Redoを用意する。既存の下絵とBake／Testを共用し、曲線は当初対象外。編集でBakeを無効化する既存方式を維持。現行Resampleは角の頂点を必ず残す方式ではないため、鋭角のBake差を実装時に確認する。
- Git状態はMS-137/Feature/MagicSystem、開始時未コミット変更なし。fetch・追跡先比較成功、コミット差分／ファイル差分なし。Play Mode・UI操作は実施していない。

## ルーンエディターの点配置編集（2026-11-11）
- ユーザー承認により、Tools/Rune EditorのCanvas EditingへPointsツールを実装。クリック順の直線接続、New Stroke／Finish Stroke（Enter）／Cancel Stroke（Escape）、下書き末尾のBackspace削除に対応。空白クリックでも新しい一筆を開始する。
- 確定済み頂点をドラッグ移動、Shift+クリックで線分上へ頂点を挿入、Deleteで選択頂点を削除。2点未満になる場合は一筆を除去。任意のSnap to Grid（2〜100分割）とグリッド表示を用意。挿入は元の線上を維持し、移動時に吸着する。
- 既存の下絵、Draw／Select、画順・反転・分割・結合、Bake／Test、Undo／Redoを共用。点ドラッグのUndoを一操作へ集約。編集時は以前のBakeを無効化し、Bakeボタンは2点以上の点配置下書きを確定してから生成する。切替・フォーカス喪失時の下書き取消も既存経路へ接続。
- RuneStrokeDataに既定falseのPreserveCornersメタ情報を追加。点配置で作成・頂点編集した線だけ、Bake時に元の角を保持し各直線をサンプル間隔以下へ細分化。分割・結合でもメタ情報を維持。既存の手描き・画像抽出データは旧Bakeの形状・点数を維持し、既存資産の再保存や自動Bakeは行わない。
- Runtime／EditorをUnity同梱Roslynと現行Bee参照で別出力コンパイル成功（既存警告3件）。起動済みUnityの非表示回帰検証でRune Editing COMPLETE。自由描画・選択削除の既存検証に加え、点配置・重複抑制・吸着・挿入時の形状維持・移動削除・Undo／Redo・取消・角保持Bake・旧Bake互換・分割結合の属性維持・既存リアルタイム判定での成功を確認。
- エディターのメニューとウィンドウの起動をUI確認。オブジェクト選択ポップアップ経由のUI自動選択が反映されず、実マウスによる点配置一連の操作は未確認。機能確認は一時RuneData／一時ウィンドウを用いたUnity内のメソッド検証。Verifyメニューは追加していない。
- Scene／Prefab／既存ルーン資産／他担当コードは未変更。保存済みBookScene SHA256は795B63625E14E7A34891FEC0E93419AAB31AFDDDEBE58CD563472894560A190Cで不変。Unityに未保存マークはあるが保存・破棄はしていない。開始時の調査追記を保持。Git status/fetch/追跡先比較を実施しコミット差分なし。禁止Git操作なし。

## なぞり判定の厳しさの再調査（2026-11-11）
- ユーザー報告：経路の近くを通っても途中で通過不足として失敗しやすい。今回は調査のみ。既存コード・FireRune.assetのユーザー編集は変更していない。
- 本番とEditor TestはRuneTraceRealtimeEvaluatorを使用し、編集点を個別チェックする方式ではなく、経路上の現在距離を順次投影する。両者の入力サンプル間隔は0.005。RuneTraceEvaluatorのCoverage／Accuracy集計は本番途中の失敗判定ではない。
- 投影探索は現在進捗から前方0.01、後方max(DistanceTolerance,0.02)の経路範囲に限定。この範囲内での距離がToleranceを超えた瞬間に失敗するため、経路全体からは近くても内部進捗との不一致で失敗し得る。
- 完了条件は終点との距離だけでなく残経路長<=min(0.01,EndTolerance)を要求。FireRuneのEndTolerance=0.1を上げても残経路長の条件は0.01のまま。開始時もStartTolerance内なら現在進捗0で開始するため、線上の先から開始しても最初の移動で失敗し得る。
- 現行FireRuneの点列と距離設定0.15を読み、投影ロジックをPythonで再現。角の前後0.04〜0.12を結ぶ短縮入力について、経路全体からの最大距離が約0.018〜0.058であっても、限定探索距離が約0.152〜0.154に達して失敗する例を再現。これは計算モデルの確認でありUnity／実マウスでの報告操作再現ではない。
- 改善案：距離許容と進捗の整合性判定を分離し、角付近の許容ショートカット・入力移動距離に対応した前方探索を設計する。経路全体へ単純に最近点投影すると交差や隣接線への飛び移りを許すため採用しない。終点許容と残進捗条件も揃える。未実装。
- Git status/fetch/追跡先比較実施。既存の点配置実装とFireRune.assetのユーザー変更を保持。禁止Git操作なし。

## なぞりの許容幅と順序追跡の修正（2026-11-11）
- ユーザー承認によりRuneTraceRealtimeEvaluatorを修正。固定の前方0.01探索で進捗が遅れる方式を廃止し、入力線分の許容幅内に入った連続した経路の先端（Coverage）を別に管理する。現在の入力位置はその到達可能な経路へ投影する。未通過の経路を挟んだ交差・並行線への飛び移りでCoverageは進まない。
- 開始時はStartTolerance内の連続した経路の先頭を通過済みとして初期化し、実際の近傍へ現在進捗を合わせる。終点は終点距離と残経路長の両方にEndToleranceを適用し、旧固定0.01の完了条件を解消。許容幅超過による即失敗、小さな後戻り、画順、失敗後の指離し待ち、発動待ちの既存構成は維持。
- 経路累積距離は開始時に配列化し、Coverage先端は元経路の線分を直接辿る。境界は二乗距離と固定16回の二分探索で求め、入力点ごとのリスト生成や参照経路の再サンプリングは追加していない。実機負荷の計測は未実施。
- Runtime／Editor別出力コンパイル成功（既存警告3件）。起動済みUnityで非表示のRuneTraceToleranceValidationを実行しRune Trace Tolerance COMPLETE。現在のFireRuneの正確な経路と、角前後0.04／0.08／0.12の短縮入力がすべて完了。交差の飛ばし／長いヘアピンの近接終点ショートカットは不成立、全経路を辿る入力は成立。小さな後戻り、実際の幅超過、終点許容、開始位置補正、重複頂点、静止入力とResetも確認。
- 既存RuneFeedbackValidationも全通過（RuneFeedback COMPLETE）。入力Controllerの即時失敗、指離し、複数筆、完成演出、発動待ち、クールダウン等を回帰確認。検証はUnity内の合成入力・メソッド呼出しであり、物理マウス／Android実機の体感確認・新規Play Mode実行ではない。Verifyメニューは追加していない。
- 点配置編集の既存変更とFireRune.assetのユーザー編集を保持。今回のゲームコード変更は判定クラスのみ。ルーン設定／Scene／Prefab／他担当コードを変更していない。保存済みBookScene SHA256は795B63625E14E7A34891FEC0E93419AAB31AFDDDEBE58CD563472894560A190C。Unityの既存未保存Sceneは保存・破棄していない。Git status/fetch/追跡先比較・diff --checkを実施。禁止Git操作なし。

## 非着弾型魔法の基底クラス検討（2026-11-11）
- AGENTS.mdと現行コードを静的調査。AimTypeは方向入力、CastTypeは発動方式として独立済み。本側INSTANT演出はあるが、PC側PlayerControllerは受信した全魔法をTargetSelector→FireBulletへ渡す。NONEは対象選択でnullとなり、非着弾効果へ到達する経路は未実装。
- 提案：InstantMagicBase等にabstract Executeのみを設けて始める。MagicDataと実行コンポーネントの対応を管理し、PC側でCastTypeを見て対象選択より前に振り分ける。方向なし判定を発動方式の代用にしない。照明・壁の持続／終了／生成位置などは派生側で管理し、必要が実証された共通項だけ後から追加する。
- 発動者や設置基準が必要ならExecuteへ小さな実行情報を渡す。既存ICastMagicCommandは通信要求、IEventMagicReceiverは着弾対象の受付であり、実効果の基底とは責務が異なる。
- 今回は調査・提案のみ。ゲームコード・Scene・Prefabは未変更、Unity実行なし。既存ルーン編集・判定・FireRuneの変更を保持。Git status/fetch/追跡先比較成功、コミット差分／確定ファイル差分なし。

## 非着弾型魔法のPrefab参照・実行経路（2026-11-11）
- ユーザーが引数なしExecuteとMagicDataのPrefab参照方式による実装を承認。InstantMagicBase : MonoBehaviourを追加し、public abstract void Execute()のみ定義。生成インスタンスの終了・破棄は派生側の責務として記載。
- MagicDataにm_instantMagicPrefab／InstantMagicPrefabを追加。既存CastType・AimType・ID・アセット設定は維持。具体的な魔法・Prefabの作成や割り当ては未実施。
- 承認された発動経路の接続としてHamada/Player/PlayerController.FireBulletの対象選択前にINSTANT分岐を追加。PrefabをInstantiateしてExecuteを一度呼び、対象選択・弾生成へ進まず終了する。未登録IDによるnullデータは無処理、Prefab未設定は警告して終了。既存の通信受信・矢印キーテストの両経路で同じ分岐を使用する。
- Unity同梱Roslynと最新Bee（1300b0aE）のRuntime参照で別出力コンパイル成功、既存警告3件。最初に選んだ古い1900b0aEの応答ファイルでは移動済みSwarmソース不在で失敗したため最新へ切替。Unity Play Mode・実効果・通信の動作確認は未実施。
- 既存ルーン関連変更とFireRuneユーザー編集を保持。Scene・Prefab・共有設定は未変更。Git status/fetch/追跡先ファイル差分確認を実施し、追跡先との確定ファイル差分なし。禁止Git操作なし。

## 担当範囲外の変更を撤回（2026-11-11）
- 前項の「承認された発動経路の接続」という記載は誤り。基底・Prefab参照方式の実装承認を、他担当コードの変更承認と解釈してしまった。AGENTS.mdの事前相談を行っていない。
- ユーザー指示により、PlayerController.csに今回追加したnull確認とINSTANT分岐の18行を除去し、変更前へ復旧。InstantMagicBaseとMagicDataのPrefab参照は担当範囲内の実装として維持。PC側の生成・Execute呼出し接続は未実装の状態へ戻った。

## PC側ジェットコースターの調査・設計（2026-11-12）
- ユーザー指定により実装せず、AGENTS.md・本記録・TROLLEY_STAGE_SETUP.mdと現行Arai/Hamada/WatanabeKaitoのスプライン/カメラ関連を静的調査。ROLLER_COASTER_DESIGN.mdへ設計を記録。
- 走行・区間加減速・停止・分岐は流用候補。スプライン側シェイク呼出しはコメントアウト。カメラ側APIは存在。対向車は生成後の走行設定/終了/対象判別が追加候補。
- Unity Splines 2.9.1のローカル実装を確認。反復配置と断面押出しは利用候補だが、既存素材の曲げと継ぎ目調整には追加設計が必要。素材パス未特定。
- 同じSplineContainerを走行・生成で共有し、連続素材は変形、支柱等は形を保った反復配置を提案。既存の距離/全長によるパラメータ評価と実距離配置の差、高速衝突イベント、急カーブの姿勢追従を課題として記載。
- Git status/fetch/追跡先比較成功、確定コミット・ファイル差分なし。開始時からBunkiScene.unityと.metaの削除あり、保持。今回の変更は設計資料と本記録のみ。ゲームコード・Scene・Prefab・共有設定未変更、Unity/Play Mode未実施。

## ジェットコースター使用素材の特定（2026-11-12）
- ユーザー指定のAssets/map/bunki/duct_lane.fbxを確認。FBX内部のModel/Geometry接続を読み取り、対象がrail_straightとduct_straightであることを確認。直線線路と直線囲いを使用予定。
- 元データは囲い8頂点/4面、線路40頂点/30面（Unityインポート前）。囲いは長手方向に中間頂点がなく、滑らかな変形には面の分割が必要。素材展示位置の除去、子メッシュのスケール反映、レールと囲いの別レイヤー生成を設計へ追加。
- isReadable=0、addColliders=0を確認。Editorで生成用Meshを保存する方式を検討。素材原本・Importer・コード・Scene・Prefabは未変更。Unityでの表示/最終寸法/端面接続は未確認。変更は設計資料と本記録のみ。

## 汚れ4画像の差し替え・配置参考への対応（2026-11-12）
- 作業開始時にAGENTS.mdと本記録を確認。MS-153/Feature/RollerCoasterでfetch／追跡先比較を実施。既存のBunkiScene削除・map素材変更／新規ファイル・ジェットコースター資料／追記を保持。禁止Git操作なし。
- ユーザー追加のData/Texture/Dirt/Ink1〜Ink4.pngとDownloads/配置参考2.pngを確認。Ink1は右上、Ink2は右下、Ink3は左上、Ink4は全見開きに飛沫を含む画像。4枚ともRGBA透過あり。原本PNG・Importer設定は変更していない。
- Rub.assetへ枠別Textureと見開き正規化Rectを設定。ObstacleInstanceが枠番号を保持し画像を選択。4枠の付与・上書き・個別解除・4番の制限・通信プロトコル・距離による連続薄化を維持する。
- 画像が跨ぐ紙面ごとにRectを切り分け、元画像UVの対応部分を4頂点で描画。左上画像の右端と4番画像の左右飛沫を撮影RTへ含め、Live Turnにも同じ状態を反映。左右Graphicは同じObstacleInstanceを参照し、一つの清掃進捗を共有する。入力矩形は両紙面の投影結果から取得する。
- 既存RequiredDistanceを日本語ラベル・説明付きにし、Obstacle Debug Windowから編集可能にした。値4を維持。2なら同じ移動で倍消える。「画像・配置の設定を選択」で使用中設定をInspectorへ表示できる。Verifyメニューは追加なし。
- Runtime／Editor別出力コンパイル成功（既存警告3件）。Unity内コア検証BookObstacle COMPLETE、現在のBookSceneのPlay Mode検証BookObstacleRuntime COMPLETE。段階ごとの画像、透過、数値による倍速、左右UV、撮影RT画素差分、めくり中／戻った後の保持、枠別解除、範囲外からの再開、4番の操作制限／解除を確認。四画像の配置キャプチャを目視確認。Android実機・物理マウスによる最終体感は未確認。
- 初回Runtime検証で汚れGraphicが白代替となった原因はRectのYAML保存でserializedVersion:2が欠けていたこと。正規形式へ修正し、配置寸法の読込チェック追加後に全検証通過。見た目確認はTemp/ObstacleValidation/four-stage-layout.png。
- Scene／Prefab／他担当コードは変更していない。保存済みBookScene SHA256は確認した2回とも509ADABD49B02D51E1A0B90F179F5BEF1689A2CD3693E72AAA82F8CB00A22710。既存の未保存Sceneは保存・破棄せず、検証後は編集モードへ戻った。変更は担当側汚れコード・設定・既存検証と資料のみ。

## 透明部分で汚れが消える問題と分割画像への対応（2026-11-12）
- ユーザー報告：画像の透明な箇所を擦っても清掃が進む。新しく分割された画像を使って修正する依頼。AGENTS.md・本記録・配置参考を確認し、新しいInk4〜Ink8を目視／寸法確認。4段階目の本体Ink6と4/5/7/8の飛沫へ再配置した。原本PNG・Importer・Sceneは変更しない。
- ObstacleDataへ4番枠の追加画像群と、小さなalpha占有マスクを追加。ObstaclePatchGraphicは表示用Textureを個別指定でき、全パーツが同一ObstacleInstanceの進捗で薄くなる。各画像を左右紙面へUV分割して撮影する既存方式は維持。
- BookObstacleControllerは各表示パーツの画面RectとUVをキャッシュし、元画像の汚れがある場所だけを入力対象とする。透明部分からは開始不可、保持中の透明部分は消去停止、戻れば押し直さず再開。入力間の経路も約1px間隔で検査し、両端が汚れ上でも透明な間隙を距離へ加算しない。矩形を埋める透明領域で下の枠への押下を奪わない。
- EditorのObstacleMaskBakerがRub設定の使用画像を読み、長辺256セル・1bit/cell・alpha26/255以上の判定データを保存。起動／関連画像のimport／設定Inspector変更で更新する。実機では小さなbit参照のみで、画像Read/WriteやGPU読戻しは不要。旧未使用Ink.assetへ一度及んだ自動生成分は除去し、自動更新をRub.assetへ限定した。
- Runtime／Editor別出力コンパイル成功（既存警告3件）。起動済みUnityでBookObstacle COMPLETE、BookObstacleRuntime COMPLETE。分割パーツ・透過マスク、透明押下不可、透明領域での進捗不変、離れた不透明端点の間隙非加算、再入場後の擦り、4番枠の解除／ルーン復帰、めくり用RTと状態保持の既存回帰も通過。表示キャプチャで参考配置の維持を確認。
- 判定マスクの分解能は原寸ピクセルと完全一致ではない（長辺256）。Android実機・物理マウス操作の最終体感は未確認。Verifyメニューは追加しない。新規スクリプトはObstacleAlphaMask／Editor ObstacleMaskBakerと.meta。
- 現在のMS-153/Feature/RollerCoasterでstatus／fetch／追跡先比較を実施。map素材・BunkiScene削除・資料を含む既存ユーザー変更を保持。旧Ink設定に差分が残っていないことを確認。保存済みBookScene SHA256は509ADABD49B02D51E1A0B90F179F5BEF1689A2CD3693E72AAA82F8CB00A22710で前作業と一致。Scene保存・破棄・他担当コード変更・禁止Git操作なし。

## PC側コース現状確認・対向車のゴミ袋化（2026-11-18）
- AGENTS.mdと作業記録、現行RollerCoaster専用Scene・生成/試走/速度/囲い/対向車コードを確認。2か所の対向車、左右への回避、らせん・落下、区間速度と停止/再発進、囲い生成の専用構成あり。
- ユーザー指定で対向車2台のPassenger Body / Head / Raised Armを除去し、各5袋（下段4+上段1）の黒い口を縛ったゴミ袋に置換。膨らみ・しわ・絞り口・結び目付き共有MeshとURPマテリアルを担当フォルダへ保存。実行時生成処理やColliderは追加していない。
- Editor/RollerCoasterTrashCargoを追加し、既存BuildCartから共通の荷物生成を呼ぶ。経路再生成時も人物に戻らない。既存車体・ライト・走行経路・速度・回避・カメラ設定は維持。
- Unity 6000.3.23f1 batchでコンパイル成功（既存警告3件）、専用Sceneの2台への反映/保存と10袋・人物除去の確認成功。撮影画像を目視確認。画像は作業フォルダtrash-cart.png。Play Mode通し走行は未実施。
- 変更前とのSceneブロック比較で、既存Transformの変更は2台の子リストのみ、既存コンポーネント設定の意味的変更なしを確認。新規荷物と人物除去以外の設定を維持。
- Git fetch/追跡先比較成功、コミット差分なし。開始時から.utmpのfingerprint、Mobile_RPAsset.asset、EditorBuildSettings.assetに既存変更があり保持。今回の対象は専用Scene・荷物生成コード・共有袋Mesh/Material・本記録。禁止Git操作なし。

## コースの速度・バンク・落下浮遊感・暗いダクト（2026-11-18）
- ユーザー要望と追加回答：頂上の完全停止を廃止して低速通過、らせん/帰路でバンク、着地後のアップダウン拡大、下降/らせん高速化、強めの浮遊演出、対向車を遅い出現・遠い開始位置・高速接近へ変更。ダクト全体を暗くし前方ライトを頼りに進む方針で確定。
- 専用SpeedProfileの頂上停止を0秒、最低速度0.65、そこから36へ0.65秒で加速。下降28→36、らせん16→24。着地後の停止/再発進は今回の停止廃止の対象外として維持。
- Courseにバンク設定（らせん22度、帰路最大14度）を追加。フレームのロールと接線を分離し、曲線形状を維持して線路/車体のupを一致させる。帰路の山を7.5/5.5→12/8.8mへ拡大（帰路の高低差を1.6倍）。既存の基準ルートも高さを反映。生成済みレールと囲いを更新し対向車のRenderer参照を修復。
- CameraMotionに落下中の浮き0.32m、後方への引き、ピッチ/小さなロール、FOV最大約89.3度、着地で沈む演出を追加。カメラ基準位置/画角を保存・終了時復帰し、再試走で累積しない。車体の落下ピッチを27度へ。
- 対向車は開始位置9→16、速度3.2→22、発火は分岐手前35/20→12/10の距離相当値。2台ともゴミ袋を維持。ライトはUnlitのランプ表現と短距離の荷台補助光により、暗闇でも直前に車体を認識できるよう調整。
- 囲いをUnlitからURPの照明/フォグ対応へ変更（ForwardとForward+のライトループ対応）。専用Sceneで環境光を低くし、全体照明を前方Spot Light（range16）へ変更。遠方は黒に近いフォグで隠す。共有URP設定や他担当コードは変更しない。
- Editor/RollerCoasterRideTuningは専用Sceneで調整/検証する固定処理。出力はTemp/RollerCoasterRideTuning。既存TrialValidationの対向車速度上限を旧3.4固定から設定値基準へ更新。
- 起動済みUnityを確認後は同じEditorで反映/Play Mode試走。最初の追加コンパイルで変数名競合を修正後、コンパイル成功。最終版の全走行検証PASS：頂上最低0.650、浮遊/バンク/両対向車確認、最大FOV89.3、視点と対向車の近似ボックスの最低余裕1.88m、実行時エラー0。確認用に2倍時間で走行。画像で暗い前方、らせん傾斜、落下、ゴミ袋車両の直前表示を目視確認。通常速度でのユーザーの体感評価は未確認。
- Git status/fetch/追跡先比較実施、追跡先とのコミット差分なし。先行のゴミ袋変更と、既存のMobile_RPAsset/EditorBuildSettings/.utmp変更を保持。今回作成した未参照の中間生成Meshだけ参照検索後に除去。禁止Git操作なし。

## 暗さの導入・落下減速・強いバンク・対向車の再接近（2026-11-18）
- ユーザー指定で画面端の暗さを緩和。専用Spotの照射角82→105度/内角48→75度、最終環境光を少し上げ、フォグ密度0.07→0.045。RollerCoasterDuctLightingを追加し、出発2秒は通常の明るさ、その後4秒で暗いダクトへ移行。Pause中は移行を停止し、Restartで明るさを初期化、終了時は元のRenderSettingsを復帰する。
- 線路なし落下区間を速度24→16で一定にし、手前で落下速度へ減速。最初の急降下36/らせん24の設定は維持。
- バンクをらせん22→30度、帰路14→最大22度に増加。線路メッシュを再生成。車体の接線/upへの姿勢と、車体の子であるCinemachine Cameraによってカメラもロールする。
- 対向車は開始距離15、速度25、発火距離13/11、最終距離2へ調整。通常速度の試走でタイミングを詰めた際に視点への食い込みを検出したため、対向車の近似ボックスと現在/予測視点の距離が0.5m以上となる位置で接近を制限する処理を追加。ユーザーの要求に沿った近接感と視点非貫通を両立する。これは物理Colliderによる車体衝突保証ではない。
- 起動済みUnityで再コンパイル後、通常時間スケール1で全走行検証PASS。最低頂上速度0.650、落下速度16.0一定、明→暗の移行、らせん/帰路バンク、浮遊と2台の対向車を確認。視点と対向車の近似ボックスの最低余裕0.51m、実行時エラー0。明るい開始/暗くなった前方/近接車両の画像を目視確認。
- 既存の未コミット変更を保持し、Git status/fetch/追跡先比較を実施、追跡先との差分なし。変更は担当側のコード/専用Scene/生成線路と本記録。共有設定・他担当コードは変更していない。禁止Git操作なし。

## 変更前バックアップ・対向車を帰路へ移設・加速と再試走修正（2026-11-18）
- ユーザー指示により、実装変更前にAssets/Packages/ProjectSettingsを.metaと未コミット内容ごとZIP保存。Assets/YasudaHaruto/Backups~/RollerCoaster-before-relocation-20261118-120908.zip（2814ファイル、282.3MiB）。CRCと全ファイルのSHA256を照合済み。ZIP内にBACKUP_MANIFEST.jsonとRESTORE.txt、隣にZIPの.sha256を保存。Unityキャッシュ/Git履歴/未保存Editor状態は含まない。Backups~はUnity取り込み対象外、フォルダ内.gitignoreでローカル保管とし、大容量ZIPを誤ってGitへ追加しない。
- 急降下の最高設定36は維持し、頂上通過後0.65→36への加速時間を0.65→3.2秒に延長。加速終了後に低い補間速度へ戻らないよう最初の下降区間の速度目標を統一。
- 旧2分岐と対向車を生成済みSceneから除去。コース設計値から再生成し、落下後の第1/第2の山を越えた下りに2つの分岐を設置。出現時の自車速度6以上、両方が落下区間より後であることを検証。ゴミ袋車両/0.5mの視点余裕を維持。専用TwoEncounterSetupと囲い生成を、落下シャフトの前後それぞれに分岐を接続できる方式へ更新。
- 帰路の既存高低差を維持し、長手方向に3周期・最大振幅3.5mの横うねりを包絡付きで追加。接線とバンクを再計算し、線路/囲いを再生成。ユーザー調整用ReturnWeaveを追加。
- 遅延の原因となる、着地演出時間が車両速度>0の間しか進まない処理を修正。Pause以外は停止中も着地演出の時間を進める。専用の着地シェイクを同じ時計から計算する方式にし、Shared CameraShakeの着地コルーチンへ依存しない。BeginRideで以前のコルーチン、揺れ/視線オフセット、上下ノイズ倍率、カメラ位置/FOV、着地状態を初期化。他担当CameraShake.csは変更しない。
- 起動済みUnityでコンパイル後、通常時間スケール1で検証PASS。着地停止中0.15秒時点で視点が沈むことを確認→その場でRestart→着地カウント/位置の初期化→全コース再走行。急な加速段差なし、最低頂上速度0.650、落下16一定、両対向車が帰路で速度の乗った後に出現、帰路バンク/浮遊/暗転を確認。視点近似ボックスの余裕最小0.50m、実行時エラー0。新2分岐の確認画像を目視確認。
- 初回の移設後フル走行も通過。最終検証で着地時間の直接確認を追加した。今回生成した未参照の中間Meshのみ参照検索後に除去し、バックアップに存在した旧資産は保持。既存の共有設定/他担当変更を保持、Git status/fetch/追跡先比較成功。Commit等の禁止Git操作なし。

## 車体接触の修正・対向車1か所・大きなS字カーブ（2026-11-18）
- ユーザー報告：対向車が実際にぶつかって見える。前回は視点の非貫通だけを根拠にしており、車体全体の分離確認が不足していた。今回はMeshFilterの全メッシュ頂点範囲を包む車両ローカルBoundsを求め、姿勢を反映したOBB同士の15軸分離判定を追加。視点距離と両車体の余裕0.3mの両条件で接近上限を決める。元の視点だけの判定は車体の非接触保証ではなかった。
- 対向車は落下後の最初の山を越えた1か所に削減。第2の分岐/対向車を生成Sceneから除去し、囲いも1分岐で再生成。最終接近距離3.6に設定。再生成しても1台となる構成。
- 添付画像の意図を、大きく左右へ回り込むS字と解釈。小振幅サイン波を追加する旧方式をやめ、帰路のBezier制御点自体を左右へ大きく配置。高低差は維持。ReturnWeaveはカーブ幅の補正に使用し、接線と帰路バンクを再計算。らせんのバンク30→40度、Inspectorの許容範囲も拡張。
- RollerCoasterCartClearance.csを追加。試走では車体包絡箱をフレーム間16分割で補間し、SATの隙間確認に加え独立したUnity Physics.ComputePenetrationでも非貫通を検証（検証用BoxColliderはPlay Mode中だけ生成）。
- 起動済みUnityでコンパイルと通常時間スケール1の全走行検証PASS。着地停止中の演出→Restart→全コース再走行も通過。対向車1台、フレーム間車体余裕最小0.29m、視点余裕最小0.50m、Unity Physicsの貫通検出なし、実行時エラー0。明暗移行/落下16/浮遊/帰路バンクも維持。包絡箱はメッシュを含む保守的な形状で、ピクセル単位の実メッシュ間距離ではない。
- 既存のローカルバックアップZIPと先行変更を保持。Git status/fetch/追跡先比較成功、追跡先コミット差分なし。他担当/共有設定の変更、禁止Git操作なし。

## 対向車は停止せず通過・右側進路から直前に左回避・囲いと線路の一致（2026-11-18）
- ユーザー指摘：本来は右へ進みそうな進路に対向車が止まらず来て、直前に自車が左へ回避する仕様。前回の実装は非接触を優先して停止/押し戻しを追加しており、仕様から逸脱していた。これを明示的に撤去。
- 対向車の距離を毎フレーム速度18×dtだけ減らし、停止点でクランプせず後方の経路終端まで通過する。車体/視点距離で逆方向へ戻す処理なし。Stop Distanceの未使用設定を撤去し、旧検証用プロパティのみ0として保持。
- 見かけの右側本線と実走行の左回避経路を分離。分岐の左側へ3.5〜5.5mの回避オフセットを付け、滑らかに帰路へ合流。対向車の後方経路は分岐前の既存線路を複製して接続。分岐前の重複レールは描画しない。開始位置は自車の区間速度を積分し、分岐から次のノットまでの65%付近へ来る時刻に同期。対向車1台を維持。
- 囲いの通常区間端でHorizontal姿勢/世界上方向オフセット、区間内でSpline姿勢/ローカルupを使う不一致と、分岐後だけ幅を縮める処理が背景単独の変形原因となっていた。通常区間端も区間内もSplineの同じ位置/姿勢/upで生成し、幅を一定化。レール・囲い・分岐の生成メッシュを更新。落下シャフトは専用構造を維持。
- 中断/再開指示あり。中断時点では通過動作と囲い修正は反映済みで車体余裕1.76mだった。再開後に通過時刻を詰め、余裕0.62mまで調整。
- 起動済みUnityでコンパイルと通常時間スケール1の全走行検証PASS。着地中のRestart→全コース再走行も通過。対向車の距離が継続して減り、速度18を維持し停止/逆走しないこと、左回避設定、フレーム間16分割の車体包絡箱とUnity Physicsの非貫通を確認。最小車体余裕0.62m/視点余裕0.92m、実行時エラー0。左側の実線路と右側を通過する対向車、囲いとレールの姿勢を画像で確認。
- バックアップZIP/先行の既存変更を保持。他担当コード/共有設定を変更していない。Git status/fetch/追跡先比較実施、追跡先コミット差分なし。禁止Git操作なし。

## 囲いの開口段差・分岐レールの接続を再修正（2026-11-18）
- ユーザー画像で囲いの矩形開口に段差/隙間、分岐でレールと枕木が交差・重複していることを確認。前回の走行/車体判定だけでは、見た目の継ぎ目を検証できていなかった。
- 囲いの分岐室は、水平投影した床/天井の扇状面を廃止。3つの接続断面の4隅を3Dのまま共有し、接続面各隅の前後サンプルから境界接線を求めて曲面パッチでつなぐ方式へ変更。床/天井は近傍レールの床面/天井面を重み付き補間し、室内の床が線路より盛り上がる問題を修正。初回の修正画像で盛り上がりを見つけて追加修正した。室内UVも小面ごとのリセットをやめて連続投影へ。
- 分岐元の実走行ノットから後方ノットとバンクを複製し、分岐開始位置/接線/upが一致することを生成時に数値検証。分岐直近は共通平面へ滑らかにバンクを抜き、分岐後に戻す。枕木が二重に重なる分岐側の最初7mの生成を抑制。線路/囲い/分岐を再生成。元FBX、他担当コード、共有設定は変更しない。
- 起動済みUnityでコンパイル後、通常時間スケール1で全走行/着地中Restart/再走行がPASS。分岐位置/接線/バンク一致のログを確認。入口前後/出口前後の4地点を通常材質と一時的な無地材質で撮影し、模様の境界と幾何段差を分けて目視確認。無地材質と検証用オブジェクトはPlay Mode内だけで保存しない。
- 最終確認では出口の連続面、床上の線路、分岐接続が画像で確認できた。対向車は1台・停止/逆走なしを維持し、車体包絡箱の最小余裕0.45m/視点余裕0.56m、Physics貫通検出なし、実行時エラー0。確認画像は作業フォルダsmooth-join-view-*.png等。
- Git status/fetch/追跡先比較実施、コミット差分なし。バックアップZIPと開始前の変更を保持。今回生成した未参照の中間Meshだけ参照検索後に除去。禁止Git操作なし。

## 視認距離を延長・壁の先へ発進レールを追加（2026-11-19）
- ユーザー要望：先が見えずストレスがあるため視認距離を伸ばす。落下時に壁と同じ位置でレールが終わっているため、その先へレールを少し延長する。
- 前方ライトのRange18→28m、Intensity8→10。Dark Fog0.045→0.028、暗い区間の環境光を0.065/0.075/0.09へ調整。最初2秒の明るさと4秒の暗転移行は維持。
- 初回は既存曲線に沿ってレール終端を延長したが、画像でレールが早く視界の下へ外れることを確認。最終版では壁の開口の先に2.5mの直線区間を実際に追加し、その先端から落下する形へ変更。現在のSplineに1ノットを挿入し、以後の経路・対向車・分岐基準を同じ量だけ平行移動。高低差/カーブ形状・対向車の通過仕様を維持する。通常のコース生成側も同じ直線区間を生成するよう更新。
- CourseにLaunchRailExtension/HasExtendedLaunch/FallLaunchParameterを追加。浮遊と車体の離陸姿勢の基準を、壁のノットではなく生成されたレール終端の実距離に合わせる。FallLaunchParameterはワールド変換したNativeSplineから求める。
- 起動済みSceneに未保存マークがあったため、再読込・破棄はせず、変更前SceneをBackups~/RollerCoaster-before-visibility-20261119-161621.unityへコピーして保護。直線区間への追加調整前も同フォルダへ別名コピー。元の大きなZIPバックアップも保持。専用VisibilitySetupは現在のSceneをそのまま対象とし、全体初期化はしない。
- Unityコンパイルと通常時間スケール1での全走行/着地中Restart/再走行がPASS。壁開口とレール終端の実距離差2.5m、浮遊開始パラメータとレール終端の一致を検証。壁手前/開口の先/離陸直後の画像を確認し、直線レールの突出を確認。対向車1台/停止逆走なし/車体非貫通を維持、最小車体余裕0.44m/視点余裕0.55m、実行時エラー0。最終的な見通しと落下の体感はユーザー確認待ち。
- 今回の変更対象は担当側のランタイム/生成/検証コード、専用Scene、生成Mesh。既存の他担当・共有設定・.vs/.utmp変更を保持。Git status/fetch/追跡先比較実施。禁止Git操作なし。

## 汚れの残り濃さによる完全消去（2026-11-19）
- ユーザー要望：だんだん透明にする表現は維持し、目に見えない程度に薄くなったら残りを完全消去する。個々の閾値を調整できるようにする。
- ObstacleDataへ1〜4番枠の残り不透明度閾値を追加。初期値0.15、設定範囲0〜0.95。Rub.assetへ4枠とも明示設定。0指定なら従来どおり清掃100%まで必要。
- ObstacleInstance.Completeを残り不透明度と枠別閾値で判断し、Opacityは到達時0へ切替。Graphicは同じOpacityを用い、既存Controller.FinishIfComplete経由で枠を解除する。4番の全パーツと入力制限の状態も揃って解除される。線形薄化・RequiredDistance・透明部分の入力除外は維持。
- Obstacle Debug Windowに枠別スライダーと説明を追加。設定項目が増えても小窓で操作できるようスクロールを追加。Inspectorでも編集可能。新規メニューは追加していない。
- Runtime／Editor別出力コンパイル成功（既存Runtime警告3、既存RollerCoaster Editor警告1）。Unity内コア検証で閾値直前の線形alpha、到達時のOpacity=0／Progress<1、実状態の解除、枠別設定、0指定、4番解除と他枠保持を確認。BookObstacle COMPLETE。
- 起動済みBookSceneでPlay Mode検証を実行しBookObstacleRuntime COMPLETE。従来の分割画像・透明範囲・めくり保持・擦り再開等に加え、4番枠が100%に達する前に閾値で消え、ルーン入力が復帰することを確認。物理マウス・Android実機での見た目の最終体感は未確認。
- 本Sceneを保存・再読込・差替えず、検証後は編集モード。BookScene SHA256は検証前後53327D4F03774C5ABFDEC32B8102429BA87288F0BCC86A03A15CF3FF85F9738Dで同一。他担当コード／画像／Scene／共有設定は変更なし。
- AGENTS.mdと本記録を読み、git status／fetch／追跡先比較を実施。既存RollerCoaster関連コード・生成Mesh・Scene・材質・資料の変更を保持。禁止Git操作なし。

## 蜘蛛の糸を吐くエフェクト（2026-11-19）
- 青緑の半透明な糸が口元から前方へ広がり、約0.62秒で消える単発演出を SpiderWebSpit.prefab に追加。着弾・拘束は仕様外。Prefab の +Z が発射方向で、攻撃時に口元の位置・回転で生成すると再生・自動破棄される。
- 現在の作業ツリーでは Hamada 側に SpiderBoss の Prefab や Attack クリップを確認できなかったため、攻撃との接続は未実施。担当側に Prefab・C#・URP シェーダーを追加。
- Unity 同梱 Roslyn と Unity 参照 DLL で C# の単体コンパイル成功。Prefab インポート、シェーダー表示、Play Mode と実際の攻撃タイミングは未確認。

## レール先端でのため・前傾・加速落下（2026-11-19）
- ユーザー指定：現在の勢いのまま落ちる動作を、端で止まるか止まらないかまで減速→トロッコが前傾して下を見る→止まったと思う間の後に一気に落ちる演出へ変更。
- SpeedProfileに専用設定を追加。レール先端まで残り9mで減速開始、残り約0.65mで0.18m/sの微速へ移行。1.15秒のための間に38度まで車体を前傾し、後半に下を見る間を確保。その後0.65秒で16m/sへ加速する。完全停止や位置の巻戻しは行わず、前回追加した2.5mのレール先端から空中区間へ移行する。
- TrialRideの車体姿勢にもための前傾を反映し、子カメラ／ライトが同じ姿勢へ追従。離陸時の前傾姿勢を空中姿勢へ滑らかにつなぐ。既存の浮遊感・着地・最初の下降／らせん速度・対向車経路は維持。
- Initialize/Restartでため／加速のタイマーと前傾状態を初期化。Pauseではタイマーを進めず、Resumeは現在のため／加速速度を復元する。
- 起動済みUnityでコンパイル、通常時間スケール1の全走行と着地中Restart後の再走行PASS。両走行で先端より手前の微速、車体／実カメラの下向き姿勢、一時停止中の進捗／前傾不変、16m/s到達、再試走時の状態初期化を検証。落下速度5.0〜16.0、浮遊／バンク、明→暗、単一対向車の連続通過、着地タイミングを確認。車体最小余裕0.45m、視点余裕0.56m、実行時エラー0。drop-anticipation.pngで下のシャフトが見えることを目視確認。最終のユーザー体感は未確認。
- 変更直前のSceneコピーをBackups~/RollerCoaster-before-drop-anticipation-20261119-172617.unityへ保存。既存変更・他担当ファイル・共有設定を保持。status/fetch/追跡先差分確認、追跡先とのコミット差分なし。禁止Git操作なし。

## バックアップ後、レール断線の視認に同期したブレーキと慣性（2026-11-19）
- ユーザー指定の順序を守り、調整前にAssets/Packages/ProjectSettings全体をBackups~/RollerCoaster-before-brake-inertia-20261119-173336.zipへ保存。2,874ファイル、375.9MiB。.metaと未コミット内容を含み、ZIP内のBACKUP_MANIFEST.jsonに全ファイルのSHA-256、RESTORE.txtに復元手順を保存。再読込した全エントリのSHA-256を元データと照合し成功、ZIP自身の.sha256も保存。Git/Library/Tempと過去のBackups~は除外。変更前Sceneに未保存マークなし。調整反映時もSceneコピーを別名保存した。
- ブレーキの合図を、現在の囲い・車体姿勢・カメラ位置/画角から計算。Editor専用BrakeSetupで一時MeshColliderへ視線を飛ばし、両レール先端とその先の床のない空間が遮られないことを確認。画面中央寄り、両レール幅が画面横幅の6.5%以上という認識用条件を加え、現行Sceneではレール終端8.4m手前へ設定。一時ColliderとPhysics設定は計算後に除去/復帰し、実行時のCollider追加やメッシュ走査は行わない。
- 初回の幾何可視条件だけでは18.4m手前・画面端の小さな終端で始まったため、撮影画像を確認して上記の大きさ/中央条件へ修正。最終画像brake-reveal.pngで正面に途切れが見えることを確認。プレイヤー自身が認識する瞬間は個人差があるため、最終体感はユーザー確認待ち。
- SpeedProfileの減速を停止距離に応じた等減速度型へ変更し、合図の直後から明確に制動。CameraMotionへ前方最大0.32m、下へ0.06m、前傾7度の慣性パルスを追加。約0.14秒で前に持っていかれ、約1.05秒までに滑らかに元へ戻る。その後、既存の0.18m/s・1.15秒のため、車体38度前傾、0.65秒で16m/sへの加速落下へ接続。
- 慣性の時計はSpeedProfileのブレーキ開始と共通。Pauseで止まり、Restartでフラグ/時計とカメラを初期化。既存の落下浮遊・着地・バンク・対向車仕様を維持。
- 起動中Unityでコンパイル成功。通常時間スケール1の全走行/着地中Restart/再走行PASS。実測ブレーキ開始8.32m/8.39m、視点の前方移動と復帰、Restartで慣性状態消去、ため/前傾/空中加速、一時停止/再開、明→暗、単一対向車の非貫通を確認。車体最小余裕0.44m、視点余裕0.54m、実行時エラー0。検証後は編集モード。
- status/fetch/追跡先コミットとファイル差分確認、追跡先との差分なし。既存変更を保持し、担当フォルダ内の専用Scene/コード/検証/資料のみ調整。他担当コード/共有設定変更、禁止Git操作なし。

## 端での停止・滑らかなにじり出し・重力加速落下・左右の火花（2026-11-19）
- ユーザー指定：徐々に減速して端でほぼ停止→数フレーム停止→微速で進み滑らかに前傾→一度止める→がくっと落ち始め重力のように加速。ブレーキ時は左右から火花を出す。
- 既存の全体ZIPを維持し、調整前のRollerCoasterスクリプト一式とSceneをBackups~/RollerCoaster-before-staged-drop-20261119-182702へ追加コピー。SHA256.csvを保存。既存の未コミット変更を保持。
- SpeedProfileにAPPROACH/EDGE_PAUSE/CREEPING/TIP_HOLD/FALLINGの段階を追加。画面正面の断線視認位置8.4mは維持し、減速は開始時の速度・残距離から所要時間を計算、五次の補間で0.02m/sへ滑らかに落とす。位置の巻戻し/停止位置へのスナップなし。端の約0.65m手前を目標とし、実走行で0.52m/0.61m手前に止まった。
- 最初の停止0.08秒（60fps換算約5フレーム）、前進/前傾1.65秒、傾いた後の停止0.35秒。前進速度は0→最大0.35→0の正弦曲線、角度は0→38度を五次補間し、始終端の角速度/角加速度を抑える。停止と移動の境目で姿勢を切り替えない。
- 最後の停止から約0.12秒で追加12度の前傾と約0.28秒の短い視点沈みを加え、がくっと崩れる感じにする。空中への姿勢接続は既存のSlerpを維持し、落下中の基本ピッチ35度へ調整。
- 落下速度は0.8m/sから、重力9.81m/s²を下降方向へ投影して毎フレーム加算（水平付近は20%を最低値として端を越えられるようにする）。上限28m/s。完全なRigidbody自由落下ではなく、既存Splineの軌跡上で重力相当の加速を行う。最終試走の空中速度は1.4〜26.6m/s、従来の短時間で16へ固定する処理は廃止。
- BrakeSparksを担当側に追加し、左右の前輪付近から黄白〜橙色の短い火花を発生。専用の加算描画URPシェーダーとMaterialを保存。発生はブレーキ開始から減速中のみ、端での停止後は自然に消える。Pauseで粒子も一時停止、Restartで残粒子と時計を消去。他担当資産の変更なし。
- 起動済みUnityでコンパイル、通常速度の全走行/着地中Restart/再走行PASS。ほぼゼロへの減速、端の手前での最初の停止、前傾の単調性/フレーム間の連続性、傾いた状態での停止、速度が飛ばず単調に増える落下、両側の粒子、一時停止/再開、Restart時の初期化を確認。粒子と前傾画像を目視確認し、初回の長すぎる火花を短く細く修正して再検証済み。
- 既存の明→暗、強い浮遊、らせん/帰路バンク、単一の対向車が停止逆走せず通過する検証もPASS。最終最小車体余裕0.43m、視点余裕0.54m、最大FOV88.6、実行時エラー0。ユーザー自身の最終体感は未確認。検証後は編集モード。
- AGENTS.md/本記録を読み、status/fetch/追跡先コミットとファイル差分確認、追跡先との差分なし。共有設定/他担当コードの変更や禁止Git操作は行わない。

## ブレーキ開始を手前へ・細かな振動・滑らかな離陸・火花短縮（2026-11-19）
- ユーザー指定：制動中にガタガタする細かいカメラシェイク、もう少し手前から制動、停止後の強い「がくっ」をなくして現在の最終角度まで滑らかに傾けて落下、エフェクトを少し短くする。
- BrakeSetupは視認判定位置に2mの先行分を加える。現行Sceneの制動開始8.4→10.4m手前。実走行の開始10.30m、停止位置は端の0.55/0.65m手前。既存の残距離から制動時間を求める処理により、開始が手前でも端でのほぼ停止を維持。
- CameraMotionへ減速中だけの専用振動を追加。回転最大0.55度を基準に18/23/29Hzの成分、上下最大9mmを27Hzで合成。ブレーキ進捗に沿って滑らかに強まり、停止時にゼロへ戻る。既存の制動慣性と着地シェイクへ加算する。時計はSpeedProfileと共通でPause中は進まず、Restart/EndRideで状態を初期化。
- 最後の追加12度の前傾を、0.12秒の急な変化から0.65秒の五次補間へ変更（DropReleaseTiltWeight）。既存の追加角度は維持し、落下への姿勢接続は従来のSlerpを使用。離陸時の0.28秒・下へ12cmの強い視点沈み込みは除去。端での2回の停止、にじり出す前傾、重力相当の加速は維持。
- 火花の粒子寿命0.18〜0.38→0.14〜0.28秒。光の筋もlengthScale1.5→1.2、velocityScale0.008→0.006へ短縮し、左右の発生位置と制動中だけ発生する条件は維持。画像brake-sparks.pngで短くなった火花を確認。
- 起動済みUnityでコンパイル成功。通常速度の全走行/着地中Restart/再走行PASS。制動中の振動発生と停止後の消失、離陸直後の前傾が急増せず視点が沈まないこと、既存の停止/微速/前傾/重力加速/一時停止復帰/左右粒子を確認。空中速度1.4〜26.6m/s、最大FOV88.6、単一対向車の車体最小余裕0.44m/視点余裕0.55m、実行時エラー0。ユーザー自身の最終体感は未確認。検証後は編集モード。
- 反映前Sceneは既存BrakeSetupのSaveScene(saveAsCopy)でBackups~へコピー。以前の全体ZIP/段階落下前のソースコピーも維持。status/fetch/追跡先比較を実施し、追跡先との差分なし。他担当コード/共有設定/既存変更を保持し、禁止Git操作なし。

## 直線入口から制動・前へ飛ばずずり落ちる経路（2026-11-19）
- ユーザー指定：ブレーキを直線になった瞬間から開始。落下時に前へ放り投げられて見えるので、そのまま下へ落ちるか、少しずつ前へずり落ちてから落ちるようにする。今回は後者として調整。
- BrakeSetupの制動開始を見え方の距離補正からSpiralEndKnot（最終直線入口）へ変更。現行距離10.77m手前、実走行10.76/10.70mで開始。五次補間は初期の減速が弱かったため、制動中の速度を時間に対し一定割合で下げ、直線へ入った直後から減速が分かるようにする。残距離と進入速度から制動時間を計算する方式を維持。停止位置は端の0.57/0.63m手前。
- 空中経路の出だしが前方へ張り出すことと、視点の上昇/引き/上向き補正が投げ出された印象につながっていた。レール先端の空中側ハンドルを0.12mへ短縮、最初の空中中継点の前進量を1.84→0.35m、次を3.12→0.8mに縮め、早い段階で下向きへ移る。着地点（総前進4m/落差36m）と着地後のコース位置は維持。CourseEditorから再生成する場合も同じ方針。
- 再発進初速0.8→0.25m/s、水平付近の最低加速度を重力の20%→4%へ抑え、端をゆっくり越えてから下へ加速。重力9.81と上限28は維持。CameraMotionの浮き上がり0.32→0.10m、空中の後方10cmオフセットと上向き7度補正を除去。既存の端での停止/滑らかな前傾/細かな制動振動/短い左右火花を維持。
- 空中経路を変更するとSpline全体の長さとNormalized値が変わるため、OriginalRoute基準にも同じ変更を施し、対向車のBegin/Peak/EndとRoomEntry/Exitをノット座標で保持して再計算。レールと囲いを再生成し、対向車のRenderer参照も修復した。
- 初回の生成チェックでレール終端の数値微分が区間外の急な空中経路へまたがり、内側反転を検出。RailSplineMeshEditorの微分サンプルを実際のレール生成区間内へ制限。失敗した変更だけの未保存状態を、開始時のSceneコピーBackups~/RollerCoaster-before-slip-20261119-185559.unityから復元し、修正後に一度だけ再適用した。既存生成物はBuild成功前に破棄しない構造を確認。開始前のユーザー変更を保持。
- 起動済みUnityでコンパイルと通常速度の全走行/着地中Restart/再走行PASS。直線入口での制動開始、最初の1〜6mの下降で水平移動が0.75m以内、滑らかな前傾、急な視点沈みなし、制動振動、左右火花、一時停止/復帰とRestartを検証。空中速度1.2〜26.6m/s、最大FOV88.7、単一対向車の車体最小余裕0.44m/視点余裕0.55m、実行時エラー0。落下と分岐出口の通常/無地キャプチャを確認。ユーザー自身の最終体感は未確認。
- AGENTS.md/本記録を読みstatus/fetch/追跡先比較を実施、追跡先との差分なし。担当側の専用Scene/経路/生成物/コード/検証/資料のみ変更。他担当/共有設定の既存変更、以前のZIP/ソースバックアップを保持。禁止Git操作なし。

## 前のめりを保ったまま落下・受け側レールの延長（2026-11-19）
- ユーザー指定/図：落下時にカメラが切り替わるような違和感。ブレーキで前のめりになった後に起き上がらず、そのまま止まれず傾いて落下する見え方へ変更。落下先の見える床にレールを延長する。
- 調査で試走開始/終了以外にカメラ切替処理は見つからず、制動慣性を1.05秒でゼロへ戻す処理と、空中へ出てから浅い35度へ姿勢を戻す補間を確認。CameraMotionの慣性位置/角度を保持し、TrialRideも離陸前の前傾姿勢をそのまま空中へ引き継ぐ。追加の滑らかな12度は維持。着地への接続が必要な空中進捗65%以後だけ、車体姿勢と慣性オフセットを滑らかに復帰する。
- Landing Rail Extensionを専用Courseの子に追加。着地点の位置/接線/upと同じ直線Splineを手前へ6m伸ばし、既存AfterFallと同じ素材/Scale/断面Offset/分割間隔でレール生成。走行Splineや着地点は変えず、見えている受け側の床を覆う。端点一致と長さを検証し、landing-receiver.pngで落下中の視界にレールがあることを確認。
- 調整前のスクリプト一式/保存済みSceneをBackups~/RollerCoaster-before-continuous-lean-20261119-191841へコピー。起動済みSceneには他作業の未保存状態があったため、再読込/破棄はせず、反映直前の実SceneをBackups~/RollerCoaster-before-landing-rails-20261119-192044.unityへSaveAsCopyして保持してから変更/保存した。
- 起動済みUnityでコンパイル、通常速度の全走行/着地中Restart/再走行PASS。ブレーキ〜落下中にMain/Virtual Cameraが変わらず同一であることを毎フレーム確認。停止中も慣性が保持されること、落下初期〜60%で実カメラが上向きへ戻らないこと、受け側レール6mと着地点への端点一致/視界内投影を検証。画像でも受けレールを確認。
- 初回の再走行では完全停止直前のフレーム計測が0.108m/sとなり、旧確認閾値0.1で検証だけが失敗。フレーム離散化を考慮して直前の微速条件を0.25m/s以下へ調整し、別途確認する完全停止/端までの残距離条件は維持して再検証。最終再走行の直前速度0.023m/s、停止位置0.65m手前。
- 最終の全走行/再走行で、制動振動/短い左右火花/微速と前傾/2回の停止/重力加速/一時停止復帰/既存の対向車非貫通もPASS。空中速度1.2〜26.6m/s、最大FOV88.7、対向車の車体最小余裕0.45m/視点余裕0.56m、実行時エラー0。ユーザー自身の最終体感は未確認。
- AGENTS.md/本記録を読みstatus/fetch/追跡先比較を実施、追跡先との差分なし。今回開始時から存在したPC_Renderer.asset/hatake側Atmosphere.asset等の他作業を保持し、他担当コード/共有設定の変更や禁止Git操作は行っていない。

## 新duct背景・らせん1周・ブレーキ直線3倍（2026-11-19）
- ユーザー指定：Assets/map内に新規追加されたductへ背景を変更し、滑らかにつなぐ。らせん2周を1周へ短縮。ブレーキ直線を現在の3倍へ延長。
- Assets/map/duct/duct.fbxとduct.mat/Color/Normal/Metalness/Roughness/Heightを確認。FBXのduct_straightは16辺の円形開口（UV端点を含む17点、計153頂点）。元FBX/Material/Texture/Importerは変更しない。担当側にSource Duct.matと専用URP PBRシェーダーを作成し、元の色/法線/金属/粗さマップを参照。元UVの壁領域（U=0〜約0.4515）を利用し、旧柄Atlasへの自動差替えとUVスクロールを除外する。
- EnclosuresへUseSourceDuct設定を追加。元Meshから取得した断面を、既存の0.25m刻みのSplineサンプルに沿って連続生成。長手/周方向に法線を平均化して滑らかにする。分岐/シャフトの既存の開口4隅は維持し、前後3mで円形から既存開口へ滑らかに断面を補間。分岐の3開口や落下部も新素材へ統一。通常の部品を並べて隙間を重ねる方式には戻さない。
- Course.Turnsを2→1へ。らせんの落差28mを維持するため勾配は変わる。ブレーキ直線はSpiralEndから発進レール先端までの実長10.771mを基準に3倍の32.313mとし、延長先2.5mと新勾配も考慮してFallApproachLengthを8→26.404242mに設定。単なるZ方向8→24ではなく、実際に走る長さを3倍とした。
- TwoEncounterSetupでコース/本線/見かけの本線/対向車/分岐を再生成。既存の幅広いS字、らせんバンク40度/帰路22度、ゴミ袋対向車1台、停止逆走なし、細かい制動シェイクと火花、前傾保持、ずり落ち/重力加速を維持。新しい着地点へ受けレール6mを再生成し、直線入口の制動距離も32.313mへ更新。
- 初回のレール生成は終端だけで内側反転を検出。詳細位置を出すチェックを追加して、発進レールのEndDistanceを「壁から2.5mの加算」ではなく実際の延長ノットの距離へ厳密に一致させた。急な空中軌道へ終端がわずかに越える問題を修正後、生成/全走行が成功。ステージング構造により、失敗中も既存のSpline/生成レールを削除しないことを確認した。
- 原本のAssets/map/ductを読取のみで扱い、調整前のスクリプト/保存済みSceneをBackups~/RollerCoaster-before-new-duct-20261119-193711へコピー。反映前の実SceneもBackups~/RollerCoaster-before-new-duct-scene-20261119-194041.unityへコピー。以前の全体ZIP等も保持。
- 起動済みUnityでC#/シェーダーコンパイル成功。通常時間スケール1の全走行/着地中Restart/再走行PASS。らせん1周と直線実長3倍は反映時に数値検証。新素材のカーブ/分岐入口・出口を通常材質と無地材質で撮影し、目立つ形状段差/隙間がないことを確認。周方向Texture端はRepeat補間へ調整し、最終版で再試走。カメラ同一/前傾の連続性、停止/微速/一時停止と復帰、受けレールの接続と視認もPASS。
- 最終走行の制動開始32.28m/再走行32.27m、端まで0.66mで停止、再走行の停止直前速度0.030m/s。空中速度1.7〜26.6m/s、最大FOV88.7。対向車の車体最小余裕0.44m/視点余裕0.55m、実行時エラー0。ユーザー自身の最終体感は未確認。検証後は編集モード。
- status/fetch/追跡先比較実施、追跡先との差分なし。新規map素材追加と他作業のPC_Renderer/Atmosphere等を保持。他担当コード/共有設定の変更、禁止Git操作はなし。今回の対象は担当側のScene/生成Mesh/派生Material/生成・検証コード/専用Shader/資料。

## 2026-12-01　らせん階段の肖像画（ボス前半）
- Yasuda_GameScene の配置済み rasenkaidan の子「Portrait Stealth」に、踏み面から作った下降Spline（97点、約147m）と進行設定を保存した。踊り場の Sp_Odoriba 終端から同じ CartController を階段上へ移し、最下段で停止して onCleared を一度呼ぶ。後半を接続する場合はこのイベントを使う。
- 魔法ID 8（既存の点灯）と11（消灯、ページID 11）はルーン最終画で指を離すと方向 NONE で送信する。呪文役は11種、図鑑役は4種。消灯の仮ルーンは左上から右下への一画。ライトの状態はPCが管理する。
- 灯りが点いている間は走行し、消灯すると停止する。肖像画は停止中も巡回し、接近音の後、同じ高さで目を2往復させる。近くで点灯していると1接近につき1回、額縁が暴れて画面が揺れ、両スロットへ SendDirt(slot, 4) を送る。
- Inspector の Spiral Stealth Encounter から走行速度、巡回速度、接近音の距離、発見距離、見回す時間を変更できる。Play Modeでコンポーネントのメニュー「Play Mode / 階段上から開始」を選ぶと、その場で区間を確認できる。
- Unity Play Modeで踊り場終端からの自動進入、消灯停止と安全な通過、再点灯、点灯中の発見、最下段での停止を確認した。PC内の検証入力で両ルーンの最終画から方向選択なしで各1回発動することも確認。接続した実機2台での操作・汚れ表示は未確認。

## 2026-12-02　コースター出口の自動で開く口
- Spider Room Exit.prefab の Automatic Exit Mouth に、入口の上下の顎・歯と同じメッシュ、材質、ductEntrance_Open クリップを設定した。出口には攻撃対象や停止トリガーを付けていない。
- 落下後に乗車視点が正面へ復帰したフレームから開き始める。以降はトロッコから口までの残距離で開き具合を決める。出口コンポーネントの Clearance は全開にする手前距離で、初期値は2.5m。出口直前はワゴンを先に通常位置に戻し、看板が視点を横切らないようにした。
- Yasuda_GameScene の描画付き Play Mode で落下手前から試走。撮影した乗車映像で正面復帰・開口・通過・蜘蛛の部屋への到達を確認。録画は Logs/CoasterExit/CoasterExit.mp4、960×540、30fps、581フレーム。録画音声は無音。
