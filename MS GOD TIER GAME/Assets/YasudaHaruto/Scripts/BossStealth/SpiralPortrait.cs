using System.Collections;
using UnityEngine;

namespace YasudaHaruto
{
    /// <summary>
    /// 螺旋階段の肖像画本体。
    /// StateMachine（Wait / Ascend / Descend / LookAround / Attack）から制御され、
    /// ポルターガイスト同様のイージング付き上昇・下降コルーチンと目線・ホバー演出を提供する。
    /// </summary>
    public sealed class SpiralPortrait : EnemyBase
    {
        [SerializeField] private StateMachine m_stateMachine;
        [SerializeField] private SkinnedMeshRenderer m_ojisan;
        [SerializeField] private Transform leftEye, rightEye;
        [SerializeField] private Material eyeGlint;
        [SerializeField, Min(0f), Tooltip("浮遊の中心から上下それぞれに動く距離（m）")]
        private float m_hoverAmplitude = .28f;
        [SerializeField, Min(.1f), Tooltip("上下に一往復する時間（秒）")]
        private float m_hoverPeriod = 1.85f;
        [SerializeField, Range(0f, 1f), Tooltip("額縁が近づく合図の音量。距離による減衰はこの音量にかかります。")]
        private float m_approachVolume = 0.25f;

        [Header("上昇・下降の位置オフセット（乗客の目線高さ基準）")]
        [SerializeField] private Vector3 m_lowerFogOffset = new Vector3(0f, -9.5f, 0f);
        [SerializeField] private Vector3 m_upperFogOffset = new Vector3(0f, 11.5f, 0f);
        [SerializeField] private Vector3 m_centerOffset = Vector3.zero;
        [SerializeField] private Vector3 m_introCenterOffset = new Vector3(0f, -2.5f, 0f);

        [Header("移動時間デフォルト（秒）")]
        [SerializeField, Min(0.1f)] private float m_moveToCenterDuration = 2.0f;
        [SerializeField, Min(0.1f)] private float m_returnToFogDuration = 1.8f;

        private float m_travelHover;
        private Transform leftGlint, rightGlint;
        private Quaternion leftRest, rightRest;
        private int m_gazeLeft, m_gazeRight, m_eyesClosed;
        private Light m_portraitLight;
        private const float DefaultPortraitLightRange = 5f;
        private static readonly Color DefaultPortraitLightColor = new Color(1f, .79f, .55f);
        private float m_portraitLightIntensityMultiplier = 1f;
        private MaterialPropertyBlock m_eyeTint;
        private Color m_restEyeColor;
        private static readonly int EyeColor = Shader.PropertyToID("_BaseColor");
        private Vector3 shaftLocalCenter;
        private bool m_hasShaftCenter;
        public Vector3 ShaftCenter => m_hasShaftCenter ? transform.parent.TransformPoint(shaftLocalCenter) : transform.position;
        private float angryUntil;
        public const float RampageSeconds = 1.3f;
        private AudioSource voice;
        private AudioLowPassFilter filter;

        // StateMachine / Battle 連携状態
        private PortraitBattleManager m_battleManager;
        private Transform m_rider;
        private float m_riderEyeHeight = 1.45f;
        private bool m_managedPoseActive;
        private Vector3 m_currentOffset;
        private float m_currentScan;
        private float m_currentEyeOpenness;
        private float m_currentAlert;
        private bool m_isTravelling;

        public PortraitBattleManager BattleManager => m_battleManager;
        public StateMachine StateMachine => m_stateMachine;
        public Vector3 CurrentOffset => m_currentOffset;
        public Vector3 LowerFogOffset => m_lowerFogOffset;
        public Vector3 UpperFogOffset => m_upperFogOffset;
        public Vector3 CenterOffset => m_centerOffset;
        public Vector3 IntroCenterOffset => m_introCenterOffset;
        public float MoveToCenterDuration => m_moveToCenterDuration;
        public float ReturnToFogDuration => m_returnToFogDuration;
        public float CurrentLightLevel { get; private set; }

        /// <summary>現在（または直前に）上の黒フォグ側にいるか。false なら下の黒フォグ側。</summary>
        public bool IsInUpperFog { get; set; }

        /// <summary>Ascend / Descend ステート開始時に向かう目的地オフセット。</summary>
        public Vector3 PendingMoveTarget { get; private set; }

