# YasudaGameScene のステージ配置とPrefab化候補

## デバッグと配置の早見表（2026-12-24）

Unity で [YasudaGameScene](Scenes/YasudaGameScene.unity) を開く。動作を試すときは Play Mode、配置を保存するときは再生を止めて Scene ビューで作業する。

### 魔法を撃つ

1. **Tools → YasudaHaruto → Magic Fire Debug** を開く。左列が Player 1、右列が Player 2。PC だけで両方を試すときは「Player 2 をデバッグ用に有効化」をオンにする。
2. 敵や扉が狙える段階になったら、各列の「照準」スライダーを動かす。左端が 0、中央が 0.5、右端が 1。乗車画面のレティクルと「狙っている相手」を確認する。
3. 使いたい魔法の行で、撃つプレイヤーの「発射」を押す。軌道は自動。次の敵を狙うときはもう一度スライダーを動かす。「明かりをつける」などの即時魔法は照準なしで「発動」を押せる。

「照準なし」では弾を撃てない。演出が終わり、対象が狙えるまで待つ。魔法の登録を変更したら「再読込」を押す。ウィンドウを閉じるとデバッグ用の照準が消え、P2 の有効設定も元に戻る。実機の接続状態は変わらない。

### チャプターを移動する

**Tools → YasudaHaruto → Ride Chapters** を開き、行き先のボタンを押す。数字キーの操作は不要。ダイジェスト再生中やシーン切り替え中はボタンが無効になる。

| 区間 | ボタン名と確認できる場面 |
|---|---|
| 出発 | 「タイトル」「チュートリアル」 |
| 寝室 | 「寝室・冒頭」「寝室・話し声」（1戦目）「寝室・キャッチボール」（2戦目） |
| 廊下 | 「廊下・入口」（額縁の稲光から）「廊下・群れ」「オバケマエストロ」 |
| 分岐・壁 | 「ドア選択」「迫るカベ」「迫るカベ・後退後」 |
| 帰還 | 「リザルト」 |

練習は「次の練習の参加者」で「2人」「P1 のみ」「P2 のみ」を選んでから「練習の開始地点」を指定して「チュートリアル」を押す。停車中は未達成の席に「命中テスト」または「操作テスト」が出る。これは練習の進行確認用で、魔法発射ツールの P2 設定とは別。

**2つのツールを一緒に使う例**　「寝室・話し声」に移動 → 2体の会話後、P1 で青、P2 でオレンジを狙う → P1 の「におい」と P2 の「水」をそれぞれ発射。壁の部屋への入り方から見るなら「ドア選択」で第2分岐を選ぶ。撃退後の照明だけを見るなら「迫るカベ・後退後」が早い。

### Scene ビューで動かせるもの

Hierarchy の検索欄に下表の名前を1つずつ入力する。非表示の部屋を編集用に有効化した場合は保存前に元へ戻す。YasudaGameScene だけの調整はシーンに保存し、共有 Prefab へ Apply All しない。

| 区間 | 検索する名前 | 調整するもの |
|---|---|---|
| ターミナル | `ObservatoryPlatform` | ホーム内の `terminal` や装飾。帰還時は親が変わる |
| 練習 | [CavePractice](Prefabs/Practice/Cave/CavePractice.prefab) | `P1`・`P2` の `GuideBook`（本）、`Target`（的）、`Muzzle`（発射位置）、`Crystal cavern`（洞窟）、`Story slope`（絵本導入）。旧 BedroomDoor は使用しない |
| 練習走路 | `SP_Practice_Ride`、`Spirit rail` | 走行線と表示用レール。ノット順を保ち、形状変更時は表示メッシュも再生成する |
| 寝室出口 | `Bedroom Door Anchors` | `BedRoom` 内。子の `Camera Focus` は停車中の注視点、`Fog Origin` は開扉時の霧の発生点 |
| 廊下 | `HallWindowFlash` | `Hallway` 内。親が額縁への稲光、子の `Left Wall Fill` が左壁への補助光 |
| 本編の線路 | `Ride Rails` | `Bedroom to Wall`、`Junction Door 1`、`Junction Door 3` は見た目用。移動経路は `StageSpline` 側で調整 |
| 第3分岐 | `Spider Room Exit 40` | `StageSpline/Room4_Odoriba` 内。口・天井・レールをまとめて移動。蜘蛛の部屋との合流を確認 |

