using System.Collections;
using UnityEngine;

namespace YasudaHaruto
{
    /// <summary>寝室の最初のペアだけに適用する導入。戦闘の生成・弱点・制限時間は既存の戦闘側が管理する。</summary>
    public sealed class BedroomGhostConversation : MonoBehaviour
    {
        [SerializeField] private StealthBattleController m_battle;
        [SerializeField] private ActiveEnemyManager m_enemies;
        [SerializeField] private Transform m_portrait;
        [SerializeField] private float m_emergeHeight = -.45f;
        [SerializeField] private GameObject m_passEffect;
        [SerializeField] private BedroomGhostCaption m_caption;
        [SerializeField, Min(.1f)] private float m_emergeSeconds = 1.6f;
        [SerializeField, Min(0f)] private float m_targetPauseSeconds = .8f;
        [SerializeField] private string m_firstLine = "新入りが来たらしいぞ！";
        [SerializeField] private string m_secondLine = "もうにどと家にはかえれないぞ～～～";
        [SerializeField, Tooltip("絵の中心を見る向きから、会話相手へ振り向く割合。0で元の額縁向き。")]
        [Range(0f, 1f)] private float m_partnerLookWeight = 0f;
        [Header("SE 設定")]
        [SerializeField] private string m_emergeSeId = "GhostPicture_SE";
        [SerializeField] private string m_firstTalkSeId = "GhostTalk_A_SE";
        [SerializeField] private string m_secondTalkSeId = "GhostTalk_B_SE";
        private MiniGhostEnemy m_first, m_second;
        private Vector3 m_waitPosition, m_fullScale;
        private bool m_played;

        // 既存の生成トリガーから呼ぶ。ここで生成された2体だけを演出に使う。
        public void OnSpawnTriggerHit(HitData hit)
        {
            if (m_battle.StateType != STEALTH_BATTLE_STATE_TYPE.NONE) return;
            var enemies = m_enemies.GetActiveEnemies();
            int start = enemies.Count;
            m_battle.SpawnGhosts();
            if (enemies.Count != start + 2) return;
            m_first = enemies[start] as MiniGhostEnemy;
            m_second = enemies[start + 1] as MiniGhostEnemy;
            if (!m_first || !m_second) return;

            m_waitPosition = m_second.transform.position;
            m_fullScale = m_second.transform.localScale;
            Vector3 portraitCenter = PortraitCenter();
            m_first.ConfigureStealthFixedIdle(m_first.transform.position, portraitCenter - m_first.transform.position);
            m_second.ConfigureStealthFixedIdle(m_waitPosition, portraitCenter - m_waitPosition);
            m_second.transform.localScale = Vector3.zero;
        }

        // 停車は従来のレールイベントに任せ、戦闘開始だけを会話の末尾まで待たせる。
        public void OnStealthStopReached(HitData hit)
        {
            if (m_played) return;
            m_played = true;
            OnSpawnTriggerHit(hit);
            if (m_first && m_second) StartCoroutine(PlayIntro(hit));
            else m_battle.OnStealthStopReached(hit);
        }

        // 波紋の位置と待機中の視線は、どちらも絵の中央を基準にする。
        private Vector3 PortraitCenter()
        {
            var meshes = PortraitMeshes();
            Bounds bounds = new Bounds(m_portrait.position, Vector3.zero);
            if (meshes.Length > 0)
            {
                bounds = meshes[0].bounds;
                foreach (var mesh in meshes) bounds.Encapsulate(mesh.bounds);
            }
            return bounds.center;
        }

        private Renderer[] PortraitMeshes()
        {
            var actor = m_portrait.GetComponentInChildren<RunAwayPortraitController>();
            if (actor) return actor.GetComponentsInChildren<Renderer>();
            return m_portrait.GetComponentsInChildren<SkinnedMeshRenderer>();
        }

