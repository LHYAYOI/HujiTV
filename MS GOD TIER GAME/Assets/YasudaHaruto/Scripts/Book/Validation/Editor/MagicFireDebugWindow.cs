using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace YasudaHaruto.BookValidation.Editor
{
    /// <summary>上画面の照準と発射処理を使い、タブレットなしで魔法を試す。</summary>
    public sealed class MagicFireDebugWindow : EditorWindow
    {
        private readonly List<MagicData> m_spells = new();
        private readonly HashSet<string> m_projectiles = new();
        private PlayerController m_player;
        private TargetSelector m_selector;
        private bool m_hasLauncher;
        private bool m_hasInstantManager;
        private Vector2 m_scroll;
        private bool? m_originalForce;
        private string m_lastCast;

        private const float NameWidth = 124f;
        private const float Gap = 8f;
        private const float RowHeight = 28f;

        [MenuItem("Tools/YasudaHaruto/Magic Fire Debug")]
        public static void Open()
        {
            var window = GetWindow<MagicFireDebugWindow>("魔法発射デバッグ");
            window.minSize = new Vector2(460, 270);
            window.Show();
        }

        private void OnInspectorUpdate() => Repaint();

        private void OnEnable() => EditorApplication.playModeStateChanged += OnPlayModeChanged;

        private void OnDisable()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            ReleaseSession();
        }

        private void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingPlayMode) ReleaseSession();
        }

        private void ReleaseSession()
        {
            if (m_originalForce.HasValue && m_selector && Application.isPlaying)
            {
                using var selector = new SerializedObject(m_selector);
                var force = selector.FindProperty("m_forceEnablePlayer2ForDebug");
                if (force != null)
                {
                    force.boolValue = m_originalForce.Value;
                    selector.ApplyModifiedPropertiesWithoutUndo();
                }
            }
            m_originalForce = null;
            m_player = null;
            m_selector = null;
            var server = BookNetworkServer.Instance;
            if (!server) return;
            server.SetDebugReticle(PLAYER_SLOT.PLAYER1, false);
            server.SetDebugReticle(PLAYER_SLOT.PLAYER2, false);
        }

        // 他担当の実行コードやキー設定を変更せず、現在のシーンの参照だけを読む。
        private void Refresh(PlayerController player)
        {
            m_player = player;
            m_spells.Clear();
            m_projectiles.Clear();
            m_lastCast = null;
            using var controller = new SerializedObject(player);
            m_selector = controller.FindProperty("m_targetSelector")?.objectReferenceValue as TargetSelector;
            m_hasInstantManager = controller.FindProperty("m_instantMagicManager")?.objectReferenceValue;
            var manager = controller.FindProperty("m_bulletManager")?.objectReferenceValue;
            var database = controller.FindProperty("m_magicDatabase")?.objectReferenceValue;
            m_hasLauncher = false;
            if (!manager || !database) return;

            using var data = new SerializedObject(database);
            var list = data.FindProperty("m_magicList");
            if (list == null) return;
            for (int i = 0; i < list.arraySize; i++)
            {
                if (list.GetArrayElementAtIndex(i).objectReferenceValue is MagicData spell)
                    m_spells.Add(spell);
            }
            m_spells.Sort((a, b) => a.MagicId.CompareTo(b.MagicId));

            // MagicBulletManager は DisplayName で弾を探す。未登録の行は誤発射を防ぐため無効化。
            using var launcher = new SerializedObject(manager);
            m_hasLauncher = launcher.FindProperty("m_bulletSpawnPoint")?.objectReferenceValue;
            var bullets = launcher.FindProperty("m_magicBulletPrefabList");
            if (bullets == null) return;
            for (int i = 0; i < bullets.arraySize; i++)
            {
                var prefab = bullets.GetArrayElementAtIndex(i).objectReferenceValue as MagicBulletController;
                if (prefab && prefab.GetMagicData())
                    m_projectiles.Add(prefab.GetMagicData().DisplayName);
            }
        }

        private void OnGUI()
        {
            var player = PlayerController.Instance;
            if (!Application.isPlaying || !player || !player.isActiveAndEnabled)
            {
                EditorGUILayout.HelpBox("上画面のゲームシーンを Play モードで起動してください。", MessageType.Info);
                return;
            }

            if (player != m_player)
            {
                ReleaseSession();
                Refresh(player);
            }

            if (GUI.Button(new Rect(position.width - 78, 5, 70, 22), "再読込"))
                Refresh(player);
            DrawPlayer2Toggle();

            if (m_spells.Count == 0)
            {
                EditorGUI.HelpBox(new Rect(8, 36, position.width - 16, 44),
                    "魔法データベースと弾の管理設定を確認してください。", MessageType.Warning);
                return;
            }

            // スクロールバーの有無にかかわらず、照準と発射ボタンの列をそろえる。
            float width = position.width - 34;
            float column = (width - NameWidth - Gap) * .5f;
            float second = NameWidth + column + Gap;
            EditorGUI.LabelField(new Rect(8, 34, NameWidth, 20), "照準", EditorStyles.boldLabel);
            EditorGUI.LabelField(new Rect(8, 58, NameWidth, 20), "軌道は自動", EditorStyles.miniLabel);
            EditorGUI.LabelField(new Rect(8, 82, NameWidth, 20), "狙っている相手", EditorStyles.miniLabel);

            using var paused = new EditorGUI.DisabledScope(EditorApplication.isPaused);
            bool active2 = m_selector && m_selector.IsPlayerActive(PLAYER_SLOT.PLAYER2);
            bool aimed1 = DrawAim(PLAYER_SLOT.PLAYER1, 8 + NameWidth, column, true);
            bool aimed2 = DrawAim(PLAYER_SLOT.PLAYER2, 8 + second, column, active2);

            var viewport = new Rect(8, 110, position.width - 16, position.height - 142);
            var content = new Rect(0, 0, width, RowHeight * m_spells.Count);
            m_scroll = GUI.BeginScrollView(viewport, m_scroll, content);
            for (int i = 0; i < m_spells.Count; i++)
            {
                var spell = m_spells[i];
                if (!spell) continue;
                float y = i * RowHeight;
                GUI.Label(new Rect(0, y, NameWidth, 25), new GUIContent(SpellName(spell), spell.name));
                bool instant = spell.CastType == MAGIC_CAST_TYPE.INSTANT;
                bool ready = instant ? m_hasInstantManager : m_hasLauncher && m_projectiles.Contains(spell.DisplayName);
                if (!ready)
                {
                    GUI.Label(new Rect(NameWidth, y, width - NameWidth, 25),
                        instant ? "即時魔法の設定なし" : "弾または発射位置が未設定");
                    continue;
                }
                DrawButton(new Rect(NameWidth, y, column, 25), PLAYER_SLOT.PLAYER1, spell, instant || aimed1);
                DrawButton(new Rect(second, y, column, 25), PLAYER_SLOT.PLAYER2, spell, active2 && (instant || aimed2));
            }
            GUI.EndScrollView();
            GUI.Label(new Rect(8, position.height - 28, position.width - 16, 23),
                EditorApplication.isPaused ? "一時停止中" : m_lastCast ?? "照準がないときは即時魔法のみ使用できます。", EditorStyles.helpBox);
        }

        private void DrawPlayer2Toggle()
        {
            var rect = new Rect(8, 6, position.width - 94, 20);
            if (!m_selector)
            {
                GUI.Label(rect, "照準の設定なし");
                return;
            }

            using var selector = new SerializedObject(m_selector);
            var force = selector.FindProperty("m_forceEnablePlayer2ForDebug");
            if (force == null)
            {
                GUI.Label(rect, "Player 2 のデバッグ設定なし");
                return;
            }

            bool enabled = GUI.Toggle(rect, force.boolValue, "Player 2 をデバッグ用に有効化");
            if (enabled == force.boolValue) return;

            // タブレットの接続状態には触れず、Play 中の強制有効フラグだけを変更する。
            m_originalForce ??= force.boolValue;
            force.boolValue = enabled;
            selector.ApplyModifiedPropertiesWithoutUndo();
            if (!enabled && BookNetworkServer.Instance)
                BookNetworkServer.Instance.SetDebugReticle(PLAYER_SLOT.PLAYER2, false);
            m_selector.SortTargets();
        }

        private bool DrawAim(PLAYER_SLOT slot, float x, float width, bool active)
        {
            using var disabled = new EditorGUI.DisabledScope(!active || !m_selector);
            string title = slot == PLAYER_SLOT.PLAYER1 ? "Player 1" : "Player 2";
            GUI.Label(new Rect(x, 34, width, 20), title, EditorStyles.centeredGreyMiniLabel);
            float value = m_selector ? m_selector.GetReticlePositionX(slot) : .5f;
            EditorGUI.BeginChangeCheck();
            value = EditorGUI.Slider(new Rect(x, 58, width, 18), value, 0f, 1f);
            if (EditorGUI.EndChangeCheck() && active && m_selector)
            {
                m_selector.SetReticlePositionX(slot, value);
                if (BookNetworkServer.Instance)
                    BookNetworkServer.Instance.SetDebugReticle(slot, true);
            }

            var target = active && m_selector ? m_selector.GetSelectedTarget(slot) : null;
            // 同じ名前の Target が複数ある場合も、敵本体の名前で見分けられるようにする。
            var ghost = target ? target.GetComponentInParent<MiniGhostEnemy>() : null;
            string name = !active ? "無効" : ghost ? ghost.name.Replace("(Clone)", "") : target ? target.name : "照準なし";
            GUI.Label(new Rect(x, 82, width, 20), new GUIContent(name, name), EditorStyles.centeredGreyMiniLabel);
            return target;
        }

        private void DrawButton(Rect rect, PLAYER_SLOT slot, MagicData spell, bool available)
        {
            using var disabled = new EditorGUI.DisabledScope(!available);
            string label = spell.CastType == MAGIC_CAST_TYPE.INSTANT ? "発動" : "発射";
            if (!GUI.Button(rect, label)) return;
            // NONE なら PlayerController が照準先の画面位置から軌道を決める。
            m_player.FireBullet(slot, spell, MAGIC_CAST_DIRECTION.NONE);
            if (BookNetworkServer.Instance)
                BookNetworkServer.Instance.SetDebugReticle(slot, false);
            int number = slot == PLAYER_SLOT.PLAYER1 ? 1 : 2;
            m_lastCast = $"直前の操作　P{number}　{SpellName(spell)}　{label}";
        }

        private static string SpellName(MagicData spell) => spell.MagicType switch
        {
            MAGIC_TYPE.FIRE => "火をつける",
            MAGIC_TYPE.DROP => "落とす",
            MAGIC_TYPE.CLOSE => "閉める",
            MAGIC_TYPE.OPEN => "開ける",
            MAGIC_TYPE.SET_BARRIER => "バリアを張る",
            MAGIC_TYPE.THROW_BALL => "ボールを投げる",
            MAGIC_TYPE.THROW_MAKURA => "枕を投げる",
            MAGIC_TYPE.LIGHT => "明かりをつける",
            MAGIC_TYPE.DARK => "明かりを消す",
            MAGIC_TYPE.SMELL => "におい",
            MAGIC_TYPE.WATER => "水",
            MAGIC_TYPE.TAKE => "取る",
            MAGIC_TYPE.TOOTH => "歯を磨く",
            _ => spell.DisplayName
        };
    }
}
