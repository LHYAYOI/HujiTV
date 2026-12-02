using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Splines;

namespace YasudaHaruto.RollerCoaster
{
    /// <summary>既存CartControllerを起動する試走用アダプター。演出速度は後で調整する。</summary>
    [DefaultExecutionOrder(1000)]
    public sealed class RollerCoasterTrialRide : MonoBehaviour
    {
        [SerializeField] private RollerCoasterCourse m_course;
        [SerializeField] private CartController m_cart;
        [SerializeField] private Camera m_rideCamera;
        [SerializeField] private Light m_trialLight;
        [SerializeField] private RollerCoasterSpeedProfile m_speedProfile;
        [SerializeField] private RollerCoasterCameraMotion m_cameraMotion;
        [SerializeField, Tooltip("乗車視点に表示する車体部分。走行用の車体を隠す処理から除外する。")]
        private Transform m_foregroundVisual;
        [SerializeField, Min(0.1f), Tooltip("区間速度が無効なときの一定速度。")]
        private float m_speed = 12f;
        [SerializeField, Range(0f, 0.99f)] private float m_startProgress;
        [SerializeField, Range(0f, 30f)] private float m_fallPitch = 15f;
        [SerializeField] private bool m_showDebugControls = true;
        private readonly List<Camera> m_disabledCameras = new List<Camera>();
        private readonly List<AudioListener> m_disabledListeners = new List<AudioListener>();
        private readonly List<CinemachineBrain> m_disabledBrains = new List<CinemachineBrain>();
        private RollerCoasterStoryboard m_storyboard;
        private readonly List<(GameObject Object, int Layer)> m_riderLayers = new List<(GameObject, int)>();
        private int m_originalCameraMask;
        private bool m_started;
        private bool m_paused;
        private bool m_finished;
        private float m_length;
        private float m_gapStart;
        private float m_gapEnd;
        private Quaternion m_takeoffRotation;
        private Quaternion m_landingRotation;
        private Quaternion m_fallHeading;
        private SplineContainer m_stageSpline;
        private Matrix4x4 m_stageTransfer = Matrix4x4.identity;
        private float m_stageLength;
        private float m_stageEntryLength;
        private float m_courseEntryLength;
        private float m_entrySpeed;
        private float m_stageProgressFloor;
        private Transform m_stageWagon;
        private Vector3 m_stageWagonBasePosition;
        private Vector3 m_stageWagonBaseScale;
        private Vector3 m_stageWagonRidePosition;
        private Vector3 m_stageWagonRideScale;


        public CartController Cart => m_cart;

        public Camera RideCamera => m_rideCamera;

        public RollerCoasterCourse Course => m_course;

        public float Progress => m_length > 0f && m_cart != null
            ? Mathf.Clamp01(Mathf.Max(CourseDistance / m_length, m_stageProgressFloor))
            : 0f;

        internal float StageEndOvershoot => m_cart.SplineOffset - m_stageLength;

        public bool IsStageRide => m_stageSpline != null;

        public bool ShowDebugControls => m_showDebugControls && !IsStageRide;

        private float CourseDistance
        {
            get
            {
                float offset = m_cart.SplineOffset;
                if (!IsStageRide)
                    return offset;
                if (offset < m_stageEntryLength)
                    return offset * m_courseEntryLength / m_stageEntryLength;
                return offset - m_stageEntryLength + m_courseEntryLength;
            }
        }

        public bool Finished => m_finished;

        public bool Paused => m_paused;

        public Transform ForegroundVisual => m_foregroundVisual;


        private void Start()
        {
            if (!m_started)
                StartRide();
        }

