using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Cinemachine;

namespace YasudaHaruto.WallRoom
{
    public sealed class WallRoomBranch : GimmickSpline
    {
        [Serializable]
        private class Route
        {
            public Vector3 m_position;
            public SplineController2 m_toSpline;
            public GimmickAnimPlayer m_openDoors;
            public Transform m_hinge;
            public TargetableObject m_target;
            public Transform[] m_objects;
            public Animator m_roomDoorAnimator;
            public Renderer m_frame;
            public bool HasIncomingCast { get; set; }
            private Renderer m_panel;
            private MaterialPropertyBlock m_tint;
            private float m_brightness = -1f;
            private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

            private Quaternion m_closedRotation;
            private float m_rattleWeight, m_rattlePhase;

            private GameObject m_preview;

            // Show only scenery. The actual spline, enemy and door triggers stay idle until impact.
            public void BuildPreview(Transform rooms)
            {
                if (m_preview) return;
                m_preview = new GameObject("View through " + m_target.name);
                m_preview.SetActive(false);
                m_preview.transform.SetParent(rooms.parent, false);
                foreach (var root in m_objects)
                {
                    Vector3 shift = root.IsChildOf(rooms) ? m_position - rooms.position : Vector3.zero;
                    foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
                    {
                        if (!filter.sharedMesh || !filter.TryGetComponent(out MeshRenderer source) || !source.enabled) continue;
                        var bounds = source.bounds;
                        bounds.center += shift;
                        if (bounds.SqrDistance(m_target.transform.position) > 12f * 12f) continue;
                        bool visible = true;
                        for (var t = filter.transform; t != root; t = t.parent)
                            if (!t.gameObject.activeSelf) { visible = false; break; }
                        if (!visible) continue;

                        var copy = new GameObject(source.name);
                        copy.layer = source.gameObject.layer;
                        copy.transform.SetParent(filter.transform, false);
                        copy.transform.SetParent(m_preview.transform, true);
                        copy.transform.position += shift;
                        copy.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                        var renderer = copy.AddComponent<MeshRenderer>();
                        renderer.sharedMaterials = source.sharedMaterials;
                        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    }
                }
            }
            public void BeginPreview()
            {
                m_closedRotation = m_hinge.localRotation;
                m_rattleWeight = m_rattlePhase = 0f;
            }

            public void Rattle(bool aimed, float dt)
            {
                if (!m_hinge || (!aimed && m_rattleWeight == 0f)) return;
                m_rattleWeight = Mathf.MoveTowards(m_rattleWeight, aimed ? 1f : 0f,
                    dt / (aimed ? .15f : .42f));
                m_rattlePhase += dt * (2f * Mathf.PI * 3.8f);
                float angle = 18f * m_rattleWeight * (.5f - .5f * Mathf.Cos(m_rattlePhase));
                m_hinge.localRotation = m_closedRotation * Quaternion.Euler(0f, -angle, 0f);
                if (m_preview && m_preview.activeSelf != (m_rattleWeight > 0f))
                    m_preview.SetActive(m_rattleWeight > 0f);
                if (m_rattleWeight == 0f) m_rattlePhase = 0f;
            }
            public void SetGlow(float amount)
            {
                // ワープでシーンを破棄すると、EndVisit より先に扉が破棄される場合がある。
                if (!m_hinge || m_brightness == amount) return;
                if (!m_panel) m_panel = m_hinge.GetComponentInChildren<MeshRenderer>();
                m_tint ??= new MaterialPropertyBlock();
                m_brightness = amount;
                Tint(m_panel, amount);
                Tint(m_frame, amount);
            }