        /// <summary>Ascend / Descend ステート開始時の移動時間（秒）。</summary>
        public float PendingMoveDuration { get; private set; }

        /// <summary>現在の移動が「黒フォグへ帰る動き」か、「ステージ中心へ出る動き」か。</summary>
        public bool IsReturningToFog { get; private set; }

        protected override void Awake()
        {
            base.Awake();
            if (m_stateMachine == null)
            {
                m_stateMachine = GetComponent<StateMachine>();
            }
            shaftLocalCenter = transform.localPosition;
            m_hasShaftCenter = true;
            if (m_ojisan)
            {
                m_gazeLeft = m_ojisan.sharedMesh.GetBlendShapeIndex("GazeLeft");
                m_gazeRight = m_ojisan.sharedMesh.GetBlendShapeIndex("GazeRight");
                m_eyesClosed = m_ojisan.sharedMesh.GetBlendShapeIndex("EyesClosed");
                m_eyeTint = new MaterialPropertyBlock();
                m_ojisan.GetPropertyBlock(m_eyeTint, 2);
                m_restEyeColor = m_ojisan.sharedMaterials[2].GetColor(EyeColor);
                m_portraitLight = new GameObject("Portrait approach light").AddComponent<Light>();
                m_portraitLight.transform.SetParent(transform, false);
                m_portraitLight.transform.localPosition = new Vector3(0f, .65f, 1.5f);
                m_portraitLight.type = LightType.Point;
                m_portraitLight.color = new Color(1f, .79f, .55f);
                m_portraitLight.range = 5f;
                m_portraitLight.intensity = 0f;
            }
            else if (leftEye && rightEye)
            {
                leftGlint = CreateGlint();
                rightGlint = CreateGlint();
                leftRest = leftEye.localRotation;
                rightRest = rightEye.localRotation;
            }
            voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.loop = false;
            voice.spatialBlend = 1f;
            voice.rolloffMode = AudioRolloffMode.Linear;
            voice.minDistance = 4f;
            voice.maxDistance = 21f;
            voice.dopplerLevel = 0f;
            filter = gameObject.AddComponent<AudioLowPassFilter>();
        }

        private void LateUpdate()
        {
            if (!m_managedPoseActive || m_rider == null) return;
            ApplyManagedPose();
        }

        public override void Initialize() { }

        public override void BattleStart() { }

        public override void BattleEnd()
        {
            StopManagedBattle();
            CompleteBattleForManager();
        }

        public void CompleteBattleForManager()
        {
            if (m_activeEnemyManager != null)
            {
                m_activeEnemyManager.RemoveActiveEnemy(this);
            }
        }

        /// <summary>PortraitBattleManager からステートマシン駆動モードを開始する。</summary>
        public void BeginManagedBattle(PortraitBattleManager manager, Transform rider, float riderEyeHeight)
        {
            EnsureStateMachine();
            m_battleManager = manager;
            m_rider = rider;
            m_riderEyeHeight = riderEyeHeight;
            m_managedPoseActive = true;
            IsInUpperFog = false;
            IsReturningToFog = false;
            m_currentOffset = m_lowerFogOffset;
            m_currentScan = 0f;
            m_currentEyeOpenness = 0f;
            m_currentAlert = 0f;
            m_isTravelling = false;
            ResetLightStyle();
            UpdateLightFromOffset();
            ApplyManagedPose();
        }

        public void StopManagedBattle()
        {
            m_managedPoseActive = false;
            m_stateMachine?.StopCurrentState();
            m_currentEyeOpenness = 0f;
            m_currentAlert = 0f;
            m_currentScan = 0f;
            m_isTravelling = false;
            CurrentLightLevel = 0f;
            ResetLightStyle();
            SetAppearance(0f, 0f, 0f);
        }

        /// <summary>肖像画のフォグ内ポイントライトの色・範囲倍率・光量倍率を設定する。</summary>
        public void SetLightStyle(Color color, float rangeMultiplier, float intensityMultiplier = 1f)
        {
            m_portraitLightIntensityMultiplier = Mathf.Max(0f, intensityMultiplier);
            if (m_portraitLight != null)
            {
                m_portraitLight.color = color;
                m_portraitLight.range = DefaultPortraitLightRange * Mathf.Max(0.1f, rangeMultiplier);
            }
            SetAppearance(CurrentLightLevel, m_currentEyeOpenness, m_currentAlert);
        }

