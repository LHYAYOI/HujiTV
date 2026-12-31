using System.Collections;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Splines;

namespace YasudaHaruto
{
    public sealed partial class RideSceneFlow
    {
        private const string TITLE_BGM_ID = "Title_BGM";
        private const float TITLE_BGM_FADE_IN_SECONDS = 1.5f;

        private Texture2D m_logo;
        private Texture m_view;
        private Texture2D m_departArt, m_spiralArt;
        private float m_departStart = float.NegativeInfinity;

        internal void SetStationArt(Texture2D logo, Texture2D depart, Texture2D spiral)
        {
            m_logo = logo;
            m_departArt = depart;
            m_spiralArt = spiral;
        }
        private float m_logoAlpha, m_viewAlpha;
        private bool m_atTitle;
        public bool IsAtTitle => m_atTitle;
        private TerminalTrack m_platform;
        public Tutorial.PracticeRoom ActivePractice { get; private set; }

        private void CinemachineCleanup()
        {
            CinemachineCore.CameraUpdatedEvent.RemoveListener(HoldStationView);
            m_titleCamera = null;
            m_heldView = null;
        }
        private Pose? m_arrivalPose;
        private CartController m_cart;
        private SplineContainer m_bedroom;
        private BedroomWakeUpEntry m_wakeUp;
        private Color m_background;
        private CameraClearFlags m_clearFlags;
        private GUIStyle m_button;
        private Font m_font;

        // 同一シーンでは、出発後に休止した駅をそのまま帰還線の終点に移す。
        // 配置参照を持たない旧シーンでは、従来どおり必要時に生成する。
        internal static TerminalTrack AcquireStation(UnityEngine.SceneManagement.Scene scene, Transform parent = null)
        {
            var entry = Checkpoints(scene);
            if (entry && entry.Station)
            {
                var station = entry.Station;
                if (parent) station.transform.SetParent(parent, true);
                station.gameObject.SetActive(true);
                return station;
            }

            string asset = UsesObservatory(scene) ? "ObservatoryPlatform" : "TerminalPlatform";
            return Instantiate(Resources.Load<TerminalTrack>(asset), parent);
        }

        // StageSpline の初期化後、寝室の起床判定より先にホームへ停める。
        public void Park(CartController cart, SplineContainer bedroom, BedroomWakeUpEntry wakeUp)
        {
            m_cart = cart;
            m_bedroom = bedroom;
            m_wakeUp = wakeUp;
            var server = BookNetworkServer.Instance;
            if (!m_atTitle) server?.OpenBookAtTitle();
            var practice = Checkpoints(cart.gameObject.scene).Practice;
            if (server && practice)
            {
                server.SetLessonState((byte)practice.StartStep, 0);
#if UNITY_EDITOR
                if (practice.Effects) practice.Effects.PreloadBallVisuals(practice.Lesson);
#endif
            }
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayBGMCrossFade(TITLE_BGM_ID, TITLE_BGM_FADE_IN_SECONDS);
            }
            // 帰着直後だけは駅の位置と向きを引き継ぎ、平行光と光芒の向きを変えない。
            var scene = cart.gameObject.scene;
            m_platform = AcquireStation(scene);
            if (m_arrivalPose.HasValue)
                m_platform.transform.SetPositionAndRotation(m_arrivalPose.Value.position, m_arrivalPose.Value.rotation);
            else if (!Checkpoints(scene).Station)
                m_platform.transform.SetPositionAndRotation(Vector3.down * 400f, Quaternion.identity);
            m_arrivalPose = null;
            m_platform.UseUpperGate();
            // 初期カメラが廊下の判定に入る前に、ホームで使われる最終照明を適用する。
            // 再読込時に紫色の初期照明から4秒かけて変化するのを防ぐ。
            foreach (var mood in LightMood.All)
            {
                if (mood.gameObject.scene != cart.gameObject.scene || mood.name != "HallwayLightingProfile") continue;
                mood.Apply(0f);
                break;
            }
            var rail = new GameObject("出発線").AddComponent<SplineContainer>();
            rail.transform.SetParent(m_platform.transform, true);
            var spline = new Spline();
            m_platform.AppendTo(spline);
            rail.Spline = spline;
            cart.SetSpline(rail, rail.CalculateLength(), false, true);
            cart.SetSpeed(0);
            cart.enabled = false;
            cart.transform.position = m_platform.Berth + m_platform.HoverOffset;
            var camera = Camera.main;
            m_background = camera.backgroundColor;
            m_clearFlags = camera.clearFlags;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            CameraManager.Instance?.SwitchCamera("FPSCamera");
            ResetCameraHistory();
            m_atTitle = true;
            CinemachineCore.CameraUpdatedEvent.RemoveListener(HoldStationView);
            m_titleCamera = m_platform.IsObservatory ? camera : null;
            m_heldView = null;
            if (m_titleCamera) CinemachineCore.CameraUpdatedEvent.AddListener(HoldStationView);
        }

