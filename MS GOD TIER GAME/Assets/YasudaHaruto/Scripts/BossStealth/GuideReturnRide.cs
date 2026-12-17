using System.Collections;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Splines;

namespace YasudaHaruto
{
    public sealed class GuideReturnRide : MonoBehaviour
    {
        private const float SecondsPerGuide = GuideResultPaper.RevealSeconds + GuideResultPaper.FlightSeconds;
        private const string RESULT_BGM_ID = "Result_BGM";
        private const float RESULT_BGM_FADE_IN_SECONDS = 1.5f;
        private const float TERMINAL_RETURN_BGM_FADE_OUT_SECONDS = 2.5f;
        private const float TERMINAL_RETURN_BGM_FADE_OUT_DISTANCE = 10f;
        private CartController m_cart;
        private SplineContainer m_route;
        private SplineContainer m_bedroom;
        private float m_length;
        private float m_cruiseSpeed;
        private float m_gateDistance = float.PositiveInfinity;
        private TerminalTrack m_platform;
        private Light m_trackLight;
        private Material m_dawn;
        private Material m_railShade;
        private Renderer m_shadeRenderer;
        private Renderer m_gate;
        private float m_glow;
        private static readonly int s_open = Shader.PropertyToID("_Opening");
        private bool m_readyToPark;
        private bool m_leftStage;
        private bool m_hasFadedOutResultBgmFlag;
        public bool HasArrived { get; private set; }

        public void BeginTerminalReturn(CartController cart) => Begin(cart, null);

        public void BeginResultPreview(CartController cart)
        {
            // 7キーでは壁の出口や床を経由せず、他の部屋と重ならない水平な直線に入る。
            BuildRoute(Vector3.down * 400f, Vector3.forward, null, true);
            Begin(cart, null, true);
            var camera = CameraManager.Instance?.GetCurrentCamera().GetCamera();
            if (camera) camera.PreviousStateIsValid = false;
        }

        // 扉が開く前に、出口レールの実際の終点・接線にトンネルを接続する。
        // 準備中はワゴンの速度やカメラに触れない。
        public void PrepareWallExit(SplineContainer exit)
        {
            BuildRoute(exit.EvaluatePosition(1f), ((Vector3)exit.EvaluateTangent(1f)).normalized, null);
            // Hide the other branch's exposed shell before the exit doors open.
            if (m_dawn && transform.parent && transform.parent.Find("RideAction/RollerCoaster Course") is Transform course)
                foreach (var renderer in course.GetComponentsInChildren<Renderer>())
                    renderer.enabled = false;
        }

        public void Begin(CartController cart, SplineContainer bedroom) => Begin(cart, bedroom, false);

        private void Begin(CartController cart, SplineContainer bedroom, bool preview)
        {
            m_cart = cart;
            m_bedroom = bedroom;
            var catalog = GuideResultCatalog.Load();
            var defeated = new List<GuideResultCatalog.Entry>();
            foreach (var species in EncounterDefeatRecord.DefeatOrder)
            {
                var entry = System.Array.Find(catalog.Entries, item => item.species == species);
                if (entry != null) defeated.Add(entry);
            }

            bool enteringFromWall = !preview && m_route != null;
            if (!m_route) BuildRoute(cart.transform.position, cart.transform.forward, bedroom);
            CameraManager.Instance?.SwitchCamera("FPSCamera");
            float offset = enteringFromWall ? Mathf.Max(0f, cart.SplineOffset - cart.CurrentSpline.CalculateLength())
                : preview ? 11f : 0f;
            cart.SetSpline(m_route, offset, false, !enteringFromWall);
            m_cruiseSpeed = m_length / Mathf.Max(18f, 7f + SecondsPerGuide * defeated.Count);
            // 最後の紙面が吸い込まれるまで出口の光が画面を覆わないようにする。
            if (m_dawn && defeated.Count > 0)
            {
                float readingTime = 4.5f + SecondsPerGuide * defeated.Count;
                m_cruiseSpeed = Mathf.Min(m_cruiseSpeed, Mathf.Max(1f, (m_gateDistance - offset - 17f) / readingTime));
            }
            if (!enteringFromWall) cart.SetSpeed(Mathf.Min(2.4f, m_cruiseSpeed));
            if (m_platform)
            {
                m_trackLight = new GameObject("帰還線の足元灯").AddComponent<Light>();
                m_trackLight.transform.SetParent(m_route.transform, false);
                m_trackLight.type = LightType.Spot;
                m_trackLight.color = new Color(1f, .81f, .58f);
                m_trackLight.range = 12f;
                m_trackLight.spotAngle = 105f;
                m_trackLight.innerSpotAngle = 62f;
                m_trackLight.shadows = LightShadows.None;
                m_trackLight.intensity = 0f;
            }
            if (!enteringFromWall && AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayBGMCrossFade(RESULT_BGM_ID, RESULT_BGM_FADE_IN_SECONDS);
            }
            StartCoroutine(ShowResults(defeated));
        }

