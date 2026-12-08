using Unity.Cinemachine;
using UnityEngine;

namespace YasudaHaruto.WallRoom
{
    /// <summary>戦闘カメラの常時振動だけを車体の表示にも加え、乗車画面内の相対位置を保つ。</summary>
    public sealed class WallRoomWagonStabilizer : CinemachineExtension
    {
        [SerializeField] private CinemachineBrain m_brain;
        [SerializeField] private Transform m_wagonVisual;

        private Vector3 m_seatLocalPosition;
        private Quaternion m_seatLocalRotation;
        private Vector3 m_beforePosition, m_noiseOffset;
        private Quaternion m_beforeRotation, m_noiseRotation = Quaternion.identity;
        private bool m_applied;

        protected override void OnEnable()
        {
            base.OnEnable();
            if (!Application.isPlaying || !m_wagonVisual) return;
            m_seatLocalPosition = m_wagonVisual.localPosition;
            m_seatLocalRotation = m_wagonVisual.localRotation;
            CinemachineCore.CameraUpdatedEvent.AddListener(OnCameraUpdated);
        }

        private void OnDisable()
        {
            CinemachineCore.CameraUpdatedEvent.RemoveListener(OnCameraUpdated);
            RestoreVisual();
        }

        protected override void PostPipelineStageCallback(CinemachineVirtualCameraBase vcam,
            CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
        {
            if (stage == CinemachineCore.Stage.Aim)
            {
                m_beforePosition = state.PositionCorrection;
                m_beforeRotation = state.GetCorrectedOrientation();
            }
            else if (stage == CinemachineCore.Stage.Noise)
            {
                // 被弾や足踏みの回転は後段のFinalizeで加算されるため、ここには含まれない。
                m_noiseOffset = state.PositionCorrection - m_beforePosition;
                m_noiseRotation = state.GetCorrectedOrientation() * Quaternion.Inverse(m_beforeRotation);
            }
        }

        private void OnCameraUpdated(CinemachineBrain brain)
        {
            if (brain != m_brain) return;
            if (!brain.IsLiveChild(ComponentOwner))
            {
                RestoreVisual();
                return;
            }

            var blend = brain.ActiveBlend;
            float weight = 1f;
            if (blend != null)
                weight = ReferenceEquals(blend.CamB, ComponentOwner) ? blend.BlendWeight : 1f - blend.BlendWeight;

            // 毎回ワゴン親の現在位置から計算する。前フレームの補正は蓄積しない。
            Transform cart = m_wagonVisual.parent;
            Vector3 pivot = brain.State.GetFinalPosition();
            Quaternion rotation = Quaternion.Slerp(Quaternion.identity, m_noiseRotation, weight);
            Vector3 seat = cart.TransformPoint(m_seatLocalPosition);
            m_wagonVisual.SetPositionAndRotation(
                pivot + rotation * (seat - (pivot - m_noiseOffset * weight)),
                rotation * cart.rotation * m_seatLocalRotation);
            m_applied = true;
        }

        private void RestoreVisual()
        {
            if (m_applied && m_wagonVisual)
                m_wagonVisual.SetLocalPositionAndRotation(m_seatLocalPosition, m_seatLocalRotation);
            m_applied = false;
        }
    }
}
