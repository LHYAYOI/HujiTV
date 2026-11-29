# AI開発運用ルール（MS GOD TIER GAME）

## 配置場所
- ルール本体: `Assets/WatanabeKaito/Docs/AI_RULES.md`
- 作業ログ: `Assets/WatanabeKaito/Docs/AI_WORK_LOG.md`
- すべてのパス記載は Unity プロジェクトルート（`Assets`・`Packages` がある階層）基準とする。

---

## 作業開始時（新しい会話でも必須）
- 最初に本ファイル `Assets/WatanabeKaito/Docs/AI_RULES.md` と `Assets/WatanabeKaito/Docs/AI_WORK_LOG.md` を読む。
- `git status --short --branch`、`git fetch`、追跡先とのコミット差分・ファイル差分を可能な範囲で確認する。失敗時は理由と未確認範囲を報告する。
- 既存の未コミット変更・未追跡ファイルを確認し、上書き・破棄しない。
- 報告時は「確認済み事実」「ユーザーの動作確認報告」「未確認事項」「提案」を明確に区別する。

---

## プロジェクト概要
- チーム共有の Unity ゲームプロジェクト **「MS GOD TIER GAME」**。
- 担当領域:
  - 敵の実装（ミニオバケ、イベント時の群れお化け、指揮者オバケ、通常群れお化け、カギオバケ、壁オバケ）
  - スプラインの調整（敵の出現タイミング、削除タイミング、追加の動きのタイミング、カメラ制御、プレイヤーの速度調整）
  - シーン制御（トランジションを含む）
  - サウンド管理
  - 設定画面の UI
- 開発環境:
  - Unity `6000.3.23f1` / C#
  - URP `17.3.0` / Input System `1.20.0` / Unity Transport `2.7.4`
  - 正確な構成は `ProjectSettings/ProjectVersion.txt`、`Packages/manifest.json`、`Packages/packages-lock.json` を参照する。

---

## 命名規則（C# / Unity）

### ローカル変数・引数
- ロワーキャメルケースで書く（例: `moveSpeed`, `targetPos`, `ansValue`）。
- できるだけ名詞で宣言する。

### 静的変数（`static` フィールド）
- ロワーキャメルケースで書き、先頭に `g_` をつける（例: `g_gameSpeed`, `g_totalScore`）。
- できるだけ名詞で宣言する。

### メンバー変数（フィールド）
- ロワーキャメルケースで書き、先頭に `m_` をつける（例: `m_moveSpeed`, `m_targetPos`）。
- `[SerializeField]` を付与するメンバー変数も `m_` プレフィックスをつける。
- できるだけ名詞で宣言する。

### 定数（`const` / `static readonly`）
- 全大文字のスネークケースで書く（例: `PLAYER_HEIGHT`, `SCREEN_SIZE`）。
- できるだけ名詞で宣言する。

### 列挙体（`enum`）
- 型名・要素名ともに全大文字のスネークケースで書き、各要素に役割を示すコメントを添える。

```csharp
public enum MINI_GHOST_STATE_TYPE // ミニお化けのステートタイプ
{
    NONE,
    IDLE,   // 待機
    SPAWN,  // 出現
    MOVE,   // 移動
    ATTACK, // 攻撃
    DYING   // 死亡
}
```

### ブール型（`bool`）
- 動詞または状態を表す語の後に `Flag` をつける（例: `m_stopFlag`, `stopFlag`, `m_deadFlag`）。
- `is～` 形式（例: `m_isStop`）は混在させない。プロパティで公開する場合も原則 `Flag` 末尾に統一する（例: `StopFlag`）。

### 関数名（メソッド名）
- パスカルケースで書く（例: `CalculateDistance`, `UpdatePlayer`）。
- できるだけ動詞で書く。

### プロパティ
- パスカルケースで書く（例: `MoveSpeed`, `MaxHp`）。

### インターフェース
- 先頭に `I` をつけたパスカルケースで書く（例: `IDamageable`, `IInteractable`）。

### 構造体・クラス名
- パスカルケースで書く（例: `PlayerController`, `CameraManager`）。
- できるだけ名詞で宣言する。

### C# スクリプトファイル名
- 定義するクラス名と完全一致するパスカルケースの名詞で書く（例: `PlayerController.cs`, `MiniGhostEnemy.cs`）。

