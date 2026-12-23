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
            bool shooting = step == PRACTICE_STEP.BALL || step == PRACTICE_STEP.RESIST ||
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