**第2分岐の壁の部屋**　共通の親は `StageSpline/Room4_Odoriba/WallBranchRoom/Straight hallway`。

| 検索する名前 | 編集対象 |
|---|---|
| `t:WallCandle` | WallCandle.prefab の各台は `Wall Candle 01` など計22台。台ごと動かすと炎とライトが追従。個別調整は `Wick flames` と `Point Light` |
| `Wax Origin` | 左右22か所ずつ。例は `Wax Origin 01 Left Ceiling 1`。Ceiling は天井、Sill はくぼみ。ローカル Y で高さ、Z で壁に沿う位置、X で壁からの出具合を調整 |
| `WallRoomLighting` | 天井裏板と照明の親。以下の部品を個別に調整する |
| `Ceiling backing` | `01 入口`、`02 壁オバケ前`、`03 曲がり角`、`04 出口` の4枚。位置と X・Z の大きさを調整 |
| `曲がり角からの光` | 曲がり角のスポットライト。子の `右通路の光` は霧越しの明かりを補う面 |
| `出口の鍵と扉の照明` | 出口の手前を照らす点光源 |

練習の文言は **Tools → YasudaHaruto → チュートリアルの表示文** から [PracticeLesson.asset](Resources/PracticeLesson.asset) を編集する。

## 配置の詳細と移行時の記録

2026-12-21 調査。対象は [YasudaGameScene](Scenes/YasudaGameScene.unity)。コースター出口、壁の部屋の燭台・天井裏板・照明、廊下の稲光、寝室出口の注視点と霧、壁のロウの目印は事前配置済み。パスは Assets/YasudaHaruto 基準。末尾の調査件数は移行前の記録。

## どこから手を付けるか

|順|対象|今の配置と再生時の動作|編集できるようにする方法|
|---|---|---|---|
|済|蜘蛛の部屋側のコースター出口|[Spider Room Exit 40](Data/YasudaTracks/Spider%20Room%20Exit%2040.prefab) を踊り場の子に配置。口・天井・レールなど計41オブジェクトを含む|Sceneビューで出口のルートを移動する。下記の合流地点も確認する|
|済|壁の部屋の燭台|[WallCandle](Data/WallRoom/WallCandle.prefab) を22か所に配置。各台に炎3つと中央のライト1つ|Hierarchy で `t:WallCandle` を検索し、各台の Transform を調整する|
|済|壁の部屋の天井、出口と曲がり角の光|[WallRoomLighting](Data/WallRoom/WallRoomLighting.prefab) を Straight hallway の子に配置|板4枚とライト2灯を個別に調整できる。点灯と減光は進行に連動|
|済|廊下の雷|[HallWindowFlash](Prefabs/HallWindowFlash.prefab) を Hallway の子に配置|親で窓の位置・方向と絵の主光、子の Left Wall Fill で左壁の補助光を調整|
|済|寝室出口|BedRoom の子に Bedroom Door Anchors を配置|Camera Focus は停車中の注視点、Fog Origin は開扉時の床霧と煙の開始位置。各子の Position を調整する|
|済|壁のロウの発生点|壁10区間の子に左右各22本の目印を配置|Hierarchy で `Wax Origin` を検索し、各目印の Position を調整する|

## 先に知っておきたい位置の上書き

- **分岐の接続位置**　`StageSpline/SP_03_Branch_Main/Bunki` の [WallRoomBranch](Scripts/WallRoom/WallRoomBranch.cs) が選択時に `StageSpline/Room4_Odoriba` のワールド座標を上書きする。接続全体の調整は各ルートの `m_position`、室内の家具の調整は各部屋の子のローカル座標で行う。表示対象は `m_objects` も確認する。親の外にある参照先は一緒には動かない。

|選択|用途|現在の親の移動先 XYZ|
|---|---|---|
|第1|カギの小部屋側|2.19, 1.05, -90.05|
|第2|壁の部屋|-2.40, 1.05, -90.05|
|第3|踊り場・蜘蛛・コースター側|-7.82, 1.05, -90.05|