        private void BuildRoute(Vector3 start, Vector3 forward, SplineContainer bedroom, bool preview = false)
        {
            var tunnel = new GameObject("帰還トンネル");
            tunnel.transform.SetParent(transform, true);
            m_route = tunnel.AddComponent<SplineContainer>();
            var end = bedroom ? (Vector3)bedroom.EvaluatePosition(0f) : start + forward * 100f;
            var arrival = bedroom ? ((Vector3)bedroom.EvaluateTangent(0f)).normalized :
                Vector3.ProjectOnPlane(forward, Vector3.up).normalized;
            var approach = end - arrival * 24f;
            var first = start + forward * 24f;
            var middle = (first + approach) * .5f;
            middle.y = Mathf.Min(start.y, end.y) - 9f;
            var points = new[] { start, start + forward * 6f, first, middle, approach,
                end - arrival * 6f };
            var spline = new Spline();
            for (int i = 0; i < points.Length; i++)
            {
                if (preview && i == 2)
                    spline.Add(new BezierKnot((float3)(start + forward * 16f)), TangentMode.AutoSmooth);
                spline.Add(new BezierKnot((float3)points[i]), TangentMode.AutoSmooth);
            }
            int mouthIndex = spline.Count;
            bool upperGate = !bedroom && RideSceneFlow.IsPresentation(gameObject.scene);
            if (bedroom)
                spline.Add(new BezierKnot((float3)end), TangentMode.AutoSmooth);
            else
            {
                var station = Instantiate(Resources.Load<TerminalTrack>("TerminalPlatform"), tunnel.transform);
                if (upperGate)
                {
                    station.UseUpperGate();
                    m_platform = station;
                }
                station.DockAt(end, arrival);
                station.AppendTo(spline);
            }
            m_route.Spline = spline;
            m_length = m_route.CalculateLength();
            // 円形の入口から先には駅モデルの内壁と線路がある。
            float tunnelEnd = spline.ConvertIndexUnit(mouthIndex, PathIndexUnit.Knot, PathIndexUnit.Normalized);
            if (upperGate) m_gateDistance = tunnelEnd * m_length;
            if (m_platform && m_platform.IsObservatory)
                CreateDawn(tunnel.transform, end, arrival);
            else
                tunnel.AddComponent<GuideTunnelShell>().Build(m_route, m_length, tunnelEnd, upperGate);
        }

        private void CreateDawn(Transform parent, Vector3 end, Vector3 forward)
        {
            // ホームの外側を見せず、手前の車体・レール・紙面は通常どおり描画する。
            var screen = GameObject.CreatePrimitive(PrimitiveType.Quad);
            screen.name = "帰着口の光";
            screen.transform.SetParent(parent, false);
            screen.transform.SetPositionAndRotation(end - forward * 1.5f + Vector3.up * .41f,
                Quaternion.LookRotation(forward, Vector3.up));
            screen.transform.localScale = new Vector3(450f, 240f, 1f);
            var collider = screen.GetComponent<Collider>();
            collider.enabled = false;
            Destroy(collider);
            m_gate = screen.GetComponent<Renderer>();
            m_gate.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            m_dawn = new Material(Resources.Load<Shader>("TerminalDawn"));
            m_gate.sharedMaterial = m_dawn;
        }