        internal void StartRide()
        {
            if (m_course == null || m_course.Spline == null || m_cart == null ||
                (!IsStageRide && m_rideCamera == null) || m_course.Spline.Spline.Count < 2)
            {
                Debug.LogError("試走のコース・トロッコ・カメラ参照を設定してください。", this);
                enabled = false;
                return;
            }
            m_storyboard = GetComponent<RollerCoasterStoryboard>();
            RefreshRouteFrames();
            if (m_length <= 0f)
            {
                enabled = false;
                return;
            }
            if (IsStageRide)
            {
                m_started = true;
                m_cart.SetSpline(m_stageSpline, 0f, false);
                InitializeRide(0f);
                return;
            }
            foreach (var camera in FindObjectsByType<Camera>(FindObjectsSortMode.None))
            {
                if (camera == m_rideCamera || !camera.enabled || camera.gameObject.scene != gameObject.scene)
                    continue;
                m_disabledCameras.Add(camera);
                camera.enabled = false;
                var brain = camera.GetComponent<CinemachineBrain>();
                if (brain != null && brain.enabled)
                {
                    m_disabledBrains.Add(brain);
                    brain.enabled = false;
                }
            }
            foreach (var listener in FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
            {
                if (!listener.enabled || listener.gameObject == m_rideCamera.gameObject || listener.gameObject.scene != gameObject.scene)
                    continue;
                m_disabledListeners.Add(listener);
                listener.enabled = false;
            }
            m_originalCameraMask = m_rideCamera.cullingMask;
            if (m_storyboard != null)
            {
                foreach (var renderer in m_cart.GetComponentsInChildren<Renderer>(true))
                {
                    // 乗車視点用の車体の縁だけは表示し、通常の自車モデルの非表示処理から除外する。
                    if (m_foregroundVisual != null && renderer.transform.IsChildOf(m_foregroundVisual))
                        continue;
                    m_riderLayers.Add((renderer.gameObject, renderer.gameObject.layer));
                    renderer.gameObject.layer = 2;
                }
                m_rideCamera.cullingMask &= ~(1 << 2);
            }
            m_rideCamera.enabled = true;
            if (m_trialLight != null)
                m_trialLight.enabled = true;
            m_started = true;
            Restart();
        }

        internal void PrepareStageRide()
        {
            var course = m_course.Spline;
            // 再入場時は前回の着地点の進行度を引き継がず、入口から新しい走行を始める。
            if (m_stageSpline != null)
                Destroy(m_stageSpline.gameObject);
            m_stageProgressFloor = 0f;
            m_stageTransfer = Matrix4x4.identity;
            var spline = new Spline(course.Spline);
            Transform frame = course.transform;
            Vector3 entrance = frame.InverseTransformPoint(m_cart.transform.position);
            Quaternion rotation = Quaternion.Inverse(frame.rotation) * m_cart.transform.rotation;
            float handleLength = Vector3.Distance(entrance, spline[1].Position) / 3f;
            // 入口の直線だけを手前の走行姿勢につなぐ。2ノット目以降の曲線は原本と同じ。
            spline.SetTangentMode(0, TangentMode.Broken);
            spline[0] = new BezierKnot(entrance, Vector3.zero, Vector3.forward * handleLength, rotation);
            var routeObject = new GameObject("Stage Coaster Spline");
            routeObject.transform.SetParent(frame, false);
            m_stageSpline = routeObject.AddComponent<SplineContainer>();
            m_stageSpline.Spline = spline;
            m_stageLength = m_stageSpline.CalculateLength();
            m_stageEntryLength = spline.GetCurveLength(0) / spline.GetLength() * m_stageLength;
            m_courseEntryLength = course.Spline.GetCurveLength(0) / course.Spline.GetLength() * course.CalculateLength();
            m_entrySpeed = m_cart.Speed;
        }

        // 移すのは車両が走るスプラインと乗車姿勢だけ。速度、距離、カメラや効果音の状態を維持する。
        internal void TransferStageRide(Matrix4x4 transfer)
        {
            var frame = m_stageSpline.transform;
            frame.SetPositionAndRotation(transfer.MultiplyPoint3x4(frame.position), transfer.rotation * frame.rotation);
            Vector3 previousPosition = m_cart.transform.position;
            if (TryGetComponent<RollerCoasterBrakeSparks>(out var sparks))
                sparks.TransferParticles(transfer);
            CinemachineCore.OnTargetObjectWarped(m_cart.transform,
                transfer.MultiplyPoint3x4(previousPosition) - previousPosition);
            m_stageTransfer = transfer;
            ApplyPose(Progress);
        }

        internal void PlaceAtCourseProgress(float progress)
        {
            float distance = progress * m_length;
            if (!IsStageRide)
            {
                m_cart.SetSpline(m_course.Spline, distance, false, true);
                return;
            }

            float stageDistance = distance < m_courseEntryLength
                ? distance * m_stageEntryLength / m_courseEntryLength
                : distance - m_courseEntryLength + m_stageEntryLength;
            m_cart.SetSpline(m_stageSpline, stageDistance, false, true);
            // 着地点を越えた判定が SplineOffset の丸めで戻らないようにする。
            m_stageProgressFloor = progress;
        }


        private void Update()
        {
            if (!m_started || !ShowDebugControls)
                return;
            if (Input.GetKeyDown(KeyCode.Space))
                TogglePause();
            if (Input.GetKeyDown(KeyCode.R))
                Restart();
        }


        private void LateUpdate()
        {
            if (!m_started)
                return;
            if (!m_paused && !m_finished && (m_speedProfile != null || m_storyboard != null))
            {
                if (m_storyboard != null && m_storyboard.enabled)
                    m_storyboard.Tick(Progress, Time.deltaTime);
                else if (m_speedProfile.UseSectionSpeeds)
                    m_speedProfile.Tick(Progress, Time.deltaTime, m_speed);
                else
                    m_cart.SetSpeed(m_speed);
                if (IsStageRide && m_cart.SplineOffset < m_stageEntryLength)
                {
                    float weight = Mathf.SmoothStep(0f, 1f, m_cart.SplineOffset / m_stageEntryLength);
                    m_cart.SetSpeed(Mathf.Lerp(m_entrySpeed, m_cart.Speed, weight));
                }
            }
            float progress = Progress;
            ApplyPose(progress);
            if (m_stageWagon != null)
                ApplyStageWagon(progress);
            if (IsStageRide ? m_cart.SplineOffset >= m_stageLength : Progress >= 1f)
            {
                m_finished = true;
                m_cart.SetSpeed(0f);
                m_stageWagon = null;
            }
        }


        public void ApplyPose(float parameter)
        {
            if (IsStageRide && m_cart.SplineOffset < m_stageEntryLength)
            {
                m_stageSpline.Evaluate(0, Mathf.Clamp01(m_cart.SplineOffset / m_stageLength),
                    out var entryPosition, out var tangent, out var up);
                m_cart.transform.SetPositionAndRotation(entryPosition, Quaternion.LookRotation(tangent, up));
                return;
            }
            Vector3 position = m_course.Spline.EvaluatePosition(0, Mathf.Clamp01(parameter));
            if (m_storyboard != null && m_storyboard.enabled)
                position += m_storyboard.WheelPivotOffset(parameter);
            // 既存の回転Lerp遅延を、この確認用車両に限って補正する。
            m_cart.transform.SetPositionAndRotation(m_stageTransfer.MultiplyPoint3x4(position), m_stageTransfer.rotation * EvaluateRideRotation(parameter));
        }


        public void RefreshRouteFrames()
        {
            m_length = m_course.Spline.CalculateLength();
            m_gapStart = m_course.FallLaunchParameter;
            m_gapEnd = SplineUtility.ConvertIndexUnit(m_course.Spline.Spline, m_course.FallEndKnot, PathIndexUnit.Knot, PathIndexUnit.Normalized);
            m_course.Spline.Evaluate(0, m_gapStart, out _, out var takeoff, out var takeoffUp);
            m_course.Spline.Evaluate(0, m_gapEnd, out _, out var landing, out var landingUp);
            m_takeoffRotation = Quaternion.LookRotation(takeoff, takeoffUp);
            m_landingRotation = Quaternion.LookRotation(landing, landingUp);
            Vector3 heading = Vector3.ProjectOnPlane(takeoff, Vector3.up);
            if (heading.sqrMagnitude < 1e-6f)
                heading = Vector3.ProjectOnPlane(landing, Vector3.up);
            if (heading.sqrMagnitude < 1e-6f)
                heading = Vector3.ProjectOnPlane(m_course.Spline.transform.forward, Vector3.up);
            if (heading.sqrMagnitude < 1e-6f)
                heading = Vector3.forward;
            m_fallHeading = Quaternion.LookRotation(heading.normalized, Vector3.up);
        }


        public Quaternion EvaluateRideRotation(float parameter)
        {
            parameter = Mathf.Clamp01(parameter);
            if (m_storyboard != null && m_storyboard.enabled)
                return m_storyboard.RotationAt(parameter);
            if (parameter >= m_gapStart && parameter <= m_gapEnd && m_gapEnd > m_gapStart)
            {
                float progress = Mathf.InverseLerp(m_gapStart, m_gapEnd, parameter);
                Quaternion falling = m_speedProfile != null && m_speedProfile.UseSectionSpeeds
                    ? m_takeoffRotation * Quaternion.Euler(m_speedProfile.DropTipDegrees * m_speedProfile.DropTipWeight + 12f * m_speedProfile.DropReleaseTiltWeight, 0f, 0f)
                    : m_fallHeading * Quaternion.Euler(m_fallPitch, 0f, 0f);
                // 落下の接線はほぼ鉛直になり、水平成分が途中で反転する場合がある。
                // その接線を視線へ使わず、離陸時の方位と着地時の姿勢を直接つなぐ。
                // ブレーキ時の前傾を引き継ぎ、空中へ出た直後に浅い角度へ戻さない。
                if (progress > 0.65f)
                    return Quaternion.Slerp(falling, m_landingRotation, Mathf.SmoothStep(0f, 1f, (progress - 0.65f) / 0.35f));
                return falling;
            }
            m_course.Spline.Evaluate(0, parameter, out _, out var tangent, out var up);
            Quaternion rotation = Quaternion.LookRotation(tangent, up);
            if (parameter < m_gapStart && m_speedProfile != null)
                rotation *= Quaternion.Euler(m_speedProfile.DropTipDegrees * m_speedProfile.DropTipWeight + 12f * m_speedProfile.DropReleaseTiltWeight, 0f, 0f);
            return rotation;
        }


        public void TogglePause()
        {
            if (!m_started)
                return;
            if (m_finished)
            {
                Restart();
                return;
            }
            m_paused = !m_paused;
            m_cart.SetSpeed(m_paused ? 0f : CurrentTargetSpeed());
        }


        public void Restart()
        {
            if (!m_started || IsStageRide)
                return;
            InitializeRide(m_startProgress);
        }


        private void InitializeRide(float progress)
        {
            m_paused = false;
            m_finished = false;
            if (!IsStageRide)
            {
                var lighting = GetComponent<RollerCoasterDuctLighting>();
                if (lighting != null)
                    lighting.RestartLighting();
                PlaceAtCourseProgress(progress);
            }
            if (m_speedProfile != null)
                m_speedProfile.Initialize(m_course, m_cart, progress);
            if (m_storyboard != null && m_storyboard.enabled)
                m_storyboard.RestartSequence();
            if (!IsStageRide)
            {
                m_cart.SetSpeed(CurrentTargetSpeed());
                ApplyPose(progress);
            }
            if (m_cameraMotion != null)
            {
                if (IsStageRide)
                {
                    PrepareStageWagon();
                    m_cameraMotion.BeginStageRide(progress);
                }
                else
                    m_cameraMotion.BeginRide(progress);
            }
        }


        private void OnDisable()
        {
            if (m_stageWagon != null)
            {
                m_stageWagon.localPosition = m_stageWagonBasePosition;
                m_stageWagon.localScale = m_stageWagonBaseScale;
            }
            if (!IsStageRide && m_cameraMotion != null)
                m_cameraMotion.EndRide();
            foreach (var entry in m_riderLayers)
                if (entry.Object != null)
                    entry.Object.layer = entry.Layer;
            m_riderLayers.Clear();
            if (m_started && !IsStageRide && m_rideCamera != null)
                m_rideCamera.cullingMask = m_originalCameraMask;
            if (m_started && m_cart != null)
                m_cart.SetSpeed(0f);
            foreach (var camera in m_disabledCameras)
                if (camera != null)
                    camera.enabled = true;
            foreach (var listener in m_disabledListeners)
                if (listener != null)
                    listener.enabled = true;
            foreach (var brain in m_disabledBrains)
                if (brain != null)
                    brain.enabled = true;
            m_disabledCameras.Clear();
            m_disabledListeners.Clear();
            m_disabledBrains.Clear();
            if (m_rideCamera != null)
                m_rideCamera.enabled = false;
            if (m_trialLight != null)
                m_trialLight.enabled = false;
            m_started = false;
        }


        private void OnGUI()
        {
            if (!m_started || !ShowDebugControls)
                return;
            GUI.Box(new Rect(12f, 12f, 340f, 76f), "Trial Ride  " + Mathf.RoundToInt(Progress * 100f) + "%   Speed " + m_cart.Speed.ToString("F1"));
            if (GUI.Button(new Rect(24f, 43f, 148f, 30f), m_finished ? "Restart (Space)" : m_paused ? "Resume (Space)" : "Pause (Space)"))
                TogglePause();
            if (GUI.Button(new Rect(184f, 43f, 156f, 30f), "Restart (R)"))
                Restart();
        }

        private void PrepareStageWagon()
        {
            Transform wagon = m_cart.transform.Find("wagon");
            if (wagon == null || m_foregroundVisual == null)
                return;

            m_stageWagon = wagon;
            m_stageWagonBasePosition = wagon.localPosition;
            m_stageWagonBaseScale = wagon.localScale;
            m_stageWagonRidePosition = wagon.parent.InverseTransformPoint(m_foregroundVisual.position);
            m_stageWagonRideScale = m_foregroundVisual.localScale;
        }

        private void ApplyStageWagon(float progress)
        {
            // カメラが通常の低い座席位置へ戻る前に、車体の縁を元の位置へ戻す。
            float weight = m_cameraMotion.StagePresentationWeight(progress, m_length, wagon: true);
            Vector3 position = Vector3.Lerp(m_stageWagonBasePosition, m_stageWagonRidePosition, weight);
            // 座席の高さをまたぐ間はメッシュを視点の後方に回し、車体の内側が映り込むのを防ぐ。
            if (m_storyboard != null && progress >= m_storyboard.FallEnd)
                position -= Vector3.forward * (4f * Mathf.Sin(Mathf.PI * weight));
            m_stageWagon.localPosition = position;
            m_stageWagon.localScale = Vector3.Lerp(m_stageWagonBaseScale, m_stageWagonRideScale, weight);
        }


#if UNITY_EDITOR
        public void SetForegroundVisual(Transform visual)
        {
            m_foregroundVisual = visual;
        }

        public void SetSpeedProfile(RollerCoasterSpeedProfile profile)
        {
            m_speedProfile = profile;
        }

        public void SetCameraMotion(RollerCoasterCameraMotion motion)
        {
            m_cameraMotion = motion;
        }

        public void Configure(RollerCoasterCourse course, CartController cart, Camera camera, Light light)
        {
            m_course = course;
            m_cart = cart;
            m_rideCamera = camera;
            m_trialLight = light;
        }

#endif
        private float CurrentTargetSpeed() => m_storyboard != null && m_storyboard.enabled ? m_storyboard.SpeedAt(Progress) : m_speedProfile != null ? m_speedProfile.CurrentSpeed(Progress, m_speed) : m_speed;
    }
}