---

## 変更権限
- 基本の作業範囲は `Assets/WatanabeKaito/` 配下とする。他メンバーのコードは調査可能だが、変更前に必ずユーザーへ相談する。
- `Assets/hatake/` 配下は原則変更禁止。チーム共通の Scene・Prefab の変更は事前相談する。
- `hatake` 側を変更する必要が生じた場合は、変更前にユーザーへ相談する。変更範囲が大きく担当側での管理・設計に利点がある場合は、必要なコードを `Assets/WatanabeKaito/` へ複製し、専用版として調整する案を優先検討する（ユーザー方針）。
- 複製を行う場合は必要な範囲に限定し、元ファイルのパス・複製時の Git 状態・独自変更点を `AI_WORK_LOG.md` に記録する。クラス名または名前空間と `.meta` の GUID を分け、既存参照を無断で置き換えない。
- 共有設定（`ProjectSettings/`、`Packages/` 等）の変更も事前相談する。担当フォルダ内であっても他メンバーから参照される資産は影響範囲を事前に調べる。
- 担当機能（サウンド設定や敵スポーン設定など）における専用構成への追加・削除・入れ替え・上限設定、およびそれらを扱う簡単な選択 UI の実装は許可されている。UI は分かりやすく軽量にし、後から変更・拡張しやすい構造にする。

---

## Unity MCP・エディタ操作ルール
- 調査には Unity MCP を優先活用し、現在開いている Scene の Hierarchy・Inspector の参照・Console ログの実状態を確認してから回答する。
- スクリプト・Scene・Prefab・アセットへ変更や書き込みを行う前に、必ず「変更対象の一覧」と「作業手順」を提示し、ユーザーの承認を得てから実行する。
- Unity エディタ上の操作を行った場合でも、Scene の自動保存（Save）は行わない。ユーザーが目視確認したうえで手動保存する。
- 既知の環境由来エラー: Console に出力される URP パッケージ内の `ReadonlyMaterialConverterTests` 関連 `has no meta file, but it's in an immutable folder` エラー（10件）は Windows のパス長制限由来の無害エラーであるため、自身の実装エラーとして扱わない。
- Unity で元プロジェクトを開いたまま、同じプロジェクトを別 Unity プロセスで起動・検証しない。調査目的で Scene や Prefab を再保存しない。

---

## 実装方針
- 入力処理は **New Input System**（`1.20.0`）を使用し、旧 `UnityEngine.Input` は使用しない。
- 描画・マテリアル・シェーダー周りは **URP 17.3.0** 前提で実装する。
- 設計は疎結合を意識し、ゲームバランスや演出の調整値は必要に応じて `ScriptableObject` や `[SerializeField]` で Inspector から調整できるようにする。
- 削除候補は C# からの呼び出しだけでなく、Scene・Prefab・ScriptableObject の GUID 参照と実行時ロード（`Resources` 等）を調べる。移動・リネーム時も `.meta` と GUID を維持する。
- 変更目的と無関係な既存コードのフォーマット整形や、既存コメントの削除を勝手に行わない。
- 変更後は目的に合った検証（Unity 側のコンパイル結果・Console エラー 0 件確認など）を行い、実施内容と未確認範囲を報告する。静的調査のみの結果を実機・Play Mode 確認済みとは記載しない。

---

## Git 運用
- AI エージェントは `commit`、`push`、`pull`、`merge`、`rebase`、`stash`、`reset` およびブランチ操作（作成・切替・削除等）を実行しない。同期・履歴確定はユーザーが行う。
- AI エージェントが実行できるのは状態確認・差分確認（`git status`, `git diff`, `git log`）と `git fetch` のみ。追跡先（upstream）がない場合は勝手に設定しない。
- ローカル環境専用の Unity Pipeline 導入に伴う `Packages/manifest.json` および `Packages/packages-lock.json` の差分が存在する場合でも、AI が勝手に編集・巻き戻しを行わない。
- 他者の変更を巻き戻したり、自動修正・整理に巻き込んだりしない。
- 作業終了時に `Assets/WatanabeKaito/Docs/AI_WORK_LOG.md` の最終作業・確認結果・未完了事項を更新する。別 PC への資料共有もユーザー自身の Git 操作で行う。