        // 駅の Start でレールのメッシュが生成されてから設定する。
        private void ShadeRails(float distance)
        {
            if (distance <= 4f)
            {
                if (m_shadeRenderer) m_shadeRenderer.enabled = false;
                return;
            }
            if (!m_shadeRenderer)
            {
                if (!m_platform.TryGetComponent<MeshFilter>(out var track)) return;
                // 帰還線だけに同じメッシュを重ねる。深度が一致する線路の画素だけを暗くする。
                var shade = new GameObject("帰還線の遠景減光");
                shade.transform.SetParent(m_platform.transform, false);
                shade.AddComponent<MeshFilter>().sharedMesh = track.sharedMesh;
                m_shadeRenderer = shade.AddComponent<MeshRenderer>();
                m_shadeRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                m_railShade = new Material(Resources.Load<Shader>("ReturnRailShade"));
                m_shadeRenderer.sharedMaterial = m_railShade;
            }
            m_railShade.SetFloat(s_open, Mathf.InverseLerp(16f, 4f, distance));
        }

        private void UpdateDawn(float distance)
        {
            if (!m_dawn) return;
            m_dawn.SetFloat(s_open, Mathf.InverseLerp(26f, 2.6f, distance));
            // 白く包まれた間に遮蔽を外し、ゲート内を抜けるにつれてホームを見せる。
            m_gate.enabled = distance > 2.4f;
            ShadeRails(distance);
            m_glow = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(6.6f, 2.6f, distance))
                * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-5.6f, 2.2f, distance));
        }

        private void OnGUI()
        {
            if (m_glow <= 0f || Event.current.type != EventType.Repaint) return;
            Color previous = GUI.color;
            GUI.color = new Color(1f, .965f, .87f, m_glow);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = previous;
        }

        private void OnDestroy()
        {
            if (m_dawn) Destroy(m_dawn);
            if (m_railShade) Destroy(m_railShade);
        }

        private IEnumerator ShowResults(List<GuideResultCatalog.Entry> entries)
        {
            yield return new WaitForSeconds(2.5f);
            var canvas = new GameObject("リザルトの見開き", typeof(RectTransform)).AddComponent<Canvas>();
            canvas.transform.SetParent(transform, false);
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            var camera = Camera.main;
            canvas.worldCamera = camera;
            canvas.planeDistance = camera.nearClipPlane + .2f;
            canvas.sortingOrder = 20;
            var papers = new List<GuideResultPaper>(entries.Count);
            for (int i = 0; i < entries.Count; i++)
            {
                var paper = new GameObject(entries[i].complete.name, typeof(RectTransform)).AddComponent<GuideResultPaper>();
                paper.transform.SetParent(canvas.transform, false);
                paper.Initialize(camera, m_cart.transform, (RectTransform)canvas.transform, entries[i], i, entries.Count);
                papers.Add(paper);
            }
            yield return new WaitForSeconds(.85f);
            foreach (var paper in papers) yield return paper.Reveal();
            yield return new WaitForSeconds(.8f);
            for (int i = 0; i < papers.Count; i++)
            {
                yield return papers[i].FlyToCart(entries[i].complete.PageId);
            }
            Destroy(canvas.gameObject);
            m_readyToPark = true;
        }

        private void LateUpdate()
        {
            if (!m_cart) return;
            if (m_platform)
            {
                m_platform.UpdateArrivalLight(m_cart.transform.position, m_cart.SplineOffset);
                UpdateDawn(m_gateDistance - m_cart.SplineOffset);
            }
            float remaining = m_length - m_cart.SplineOffset;
            // 最後の水平区間で浮き始め、停車後もタイトルと同じ高さに保つ。
            if (m_platform && remaining < 2f)
            {
                Vector3 position = m_cart.transform.position;
                position.y = m_platform.Berth.y + m_platform.HoverOffset.y * Mathf.SmoothStep(0f, 1f, 1f - remaining / 2f);
                m_cart.transform.position = position;
            }
            if (HasArrived) return;
            if (m_readyToPark && !m_hasFadedOutResultBgmFlag
                && (m_cart.SplineOffset >= m_gateDistance || remaining <= TERMINAL_RETURN_BGM_FADE_OUT_DISTANCE))
            {
                FadeOutResultBgmForTerminal();
            }
            // 暗い谷間でも枕木が読めるように進行方向を照らし、ホーム灯の手前で消す。
            if (m_trackLight && m_trackLight.enabled)
            {
                float t = Mathf.Clamp01(m_cart.SplineOffset / m_length);
                Vector3 forward = m_route.EvaluateTangent(t);
                if (forward.sqrMagnitude > .0001f)
                {
                    var frame = Quaternion.LookRotation(forward, Vector3.up);
                    m_trackLight.transform.SetPositionAndRotation(m_cart.transform.position + frame * Vector3.up * 2.2f,
                        frame * Quaternion.Euler(38f, 0f, 0f));
                }
                float distance = m_gateDistance - m_cart.SplineOffset;
                m_trackLight.intensity = 12f * Mathf.SmoothStep(0f, 1f, distance / 7f);
                if (m_platform && m_platform.IsObservatory)
                {
                    // 下り坂で視線が枕木に向く間は、車体の先を照らして停車前に消す。
                    float slope = Mathf.SmoothStep(0f, 1f, (10f - remaining) / 5f)
                        * Mathf.SmoothStep(0f, 1f, remaining / 4f);
                    m_trackLight.intensity += 8f * slope;
                    if (remaining <= .03f) m_trackLight.enabled = false;
                }
                else if (distance <= 0f) m_trackLight.enabled = false;
            }
            if (!m_bedroom && !m_leftStage && m_cart.SplineOffset > 9f)
            {
                // 出口がトンネルの背後に隠れた時点で元の舞台を片づける。
                // 壁ルートと駅は別セットなので、駅の開口から元の部屋が見えないようにする。
                m_leftStage = true;
                foreach (var renderer in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                {
                    var item = renderer.transform;
                    if (item.gameObject.scene == gameObject.scene && !item.IsChildOf(m_cart.transform) &&
                        !item.IsChildOf(m_route.transform) && !item.GetComponentInParent<GuideResultPaper>())
                        renderer.enabled = false;
                }
                var camera = Camera.main;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = RideSceneFlow.IsPresentation(gameObject.scene)
                    ? Color.black : new Color(.065f, .085f, .14f);
            }
            if (remaining <= .03f && m_readyToPark)
            {
                m_cart.SetSpeed(0f);
                if (m_bedroom) m_cart.SetSpline(m_bedroom, 0f, false, true);
                else StartCoroutine(ReturnToTitle());
                HasArrived = true;
                return;
            }
            float dt = Mathf.Max(Time.deltaTime, .001f);
            float limit = Mathf.Max(0f, remaining - (m_readyToPark ? 0f : 4f));
            if (m_dawn && !m_readyToPark)
                limit = Mathf.Min(limit, Mathf.Max(0f, m_gateDistance - m_cart.SplineOffset - 12f));
            float targetSpeed = m_cruiseSpeed;
            if (m_cart.SplineOffset >= m_gateDistance - 10f)
                targetSpeed = Mathf.Min(targetSpeed, 3.6f);
            float speed = Mathf.MoveTowards(m_cart.Speed, targetSpeed, 2.5f * dt);
            m_cart.SetSpeed(Mathf.Min(speed, Mathf.Sqrt(5f * limit), limit / dt));
        }

        private IEnumerator ReturnToTitle()
        {
            FadeOutResultBgmForTerminal();
            // ホームに停車したことを見せてから、同じホームにあるタイトルを開く。
            yield return new WaitForSeconds(.8f);
            if (RideSceneFlow.IsPresentation(gameObject.scene))
                RideSceneFlow.Instance.ShowArrival(m_platform);
            else RideSceneFlow.Instance.Go(RideStop.Title);
        }

        private void FadeOutResultBgmForTerminal()
        {
            if (m_hasFadedOutResultBgmFlag) return;
            m_hasFadedOutResultBgmFlag = true;
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.StopBGMFadeOut(TERMINAL_RETURN_BGM_FADE_OUT_SECONDS);
            }
        }
    }
}

