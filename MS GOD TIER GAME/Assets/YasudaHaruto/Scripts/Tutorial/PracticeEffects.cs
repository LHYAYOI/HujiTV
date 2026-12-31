using UnityEngine;

namespace YasudaHaruto.Tutorial
{
    /// <summary>
    /// 本編の弾と照準を練習用の的に接続する。左右の担当が固定のため、通常戦闘の
    /// TargetSelector には登録せず、練習室内の TargetableObject は無効のまま参照する。
    /// </summary>
    public sealed class PracticeEffects : MonoBehaviour
    {
        public MagicBulletController[] Spells;
        public TargetableObject Left, Right, Door;
        public LockOnTargetController LeftRing, RightRing, DoorRing;
        private BookNetworkServer m_server;
        private PracticeRoom m_room;
        private int m_selected;

        public void Bind(PracticeRoom room, BookNetworkServer server)
        {
            m_room = room;
            m_server = server;
            server.CastAimChanged += Aim;
            server.CastSelectionChanged += Select;
        }

#if UNITY_EDITOR
        // Editorでは初めて粒子を描画する際にマテリアル初期化が集中する。
        // タイトル準備中に練習用ボールの見た目と発射光だけを小さな別画面で描画する。
        // 発射処理・衝突判定・通信は起動しない。
        public void PreloadBallVisuals(PracticeLesson lesson)
        {
            var ball = lesson?.Ball?.Action?.MagicData;
            if (!ball || Spells == null) return;
            var prefab = System.Array.Find(Spells, spell => spell && spell.GetMagicData() == ball);
            if (!prefab) return;

            const int previewLayer = 31;
            var root = new GameObject("Practice particle warmup");
            root.transform.position = Vector3.down * 2000f;
            var camera = root.AddComponent<Camera>();
            var texture = new RenderTexture(32, 32, 16);
            camera.targetTexture = texture;
            camera.cullingMask = 1 << previewLayer;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.farClipPlane = 10f;
            camera.allowHDR = false;
            camera.allowMSAA = false;

            // 破棄予約を先に行い、直後にチャプターを変更しても残さない。
            Destroy(root, .12f);
            Destroy(texture, .15f);
            var visual = prefab.transform.Find("Visual");
            if (visual) Prepare(visual.gameObject);
            Prepare(prefab.GetKiranEffect());

            void Prepare(GameObject source)
            {
                if (!source) return;
                var copy = Instantiate(source, root.transform, false);
                copy.transform.localPosition = Vector3.forward * 3f;
                foreach (var child in copy.GetComponentsInChildren<Transform>(true))
                    child.gameObject.layer = previewLayer;
                foreach (var particle in copy.GetComponentsInChildren<ParticleSystem>())
                    particle.Play(false);
            }
        }
#endif

        private void OnDisable()
        {
            if (!m_server) return;
            m_server.CastAimChanged -= Aim;
            m_server.CastSelectionChanged -= Select;
            m_server = null;
        }

        public void Show(PRACTICE_STEP step)
        {
            m_selected = 0;
            bool shooting = m_room.Shooting || step == PRACTICE_STEP.BALL || step == PRACTICE_STEP.RESIST ||
                step == PRACTICE_STEP.WEAKNESS;
            Prepare(LeftRing, Left, shooting && (m_room.Players & 1) != 0);
            Prepare(RightRing, Right, shooting && (m_room.Players & 2) != 0);
            Prepare(DoorRing, Door, step == PRACTICE_STEP.DOOR);
        }

        private static void Prepare(LockOnTargetController ring, TargetableObject target, bool visible)
        {
            ring.gameObject.SetActive(visible);
            if (!visible) return;
            ring.Init();
            ring.SetTarget(target);
            ring.AppearTargetUI(LOCK_ON_SELECT_STATE.NONE);
        }

        private void Select(PLAYER_SLOT seat, bool active)
        {
            if (!active) Aim(seat, -1);
        }

        private void Aim(PLAYER_SLOT seat, float x)
        {
            int bit = (int)seat;
            if ((m_room.Players & bit) == 0 || (m_room.Completed & bit) != 0) return;
            bool door = m_room.Step == PRACTICE_STEP.DOOR;
            var ring = door ? DoorRing : bit == 1 ? LeftRing : RightRing;
            if (!ring.isActiveAndEnabled || ring.IsPlayingSelectedEffect()) return;
            bool aimed = x >= 0 && m_server.IsPlayerSelectingCast(seat) &&
                (door ? Mathf.Abs(x - .5f) <= .16f : bit == 1 ? x < .34f : x > .66f);
            if (((m_selected & bit) != 0) == aimed) return;
            m_selected = aimed ? m_selected | bit : m_selected & ~bit;
            ring.SetSelectState((LOCK_ON_SELECT_STATE)(door ? m_selected : m_selected & bit));
            if (aimed) m_server.NotifyTargetSelected(seat);
        }

        public TargetableObject Target(PLAYER_SLOT seat) => m_room.Step == PRACTICE_STEP.DOOR ?
            Door : seat == PLAYER_SLOT.PLAYER1 ? Left : Right;

        public MagicBulletController Launch(PLAYER_SLOT seat, byte magic, MAGIC_CAST_DIRECTION direction,
            Transform muzzle, TargetableObject target, bool hit)
        {
            // 洞窟では即時魔法も方向の練習に使う。専用弾がない場合だけ練習用のボールを飛ばす。
            if (m_room.Story && !System.Array.Exists(Spells, p => p && p.GetMagicData().MagicId == magic))
                magic = m_room.Lesson.Ball.Action.MagicData.MagicId;
            foreach (var prefab in Spells)
            {
                if (!prefab || prefab.GetMagicData().MagicId != magic) continue;
                var shot = Instantiate(prefab, muzzle.position, Quaternion.identity);
                shot.FireBullet(target, direction);
                var flash = shot.GetKiranEffect();
                if (flash) Instantiate(flash, muzzle.position, Quaternion.identity);
                if (hit)
                {
                    var ring = target == Door ? DoorRing : target == Left ? LeftRing : RightRing;
                    ring.AddMagicBulletController(shot);
                    ring.SelectedTargetUI(seat);
                }
                return shot;
            }
            return null;
        }

        public void FinishShot(PLAYER_SLOT seat, bool retry)
        {
            var target = Target(seat);
            var ring = target == Door ? DoorRing : target == Left ? LeftRing : RightRing;
            m_selected &= ~(int)seat;
            Prepare(ring, target, retry);
        }
    }
}