- **扉から見える景色**　`View through Target1～3` は扉付近のメッシュを寄せて見せるための一時表示。分岐確認時の子は順に7、10、3個。編集対象は元の部屋。分岐の配置作業が多い場合は、選択したルートの座標と表示状態を一時的に再現して復元するEditorプレビューが有用。プレビューの複製は保存しない。
- **レール上のイベント**　[AraiのGimmickSpline](../Arai/Script/Gimmick/GimmickSpline.cs) が付いた物は親のスプラインと `m_gimmickPoint` から位置を再計算する。イベント発動場所はこの距離、装飾のずれは子のTransformで調整する。レールの表示切替だけを行う RideRailReveal もある。
- **ターミナル**　[ObservatoryPlatform](Resources/ObservatoryPlatform.prefab) は配置済み。帰還時は既存のホームが `BattleManager/帰還トンネル` の下に移る。家具はホーム内で動かし、ホームの初期ワールド座標を帰着位置の指定に使わない。

## 区間別の移行時の注意

### コースターと蜘蛛の部屋

[RollerCoasterStageEntry](Scripts/RollerCoaster/RollerCoasterStageEntry.cs) の Awake で既存の `RideAction` が踊り場の子に移る。コース本体は編集時に `RideAction/RollerCoaster Course/SP_07_Coaster_Main` から確認できる。

1. `StageSpline/Room4_Odoriba/Spider Room Exit 40` の Transform で位置と回転を調整する。初期ローカル位置は (45.55, -6.44, -10.8)。シーンに保存する。共有Prefabへの Apply は不要。
2. RideAction の RollerCoasterStageEntry はシーン上の Exit Tunnel を優先する。未指定なら旧シーン用の生成に戻る。出口を動かすと転送先も追従する。終端の合流先は Path_06_Landing_Main の44m地点に固定されているので、位置と向きを合わせる。合流位置を変更するときは Rejoin Distance も確認する。
3. 第3分岐で出口が1つだけあること、Keep Outの板の複製と転送、口の開閉、蜘蛛の部屋との床・天井の継ぎ目を確認。第1・第2選択時の表示も確認する。走行用スプラインと破片は引き続き実行時に扱う。

### 壁の部屋

`StageSpline/Room4_Odoriba/WallBranchRoom` は [既存の部屋Prefab](Data/WallRoom/WallBranchRoom.prefab)。Main_Game_Scene_Happyou や他担当のシーンも参照している。最初はYasudaGameSceneのインスタンスに限定し、共有元に一括反映しない。Variant化する場合は分岐、扉、レール、ワゴンへの参照を照合する。

- 燭台は `Straight hallway` 内の各区間にある `Wall Candle NN` を動かす。壁の部屋が非表示なら編集用に一時的に有効化し、保存前に元の非アクティブ状態へ戻す。炎とライトは `Wick flames` の下にある。点灯をプレビューしたらこの子を消灯状態に戻す。
- [WallCandleSequence](Scripts/WallRoom/WallCandleSequence.cs) は WallCandle コンポーネントを集め、入口・正面・右折後の区間ごとに位置から順番を求める。番号や名前には依存しない。追加は同じ区間の1台を複製する。点火時間は WallGhostEncounter の Ignition Seconds で調整する。配置済み燭台がない旧シーンのみ従来の動的生成を使う。
- `Straight hallway/WallRoomLighting` は Hierarchy で `t:WallRoomLighting` と検索できる。編集用に部屋を一時表示した場合は保存前に元の状態に戻す。共有の WallBranchRoom への Apply は不要。
- `Ceiling backing` の子は入口、壁オバケ前、曲がり角、出口の4枚。各 Transform の Position と Scale の X・Z で調整する。初期の高さはローカル Y 5.29。隣の板との隙間に注意。暗い裏板の色は再生時に [WallRoomCeiling](Scripts/WallRoom/WallRoomCeiling.cs) の共通値を適用する。
- `曲がり角からの光` は Spot Light。Transform、色、範囲、角度、Intensity（最大値、初期135）を調整する。子の `右通路の光` は霧越しに見える明かりの補助面。光源を動かすと一緒に動く。光量と光の筋は [WallGhostPresentation](Scripts/WallRoom/WallGhostPresentation.cs) が時間と距離に応じて変化させる。
- `出口の鍵と扉の照明` は扉手前の Point Light（初期強度5、範囲4.5）。扉と一緒には回らない。両ライトは編集時に点灯しており、再生時には消灯から始める。曲がり角は壁の退避後、出口灯は [WallRoomRide](Scripts/WallRoom/WallRoomRide.cs) の再発進時に点灯する。
- [WallWaxRunoff](Scripts/WallRoom/WallWaxRunoff.cs) の目印は「Wax Origin 区間番号 Left/Right Ceiling/Sill 通し番号」。番号は Sections 配列順。Ceiling は天井、Sill は燭台のくぼみ。各区間内のローカル Z で壁に沿って移動、Y で高さ、X で壁からの出具合を調整する。床の高さは固定。
- 凹凸の形状は元の位置で計測した値を維持するため、枠やくぼみをまたぐ場合は X も確認する。配列の並びは維持し、シーンの目印を移動する。発生点が未指定なら従来の位置を使う。ロウのメッシュは近づいたときだけ生成。敵本体の顔・指は別系統。

