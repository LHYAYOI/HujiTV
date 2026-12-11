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
        [SerializeField] private GameObject m_passEffect;
        [SerializeField] private BedroomGhostCaption m_caption;
        [SerializeField, Min(.1f)] private float m_emergeSeconds = 1.6f;
        [SerializeField, Min(0f)] private float m_targetPauseSeconds = .8f;
        [SerializeField] private string m_firstLine = "新入りが来たらしいぞ！";
        [SerializeField] private string m_secondLine = "もうにどと家にはかえれないぞ～～～";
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
            var meshes = m_portrait.GetComponentsInChildren<SkinnedMeshRenderer>();
            Bounds bounds = new Bounds(m_portrait.position, Vector3.zero);
            if (meshes.Length > 0)
            {
                bounds = meshes[0].bounds;
                foreach (var mesh in meshes) bounds.Encapsulate(mesh.bounds);
            }
            return bounds.center;
        }

        private IEnumerator PlayIntro(HitData hit)
        {
            Vector3 surface = PortraitCenter();
            Vector3 start = surface - Vector3.up * .45f;
            yield return WaitForPortraitShot(start);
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
            Vector3 head = FindLeadingPoint(ghost, normal);
            Vector3 contact = start + normal * .008f;
            start += contact - head;
            ghost.position = start;
            var fx = SpawnPassEffect(contact, normal);
            fx.transform.localScale *= 1.25f;
            var particles = fx.GetComponentsInChildren<ParticleSystem>();
            foreach (var system in particles)
            {
                system.Play(false);
                system.Emit(1);
            }
            // 元の通過エフェクトは波紋と煙を重ねて輪郭を作る。生成した個体だけを
            // 頭頂が初めて見えるフレームに、既に広がった輪郭を合わせる。
            var passage = fx.GetComponent<ParticleSystem>();
            passage.Simulate(.85f, true, false);
            passage.Play(true);
            // 覗き込む途中で目まで出てしまわないよう、波紋が広がる最初の一瞬は頭頂だけを残す。
            yield return new WaitForSeconds(.45f);
            for (float t = 0; t < m_emergeSeconds; t += Time.deltaTime)
            {
                float phase = t / m_emergeSeconds;
                float progress = Mathf.SmoothStep(0, 1, phase);
                m_second.transform.position = Vector3.Lerp(start, m_waitPosition, progress);
                float turn = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.60f, 1f, phase));
                ghost.rotation = Quaternion.Slerp(headFirst, watching, turn);
                yield return null;
            }
            m_second.transform.SetPositionAndRotation(m_waitPosition, watching);
            m_second.transform.localScale = m_fullScale;
            foreach (var system in particles) system.Stop(false, ParticleSystemStopBehavior.StopEmitting);
            Destroy(fx, 4f);

            yield return m_caption.Reveal(m_first.transform, m_firstLine);
            yield return new WaitForSeconds(1.1f);

            // 最後の文字を読める間を置き、照準と戦闘時計を一緒に解禁する。
            yield return m_caption.Reveal(m_second.transform, m_secondLine);
            yield return new WaitForSeconds(m_targetPauseSeconds);
            m_caption.Hide();
            m_battle.OnStealthStopReached(hit);
        }


        private GameObject SpawnPassEffect(Vector3 contact, Vector3 normal)
        {
            // 波紋のメッシュは片面描画。絵の厚みの内側に埋まらないよう、乗客に見える面へ置く。
            Vector3 visibleNormal = normal;
            if (Camera.main && Vector3.Dot(visibleNormal, Camera.main.transform.position - contact) < 0f)
                visibleNormal = -visibleNormal;
            float front = Vector3.Dot(contact, visibleNormal);
            foreach (var mesh in m_portrait.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var bounds = mesh.localBounds;
                Vector3 axis = mesh.transform.localToWorldMatrix.transpose.MultiplyVector(visibleNormal);
                Vector3 extent = bounds.extents;
                float depth = Mathf.Abs(axis.x) * extent.x + Mathf.Abs(axis.y) * extent.y + Mathf.Abs(axis.z) * extent.z;
                front = Mathf.Max(front, Vector3.Dot(mesh.transform.TransformPoint(bounds.center), visibleNormal) + depth);
            }
            Vector3 ripplePosition = contact + visibleNormal * (front - Vector3.Dot(contact, visibleNormal) + .025f);
            return Instantiate(m_passEffect, ripplePosition, Quaternion.FromToRotation(Vector3.up, visibleNormal));
        }

        private static Vector3 FindLeadingPoint(Transform ghost, Vector3 normal)
        {
            Vector3 leading = ghost.position;
            float furthest = float.NegativeInfinity;
            var pose = new Mesh();
            foreach (var skin in ghost.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!skin.enabled || !skin.sharedMesh) continue;
                skin.BakeMesh(pose);
                foreach (var vertex in pose.vertices)
                {
                    Vector3 world = skin.transform.TransformPoint(vertex);
                    float distance = Vector3.Dot(world - ghost.position, normal);
                    if (distance <= furthest) continue;
                    furthest = distance;
                    leading = world;
                }
            }
            Destroy(pose);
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
