using UnityEngine;

namespace YasudaHaruto.WallRoom
{
    public sealed class BranchDoorTarget : TargetableObject
    {
        [SerializeField] private WallRoomBranch m_branch;
        [SerializeField] private int m_routeIndex;

        public void ReceiveMagic(HitData hit)
        {
            if (hit?.GetMagicData == null) return;
            var bullet = hit.GetHitObjectComponent<MagicBulletController>();
            if (bullet == null) return;

            if (IsTargetable() && hit.GetMagicData.MagicType == MAGIC_TYPE.OPEN) m_branch.SetRoute(m_routeIndex);
            var impact = new HitData();
            impact.SetHitObject(gameObject);
            bullet.HitProcess(impact);
        }
    }
}