            private void Tint(Renderer renderer, float amount)
            {
                if (!renderer) return;
                Color color = renderer.sharedMaterial.GetColor(BaseColor);
                float alpha = color.a;
                color *= 1f + amount * 2.3f;
                color.a = alpha;
                renderer.GetPropertyBlock(m_tint);
                m_tint.SetColor(BaseColor, color);
                renderer.SetPropertyBlock(m_tint);
            }
        }
        [SerializeField] private CartController m_cart;
        [SerializeField] private Transform m_rooms;
        [SerializeField] private GimmickSplineStop m_stop;
        [SerializeField] private GimmickSplineSwitchPoint m_switchPoint;
        [SerializeField] private Route[] m_routes;
        [SerializeField] private MagicData m_openMagic;
        [SerializeField, Range(0f, 1f), Tooltip("入力待ちの全扉の発光強度。0で従来の順送り")]
        private float m_idlePulseStrength;
        [Header("SE")]
        [SerializeField] private string m_doorCreakSeId = "DoorCreakBig_SE";
        [SerializeField, Min(0f)] private float m_doorCreakSeDelay = 0f;
        [Header("BGM")]
        [SerializeField] private string m_bunkiBgmId = "Bunki_BGM";
        [SerializeField, Min(0f)] private float m_bunkiBgmFadeDuration = 1.5f;
        private BookNetworkServer m_server;
        private float m_visitStart;
        private bool m_castThisFrame;
        private MagicBulletController[] m_projectiles = Array.Empty<MagicBulletController>();
        private bool m_selected;
        private bool m_atBranch;
        private CinemachineBasicMultiChannelPerlin m_pausedNoise;
        private CinemachineBrain m_brain;

        private void Update()
        {
            if (m_cart.CurrentSpline != Spline)
            {
                if (m_atBranch) EndVisit();
                return;
            }

            BeginVisit();
            UpdateStoppedCamera();
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.f1Key.wasPressedThisFrame) SetRoute(0);
            else if (keyboard.f2Key.wasPressedThisFrame) SetRoute(1);
            else if (keyboard.f3Key.wasPressedThisFrame) SetRoute(2);
        }

        private void BeginVisit()
        {
            if (m_atBranch) return;
            m_atBranch = true;
            if (AudioManager.Instance != null && !string.IsNullOrEmpty(m_bunkiBgmId))
            {
                AudioManager.Instance.PlayBGMCrossFade(m_bunkiBgmId, m_bunkiBgmFadeDuration);
            }
            if (Camera.main) Camera.main.TryGetComponent(out m_brain);
            m_selected = false;
            m_visitStart = Time.time;
            m_castThisFrame = false;
            m_projectiles = Array.Empty<MagicBulletController>();
            SetDoorTargets(true);
            m_switchPoint.TargetSplineController = null;
            foreach (var route in m_routes)
            {
                route.BuildPreview(m_rooms);
                route.BeginPreview();
                route.HasIncomingCast = false;
                foreach (var item in route.m_objects)
                    item.gameObject.SetActive(false);
            }
        }

        private void UpdateStoppedCamera()
        {
            var camera = m_brain ? m_brain.ActiveVirtualCamera as CinemachineCamera : null;
            var noise = camera && Mathf.Approximately(m_cart.Speed, 0f)
                ? camera.GetComponent<CinemachineBasicMultiChannelPerlin>() : null;
            if (noise == m_pausedNoise) return;
            ResumeCamera();
            if (noise && noise.enabled)
            {
                noise.enabled = false;
                m_pausedNoise = noise;
            }
        }

        private void ResumeCamera()
        {
            if (m_pausedNoise) m_pausedNoise.enabled = true;
            m_pausedNoise = null;
        }

