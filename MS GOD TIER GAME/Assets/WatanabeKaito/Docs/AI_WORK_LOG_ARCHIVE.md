# AI作業ログ アーカイブ（MS GOD TIER GAME）

運用ルール本体は `Assets/WatanabeKaito/Docs/AI_RULES.md`、最新の作業状態・直近履歴は `Assets/WatanabeKaito/Docs/AI_WORK_LOG.md` を参照する。
本ファイルは過去の作業履歴の保管用であり、通常時は読まず、過去経緯の調査が必要な時のみ参照する。
すべてのパス記載は Unity プロジェクトルート（`Assets`・`Packages` がある階層）基準とする。

---

## 作業履歴（アーカイブ）

### 2026-11-30 16:54 (JST) — カギオバケ仕様変更（KeyGhostBook 統一・常時出現・4 箇所 10 秒停止・撃破パーティクル・door4 解除＆ルート切替）
- **ブランチ**: `MS-177/Fix/KeyGhost`（`f57ab96`）
- **実施内容**:
  - `Ghost_hokori_KeyBook.prefab` / `EM_hokori_KeyBook.mat` を複製・金色調整し、`KeyGhostBook.prefab` へ割り当て。
  - `KeyGhostManager.cs`・`EnemySpawnManager.cs` を修正、`KeyGhostSpawnPoint.cs`（風呂両面対応の `m_addRotationChangeFlag` 付）・`TimedSplineStop.cs`・`Room4DoorUnlockController.cs` を新規作成。
  - `Kaito_BunkiScene.unity` の `EnemySpawnManager`（Index 6〜8）・`Key_Bath_SWN` / `Key_Toilet_SWN`（トイレフタ付） / `Key_Book_SWN`・`Sp_Room`（スクリーンショット指定の 4 箇所 `9.5m / 17.5m / 26.7m / 36.8m` 10 秒停止＆`50.0m` 出口切替）・`Room4`（`Door4UnlockController`・`Sp_Room4_Exit`）を設定（Scene 未自動保存）。
- **検証結果**:
  - 再コンパイル成功（`compilationFailed: false`、`errors: []`）、新規実装起因の Console エラー 0 件、全参照・イベント接続・他メンバー領域未変更を確認済み。
- **未確認事項**:
  - Play Mode での全 4 箇所の停止画角・挙動・演出の体感確認および `Kaito_BunkiScene.unity` の手動保存。

### 2026-11-30 02:11 (JST) — Develop マージ後の BattleCamera 重複による LookTarget カメラ回転不具合修正
- **ブランチ**: `MS-135/Feature/CrushingWallEnemy`（`6fe5819`）
- **実施内容**:
  - `CrushingWallEnemyScene.unity` の `CameraManager`（`"BattleCamera"`）参照を `TrokkoController.prefab` 側の正規 `BattleCamera` へ付け替え。
  - `TrokkoController` 配下に重複していた古いシーン追加オーバーライドの `BattleCamera` を削除（Undo 対応、Scene 未自動保存）。
- **検証結果**:
  - `TrokkoController` 配下のカメラが `FPSCamera` / `BattleCamera` の各 1 台のみとなり、`CameraManager.m_cameraList` の参照 ID と完全一致することを確認。Console エラー 0 件。
- **未確認事項**:
  - Play Mode での `LookTarget (1)` / `LookTarget (2)` カメラ回転確認および Scene の手動保存。

### 2026-11-29 21:32 (JST) — 壁オバケ曲がり角ワープ廃止（ステップ接近移動化）および距離連動シェイク実装
- **ブランチ**: `MS-135/Feature/CrushingWallEnemy`（`62ca07e`）
- **実施内容**:
  - `CrushingWallEnemy.cs` に停止地点（`m_firstStopPointT` / `m_secondStopPointT`）までのステップ接近移動と `ApproachToStopPosition` を追加。
  - ステップ停止時のカメラシェイクへプレイヤー距離に応じた減衰倍率を導入。
  - `ActiveEnemyManager.cs` の `MoveAllActiveCrushingWallsToStopPosition` を `ApproachToStopPosition` 呼び出しへ変更し、`CrushingWallEnemy.prefab` に `0.53` / `0.90` を設定。
