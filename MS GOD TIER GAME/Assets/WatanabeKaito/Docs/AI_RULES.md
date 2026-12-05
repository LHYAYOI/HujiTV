# AI開発運用ルール（MS GOD TIER GAME）

ルール本体: Assets/WatanabeKaito/Docs/AI_RULES.md

作業ログ: Assets/WatanabeKaito/Docs/Logs/[ブランチ名（/は_に置換）].md

過去ログ: Assets/WatanabeKaito/Docs/Logs/Archive/[ブランチ名（/は_に置換）]_archive.md（通常時は読まず、過去経緯の調査が必要な時のみ参照）

パスはすべて Unity プロジェクトルート基準。

## 1. 作業開始・終了（新規チャット必須）

開始時: git branch --show-current で現在ブランチを確認し、本ファイルと該当ブランチの作業ログ（未作成なら新規作成）を読む。git status --short --branch、git fetch、追跡先とのコミット/ファイル差分を可能な範囲で確認（失敗時は理由と未確認範囲を報告）。

報告区分: 「確認済み事実」「ユーザーの動作確認報告」「未確認事項」「提案」を明確に区別する。

終了時: 該当ブランチの作業ログの最終作業・確認結果・未完了事項を更新する（他ブランチのログは編集しない）。

ログ整理: 該当ブランチの作業ログの作業履歴は直近3〜5件に保ち、古い履歴は Assets/WatanabeKaito/Docs/Logs/Archive/[ブランチ名（/は_に置換）]_archive.md へ移動する（ログ更新・アーカイブ移動は事前承認不要）。ただし「未完了事項」「継続中の引き継ぎ・複製ファイル一覧」はアーカイブせず作業ログ上部に残す。

## 2. プロジェクト概要・環境
- **環境**: Unity `6000.3.23f1` / C# / URP `17.3.0` / New Input System `1.20.0` / Unity Transport `2.7.4`（正確値は `ProjectSettings/ProjectVersion.txt`, `Packages/manifest.json`, `Packages/packages-lock.json` を参照）。
- **担当**: 敵実装（ミニオバケ、イベント群れお化け、指揮者オバケ、通常群れお化け、カギオバケ、壁オバケ）、スプライン調整（敵出現/削除/追加動作タイミング、カメラ制御、プレイヤー速度）、シーン制御（トランジション含む）、サウンド管理、設定UI。

## 3. 命名規則（C# / Unity）
| 対象 | 規則 | 例・補足 |
| :--- | :--- | :--- |
| ローカル変数・引数 | `camelCase` | `moveSpeed`, `targetPos` |
| `static` フィールド | `g_camelCase` | `g_gameSpeed`, `g_totalScore` |
| メンバー変数 | `m_camelCase` | `m_moveSpeed`（`[SerializeField]` 含む） |
| 定数 (`const` / `static readonly`) | `UPPER_SNAKE_CASE` | `PLAYER_HEIGHT`, `SCREEN_SIZE` |
| `enum`（型名・要素名） | `UPPER_SNAKE_CASE` | `MINI_GHOST_STATE_TYPE` / `IDLE, // 待機`（各要素に役割コメント必須） |
| `bool` | 末尾 `Flag`（`is～` 禁止） | `m_stopFlag`, `stopFlag`, プロパティは `StopFlag` |
| メソッド / プロパティ | `PascalCase` | `UpdatePlayer`（動詞） / `MoveSpeed` |
| インターフェース | `IPascalCase` | `IDamageable`, `IInteractable` |
| クラス・構造体・CSファイル名 | `PascalCase`（完全一致） | `MiniGhostEnemy` / `MiniGhostEnemy.cs` |

## 4. 変更権限・安全ルール
- **基本範囲**: `Assets/WatanabeKaito/` 配下のみ。担当機能（サウンド・敵スポーン等）の専用構成の追加/削除/入替/上限設定と、軽量で拡張しやすい選択UIの実装は許可。
- **事前相談が必須**:
  - `Assets/hatake/` 配下（原則変更禁止・調査のみ可）および他メンバーのコード
  - チーム共通 Scene / Prefab、共有設定（`ProjectSettings/`, `Packages/`）
  - 担当フォルダ内でも他メンバーから参照される資産（事前に影響調査）
- **hatake 側の変更が必要な場合**: 変更が大きい・担当側での管理/設計に利点がある場合は、必要分のみ `Assets/WatanabeKaito/` へ複製し専用版にする案を優先検討。複製時は元パス・複製時 Git 状態・独自変更点を該当ブランチの作業ログに記録し、クラス名または名前空間と `.meta` の GUID を分け既存参照を無断置換しない。

## 5. Unity MCP・エディタ操作
- **MCP 優先**: 現在開いている Scene の Hierarchy / Inspector / Console の実状態を確認してから回答する。
- **変更前承認**: スクリプト・Scene・Prefab・アセット変更前に「変更対象一覧」と「作業手順」を提示し承認を得る（該当ブランチの作業ログ / 過去ログの更新・履歴移動は例外として事前承認不要）。
- **禁止事項**: Scene の自動保存（ユーザーが目視確認後に手動保存）、調査目的での Scene/Prefab 再保存、同一プロジェクトの別 Unity プロセス起動。
- **既知の無害エラー**: Console の URP `ReadonlyMaterialConverterTests` 関連 `has no meta file, but it's in an immutable folder`（10件）は Windows パス長由来のため実装エラー扱いしない。

## 6. 実装方針
- 入力は **New Input System** のみ（旧 `UnityEngine.Input` 禁止）。描画周りは **URP** 前提。
- 疎結合にし、調整値は `ScriptableObject` や `[SerializeField]` で Inspector から調整可能にする。
- 削除候補は C# 参照だけでなく Scene / Prefab / ScriptableObject の GUID 参照と実行時ロード（`Resources` 等）を確認。移動・リネーム時は `.meta` と GUID を維持。
- 目的外の既存コード整形・既存コメント削除をしない。
- 変更後はコンパイル結果や Console エラー0件等を確認し、実施内容と未確認範囲を報告（静的調査のみを実機・Play Mode 確認済みと記載しない）。

## 7. Git 運用
- **実行可能**: `git branch --show-current`, `git status`, `git diff`, `git log`, `git fetch` のみ（upstream の無断設定禁止）。
- **実行禁止**: `commit`, `push`, `pull`, `merge`, `rebase`, `stash`, `reset`, ブランチ操作（同期・履歴確定・別PC共有はユーザー実施）。
- 未コミット変更・未追跡ファイル・ローカル Unity Pipeline 由来の `Packages/manifest.json` / `packages-lock.json` 差分は上書き・編集・破棄・巻き戻ししない。