        private void LateUpdate()
        {
            if (!m_atBranch || m_selected) return;
            if (!m_server && BookNetworkServer.Instance)
            {
                m_server = BookNetworkServer.Instance;
                m_server.CastMagicReceived += OnCast;
            }

            if (m_castThisFrame)
            {
                // FireBullet runs in the cast event. Resolve its live projectile after all listeners finish.
                m_projectiles = FindObjectsByType<MagicBulletController>(FindObjectsSortMode.None);
                m_castThisFrame = false;
            }
            bool flying = Array.Exists(m_projectiles, IsOpenProjectile);
            bool first = m_server && m_openMagic && m_server.IsAimingMagic(PLAYER_SLOT.PLAYER1, m_openMagic.MagicId);
            bool second = m_server && m_openMagic && m_server.IsAimingMagic(PLAYER_SLOT.PLAYER2, m_openMagic.MagicId);
            var selector = TargetSelector.Instance;
            float elapsed = Time.time - m_visitStart;
            float beat = elapsed / .55f;
            float idleGlow = m_idlePulseStrength > 0f ? IdlePulse(elapsed) : 0f;
            // The route array runs from screen right to screen left.
            int sweep = m_routes.Length - 1 - Mathf.FloorToInt(beat) % m_routes.Length;
            for (int i = 0; i < m_routes.Length; i++)
            {
                float amount = 0f;
                var route = m_routes[i];
                if (flying)
                {
                    if (route.HasIncomingCast) amount = 1f;
                }
                else
                {
                    route.HasIncomingCast = false;
                    if (first || second)
                    {
                        var target = m_routes[i].m_target;
                        if (selector && ((first && selector.GetSelectedTarget(PLAYER_SLOT.PLAYER1) == target) ||
                            (second && selector.GetSelectedTarget(PLAYER_SLOT.PLAYER2) == target))) amount = 1f;
                    }
                    else if (m_idlePulseStrength > 0f) amount = idleGlow;
                    else if (i == sweep) amount = Mathf.Sin(Mathf.PI * Mathf.Repeat(beat, 1f));
                }
                m_routes[i].Rattle(!flying && (first || second) && amount > 0f, Time.deltaTime);
                m_routes[i].SetGlow(amount);
            }
        }

        private float IdlePulse(float seconds)
        {
            // 3枚で同じ波を使い、周期と明るさを少しずつ変える。谷では発光を完全に止める。
            float phase = seconds * 3f + .65f * Mathf.Sin(seconds * 1.34f);
            float wave = Mathf.Clamp01((.55f - Mathf.Cos(phase)) / 1.55f);
            float peak = m_idlePulseStrength * (.85f + .15f * Mathf.Sin(seconds * 1.82f));
            return peak * Mathf.SmoothStep(0f, 1f, wave);
        }

        private static bool IsOpenProjectile(MagicBulletController bullet)
        {
            return bullet && bullet.GetMagicData() && bullet.GetMagicData().MagicType == MAGIC_TYPE.OPEN;
        }

        private void OnCast(PLAYER_SLOT slot, byte magicId, MAGIC_CAST_DIRECTION direction)
        {
            if (!m_openMagic || magicId != m_openMagic.MagicId || !TargetSelector.Instance) return;
            var target = TargetSelector.Instance.GetSelectedTarget(slot);
            foreach (var route in m_routes)
                if (target == route.m_target)
                {
                    route.HasIncomingCast = true;
                    m_castThisFrame = true;
                    break;
                }
        }

        private void EndVisit()
        {
            ResumeCamera();
            if (m_server) m_server.CastMagicReceived -= OnCast;
            m_server = null;
            SetDoorTargets(false);
            foreach (var route in m_routes)
            {
                route.Rattle(false, 1f);
                route.SetGlow(0f);
            }
            m_atBranch = false;
        }

        private void OnDisable()
        {
            if (m_atBranch) EndVisit();
        }
        private void SetDoorTargets(bool available)
        {
            foreach (var route in m_routes)
                if (route.m_target) route.m_target.SetTargetable(available);
        }

        private Route ActivateWallRoom()
        {
            var wall = m_routes[1];
            foreach (var route in m_routes)
                if (route != wall)
                    foreach (var item in route.m_objects) item.gameObject.SetActive(false);
            m_rooms.position = wall.m_position;
            foreach (var item in wall.m_objects) item.gameObject.SetActive(true);
            return wall;
        }

        internal void BeginWallReturn()
        {
            var wall = ActivateWallRoom();
            foreach (var item in wall.m_objects)
            {
                var encounter = item.GetComponentInChildren<WallGhostEncounter>(true);
                if (!encounter) continue;
                encounter.StartAtReturn();
                return;
            }
            Debug.LogError("壁オバケの開始地点が見つかりません。", this);
        }