- **検証結果**:
  - 再コンパイル成功（`compilationFailed: false`, `consoleErrors: 0`）。`CrushingWallEnemy.cs` の `CS0414` 警告 2 件も解消。
- **未確認事項**:
  - Play Mode での曲がり角接近演出・距離減衰シェイクの体感確認および Scene の手動保存。

### 2026-11-29 21:14 (JST) — 壁オバケ攻撃（右手→左手）インパクト演出実装
- **ブランチ**: `MS-135/Feature/CrushingWallEnemy`（`62ca07e`）
- **実施内容**:
  - `RideCameraEffectController` のユーザーによる削除を確認。
  - `wall_ghost_atk_clip` のボーン解析結果に基づき、`CrushingWallEnemy.cs` に右手（`2.50s`）・左手（`3.05s`）の 2 連インパクト演出（`CameraShake.VHShake`＋`CameraShake.KickRotation`＋パーティクル生成）を追加。
  - `CrushingWallEnemy.prefab` の `m_attackImpactParticlePrefab` に `EFF_WallGhostStepDust.prefab` を割り当て。
- **検証結果**:
  - 再コンパイル成功（`compilationFailed: false`, `consoleErrors: 0`）。`CrushingWallEnemyScene.unity` は未自動保存（`isDirty: true`）。
- **未確認事項**:
  - Play Mode での攻撃タイミング一致・シェイク／キック強度・パーティクル位置の確認。

### 2026-11-29 20:50 (JST) — ライド演出コンポーネント実装および SP_LongHallway テンポ・速度調整（A＋B）
- **ブランチ**: `MS-135/Feature/CrushingWallEnemy`（`62ca07e`）
- **実施内容**:
  - `Assets/WatanabeKaito/Scripts/Camera/RideCameraEffectController.cs` を新規作成し、`CrushingWallEnemyScene.unity` へ配置（速度連動 FOV・走行振動・カーブバンク・加減速ピッチ）。
  - `CrushingWallEnemy.cs` に壁激突時（`14.png`）の FOV パルス・カメラキック連動を追加。
  - シーン上オーバーライドで `Main Camera` の `DefaultBlend.Time` を `0.9`、`SP_LongHallway/LookTarget` 系を `1.2 / 1.0 / 1.2`、`SpeedChange (1)〜(4)` を第 1 チェイス `6.5` / 第 2 チェイス `8.0` へ調整（Scene は未自動保存）。
  - `CrushingWallEnemy.prefab` の `m_playerMoveSpeed`（`6.5`）・`m_stepSpeedMultiplier`（`2.1`）・`m_restartSpeedRampDuration`（`9.0`）を調整。
- **検証結果**:
  - 再コンパイル成功（`compilationFailed: false`, `consoleErrors: 0`）、他メンバー資産（`Assets/Arai/`, `Assets/Hamada/`, `Assets/hatake/`）未変更確認済み。
- **未確認事項**:
  - Play Mode での体感・酔いやすさ・チェイス距離感の確認および Scene の手動保存。

### 2026-11-29 19:57 (JST) — 壁オバケ砂煙パーティクルを下側のみ（増量維持）へ戻し
- **ブランチ**: `MS-135/Feature/CrushingWallEnemy`（`62ca07e`）
- **実施内容**:
  - `EFF_WallGhostStepDust.prefab` から `TopDust` / `LeftDust` / `RightDust` を削除し、`BottomDust` のみ（70 粒）へ更新。
  - `EFF_WallGhostCrashDust.prefab` から上・左右・中央要素を削除し、`BottomDust`（120 粒）＋`CrashDustPuff`（55 粒）の下側構成（計 175 粒）へ更新。
  - 生成位置オフセット（`CrushingWallEnemy.cs` / `CrushingWallEnemy.prefab`）は未変更。
