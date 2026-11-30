using Unity.Cinemachine;
using UnityEngine;

namespace YasudaHaruto.RollerCoaster
{
    public sealed class RollerCoasterRideCameraExtension : CinemachineExtension
    {
        private CameraState m_rideState;
        private float m_weight;

        internal void SetMotion(CameraState rideState, float weight)
        {
            m_rideState = rideState;
            m_weight = weight;
        }

        protected override void PostPipelineStageCallback(CinemachineVirtualCameraBase vcam,
            CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
        {
            if (stage != CinemachineCore.Stage.Finalize || m_weight <= 0f)
                return;

            Vector3 position = Vector3.Lerp(state.GetFinalPosition(), m_rideState.GetFinalPosition(), m_weight);
            Quaternion orientation = Quaternion.Slerp(state.GetCorrectedOrientation(), m_rideState.GetCorrectedOrientation(), m_weight);
            state.PositionCorrection = position - state.RawPosition;
            state.OrientationCorrection = Quaternion.Inverse(state.RawOrientation) * orientation;
            state.Lens = LensSettings.Lerp(state.Lens, m_rideState.Lens, m_weight);
        }
    }
}