        private Camera m_titleCamera;
        private Pose? m_heldView;

        // 停車中の上下動や微振動を背景に伝えない。UI カメラと車体の動きはそのまま。
        private void HoldStationView(CinemachineBrain brain)
        {
            if (!m_atTitle || !m_titleCamera || brain.OutputCamera != m_titleCamera || !m_platform) return;
            if (!m_heldView.HasValue)
            {
                // 浮遊周期のどこで開始しても、目線の高さは同じ位置にそろえる。
                var eye = brain.State.GetFinalPosition() - m_cart.transform.position;
                m_heldView = new Pose(m_platform.Berth + Vector3.up * .105f + eye, brain.State.GetFinalOrientation());
            }
            var pose = m_heldView.Value;
            m_titleCamera.transform.SetPositionAndRotation(pose.position, pose.rotation);
        }

        private static void ResetCameraHistory()
        {
            var camera = CameraManager.Instance?.GetCurrentCamera().GetCamera();
            if (camera) camera.PreviousStateIsValid = false;
        }

        private void Update()
        {
            if (HandleDigestInput() || !m_atTitle) return;
#if UNITY_EDITOR
            if (m_startPractice && !m_loading)
            {
                m_startPractice = false;
                Depart();
                return;
            }
#endif
            if (m_platform && m_cart)
                m_cart.transform.position = m_platform.Berth + m_platform.HoverOffset;
            m_logoAlpha = Mathf.MoveTowards(m_logoAlpha, 1, Mathf.Min(Time.unscaledDeltaTime, .05f) / .85f);
            var keys = Keyboard.current;
            if (keys != null && (keys.enterKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame))
                Depart();
        }

        public void ShowArrival(TerminalTrack station = null)
        {
            if (m_loading) return;
            if (station) m_arrivalPose = new Pose(station.transform.position, station.transform.rotation);
            StartCoroutine(ResetAtStation());
        }

        private IEnumerator ResetAtStation()
        {
            m_loading = true;
            // 到着した乗車視点を保持している間に、一度限りのトリガーと戦闘を初期化する。
            m_logoAlpha = 0;
            yield return new WaitForEndOfFrame();
            m_view = CaptureStation();
            m_viewAlpha = 1;
            BookNetworkServer.Instance?.OpenBookAtTitle();
            m_atTitle = true;
            // シーンの読み込み・初期化がロゴのフェード途中に割り込まないようにする。
            while (m_logoAlpha < 1f) yield return null;
            yield return new WaitForEndOfFrame();
            var load = Load(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path);
            if (load != null)
            {
                yield return load;
                yield return null;
                yield return new WaitForEndOfFrame();
                // 再読込直後の一時的に明るい背景を見せず、出発操作は先に受け付ける。
                m_loading = false;
                yield return BlendView(.65f);
                yield break;
            }
            m_loading = false;
        }

        private static Texture2D CaptureStation()
        {
            var shot = ScreenCapture.CaptureScreenshotAsTexture();
            // 画面の画素は既にsRGB。Linear扱いのままGUIへ戻すと再度明るくなる。
            if (!shot || QualitySettings.activeColorSpace != ColorSpace.Linear || shot.isDataSRGB)
                return shot;

            var image = new Texture2D(shot.width, shot.height, shot.format, false, false);
            image.LoadRawTextureData(shot.GetRawTextureData<byte>());
            image.Apply(false, true);
            Destroy(shot);
            return image;
        }

        private void Depart()
        {
            if (m_loading || !m_atTitle || m_digest) return;
            if (!m_platform)
            {
                // 再読込に失敗した場合は次の操作で再試行する。
                ReleaseView();
                m_atTitle = false;
                m_logoAlpha = 0;
                ShowArrival();
                return;
            }
            m_departStart = Time.unscaledTime;
            StartCoroutine(LeaveStation());
        }