- **検証結果**:
  - GUID・`CrushingWallEnemy.prefab` からの参照維持を確認。Console エラー 0 件、`CrushingWallEnemyScene.unity` は `isDirty: false`。
- **未確認事項**:
  - 下側のみ構成での Play Mode 確認は未実施。

### 2026-11-29 19:46 (JST) — 壁オバケ砂煙パーティクルの 4 辺（下・上・左・右）化および増量調整
- **ブランチ**: `MS-135/Feature/CrushingWallEnemy`（`62ca07e`）
- **実施内容**:
  - `EFF_WallGhostStepDust.prefab` を 4 辺構成（`BottomDust` / `TopDust` / `LeftDust` / `RightDust`、計約 190 粒）へ更新。
  - `EFF_WallGhostCrashDust.prefab` を 4 辺＋中央衝撃波構成（計約 490 粒）へ更新。
  - 壁本体実寸に合わせ `CrushingWallEnemy.cs` と `CrushingWallEnemy.prefab` のオフセットを更新（`(-0.25, 0, 1.75)` / `(-0.25, 0, 2.2)`）。
- **検証結果**:
  - 再コンパイル成功（`compilationFailed: false`、`consoleErrors: 0`）、GUID 維持、`CrushingWallEnemyScene.unity` は `isDirty: false`。
- **未確認事項**:
  - 4 辺化・増量後の Play Mode 確認は未実施。

### 2026-11-29 19:29 (JST) — 壁オバケのステップ移動・画面シェイク・砂煙パーティクル・激突演出実装
- **ブランチ**: `MS-135/Feature/CrushingWallEnemy`（`62ca07e`）
- **実施内容**:
  - `Assets/WatanabeKaito/Scripts/Enemy/CrushingWall/CrushingWallEnemy.cs` に一定間隔の移動→停止ステップ移動、停止時・激突時の `CameraShake` 連携、移動開始・停止・壁激突時の砂煙パーティクル生成、および `14.png` 最終突進時のスプライン終端激突判定を追加。
  - `Assets/WatanabeKaito/Materials/Enemy/Wall/WallGhostDust.mat`、`Assets/WatanabeKaito/Prefabs/Effect/EFF_WallGhostStepDust.prefab`、`Assets/WatanabeKaito/Prefabs/Effect/EFF_WallGhostCrashDust.prefab` を新規作成し、`Assets/WatanabeKaito/Prefabs/Enemy/CrushingWall/CrushingWallEnemy.prefab` へ割り当て。
- **検証結果**:
  - Unity 側で再コンパイル完了（`compilationFailed: false`、`consoleErrors: 0`）。
  - `CrushingWallEnemy.prefab` のパーティクル参照・URP シェーダー・`CameraManager` 配下の `CameraShake` 存在を Unity MCP で確認済み。
  - `CrushingWallEnemyScene.unity` は `isDirty: false`。
- **未確認事項**:
  - Play Mode での体感・見た目（ステップ間隔、シェイク強度、砂煙の位置とサイズ）の確認は未実施。

### 2026-11-29 18:19 (JST) — 作業開始時確認およびドキュメント整備
- **ブランチ**: `MS-135/Feature/CrushingWallEnemy`（`62ca07e`）
- **実施内容**:
  - `Assets/WatanabeKaito/Docs/AI_RULES.md` のスプライン担当詳細を反映（`AI_WORK_LOG.md` にのみ記載されていた「削除タイミング、追加の動きのタイミング、プレイヤーの速度調整」を統合）。
  - `Assets/WatanabeKaito/Docs/AI_WORK_LOG.md` に誤って入っていたルール本文を作業ログ用フォーマットへ整備。
- **検証結果**:
  - テキストドキュメント（`.md`）のみの変更。既存スクリプト・Scene・Prefab・`.meta`・`Packages/` は未変更。
- **未確認事項**:
  - コード・Scene 関連の詳細調査および Play Mode 確認は未実施。
