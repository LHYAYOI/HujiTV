using Unity.Cinemachine;
using UnityEngine;

namespace YasudaHaruto.RollerCoaster
{
    public sealed class RollerCoasterRideCameraExtension : CinemachineExtension
    {
        private Quaternion m_rideOrientation;
        private Vector3 m_shakeOffset;
        private float m_weight;

        internal void SetMotion(CameraState rideState, Vector3 rideDisplacement, float weight)
        {
            m_rideOrientation = rideState.GetCorrectedOrientation();
            m_shakeOffset = rideState.PositionCorrection + rideDisplacement;
            m_weight = weight;
        }

        protected override void PostPipelineStageCallback(CinemachineVirtualCameraBase vcam,
            CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
        {
            if (stage != CinemachineCore.Stage.Finalize || m_weight <= 0f)
                return;

            // 通常の座席を基準に、コースターで生じた変位だけを加える。
            state.PositionCorrection += m_shakeOffset * m_weight;
            Quaternion orientation = Quaternion.Slerp(state.GetCorrectedOrientation(), m_rideOrientation, m_weight);
            state.OrientationCorrection = Quaternion.Inverse(state.RawOrientation) * orientation;
        }
    }
}