        private IEnumerator LeaveStation()
        {
            m_loading = true;
            m_atTitle = false;
            var camera = Camera.main;
            CinemachineCore.CameraUpdatedEvent.RemoveListener(HoldStationView);
            var held = m_heldView;
            m_heldView = null;
            m_titleCamera = null;
            float departureTime = Time.time;
            float weight = 0f;
            void Sway(CinemachineBrain brain)
            {
                if (brain.OutputCamera != camera) return;
                // 本編の照準は Camera.main を向く。合成用カメラと同じ位置に合わせておく。
                if (ActivePractice && ActivePractice.View)
                {
                    var eye = ActivePractice.View.transform;
                    camera.transform.SetPositionAndRotation(eye.position, eye.rotation);
                    return;
                }
                float phase = (Time.time - departureTime) * 9f;
                var rotation = brain.State.GetFinalOrientation();
                float lift = .017f * Mathf.Sin(phase) * weight;
                var position = brain.State.GetFinalPosition() + rotation * Vector3.up * lift;
                rotation *= Quaternion.Euler(.38f * Mathf.Cos(phase) * weight, 0, .22f * Mathf.Sin(phase * .53f) * weight);
                if (held.HasValue)
                {
                    // 出発の加速中に、固定していた目線から通常の乗車カメラへ戻す。
                    float blend = Mathf.SmoothStep(0f, 1f, (Time.time - departureTime) / .6f);
                    position = Vector3.Lerp(held.Value.position, position, blend);
                    rotation = Quaternion.Slerp(held.Value.rotation, rotation, blend);
                }
                camera.transform.SetPositionAndRotation(position, rotation);
            }
            CinemachineCore.CameraUpdatedEvent.AddListener(Sway);
            try
            {
                yield return RollOut(camera, value => weight = value);
            }
            finally
            {
                CinemachineCore.CameraUpdatedEvent.RemoveListener(Sway);
            }
#if UNITY_EDITOR
            if (m_afterPractice.HasValue)
            {
                var next = m_afterPractice.Value;
                m_afterPractice = null;
                m_loading = false;
                Go(next);
                yield break;
            }
#endif
            m_cart.SetSpeed(1f);
            m_cart.enabled = true;
            BookNetworkServer.Instance?.BeginGame();
            if (m_wakeUp && m_wakeUp.isActiveAndEnabled) m_wakeUp.BeginDeparture();
            m_loading = false;
        }

        private IEnumerator RollOut(Camera camera, System.Action<float> setSway)
        {
            var start = m_platform.Berth;
            float initialAlpha = m_logoAlpha;
            const float seconds = 1.55f;
            CameraManager.Instance?.SetRateOnTrolleyShake(1f);
            for (float t = 0; t < seconds; t += Time.deltaTime)
            {
                setSway(Mathf.SmoothStep(0, 1, t / .65f));
                m_logoAlpha = initialAlpha * (1f - Mathf.SmoothStep(0, 1, t / .7f));
                // ホームで 4m/s まで加速し、トンネルに入るまでは等速で進む。
                float hover = 1f - Mathf.SmoothStep(0f, 1f, t / seconds);
                m_cart.transform.position = start + m_platform.Departure * (2f * t * t / seconds)
                    + m_platform.HoverOffset * hover;
                yield return null;
            }
            m_logoAlpha = 0;
            for (float distance = 3.1f; distance < m_platform.FadeDistance; distance += 4f * Time.deltaTime)
            {
                float remaining = m_platform.FadeDistance - distance;
                if (m_platform.IsObservatory)
                {
                    // 車体のみの画と重ねる前に、専用の上下動を徐々に収める。
                    setSway(Mathf.SmoothStep(0f, 1f, remaining / 3f));
                }
                else m_platform.SetPlatformBrightness(Mathf.SmoothStep(0f, 1f, remaining));
                m_cart.transform.position = m_platform.DeparturePoint(distance);
                yield return null;
            }
            m_platform.SetPlatformBrightness(0f);
            yield return RideThroughDarkness(camera, setSway);
        }