        public void PlaceAtWallExit(CartController cart)
        {
            var rail = ActivateWallRoom().m_toSpline.Spline;
            cart.SetSpline(rail, rail.CalculateLength(), false, true);
            cart.SetSpeed(0f);
        }

        internal void PlaceAtSpiderRoom(CartController cart)
        {
            if (m_routes == null || m_routes.Length <= 2 || !cart) return;
            var landing = m_routes[2];
            foreach (var route in m_routes)
                if (route != landing)
                    foreach (var item in route.m_objects) item.gameObject.SetActive(false);
            m_rooms.position = landing.m_position;
            SplineController2 mainSpline = null;
            foreach (var item in landing.m_objects)
            {
                item.gameObject.SetActive(true);
                if (item.name == "SP_06_Landing_Main" && item.TryGetComponent(out SplineController2 sc))
                    mainSpline = sc;
            }
            if (!mainSpline || !mainSpline.Spline)
            {
                Debug.LogError("クモの部屋のスプライン（SP_06_Landing_Main）が見つかりません。", this);
                return;
            }
            // 階段を下りて右折しクモ戦（図1→図2）へスムーズに入れる位置から開始する。
            float startOffset = Mathf.Min(28f, mainSpline.Spline.CalculateLength());
            cart.SetSpline(mainSpline.Spline, startOffset, false, true);
            cart.SetSpeed(2f);
        }

        public void SetRoute(int index)
        {
            if (m_cart.CurrentSpline != Spline || index < 0 || index >= m_routes.Length) return;
            BeginVisit();
            if (m_selected) return;
            m_selected = true;
            SetDoorTargets(false);
            var route = m_routes[index];
            m_rooms.position = route.m_position;
            foreach (var item in route.m_objects)
            {
                item.gameObject.SetActive(true);
                var wall = item.GetComponentInChildren<WallRoomRide>();
                if (wall) wall.BeginEntranceLighting(Spline, route.m_toSpline.Spline);
            }
            m_switchPoint.TargetSplineController = route.m_toSpline;
            StartCoroutine(OpenAndDepart(route));
        }

        private IEnumerator OpenAndDepart(Route route)
        {
            foreach (var door in m_routes) door.Rattle(false, 1f);
            Quaternion closed = route.m_hinge.localRotation;
            foreach (var door in m_routes) door.SetGlow(0f);
            const float flashSeconds = .38f;
            for (float elapsed = 0f; elapsed < flashSeconds; elapsed += Time.deltaTime)
            {
                float t = elapsed / flashSeconds;
                route.SetGlow((1f - t) * (.55f + .45f * Mathf.Cos(t * Mathf.PI * 4f)));
                yield return null;
            }
            route.SetGlow(0f);

            var front = route.m_hinge.GetComponentInParent<Animator>();
            float speed = front.speed;
            float roomSpeed = route.m_roomDoorAnimator ? route.m_roomDoorAnimator.speed : 1f;
            front.speed = speed * .32f;
            if (route.m_roomDoorAnimator) route.m_roomDoorAnimator.speed = roomSpeed * .32f;
            route.m_openDoors.Play();
            if (AudioManager.Instance != null && !string.IsNullOrEmpty(m_doorCreakSeId))
            {
                Vector3 sePosition = route.m_hinge != null ? route.m_hinge.position : transform.position;
                AudioManager.Instance.PlaySE(m_doorCreakSeId, sePosition, m_doorCreakSeDelay);
            }
            // 選択が停車より早い場合も、停止ギミックがワゴンを受け取ってから再発進する。
            bool opened = false;
            while (m_cart.CurrentSpline == Spline)
            {
                opened |= Quaternion.Angle(closed, route.m_hinge.localRotation) >= 80f;
                if (opened && Mathf.Approximately(m_cart.Speed, 0f))
                {
                    m_stop.Move();
                    break;
                }
                yield return null;
            }
            front.speed = speed;
            if (route.m_roomDoorAnimator) route.m_roomDoorAnimator.speed = roomSpeed;
        }
    }
}
