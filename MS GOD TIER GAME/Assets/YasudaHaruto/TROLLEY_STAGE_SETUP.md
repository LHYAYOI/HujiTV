# トロッコステージ設定ガイド

対象は Arai 担当のトロッコ走行とギミック、および Hamada 担当のカメラ・当たり判定との接続です。2026-11-04 時点の保存済みシーン、Prefab、C# を確認してまとめています。Play Mode での動作は未確認です。

## Yasuda_GameScene の遭遇とギミック一覧（2026-12-04）

Unity で保存済みシーンの Prefab とインスタンス上書きを展開して調査した。以下の数値は各レールの先頭を基準にした Inspector の設定値。Collider の大きさにより、乗車位置がこの数値に達する少し前に衝突が発生する。

| 場所 | 敵が現れる地点 | 戦闘・走行の進み方 | 撃破を判別できる場所 |
| --- | --- | --- | --- |
| 寝室のミニお化け1戦目（接近戦の試作） | `Sp_BedRoom` の14で出現番号0・6を生成。14.3でこの群れへ視線を誘導 | 走行中に狙える。27.6が発見地点。生存者がいれば代表1体が一度突進し、被弾演出を表示。トロッコはそのまま進む | 発見までに青を「におい」、オレンジを「水」で倒し、両方が死亡状態になった時点で登録 |
| 寝室のミニお化け2戦目 | 同じレールの38.8で出現番号1・2・3を生成 | 40.7で戦闘開始、40.8で停止。制限15秒 | この戦闘の3体全滅。前の戦闘と種類は同じ |
| 廊下の突撃お化け | `Sp_Hallway (1)` の25.5で出現番号7を生成 | 61.5で戦闘開始、62でターゲット設定。時間制限は無効。終了地点には敵の終了・片付け用の衝突イベントがある | シャンデリアと群れのリーダーが接触して全体の死亡演出を開始。終了地点を通るだけでも敵は消える |
| 廊下の指揮者 | 同じレールの65.1で出現番号5を生成 | 73.2で戦闘開始、74で停止。制限100秒。終了通知で再発進 | 上下の引き出しを封じ、配下の群れの体力が0になると指揮者が撃破を確定 |
| 踊り場の蜘蛛 | 通常ルートの `Sp_Odoriba` に配置済み | 34〜38.5で速度変更、38.5で注視変更、38.8の `Stop_Spider` が停止・登場を起動。蜘蛛自身が攻撃と死亡を管理 | `SpiderController` の死亡演出完了通知。コースター出口は44へ合流して停止地点を通らない |
| 螺旋階段の肖像画 | `rasenkaidan/Portrait Stealth` | StageSpline の開始欄に Portrait Stealth を指定すると直接開始。通常は Sp_Odoriba の終端で同じワゴンが乗り換わる | Travel Distance の実走距離で後半戦へ移行 |

### 階段から試すとき

StageSpline の Start Spline Controller に Hierarchy の Portrait Stealth をドラッグして Play。Start Offset は階段上の開始距離、区間中の速度は Spiral Stealth Encounter の Ride Speed で決まる。通常の進行を試す場合は開始欄を元のレールへ戻す。

Floating Portrait の Spiral Portrait Patrol で上下の移動速度と折り返しの待ち時間を調整する。Warning Range と Danger Range は乗客との高低差（m）。音は接近して Warning Range に入った時に一度鳴り、遠ざかる間は鳴らない。警告から発見範囲までは、初期設定で (7 − 1.5) ÷ 1 = 5.5秒。

### 部品を用途から探す

