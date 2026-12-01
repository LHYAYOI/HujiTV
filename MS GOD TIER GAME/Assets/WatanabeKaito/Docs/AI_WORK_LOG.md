# AI作業ログ（MS GOD TIER GAME）

運用ルール本体は `Assets/WatanabeKaito/Docs/AI_RULES.md`、過去履歴は `Assets/WatanabeKaito/Docs/AI_WORK_LOG_ARCHIVE.md` を参照する。
すべてのパス記載は Unity プロジェクトルート（`Assets`・`Packages` がある階層）基準とする。

---

## 現在の状態
- **最終更新日時**: 2026-12-01 09:25 (JST)
- **現在のブランチ**: `MS-177/Fix/KeyGhost`
- **最新コミット**: `f57ab96 壁オバケのプレイヤーへのダメージ追加`
- **Unity 環境**: `6000.3.23f1` / 開いている Scene: `Assets/WatanabeKaito/Scenes/Kaito_BunkiScene.unity`（`isDirty: true`・未自動保存、ユーザー確認後に手動保存予定）

---

## 最終作業・確認結果・未完了事項

### 最終作業
- `door4` ロック解除後、ドア手前の見上げ位置で停止してドアが開く様子を見せてから発進するシーケンスを実装:
  - `Room4DoorUnlockController.cs`:
    - `m_autoOpenByDistanceFlag = false` を追加し、接近だけで停止前に開き始めないように変更。
    - `m_openStartDelay = 0.3f`・`m_moveAfterOpenDelay = 0.4f`・`ExitDoorSequenceCoroutine`・`FindClosestSplineOffset` を追加。
    - `OnExitSwitchHit` 発動時に「滑らか減速停止 → `0.3秒` 待機 → `door4` ゆっくり開放（`2.5秒`）完了待ち → `0.4秒` 待機 → `Sp_Room4_Exit` の最寄りオフセットへ切替＆`0 → m_roomCartSpeed` 加速発進」の順で進行。
  - `Kaito_BunkiScene.unity`（未自動保存）:
    - `Sp_Room/Door4ExitSwitch` を `50.0m → 49.0m` へ移動（`1.0秒` の減速滑走により `LookTarget (6)` 見上げ位置の `d ≈ 50.0m` で完全停止）。
    - `Room4/Sp_Room4_Exit` の始点を `49.5m` 付近まで延長し、`ResetCameraOrientation` を `2.0m` へ再配置。
    - `Room4/Door4UnlockController` に `m_autoOpenByDistanceFlag = false`、`m_openStartDelay = 0.3`、`m_moveAfterOpenDelay = 0.4` を設定。

### 確認済み事実
- Unity コンパイル・Console 状態:
  - `script.recompile_status`: `status: completed`、`compilationFailed: false`、`errors: []`
  - `console.status`: `consoleErrors: 0`（新規エラーなし）
- 参照・値確認:
  - `Door4ExitSwitch = 49.0m` `(-0.71, -0.75, -99.33)`、`Sp_Room4_Exit` 全長 `8.21m`、`ResetCameraOrientation = 2.0m` `(-0.20, -0.75, -97.16)`。
  - `Kaito_BunkiScene.unity` は `isDirty: true`（未自動保存）。他メンバー領域は一切未変更。

### ユーザーの動作確認報告
- ロック解除後、`door4` の手前（プレイヤーがドアを見上げる位置）で停止し、ドアが開く様子を見せてから移動したいとの要望。

### 未完了事項・未確認事項
- Play Mode での `door4` 手前停止位置・見上げ画角・開放演出・発進〜ドア先停止の一連確認。
- ユーザーによる `Kaito_BunkiScene.unity` の目視確認および手動保存（現在 `isDirty: true`）。

---

## 複製管理一覧
`Assets/hatake/` 等から `Assets/WatanabeKaito/` 配下へコードを複製した場合、元ファイルのパス・複製時の Git 状態・独自変更点を記録する。

| 複製先パス | 元ファイルパス | 複製時の Git 状態 | 独自変更点 |
| --- | --- | --- | --- |
| `Assets/WatanabeKaito/Materials/Enemy/ghost/Key/EM_hokori_KeyBook.mat` | `Assets/Desingners/Particles/Mat/hokori/EM_hokori01.mat` | `MS-177/Fix/KeyGhost` (`f57ab96`) | `_EmissionColor` / `_EdgeColor` を `KeyGhostBook` の金・黄色系へ変更 |
| `Assets/WatanabeKaito/Prefabs/Enemy/Particle/Ghost_hokori_KeyBook.prefab` | `Assets/WatanabeKaito/Prefabs/Enemy/Particle/Ghost_hokori_M01.prefab` | `MS-177/Fix/KeyGhost` (`f57ab96`) | 子 `Smoke` のマテリアルを `EM_hokori_KeyBook.mat` へ差替 |

---

## 作業履歴（直近 5 件・古い履歴は `AI_WORK_LOG_ARCHIVE.md` へ移動済み）