        private IEnumerator PlayIntro(HitData hit)
        {
            Vector3 surface = PortraitCenter();
            Vector3 start = surface + Vector3.up * m_emergeHeight;
            yield return WaitForPortraitShot(start);
            var actor = m_portrait.GetComponentInChildren<RunAwayPortraitController>();
            SkinnedMeshRenderer picture = null;
            if (actor)
            {
                actor.ChangeState("SpawnGhost");
                foreach (var skin in actor.GetComponentsInChildren<SkinnedMeshRenderer>())
                    if (skin.name == "Head_picture") picture = skin;
                // SpawnGhost への姿勢ブレンドを待ち、揺れ始めた絵の中心を使う。
                if (picture) yield return new WaitForSeconds(.2f);
                start = PortraitCenter() + Vector3.up * m_emergeHeight;
            }
            Vector3 normal = m_portrait.forward;
            if (Vector3.Dot(normal, m_waitPosition - start) < 0) normal = -normal;
            Quaternion watching = m_second.transform.rotation;
            Vector3 travel = Vector3.ProjectOnPlane(m_waitPosition - start, Vector3.up).normalized;
            if (travel.sqrMagnitude < .001f) travel = watching * Vector3.forward;
            // 頭側は+Y、顔は-Z。仰向けからさらに額縁側へ顔を反らし、乗客にはまず頭頂を見せる。
            Quaternion headFirst = Quaternion.LookRotation(Vector3.down, travel)
                * Quaternion.AngleAxis(-18f, Vector3.right);
            Transform ghost = m_second.transform;
            ghost.SetPositionAndRotation(start, headFirst);
            ghost.localScale = m_fullScale;

            // 現在のポーズで絵の手前に最初に出る頂点を求め、頭がのぞく位置に波紋を合わせる。
            Vector3 head = FindLeadingPoint(ghost, normal, out float headWidth);
            Vector3 contact = start + normal * .008f;
            start += contact - head;
            Vector3 right = Vector3.Cross(normal, Vector3.up).normalized;
            if (picture)
            {
                // 斜めの頭頂から頭の中心までの差を、お化け側で補正する。
                contact = picture.bounds.center;
                start = ghost.position + (contact - head) - right * .045f + Vector3.up * .03f;
            }
            ghost.position = start;
            var fx = SpawnPassEffect(contact, normal);
            PlaySeIfConfigured(m_emergeSeId, contact);
            fx.transform.localScale *= 1.25f;
            var particles = fx.GetComponentsInChildren<ParticleSystem>();
            ParticleSystem ripple = null;
            foreach (var system in particles)
            {
                if (picture && system.name == "hamon")
                {
                    // 絵を抜けるまで波紋だけを元の放出頻度で継続する。
                    ripple = system;
                    ripple.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                    var settings = ripple.main;
                    settings.loop = true;
                }
                if (actor && headWidth > .01f && system.name == "hamon" &&
                    system.TryGetComponent(out ParticleSystemRenderer rings) && rings.mesh)
                {
                    // 片面の平面をランダムに反転させると乗客側から波紋が見えなくなる。
                    rings.flip = Vector3.zero;
                    // 旧演出の表示開始時点で頭の外周を少し囲む。煙は元のサイズのまま。
                    var main = system.main;
                    var size = system.sizeOverLifetime;
                    var plane = rings.mesh;
                    float age = .85f / main.startLifetime.constant;
                    float diameter = plane.bounds.size.x * main.startSize.constant * size.size.Evaluate(age)
                        * Mathf.Abs(system.transform.lossyScale.x) * .9f; // 波紋画像の余白を除く
                    if (diameter > .01f) main.startSizeMultiplier *= Mathf.Min(1f, headWidth * 1.12f / diameter);
                }
                system.Play(false);
                system.Emit(1);
            }
            var passage = fx.GetComponent<ParticleSystem>();
            passage.Simulate(.85f, true, false);
            passage.Play(true);
            // 覗き込む途中で目まで出てしまわないよう、波紋が広がる最初の一瞬は頭頂だけを残す。
            yield return new WaitForSeconds(.45f);
            Quaternion firstStart = m_first.transform.rotation;
            Quaternion firstEnd = firstStart;
            if (m_partnerLookWeight > 0f)
            {
                Vector3 painting = picture ? picture.bounds.center : PortraitCenter();
                firstEnd = ConversationRotation(m_first.transform.position, painting, m_waitPosition, firstStart);
                watching = ConversationRotation(m_waitPosition, painting, m_first.transform.position, watching);
            }
            Vector3 exit = m_waitPosition - start;
            Vector3 straight = normal * Vector3.Dot(exit, normal);
            for (float t = 0; t < m_emergeSeconds; t += Time.deltaTime)
            {
                float phase = t / m_emergeSeconds;
                // 体が絵を抜け、待機位置に向かって向き直る前に余韻を残して消す。
                if (ripple && phase >= .5f)
                {
                    ripple.Stop(false, ParticleSystemStopBehavior.StopEmitting);
                    StartCoroutine(FadeRipple(ripple));
                    ripple = null;
                }
                float progress = Mathf.SmoothStep(0, 1, phase);
                // 絵を通り抜けるまでは手前に直進し、抜けてから待機位置へ曲がる。
                float sideways = picture ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.42f, 1f, phase)) : progress;
                ghost.position = start + straight * progress + (exit - straight) * sideways;
                // 横向きのポーズで胴が左に膨らむ間だけ絵の内側に寄せる。
                if (picture)
                {
                    float body = Mathf.SmoothStep(0f, 1f, phase / .21f)
                        * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.31f, .50f, phase)));
                    ghost.position += right * (.095f * body);
                }
                float turn = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.60f, 1f, phase));
                ghost.rotation = Quaternion.Slerp(headFirst, watching, turn);
                if (m_partnerLookWeight > 0f && phase > .48f)
                {
                    float follow = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.48f, .96f, phase));
                    m_first.transform.rotation = Quaternion.Slerp(firstStart, firstEnd, follow);
                }
                yield return null;
            }
            if (m_partnerLookWeight > 0f) m_first.transform.rotation = firstEnd;
            m_second.transform.SetPositionAndRotation(m_waitPosition, watching);
            m_second.transform.localScale = m_fullScale;
            foreach (var system in particles) system.Stop(false, ParticleSystemStopBehavior.StopEmitting);
            Destroy(fx, 4f);

            if (actor) actor.ChangeState("Talk");
            PlaySeIfConfigured(m_firstTalkSeId, m_first.transform.position);
            yield return m_caption.Reveal(m_first.transform, m_firstLine);
            yield return new WaitForSeconds(1.1f);

            // 最後の文字を読める間を置き、照準と戦闘時計を一緒に解禁する。
            PlaySeIfConfigured(m_secondTalkSeId, m_second.transform.position);
            yield return m_caption.Reveal(m_second.transform, m_secondLine);
            yield return new WaitForSeconds(m_targetPauseSeconds);
            m_caption.Hide();
            if (actor) actor.ChangeState("Idle");
            m_battle.OnStealthStopReached(hit);
        }

        private static void PlaySeIfConfigured(string seId, Vector3 position)
        {
            if (string.IsNullOrEmpty(seId) || AudioManager.Instance == null)
            {
                return;
            }

            AudioManager.Instance.PlaySE(seId, position);
        }


        private Quaternion ConversationRotation(Vector3 origin, Vector3 painting, Vector3 partner, Quaternion fallback)
        {
            Vector3 toPainting = Vector3.ProjectOnPlane(painting - origin, Vector3.up);
            Vector3 toPartner = Vector3.ProjectOnPlane(partner - origin, Vector3.up);
            if (toPainting.sqrMagnitude < .0001f || toPartner.sqrMagnitude < .0001f) return fallback;

            // ミニお化けはローカル-Zが正面。絵を見る姿勢を基準に相手側へ少し振る。
            Quaternion rotation = Quaternion.Slerp(Quaternion.LookRotation(-toPainting),
                Quaternion.LookRotation(-toPartner), m_partnerLookWeight);

            // 既に横を向いている側は、待機モーションで目が見えない範囲に留める。
            var camera = Camera.main;
            if (!camera) return rotation;
            Vector3 away = Vector3.ProjectOnPlane(origin - camera.transform.position, Vector3.up);
            if (away.sqrMagnitude < .0001f) return rotation;
            return Quaternion.RotateTowards(Quaternion.LookRotation(-away), rotation, 52f);
        }

        private static IEnumerator FadeRipple(ParticleSystem ripple)
        {
            var renderer = ripple.GetComponent<ParticleSystemRenderer>();
            var block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            int emission = Shader.PropertyToID("_EmissionColor");
            Color color = renderer.sharedMaterial.GetColor(emission);
            for (float t = 0; t < .3f && ripple; t += Time.deltaTime)
            {
                var faded = color;
                faded.a *= Mathf.SmoothStep(1f, 0f, t / .3f);
                block.SetColor(emission, faded);
                renderer.SetPropertyBlock(block);
                yield return null;
            }
            if (ripple) ripple.Clear(false);
        }

        private GameObject SpawnPassEffect(Vector3 contact, Vector3 normal)
        {
            // 波紋のメッシュは片面描画。絵の厚みの内側に埋まらないよう、乗客に見える面へ置く。
            Vector3 visibleNormal = normal;
            if (Camera.main && Vector3.Dot(visibleNormal, Camera.main.transform.position - contact) < 0f)
                visibleNormal = -visibleNormal;
            float front = Vector3.Dot(contact, visibleNormal);
            foreach (var mesh in PortraitMeshes())
            {
                // 寝室の絵は4頂点の平面。スキンのローカル境界を額縁のTransformで
                // 拡大すると、波紋が絵より手前に浮くのでワールド座標の絵の面を使う。
                if (mesh is SkinnedMeshRenderer picture && picture.sharedMesh &&
                    picture.sharedMesh.vertexCount <= 6 && picture.name == "Head_picture")
                {
                    front = Vector3.Dot(picture.bounds.center, visibleNormal);
                    break;
                }
                var bounds = mesh.localBounds;
                Vector3 axis = mesh.transform.localToWorldMatrix.transpose.MultiplyVector(visibleNormal);
                Vector3 extent = bounds.extents;
                float depth = Mathf.Abs(axis.x) * extent.x + Mathf.Abs(axis.y) * extent.y + Mathf.Abs(axis.z) * extent.z;
                front = Mathf.Max(front, Vector3.Dot(mesh.transform.TransformPoint(bounds.center), visibleNormal) + depth);
            }
            Vector3 ripplePosition = contact + visibleNormal * (front - Vector3.Dot(contact, visibleNormal) + .025f);
            return Instantiate(m_passEffect, ripplePosition, Quaternion.FromToRotation(Vector3.up, visibleNormal));
        }

        private static Vector3 FindLeadingPoint(Transform ghost, Vector3 normal, out float width)
        {
            width = 0f;
            Vector3 leading = ghost.position;
            float furthest = float.NegativeInfinity;
            float nearest = float.PositiveInfinity;
            var points = new System.Collections.Generic.List<Vector3>();
            var pose = new Mesh();
            foreach (var skin in ghost.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!skin.enabled || !skin.sharedMesh) continue;
                skin.BakeMesh(pose);
                foreach (var vertex in pose.vertices)
                {
                    Vector3 world = skin.transform.TransformPoint(vertex);
                    points.Add(world);
                    float distance = Vector3.Dot(world - ghost.position, normal);
                    nearest = Mathf.Min(nearest, distance);
                    if (distance <= furthest) continue;
                    furthest = distance;
                    leading = world;
                }
            }
            Destroy(pose);
            if (points.Count == 0) return leading;
            // 頭側の断面から波紋の直径を求める。
            Vector3 right = Vector3.Cross(Vector3.up, normal).normalized;
            float depth = (furthest - nearest) * .35f;
            float leftEdge = 0f, rightEdge = 0f;
            foreach (var world in points)
            {
                Vector3 delta = world - leading;
                if (Vector3.Dot(delta, normal) < -depth) continue;
                float x = Vector3.Dot(delta, right);
                leftEdge = Mathf.Min(leftEdge, x);
                rightEdge = Mathf.Max(rightEdge, x);
            }
            width = rightEdge - leftEdge;
            return leading;
        }

        private IEnumerator WaitForPortraitShot(Vector3 surface)
        {
            // 覗き込みの途中、頭が出る場所が画面に入った時点で始める。
            for (float elapsed = 0f; elapsed < 4f; elapsed += Time.deltaTime)
            {
                var camera = Camera.main;
                if (!camera) yield break;
                Vector3 point = camera.WorldToViewportPoint(surface);
                bool framed = point.z > 0f && point.x > .12f && point.x < .88f
                    && point.y > .12f && point.y < .88f;
                if (framed) yield break;
                yield return null;
            }
        }
    }
}
