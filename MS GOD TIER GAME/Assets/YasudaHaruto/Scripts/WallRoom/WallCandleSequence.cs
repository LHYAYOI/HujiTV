using System.Collections.Generic;
using UnityEngine;

namespace YasudaHaruto.WallRoom
{
    /// <summary>部屋内の燭台を走行順に点火し、最後の炎が立ち上がるまで待つ。</summary>
    internal sealed class WallCandleSequence
    {
        // candle_wall_mdl の芯の先端。FBX の cm を Unity の m に換算したローカル位置。
        private static readonly Vector3[] Wicks =
        {
            new(0f, .462f, 0f),
            new(-.147f, .425f, .075f),
            new(.149f, .425f, .074f)
        };

        private readonly List<Transform> m_flames = new();
        private float m_elapsed;
        private int m_lit;

        public WallCandleSequence(Transform room)
        {
            // 部屋は分岐選択まで非アクティブ。配置済みの燭台は位置・向きに触れない。
            var candles = room.GetComponentsInChildren<WallCandle>(true);
            if (candles.Length == 0)
            {
                CreateLegacyCandles(room);
                return;
            }

            foreach (var candle in candles)
            {
                if (!candle.isActiveAndEnabled) continue;
                if (!candle.Flames)
                {
                    Debug.LogWarning("壁の燭台に点火対象が設定されていません。", candle);
                    continue;
                }
                candle.Flames.gameObject.SetActive(false);
                m_flames.Add(candle.Flames);
            }
        }

        // 従来の浮遊燭台を配置している他シーンだけ、旧方式で壁付け燭台に差し替える。
        private void CreateLegacyCandles(Transform room)
        {
            // この枝の中だけを検索し、寝室・廊下にある同じ浮遊燭台には触れない。
            GameObject fixture = null;
            foreach (Transform anchor in room.GetComponentsInChildren<Transform>(true))
            {
                if (!anchor.name.StartsWith("Wall niche ", System.StringComparison.Ordinal)) continue;
                if (!fixture) fixture = Resources.Load<GameObject>("WallWax/candle_wall_mdl");
                if (!fixture || !anchor.TryGetComponent<MeshRenderer>(out var source)) continue;
                var flame = anchor.GetComponentInChildren<ParticleSystem>(true);
                if (!flame) continue;

                // 壁面取付式なので、元の揺動スクリプトを含む親ごと休止。位置・向きは引き継ぐ。
                anchor.gameObject.SetActive(false);
                Transform bracket = Object.Instantiate(fixture, anchor.parent, false).transform;
                bracket.localPosition = anchor.localPosition;
                bracket.localRotation = anchor.localRotation;
                foreach (var mesh in bracket.GetComponentsInChildren<MeshRenderer>())
                    mesh.sharedMaterial = source.sharedMaterial;

                var group = new GameObject("Wick flames").transform;
                group.SetParent(bracket, false);
                group.gameObject.SetActive(false);
                for (int i = 0; i < Wicks.Length; i++)
                {
                    Transform fire = Object.Instantiate(flame.transform, group, false);
                    fire.localPosition = Wicks[i];
                    // 高コストな点光源は燭台中央に一つだけ。両脇は炎の粒子だけ描く。
                    if (i == 0) continue;
                    foreach (var lamp in fire.GetComponentsInChildren<Light>(true))
                        lamp.gameObject.SetActive(false);
                }
                m_flames.Add(group);
            }
        }

        public bool HasCandles => m_flames.Count != 0;

        public void Begin(Transform room)
        {
            // 曲がる前の入口は x が負、正面の廊下は +z、出口の右折後は +x の順に並ぶ。
            float Distance(Transform flame)
            {
                Vector3 pos = room.InverseTransformPoint(flame.position);
                if (pos.x < -3f) return pos.x;
                if (pos.x > 3f) return pos.x + Mathf.Max(pos.z, 31f);
                return pos.z;
            }
            m_flames.Sort((a, b) => Distance(a).CompareTo(Distance(b)));
            m_elapsed = 0f;
            m_lit = 0;
        }

        public bool Tick(float seconds)
        {
            m_elapsed += Time.deltaTime;
            int visible = 1 + Mathf.FloorToInt(Mathf.Clamp01(m_elapsed / seconds) * (m_flames.Count - 1));
            Ignite(visible);
            // 最後の炎が立ち上がってからズームへ渡す。
            return m_elapsed >= seconds + .25f;
        }

        public void IgniteAll() => Ignite(m_flames.Count);

        private void Ignite(int count)
        {
            while (m_lit < count)
                m_flames[m_lit++].gameObject.SetActive(true);
        }
    }
}