### 2026-12-01 09:25 (JST) — door4 ロック解除後のドア前停止・開放演出→発進シーケンス実装
- **ブランチ**: `MS-177/Fix/KeyGhost`（`f57ab96`）
- **実施内容**:
  - `Room4DoorUnlockController.cs` に距離自動開放切替（`m_autoOpenByDistanceFlag = false`）・`m_openStartDelay = 0.3f`・`m_moveAfterOpenDelay = 0.4f`・`ExitDoorSequenceCoroutine`・`FindClosestSplineOffset` を実装。
  - `Kaito_BunkiScene.unity` の `Sp_Room/Door4ExitSwitch` を `49.0m` へ移動、`Sp_Room4_Exit` 始点を `49.5m` 付近まで延長、`Door4UnlockController` の設定を更新（Scene 未自動保存）。
- **検証結果**:
  - 再コンパイル成功（`compilationFailed: false`、`errors: []`）、Console エラー 0 件、設定反映確認済み。
- **未確認事項**:
  - Play Mode でのドア前停止位置・開放演出・発進挙動の確認および `Kaito_BunkiScene.unity` の手動保存。

### 2026-11-30 18:53 (JST) — 部屋突入時・Sp_Room 合流時の減速およびガクつき解消
- **ブランチ**: `MS-177/Fix/KeyGhost`（`f57ab96`）
- **実施内容**:
  - `Kaito_BunkiScene.unity` の `TrokkoController.m_switchSpeed` を `1.0 → 2.0` へ変更。
  - `Sp_Bunki_Door1/SwitchPoint`（`9.71m`）・`Sp_Bunki_Door2/SwitchPoint`（`7.49m`）および `Room4/Sp_Bunki_Door1 (1)/SwitchPoint`（`offset = 12.58m`）・`Sp_Bunki_Door2 (1)/SwitchPoint`（`2.25m`, `offset = 4.05m`）の接合ギャップを解消（Scene 未自動保存）。
- **検証結果**:
  - Console エラー 0 件、接合ギャップ `0.01〜0.06m` への縮小を確認済み。
- **未確認事項**:
  - Play Mode での部屋突入〜`Sp_Room` 合流の滑らかさ確認および `Kaito_BunkiScene.unity` の手動保存。

### 2026-11-30 18:36 (JST) — カギオバケ正面停止の滑らか減速停止化およびトリガー位置 1.0m 手前調整
- **ブランチ**: `MS-177/Fix/KeyGhost`（`f57ab96`）
- **実施内容**:
  - `Room4DoorUnlockController.cs` に `m_stopDecelerationDuration = 1.0f` を追加し、減速停止・再加速を単一コルーチンで一元管理。
  - `TimedSplineStop.cs` を減速完了後の 10 秒カウントおよび減速中撃破時の即再加速へ対応。
  - `Kaito_BunkiScene.unity` の `Sp_Room` 停止トリガー 4 箇所を `8.5m / 16.5m / 25.7m / 35.8m` へ調整（Scene 未自動保存）。
- **検証結果**:
  - 再コンパイル成功（`compilationFailed: false`、`errors: []`）、Console エラー 0 件、設定反映確認済み。
- **未確認事項**:
  - Play Mode での減速感・最終停止位置の確認および `Kaito_BunkiScene.unity` の手動保存。

### 2026-11-30 18:13 (JST) — カギオバケ部屋内のトロッコ速度管理（調整可能）および停止解除時の 0→部屋内速度 加速実装
- **ブランチ**: `MS-177/Fix/KeyGhost`（`f57ab96`）
- **実施内容**:
  - `Room4DoorUnlockController.cs` に `m_roomCartSpeed = 2.0f`・`m_resumeAccelerationDuration = 1.5f`・`OnEnterRoomHit`・`StopCart`・`AccelerateCartToRoomSpeed` を追加。
  - `TimedSplineStop.cs` を `Door4UnlockController` 経由の停止・`0 → m_roomCartSpeed` 滑らか加速へ変更。
  - `Kaito_BunkiScene.unity` の `Sp_Bunki_Door1 (1)` / `Door2 (1)` `SwitchPoint` へ `OnEnterRoomHit` を接続、競合 `SpeedChange` を非アクティブ化、および `Sp_Bunki_Door1`〜`3/SpeedChange/range tn` の Collider 無効化・手前調整を実施（Scene 未自動保存）。
- **検証結果**:
  - 再コンパイル成功（`compilationFailed: false`、`errors: []`）、Console エラー 0 件、設定反映確認済み。
- **未確認事項**:
  - Play Mode での部屋突入時の速度維持および停止解除後の加速感の確認、ならびに `Kaito_BunkiScene.unity` の手動保存。

### 2026-11-30 17:12 (JST) — お風呂・トイレのカギオバケ出現位置調整およびトイレフタ貫通修正
- **ブランチ**: `MS-177/Fix/KeyGhost`（`f57ab96`）
- **実施内容**:
  - `KeyGhostManager.cs` にフタ先行開放倍率（`m_lidOpenSpeedMultiplier = 1.4f`）を追加。
  - `Kaito_BunkiScene.unity` の `Key_Bath_SWN`（`m_moveTargetLocalOffset = (0, 1.90, 0)`）、`Key_Toilet_SWN`（`(-0.15, 1.30, 0.20)`）、`Key_Toilet_SWN/LidCenter`（`m_openAngle = -75`）を更新（Scene 未自動保存）。
- **検証結果**:
  - 再コンパイル成功（`compilationFailed: false`、`errors: []`）、Console エラー 0 件、変更値の反映を確認済み。
- **未確認事項**:
  - 修正後の Play Mode での見た目・非貫通確認および `Kaito_BunkiScene.unity` の手動保存。