        private IEnumerator RideThroughDarkness(Camera camera, System.Action<float> setSway)
        {
            // 本番カメラの合成結果やUIを取り込まず、車体だけを黒背景に描画する。
            const int isolatedLayer = 30;
            var wagon = m_cart.transform.Find("wagon");
            var frame = new RenderTexture(Screen.width, Screen.height, 24, RenderTextureFormat.ARGB32);
            frame.Create();
            var capture = new GameObject("Wagon only").AddComponent<Camera>();
            capture.CopyFrom(camera);
            // PC_Renderer の距離フォグ・光芒は通常カメラの黒いクリア色にも合成される。
            // オフスクリーンの車体撮影では両方の対象外にする。
            capture.cameraType = CameraType.Reflection;
            // 乗車カメラの最終姿勢（Cinemachine の揺れを含む）を毎フレーム共有。
            capture.transform.SetParent(camera.transform, false);
            capture.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            capture.clearFlags = CameraClearFlags.SolidColor;
            capture.backgroundColor = Color.black;
            capture.cullingMask = 1 << isolatedLayer;
            capture.useOcclusionCulling = false;
            capture.targetTexture = frame;
            var layers = new Dictionary<GameObject, int>();
            int originalMask = camera.cullingMask;
            try
            {
                camera.cullingMask |= 1 << isolatedLayer;
                foreach (var renderer in (wagon ? wagon : m_cart.transform).GetComponentsInChildren<Renderer>())
                {
                    if (!(renderer is MeshRenderer || renderer is SkinnedMeshRenderer)) continue;
                    var item = renderer.gameObject;
                    if (layers.TryAdd(item, item.layer)) item.layer = isolatedLayer;
                }
                m_view = frame;
                bool observatory = m_platform.IsObservatory;
                float fadeSeconds = observatory ? 1.75f : 2.2f;
                var origin = m_platform.DeparturePoint(m_platform.FadeDistance);
                for (float t = 0; t < fadeSeconds; t += Mathf.Min(Time.deltaTime, .05f))
                {
                    // DrawStation 側で SmoothStep を適用。車体を残して周囲だけを暗くする。
                    // 車体だけの画をゲート内の照度で保持し、寝室への移動時も同じ画から明転する。
                    if (observatory && t >= .25f) capture.enabled = false;
                    m_viewAlpha = t / fadeSeconds;
                    m_cart.transform.position = origin + m_platform.Departure * (4f * t);
                    yield return null;
                }
                m_viewAlpha = 1f;
                origin += m_platform.Departure * (4f * fadeSeconds);
                const float entrySpeed = .65f;
                for (float t = 0; t < 1f; t += Mathf.Min(Time.deltaTime, .05f))
                {
                    float distance = 4f * t - .5f * (4f - entrySpeed) * t * t;
                    m_cart.transform.position = origin + m_platform.Departure * distance;
                    yield return null;
                }

                camera.clearFlags = m_clearFlags;
                camera.backgroundColor = m_background;
                if (m_platform.IsObservatory) m_platform.gameObject.SetActive(false);
                else Destroy(m_platform.gameObject);
                m_platform = null;
                // 駅を抜けた黒背景と乗車用の合成カメラをそのまま使う。未配置のシーンは従来どおり。
                var practice = Checkpoints(m_cart.gameObject.scene).Practice;
                var server = BookNetworkServer.Instance;
                if (practice && server)
                {
                    ActivePractice = practice;
                    int mask = 3;
#if UNITY_EDITOR
                    mask = PracticePlayers;
#endif
                    yield return practice.Run(server, m_cart.transform, capture, mask);
                    ActivePractice = null;
#if UNITY_EDITOR
                    if (m_afterPractice.HasValue) yield break;
#endif
                }
                m_cart.SetSpline(m_bedroom, 0, false, true);
                ResetCameraHistory();
                // 見回しを使わない場合は、明転中に通常走行の初速まで加速する。
                float exitSpeed = m_wakeUp && m_wakeUp.isActiveAndEnabled ? 0f : 1f;
                const float duration = 2.6f;
                float elapsed = 0f;
                while (elapsed < duration)
                {
                    yield return null;
                    elapsed = Mathf.Min(duration, elapsed + Mathf.Min(Time.deltaTime, .05f));
                    float u = elapsed / duration;
                    if (!observatory) setSway(Mathf.SmoothStep(1f, 0f, u));
                    float distance = elapsed * Mathf.Lerp(entrySpeed, exitSpeed, .5f * u);
                    m_cart.SetSpline(m_bedroom, distance, false, true);
                    m_viewAlpha = 1f - u;
                }
            }
            finally
            {
                if (camera) camera.cullingMask = originalMask;
                foreach (var pair in layers)
                    if (pair.Key) pair.Key.layer = pair.Value;
                if (capture)
                {
                    capture.enabled = false;
                    capture.targetTexture = null;
                    Destroy(capture.gameObject);
                }
                if (m_view == frame) ReleaseView();
                else Destroy(frame);
            }
        }