| 用途 | 部品 | 現シーンでの使い方 |
| --- | --- | --- |
| 地点で一度処理を呼ぶ | `GimmickSpline`、`CartHitter`、`HitReceiverController` | 親のレール上にマーカーを配置し、トロッコの衝突で Inspector の On Hit に登録した処理を呼ぶ。再通過時の多重起動防止は受け側で扱う |
| 区間の進捗を得る | `GimmickSplineRange` | 入口と Pair の2点で区間を指定。進入・区間中の0〜1・退出を通知。寝室の戦闘カメラの有効区間は13〜44.5。停止中は距離による進捗も止まる |
| 出現・戦闘開始・終了 | `GimmickSplineBattle`、`BattleData`、`BattleManager` | 出現と戦闘開始を別の衝突に割り当てる。Spawn Ids は EnemySpawnManager の出現設定の添字。Battle Time は戦闘開始後の秒数。現在の共通戦闘は同時に1件 |
| 止める・動かす | `GimmickSplineStop` | ミニお化け、指揮者、分岐、口の扉、蜘蛛で使用。StopHit が進入速度を記憶し、戦闘終了などから Move を呼ぶ |
| 区間内で加減速 | `GimmickSpeedChanger`、`GimmickSpeedChangeHamada` | 前者は寝室・廊下などの通常速度と目標速度の間を補間。後者は蜘蛛の前後で、進入時の実速度から目標値へ補間する |
| 乗車視点と戦闘視点を切り替える | `GimmickSplineSetBattleCamera`、`GimmickSplineSetFPSCamera` | Range の進入で戦闘カメラ、退出で乗車カメラ。廊下74.21には乗車視点への明示的な切り替えもある |
| 注視先を決める・動かす・戻す | `GimmickSplineSetLookTarget`、`GimmickSplineMoveLookTarget`、`GimmickSplineResetCameraOrientation` | 寝室・廊下で敵へ視線を誘導。踊り場の部屋では区間進捗に応じて注視先自体を別スプライン上で動かす |
| 分岐・合流 | `Bunki`、`GimmickSplineSwitchPoint` | `Sp_Bunki` は2.33で停止、2.67に選択部品、2.87に切替点。各出口から次のレールへ接続。コースター出口の合流は専用の `RollerCoasterStageEntry` が担当 |
| 扉・演出・霧 | `GimmickSplineAnimPlayer`、`GimmickSplineFogSetter`、各扉の受信処理 | 寝室20.4・廊下56.5に Animator のトリガー。分岐の各出口とコースター入口で霧を区間変化。寝室の呪文待ちは実行時に追加する `BedroomDoorSpellGate` |

単体出現用の `GimmickSplineEnemySpawn`、一時オブジェクト生成用の `GimmickSplineCreateObject`、`GimmickSplineCameraShake`、`GimmickSplineSwitchPointTeleport` はコードがあるが、今回の保存済みシーンにこれらのコンポーネントの配置はなかった。寝室の旧カメラ区間など、Hierarchy で無効な配置も残っている。

### 次の接近戦へ流用する場合

- 出現地点を「図鑑を調べ始められる地点」、その先の衝突地点を「まだ生きていれば気づかれる地点」として使える。既存の BattleStart はその時点で敵全体の戦闘行動を開始するため、待機中の弱点受付と発見時の攻撃を分ける必要がある。
- 距離を期限にする場合、途中で StopHit を呼ぶと発見地点に届かない。速度も調査時間に影響する。秒数を固定する場合は BattleTime の起算地点を決める。分岐する場合は、各ルートで実際に通る地点に終了条件を置く。
- 指揮者は複合条件、蜘蛛は固有の状態遷移、肖像画は区間の踏破で進む。全遭遇を新仕様の対象とし、これらの弱点・失敗条件は個別に決める。一時的な汚れとクリア後の大全イラストの表示は次工程。

## まず開くもの

| Unity の Project 内の場所 | 確認する内容 |
| --- | --- |
| `Assets/Main/Main_Game_Scene_Alpha.unity` | 走行・戦闘カメラ・敵出現と戦闘開始をまとめて追える既存例。保存値の `Start Offset` に 60 の上書きがあるので、冒頭から確認するときは複製側で開始位置を調整する。 |
| `Assets/Arai/Scene/Stage_MultiSwitchSplineGimmick.unity` | 分岐用の参照シーン。個々の `Switch Point` の切替先が埋まっているか確認して使う。 |
| `Assets/Arai/Prefabs/Stage` | 走行・停止・分岐・視線変更などの設定済み Prefab。シーンに配置したインスタンスで参照を割り当てる。 |

作業を試すときはシーンを複製し、Prefab のフィールドをシーン側で調整します。以下のフィールド名は Inspector 表記に寄せています。必要に応じて括弧内の C# 名で検索できます。

## 1. トロッコを走らせる

1. `StageSpline.prefab` と `TrokkoController.prefab` を置く。 `StageSpline` の `Cart` にトロッコの `CartController` を割り当てる。StageSpline の Prefab 原本ではこの参照は空。
2. `StageSpline` 配下の `SplineController2` を選択し、その `Spline` に登録されている `SplineContainer` を確認する。Scene ビューでスプラインのノットを編集し、先頭から終点までの向きと高さを整える。分岐先は `SplineController.prefab` を使って別の Container に分ける。走行は Container の先頭スプラインを評価する。
3. `StageSpline` の `Start Spline Controller` に開始ルート、`Start Offset` にルート先頭からの開始位置、`Start Speed` に走行開始速度を設定する。最小確認なら開始位置 0、速度 1。Play 開始時にこの位置へ移動して走り出す。
4. 終端で先頭へ戻すなら、そのルートの `SplineController2 > Loop Flag` を有効にする。形状も滑らかにつなぎたい場合はスプラインの閉じ方と始終端を確認する。