### 廊下と寝室

- 位置合わせは Hallway/HallWindowFlash を一時的に有効にして確認し、保存前に無効へ戻す。両灯の Light の Intensity がそれぞれ最大光量。親を回すと子も連動する。絵の左半分と左壁の境目、絵の右外への光漏れを確認する。
- Bunki の [HallWindowLightning](Scripts/WallRoom/HallWindowLightning.cs) で発光地点と点滅カーブ、雷鳴を設定する。窓桟と左壁の投影は HallPortraitCookie と HallWallCookie。旧シーン用の座標・光量は両灯の参照が揃っていれば使わない。
- 寝室の `Bedroom entry bookshelf` と時計は配置済み。[BedroomDoorSpellGate](Scripts/Network/BedroomDoorSpellGate.cs) が寝室出口の目印を参照。Camera Focus を動かしても照準と停止位置は変わらない。Fog Origin は扉が開き始める瞬間の位置。以降は扉に追従し、向きと生成は [DoorAutoOpen](../hatake/script/DoorAutoOpen.cs) に任せる。参照がないシーンでは従来の自動計算を使う。額縁の移動、ベッドの上下、オーラと会話はタイミングを維持する。

### ターミナル・帰還・らせん階段

- [TerminalTrack.Observatory](Scripts/Showcase/TerminalTrack.Observatory.cs) は出発用の固定レールと帰着口を切り替え、専用照明と帰還時の線路を用意する。帰還トンネルと線路は壁の出口に合わせるため、経路計算を維持する。専用照明を保存する場合はタイトルと帰還でのVolumeの重み、太陽、星空の切替を維持する。
- 階段の元モデル `rasenkaidan` と `SP_08_Spiral_Descent` は配置済み。[SpiralStairRoute](Scripts/BossStealth/SpiralStairRoute.cs) が設定距離に合わせて中間部と継ぎ目を増やし、下端と経路を合わせる。編集対象は繰り返す1区間と接続位置に絞る。

## 調査範囲

シーンファイルのハッシュが一致する検証コピーで、無音の画面ありPlay Modeを使用。非アクティブを含む対象シーン内のGameObject数は編集時1,994、タイトル2,055、分岐2,077、第2選択後2,294、リザルト確認時2,059。別シーンとDontDestroyOnLoadは集計外。ローカルの `Logs/StageLayoutAudit` に各時点のTSVを保存。

チャプター移動とルート指定による抜き取り調査。寝室から全区間の連続走行、雷の発光中、コースター転送中、階段延長中の挙動は今回コードと保存データで確認。検証コピーの起動時にUnity Editorの検索インデックスで例外が2件出たが、5時点の一覧は取得できた。個数は負荷測定値ではない。Prefab化後の速度評価は同じ区間のProfilerで生成時間、GC Alloc、描画負荷を比較する。