        public void ResetLightStyle()
        {
            SetLightStyle(DefaultPortraitLightColor, 1f, 1f);
        }

        public void ChangeState(string stateName)
        {
            EnsureStateMachine();
            m_stateMachine?.ChangeState(stateName);
        }

        private void EnsureStateMachine()
        {
            if (m_stateMachine == null)
            {
                m_stateMachine = GetComponent<StateMachine>();
                if (m_stateMachine == null)
                {
                    m_stateMachine = gameObject.AddComponent<StateMachine>();
                }
            }
            if (!m_stateMachine.HasStates)
            {
                m_stateMachine.RegisterRuntimeStates(
                    ScriptableObject.CreateInstance<SpiralPortrait_Wait>(),
                    ScriptableObject.CreateInstance<SpiralPortrait_Ascend>(),
                    ScriptableObject.CreateInstance<SpiralPortrait_Descend>(),
                    ScriptableObject.CreateInstance<SpiralPortrait_LookAround>(),
                    ScriptableObject.CreateInstance<SpiralPortrait_Attack>());
            }
        }

        /// <summary>次の Ascend / Descend で向かう目的地・時間・帰還フラグをセットする。</summary>
        public void SetPendingMove(Vector3 targetOffset, float duration, bool returningToFog)
        {
            PendingMoveTarget = targetOffset;
            PendingMoveDuration = Mathf.Max(0.05f, duration);
            IsReturningToFog = returningToFog;
        }

        public void PrepareMoveToCenter(bool isIntro = false)
        {
            SetPendingMove(isIntro ? m_introCenterOffset : m_centerOffset, m_moveToCenterDuration, false);
        }

        public void PrepareReturnToLowerFog()
        {
            SetPendingMove(m_lowerFogOffset, m_returnToFogDuration, true);
        }

        public void PrepareReturnToUpperFog()
        {
            SetPendingMove(m_upperFogOffset, m_returnToFogDuration, true);
        }

        public void SetGazeState(float eyeOpenness, float scan, float alert)
        {
            m_currentEyeOpenness = Mathf.Clamp01(eyeOpenness);
            m_currentScan = scan;
            m_currentAlert = Mathf.Clamp01(alert);
            SetAppearance(CurrentLightLevel, m_currentEyeOpenness, m_currentAlert);
        }

        /// <summary>汎用上昇コルーチン：目的の場所（乗客目線基準オフセット）と時間を指定して滑らかに上昇する。</summary>
        public IEnumerator AscendRoutine(Vector3 targetPosition, float duration)
        {
            yield return MoveToOffsetRoutine(targetPosition, duration);
        }

        /// <summary>汎用下降コルーチン：目的の場所（乗客目線基準オフセット）と時間を指定して滑らかに下降する。</summary>
        public IEnumerator DescendRoutine(Vector3 targetPosition, float duration)
        {
            yield return MoveToOffsetRoutine(targetPosition, duration);
        }

        private IEnumerator MoveToOffsetRoutine(Vector3 targetOffset, float duration)
        {
            Vector3 startOffset = m_currentOffset;
            float moveDuration = Mathf.Max(0.01f, duration);
            float elapsed = 0f;
            m_isTravelling = true;

            while (elapsed < moveDuration)
            {
                elapsed += Time.deltaTime;
                float rate = Mathf.Clamp01(Easing.EaseInOutCubic(Mathf.Clamp01(elapsed / moveDuration)));
                m_currentOffset = Vector3.Lerp(startOffset, targetOffset, rate);
                UpdateLightFromOffset();
                yield return null;
            }

            m_currentOffset = targetOffset;
            m_isTravelling = false;
            UpdateLightFromOffset();
        }

        private void UpdateLightFromOffset()
        {
            float fogDepth = m_currentOffset.y >= 0f
                ? Mathf.Max(1f, Mathf.Abs(m_upperFogOffset.y))
                : Mathf.Max(1f, Mathf.Abs(m_lowerFogOffset.y));
            float litDepth = 1.5f;
            CurrentLightLevel = Mathf.InverseLerp(fogDepth, litDepth, Mathf.Abs(m_currentOffset.y));
            SetAppearance(CurrentLightLevel, m_currentEyeOpenness, m_currentAlert);
        }