**位置指定の読み方**  
`Start Offset`、`Gimmick Point`、`Switch Offset` は、それぞれのルート上での距離相当値です。内部では「値 ÷ スプライン全長」で 0〜1 の評価値に変換します。例えば全長 40 のルートで 10 を指定すると評価値は 0.25 です。厳密な等距離変換ではないため、カーブを編集したら Scene ビューで実位置を見直します。

`CartController > Speed` は `Awake` で復帰用の `BaseSpeed` に保存され、走行開始時には `StageSpline > Start Speed` が現在速度を上書きします。通常速度を統一したい場合は両方を揃えます。分岐時のレール間移動速度は `CartController > Switch Speed` です。

## 2. 通過イベントを置く

**トロッコの Collider → CartHitter → ギミックの HitReceiverController → On Hit → 実行するメソッド**

1. ギミック Prefab を、発火させたい `SplineController2` の子孫に置く。 `GimmickSpline` は親を検索して所属ルートを決める。
2. `Gimmick Point` を設定し、Scene ビューで発火用 Collider の位置を見る。基底クラスがスプライン上へ配置するタイプでは、この欄を調整する。
3. 当たり判定用 GameObject の `HitReceiverController > On Hit` に、実行先のコンポーネントとメソッドを設定する。 `Switch(HitData)` や `StopHit(HitData)` は Dynamic の項目を使う。引数のない `Play()` などは通常の項目を選ぶ。
4. `CartHitter` は `OnCollisionEnter` を使う。既存 Prefab と同じく `Is Trigger` をオフにし、衝突相手の Collider と受信コンポーネントの GameObject、トロッコ側の Rigidbody、レイヤー同士の衝突設定を確認する。トロッコを必要とするメソッドは受信データから `CartController` を取得する。

| やりたいこと | Prefab / コンポーネント | 設定する欄と接続 |
| --- | --- | --- |
| 別ルートへ分岐 | `SwitchPoint` / `GimmickSplineSwitchPoint` | `Target Spline Controller` に切替先、`Switch Offset` に切替先での合流位置、`On Hit → Switch(HitData)`。 `Teleport` オンで即座に位置と向きを移し、オフで合流地点まで直線移動する。 |
| 一時停止・再開 | `Stop` / `GimmickSplineStop` | `On Hit → StopHit(HitData)` で進入速度を覚えて 0 にする。戦闘終了などから同じ Stop の `Move()` を呼ぶと進入速度へ戻る。 |
| 区間で加速・減速 | `SpeedChange` / `GimmickSpeedChanger` | 同じレールの異なる地点に Range のペアを置く。 `Normal To Target` と `Target To Normal` にそれぞれ担当する入口を指定。 `Target Speed` と通常速度を設定する。 `Use Base Speed` オン時はトロッコの `BaseSpeed` を使用。 |
| アニメーション | `PlayAnim` / `GimmickSplineAnimPlayer` | `Animator` と Animator Controller の Trigger 名を指定し、`On Hit → Play()`。 |
| オブジェクト生成 | `GimmickSplineCreateObject` | `Prefab`、`Instantiate Transform`、`Destroy Timer` を指定し、`On Hit → Create(HitData)`。生成位置・向きは指定した Transform を使う。 |
| 敵を単独で出現 | `GimmickSplineEnemySpawn` | `Enemy Manager` と `Spawn Id` を設定し、`On Hit → Spawn(HitData)`。番号に対応する敵Prefab・経路・出現位置は `EnemySpawnManager` 側で設定する。 |

`Range` は入口の衝突で `EnterRange(HitData)` を実行し、その時点のトロッコ位置から `Pair` の地点までの進捗を毎フレーム通知します。出口判定は位置の比較です。入口と出口を同じルート上の別地点に置き、ペア参照を埋めてから Play します。停止や速度変更の発火順を分かりやすくするため、最初の確認では発火地点を離して配置します。

## 3. カメラを切り替える

