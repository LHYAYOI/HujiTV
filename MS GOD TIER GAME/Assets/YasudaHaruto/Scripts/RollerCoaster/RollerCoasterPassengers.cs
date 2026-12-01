using UnityEngine;

namespace YasudaHaruto.RollerCoaster
{
    public sealed class RollerCoasterPassengers : ScriptableObject
    {
        [SerializeField] private Material[] m_colors;
        [SerializeField] private RuntimeAnimatorController m_idleController;
        [SerializeField] private float m_rightTurnMeetingMeters = 22f;

        public void Configure(RollerCoasterStoryboard story)
        {
            for (int i = 0; i < story.Actors.Length; i++)
            {
                var actor = story.Actors[i];
                var passenger = actor.Cart.Find("Mini Ghost Passenger");
                if (passenger == null)
                    continue;

                if (actor.Kind != RollerCoasterStoryboard.ACTOR_KIND.PARALLEL)
                    passenger.localRotation = Quaternion.identity;

                var material = m_colors[i % m_colors.Length];
                foreach (var renderer in passenger.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    renderer.sharedMaterial = material;

                if (!passenger.TryGetComponent<Animator>(out var animator))
                    animator = passenger.gameObject.AddComponent<Animator>();
                animator.applyRootMotion = false;
                animator.runtimeAnimatorController = m_idleController;

                if (actor.Section == 8 && actor.Kind == RollerCoasterStoryboard.ACTOR_KIND.ONCOMING)
                    actor.Meeting = story.Markers[7] + m_rightTurnMeetingMeters / story.Length;
            }
        }
    }
}
