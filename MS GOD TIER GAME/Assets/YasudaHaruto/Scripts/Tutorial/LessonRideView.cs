using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace YasudaHaruto.Tutorial
{
    /// <summary>Greybox set and rider camera. The director owns progression; this view
    /// only animates the current cue and reports the arrival of a practice projectile.</summary>
    public sealed class LessonRideView : MonoBehaviour
    {
        private Transform m_seat, m_camera, m_enemy, m_book, m_leaf;
        private Light m_fill;
        private float m_startZ;
        private readonly Dictionary<Color, Material> m_materials = new();
        private static readonly Color Wood = new Color(.31f, .16f, .075f);
        private static readonly Color Iron = new Color(.28f, .33f, .38f);
        private static readonly Color Paper = new Color(.95f, .80f, .54f);

        public void Prepare(RideLesson content)
        {
            RenderSettings.ambientLight = new Color(.28f, .27f, .34f);
            m_seat = Group("乗車位置", transform);
            FitModel(content.WagonModel, m_seat, 2.2f);
            m_camera = Group("乗車カメラ", m_seat);
            var cam = m_camera.gameObject.AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(.045f, .047f, .08f);
            cam.nearClipPlane = .04f;
            cam.fieldOfView = 62;
            m_camera.gameObject.AddComponent<AudioListener>();
            m_camera.localPosition = new Vector3(0, 1.25f, 0);

            BuildRails();
            m_fill = Group("車庫の明かり", transform).gameObject.AddComponent<Light>();
            m_fill.type = LightType.Directional;
            m_fill.transform.rotation = Quaternion.Euler(48, -28, 0);
            m_fill.intensity = 1.7f;
            var lamp = Group("トロッコの前照灯", m_seat).gameObject.AddComponent<Light>();
            lamp.type = LightType.Spot;
            lamp.spotAngle = 68;
            lamp.range = 28;
            lamp.intensity = 22;
            lamp.color = new Color(1, .86f, .64f);
            lamp.transform.localPosition = new Vector3(0, 1.35f, .5f);

            m_enemy = Group("練習用ミニお化け", transform);
            var ghost = FitModel(content.GhostModel, m_enemy, 1.65f);
            ghost.localRotation = Quaternion.Euler(0, 180, 0);
            var animator = ghost.GetComponentInChildren<Animator>();
            if (!animator) animator = ghost.gameObject.AddComponent<Animator>();
            if (content.Idle) animator.runtimeAnimatorController = content.Idle;
            m_enemy.gameObject.SetActive(false);
            BuildPortal();
        }

        private void BuildRails()
        {
            Block("床", transform, new Vector3(0, -.28f, 13), new Vector3(13, .35f, 48), Wood);
            for (int side = -1; side <= 1; side += 2)
            {
                Block("レール", transform, new Vector3(side * .63f, -.01f, 13), new Vector3(.10f, .13f, 48), Iron);
                Block("側壁", transform, new Vector3(side * 5, 2.8f, 13), new Vector3(.3f, 6, 48), new Color(.20f, .18f, .26f));
                for (int i = 0; i < 10; i++)
                    Block("柱", transform, new Vector3(side * 4.7f, 2.8f, i * 4 - 6), new Vector3(.35f, 6, .42f), Wood);
            }
            for (int i = -9; i < 37; i++)
                Block("枕木", transform, new Vector3(0, -.11f, i), new Vector3(1.75f, .12f, .23f), Wood);
        }

        private void BuildPortal()
        {
            m_book = Group("絵本の入口", transform);
            // Four paper edges leave a real opening for the camera to pass through.
            Block("左ページ", m_book, new Vector3(-2.25f, 2, 0), new Vector3(1.5f, 4, .18f), Paper);
            Block("右ページ", m_book, new Vector3(2.25f, 2, 0), new Vector3(1.5f, 4, .18f), Paper);
            Block("上余白", m_book, new Vector3(0, 3.65f, 0), new Vector3(3, .7f, .18f), Paper);
            Block("下余白", m_book, new Vector3(0, .20f, 0), new Vector3(3, .4f, .18f), Paper);
            m_leaf = Group("めくるページの背", m_book);
            m_leaf.localPosition = new Vector3(-1.5f, 0, -.12f);
            Block("扉絵", m_leaf, new Vector3(1.5f, 2, 0), new Vector3(3, 4, .10f), new Color(.66f, .36f, .18f));
            m_book.gameObject.SetActive(false);
        }

        public void Enter(LESSON_STEP step)
        {
            // デモ終盤はライトの先からお化けが横切る。練習の敵とは別の登場演出。
            if (step == LESSON_STEP.APPROACH)
            {
                m_enemy.position = new Vector3(0, 1, 15);
                m_enemy.gameObject.SetActive(true);
            }
            if (step == LESSON_STEP.TURN_RIGHT) m_seat.position = new Vector3(0, 0, 3);
            m_startZ = m_seat.position.z;
            if (step == LESSON_STEP.ENCOUNTER || step == LESSON_STEP.SECOND_ENCOUNTER || step == LESSON_STEP.TURN_RIGHT)
            {
                m_enemy.position = new Vector3(0, .7f, m_startZ + 8);
                m_enemy.gameObject.SetActive(true);
            }
            if (step == LESSON_STEP.ENTER_BOOK)
            {
                m_enemy.gameObject.SetActive(false);
                m_book.position = new Vector3(0, 0, m_startZ + 5);
                m_book.gameObject.SetActive(true);
            }
        }

        public void Present(LESSON_STEP step, float progress)
        {
            if (step == LESSON_STEP.BOARD)
            {
                float t = Mathf.SmoothStep(0, 1, progress);
                m_camera.localPosition = Vector3.Lerp(new Vector3(-2.6f, 2.3f, -3), new Vector3(0, 1.25f, 0), t);
                m_camera.localRotation = Quaternion.Euler(10 * (1 - t), 27 * (1 - t), 0);
            }
            if (step == LESSON_STEP.APPROACH || step == LESSON_STEP.ENCOUNTER || step == LESSON_STEP.SECOND_ENCOUNTER)
            {
                m_seat.position = Vector3.forward * (m_startZ + Mathf.SmoothStep(0, 3, progress));
            }
            m_fill.intensity = step == LESSON_STEP.BOARD ? 1.7f :
                step == LESSON_STEP.APPROACH ? Mathf.SmoothStep(1.7f, .26f, progress / .75f) : .26f;
            if (m_enemy.gameObject.activeSelf)
            {
                var p = m_enemy.position;
                p.y = .75f + .15f * Mathf.Sin(Time.time * 2);
                if (step == LESSON_STEP.APPROACH)
                {
                    float t = Mathf.SmoothStep(0, 1, (progress - .25f) / .675f);
                    p.z = Mathf.Lerp(15f, m_startZ + 2f, t);
                    p.x = Mathf.Lerp(0f, 2.8f, t * t * t);
                }
                m_enemy.position = p;
                if (step == LESSON_STEP.SECOND_ENCOUNTER)
                {
                    // 前の敵が消えた後、レールの先から次の敵が姿を現す。
                    m_enemy.localScale = Vector3.one * Mathf.SmoothStep(0, 1, (progress - .15f) / .2f);
                }
            }
            if (step == LESSON_STEP.ENTER_BOOK)
            {
                m_leaf.localRotation = Quaternion.Euler(0, Mathf.SmoothStep(0, 165, progress / .375f), 0);
                m_seat.position = Vector3.forward * (m_startZ + Mathf.SmoothStep(0, 7, (progress - .25f) / .75f));
            }
        }

        public void Shoot(MAGIC_CAST_DIRECTION direction, bool fire, bool effective, Action arrived)
            => StartCoroutine(AnimateShot(direction, fire, effective, arrived));

        private IEnumerator AnimateShot(MAGIC_CAST_DIRECTION direction, bool fire, bool effective, Action arrived)
        {
            Vector3 start = m_camera.position + m_camera.forward * .7f - m_camera.up * .22f;
            Vector3 aim = m_enemy.position + Vector3.up * .7f;
            if (direction != MAGIC_CAST_DIRECTION.CENTER)
                aim += Vector3.right * (direction == MAGIC_CAST_DIRECTION.LEFT ? -3 : 3);
            Vector3 end = effective ? aim : start + (aim - start) * 1.6f;
            var shot = Shape(fire ? "火" : "ボール", PrimitiveType.Sphere, transform,
                start, Vector3.one * .32f, fire ? new Color(1, .31f, .035f) : new Color(.28f, .74f, 1));
            for (float t = 0; t < 1; t += Time.deltaTime / .48f)
            {
                shot.position = Vector3.Lerp(start, end, t) + Vector3.up * (Mathf.Sin(Mathf.PI * t) * .22f);
                yield return null;
            }
            Destroy(shot.gameObject);
            arrived();
        }

        private static Transform Group(string label, Transform parent)
        {
            var t = new GameObject(label).transform;
            t.SetParent(parent, false);
            return t;
        }

        private static Transform FitModel(GameObject prefab, Transform parent, float size)
        {
            var t = Instantiate(prefab, parent, false).transform;
            var renderers = t.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return t;
            var bounds = renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            float scale = size / Mathf.Max(.001f, bounds.size.x, bounds.size.y, bounds.size.z);
            t.localScale *= scale;
            t.position -= new Vector3(bounds.center.x - parent.position.x, bounds.min.y - parent.position.y, bounds.center.z - parent.position.z) * scale;
            return t;
        }

        private Transform Block(string label, Transform parent, Vector3 at, Vector3 size, Color color)
            => Shape(label, PrimitiveType.Cube, parent, at, size, color);

        private Transform Shape(string label, PrimitiveType type, Transform parent, Vector3 at, Vector3 size, Color color)
        {
            var obj = GameObject.CreatePrimitive(type);
            obj.name = label;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = at;
            obj.transform.localScale = size;
            Destroy(obj.GetComponent<Collider>());
            if (!m_materials.TryGetValue(color, out var mat))
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                mat.color = color;
                m_materials.Add(color, mat);
            }
            obj.GetComponent<Renderer>().sharedMaterial = mat;
            return obj.transform;
        }

        private void OnDestroy()
        {
            foreach (var material in m_materials.Values) Destroy(material);
        }
    }
}