        private IEnumerator BlendView(float seconds)
        {
            var arrival = m_view;
            var lighting = FindFirstObjectByType<LightMoodDirector>();
            while (m_view == arrival && m_viewAlpha > 0)
            {
                if (!m_atTitle) break;
                if (lighting && lighting.IsBlending)
                {
                    yield return null;
                    continue;
                }
                m_viewAlpha = Mathf.MoveTowards(m_viewAlpha, 0, Mathf.Min(Time.unscaledDeltaTime, .05f) / seconds);
                yield return null;
            }
            if (m_view == arrival) ReleaseView();
        }

        private void ReleaseView()
        {
            if (m_view) Destroy(m_view);
            m_view = null;
            m_viewAlpha = 0;
        }

        private void DrawStation()
        {
            if (!m_view && m_logoAlpha <= 0) return;
            var old = GUI.color;
            GUI.depth = -9900;
            if (m_view)
            {
                float opacity = Mathf.SmoothStep(0, 1, m_viewAlpha);
                var screen = new Rect(0, 0, Screen.width, Screen.height);
                GUI.color = new Color(1, 1, 1, opacity);
                GUI.DrawTexture(screen, m_view, ScaleMode.ScaleAndCrop, opacity < 1f);
            }
            if (m_logo && m_logoAlpha > 0)
            {
                float unit = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
                float mid = Screen.width * .5f;
                float alpha = Mathf.SmoothStep(0, 1, m_logoAlpha);
                GUI.color = new Color(1, 1, 1, alpha);
                GUI.DrawTexture(new Rect(mid - 370 * unit, Screen.height * .46f - 264 * unit,
                    740 * unit, 528 * unit), m_logo, ScaleMode.ScaleToFit);
                if (m_platform && m_departArt && m_spiralArt)
                    DrawDeparture(mid, unit, alpha);
                else if (m_atTitle && !m_loading)
                {
                    if (m_button == null)
                    {
                        m_font = Font.CreateDynamicFontFromOSFont(new[] { "Meiryo", "Yu Gothic", "Arial" }, 36);
                        m_button = new GUIStyle(GUI.skin.button) { font = m_font, fontStyle = FontStyle.Bold };
                    }
                    m_button.fontSize = Mathf.RoundToInt(28 * unit);
                    if (GUI.Button(new Rect(mid - 135 * unit, Screen.height * .86f, 270 * unit, 60 * unit),
                        m_platform ? "出発する" : "もう一度準備する", m_button)) Depart();
                }
            }
            GUI.color = old;
        }

        private void DrawDeparture(float mid, float unit, float alpha)
        {
            bool ready = m_atTitle && !m_loading;
            float t = ready ? 0f : Mathf.Clamp01((Time.unscaledTime - m_departStart) / .44f);
            if (t >= 1f) return;
            float size = unit * (1f + .52f * (1f - (1f - t) * (1f - t)));
            float y = Screen.height * .89f;
            GUI.color = new Color(1, 1, 1, alpha * (1f - Mathf.SmoothStep(0, 1, t)));
            var rect = new Rect(mid - 135 * size, y - 50 * size, 270 * size, 100 * size);
            GUI.DrawTexture(rect, m_departArt, ScaleMode.ScaleToFit);
            var matrix = GUI.matrix;
            for (int side = -1; side <= 1; side += 2)
            {
                var center = new Vector2(mid + side * 85 * size, y);
                GUIUtility.RotateAroundPivot(side * (Time.unscaledTime * 96f % 360f), center);
                GUI.DrawTexture(new Rect(center.x - 10.5f * size, y - 11.25f * size, 21 * size, 22.5f * size),
                    m_spiralArt, ScaleMode.ScaleToFit);
                GUI.matrix = matrix;
            }
            if (ready && GUI.Button(rect,
                    GUIContent.none, GUIStyle.none)) Depart();
        }

        private void OnDestroy()
        {
            CinemachineCore.CameraUpdatedEvent.RemoveListener(HoldStationView);
            ReleaseView();
            if (m_font) Destroy(m_font);
        }
    }
}