1. 描画用 Camera に `CinemachineBrain` を用意し、`CameraManager > Brain` に登録する。 `Camera List` に通常用と戦闘用の `CinemachineCamera` を登録し、各 Name を **`FPSCamera` / `BattleCamera`** にする。コードはリストの Name で検索する。追従・画角は各 Cinemachine Camera、切替時のブレンドは Brain を確認する。
2. `SetBattleCamera` を対象レール配下に置き、子の Range で入口・出口を決める。 `GimmickSplineSetBattleCamera > Range` が進行方向側の入口を指し、その入口の `Pair` が出口を指すことを確認する。入口から区間内に入ると戦闘カメラ、区間外へ出ると通常カメラへ切り替わる。実際の切替地点は子 Range の値で決まる。
3. 戦闘カメラの視線を演出するなら、戦闘用 `CinemachineCamera` に `CameraLookTargetChanger` があることを確認する。 `LookTarget` の `Target` に見せたい GameObject、`Duration` に視線変更の時間を指定し、`On Hit → SetLookTarget()`。元の向きに戻したい地点には `ResetCameraOrientation` を置き、`On Hit → Reset()`。この Reset は戦闘カメラの向きを戻す操作で、通常カメラへの切替は Range の退出で行う。
4. カメラ登録だけを切り分けたい場合は、`CameraManager` のデバッグ入力 P（戦闘）／O（通常）を Play 中に確認する。切替は対象の Priority を 10、リスト内の他カメラを 0 にする。

現行の `GimmickSplineCameraShake.Shake()` はカメラ呼び出しがコメントアウトされています。 `GimmickSplineSwitchPointTeleport` も内部では即時移動を指定していません。即時分岐の設定箇所は通常の `SwitchPoint > Teleport` です。

## 4. 戦闘で止めて、終わったら発進させる

以下は2戦目などの停止戦闘に使う構成。寝室1戦目は出現地点の `BedroomMiniGhostApproach.BeginApproach` と発見地点から同じインスタンスへの `ReachDetectionPoint` を使う。調査時間は両マーカー間の距離と走行速度で決まり、BattleData は群れの出現番号だけを供給する。

1. シーンの `BattleManager` に `Active Enemy Manager` を割り当て、`EnemySpawnManager` が存在することを確認する。
2. `BattleData` に制限時間の有無・秒数と `Spawn Ids` を設定する。各番号は `EnemySpawnManager` の出現設定を指し、そこからPrefab・経路・出現位置が決まる。
3. 手前の発火地点で `GimmickSplineBattle > Battle Data` に上のデータを指定し、`On Hit → SpawnStart()` で敵を出す。後ろの発火地点から `BattleStart()` を呼ぶ。停止用 `StopHit(HitData)` も配線し、停止したせいで戦闘開始地点に届かなくならないよう、戦闘開始と停止を同じ `On Hit` に登録するか、走行順を調整する。
4. **`BattleStart()` を呼ぶ側**の `On Finish Battle` に、停止に使った `GimmickSplineStop.Move()` を登録する。敵が全滅した場合も制限時間が切れた場合も、この終了イベントが呼ばれる。戦闘カメラ区間の出口は、再発進後に抜ける位置へ置く。

## 5. Play Mode で確認する順番

| 症状 | 最初に確認する欄 |
| --- | --- |
| 出発しない | `StageSpline` の `Cart` と `Start Spline Controller`、Container の全長、開始位置・速度。Console に参照エラーが出ていないか。 |
| 通過しても発火しない | ギミックの親ルート、`Gimmick Point`、Collider の位置と Trigger、Rigidbody・衝突レイヤー、`On Hit` の参照先。開始位置が発火地点より先になっていないか。 |
| 分岐先で止まる | `Target Spline Controller`、`Switch Offset` が切替先の全長内か、`Switch Speed` が正か、現在速度が 0 になっていないか。 |
| カメラが戻らない | `Camera List` の名前、Range の入口と Pair、出口が実際に通るレール上にあるか。 |
| 戦闘後に発進しない | `SpawnStart()` が先に呼ばれたか、`BattleStart()` 側の `On Finish Battle` が停止に使った Stop の `Move()` を指すか。 |

順番は「走る → 1個のイベントが発火する → 分岐・カメラ区間を通る → 戦闘後に再発進する」。複数の演出を置くときも、最初の段階から順に通すと止まった箇所を絞れます。

## 実装を確認する場所

- 走行とルートの初期化 [StageSpline.cs](../Arai/Script/Trokko/StageSpline.cs) / [CartController.cs](../Arai/Script/Trokko/CartController.cs)
- 衝突と位置指定 [CartHitter.cs](../Arai/Script/Trokko/CartHitter.cs) / [HitReceiverController.cs](../Hamada/Scripts/Hit/HitReceiverController.cs) / [GimmickSpline.cs](../Arai/Script/Gimmick/GimmickSpline.cs)
- 区間・カメラ [GimmickSplineRange.cs](../Arai/Script/Gimmick/GimmickSplineRange.cs) / [CameraManager.cs](../Hamada/Scripts/Camera/CameraManager.cs)
- 戦闘の開始と終了 [BattleManager.cs](../Arai/Script/Battle/BattleManager.cs)