        private void ApplyManagedPose()
        {
            Vector3 riderPos = m_rider.position + Vector3.up * m_riderEyeHeight;
            Pose(riderPos.y + m_currentOffset.y, riderPos, m_currentScan, m_isTravelling, new Vector3(m_currentOffset.x, 0f, m_currentOffset.z));
        }

        // 暗い眼窩でも目線が読めるように、小さな反射光を配置する。
        private Transform CreateGlint()
        {
            var glint = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            glint.name = "Eye glint";
            glint.GetComponent<Collider>().enabled = false;
            glint.GetComponent<Renderer>().sharedMaterial = eyeGlint;
            glint.transform.SetParent(transform, false);
            glint.transform.localScale = new Vector3(.115f, .045f, .035f);
            return glint.transform;
        }

        public void PlayApproach(AudioClip clip)
        {
            if (clip) voice.PlayOneShot(clip, m_approachVolume);
        }

        public void StartRampage() => angryUntil = Time.time + RampageSeconds;

        public void SetAppearance(float lightLevel, float eyeOpenness, float alert = 0f)
        {
            if (m_portraitLight) m_portraitLight.intensity = 5f * lightLevel * m_portraitLightIntensityMultiplier;
            if (m_ojisan && m_eyesClosed >= 0)
            {
                m_ojisan.SetBlendShapeWeight(m_eyesClosed, (1f - eyeOpenness) * 100f);
                m_eyeTint.SetColor(EyeColor, Color.Lerp(m_restEyeColor, Color.red, alert));
                m_ojisan.SetPropertyBlock(m_eyeTint, 2);
            }
        }

        public void Pose(float altitude, Vector3 rider, float scan, bool travelling = false)
        {
            Pose(altitude, rider, scan, travelling, Vector3.zero);
        }

        public void Pose(float altitude, Vector3 rider, float scan, bool travelling, Vector3 horizontalOffset)
        {
            Vector3 center = ShaftCenter + horizontalOffset;
            center.y = altitude;
            Vector3 facing = Vector3.ProjectOnPlane(rider - center, Vector3.up);
            if (facing.sqrMagnitude > .01f) transform.rotation = Quaternion.LookRotation(facing);
            float t = Time.time;
            float anger = Mathf.Clamp01((angryUntil - t) * 3f);
            m_travelHover = Mathf.MoveTowards(m_travelHover, travelling ? 1f : 0f, Time.deltaTime * 2f);
            float hover = m_hoverAmplitude * (1f + .5f * m_travelHover) * Mathf.Sin(t * (2f * Mathf.PI / m_hoverPeriod));
            transform.position = center + Vector3.up * (hover + anger * .4f * Mathf.Abs(Mathf.Sin(t * 12f)))
                + transform.right * (.08f * Mathf.Sin(t) + anger * .28f * Mathf.Sin(t * 15f));
            transform.Rotate(0f, 0f, anger * 10f * Mathf.Sin(t * 13f));
            UpdateGaze(scan);
            float near = 1f - Mathf.InverseLerp(5f, 17f, Vector3.Distance(transform.position, rider));
            filter.cutoffFrequency = Mathf.Lerp(950f, 17000f, near * near);
        }

        private void UpdateGaze(float scan)
        {
            if (m_ojisan)
            {
                if (m_gazeLeft >= 0) m_ojisan.SetBlendShapeWeight(m_gazeLeft, Mathf.Max(0f, -scan) * 100f);
                if (m_gazeRight >= 0) m_ojisan.SetBlendShapeWeight(m_gazeRight, Mathf.Max(0f, scan) * 100f);
                return;
            }
            if (!leftEye || !rightEye) return;
            Quaternion offset = Quaternion.Euler(0f, scan * 22f, 0f);
            leftEye.localRotation = leftRest * offset;
            rightEye.localRotation = rightRest * offset;
            if (leftGlint && rightGlint)
            {
                leftGlint.localPosition = leftEye.localPosition + leftEye.localRotation * (Vector3.forward * .09f);
                rightGlint.localPosition = rightEye.localPosition + rightEye.localRotation * (Vector3.forward * .09f);
            }
        }
    }
}
