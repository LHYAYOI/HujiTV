using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Splines;

namespace YasudaHaruto
{
    /// <summary>中央の一周分を複製し、既存のトロッコが連続した一本のスプラインを走れるようにする。</summary>
    internal sealed class SpiralStairRoute
    {
        // Yasuda_GameScene の中央階段一周。次区画の先頭ノットは複製に含めない。
        private const int First = 52, Next = 78;
        private readonly SplineContainer route;
        private readonly Spline original;
        private readonly Transform center, bottom;
        private readonly Mesh wallSeam;
        private readonly Vector3 originalBottom;
        private readonly float end, lap, pitch;
        private readonly List<Transform> copies = new List<Transform>();

        public SpiralStairRoute(SplineContainer route, Mesh wallSeam)
        {
            this.route = route;
            this.wallSeam = wallSeam;
            center = route.transform.parent.Find("center");
            bottom = route.transform.parent.Find("under");
            original = route.Spline;
            if (!center || !bottom || original.Count <= Next)
                throw new System.InvalidOperationException("中央階段と対応する下降スプラインを確認してください。");
            originalBottom = bottom.localPosition;
            float length = route.CalculateLength();
            float begin = original.ConvertIndexUnit(First, PathIndexUnit.Knot, PathIndexUnit.Normalized) * length;
            end = original.ConvertIndexUnit(Next, PathIndexUnit.Knot, PathIndexUnit.Normalized) * length;
            lap = end - begin;
            pitch = original[Next].Position.y - original[First].Position.y;
        }

        // Preserve the occupied section; add or remove complete turns only beyond it.
        public void SetMiddleEnd(float distance)
        {
            int repeats = Mathf.Max(0, Mathf.CeilToInt((distance - end) / lap));
            if (repeats == copies.Count) return;
            for (int i = copies.Count - 1; i >= repeats; i--)
            {
                Object.Destroy(copies[i].gameObject);
                copies.RemoveAt(i);
            }
            var expanded = new Spline();
            // center は踏み面と八角形の壁を同じメッシュに収録している。壁は第2サブメッシュ。
            const int wallIndex = 1;
            Bounds wall = center.GetComponent<MeshFilter>().sharedMesh.GetSubMesh(wallIndex).bounds;
            var wallMaterial = center.GetComponent<MeshRenderer>().sharedMaterials[wallIndex];
            float seamHeight = -pitch / center.localScale.y - wall.size.y;
            for (int i = 0; i < Next; i++) expanded.Add(original[i], TangentMode.Broken);
            for (int copy = copies.Count + 1; copy <= repeats; copy++)
            {
                var segment = Object.Instantiate(center, center.parent);
                copies.Add(segment);
                segment.localPosition = center.localPosition + Vector3.up * (pitch * copy);
                if (seamHeight > 0f && wallSeam)
                {
                    var seam = new GameObject("Wall seam");
                    seam.layer = segment.gameObject.layer;
                    seam.transform.SetParent(segment, false);
                    seam.transform.localPosition = Vector3.up * wall.max.y;
                    seam.transform.localScale = new Vector3(1f, seamHeight, 1f);
                    seam.AddComponent<MeshFilter>().sharedMesh = wallSeam;
                    seam.AddComponent<MeshRenderer>().sharedMaterial = wallMaterial;
                }
            }
            for (int copy = 1; copy <= repeats; copy++)
            {
                for (int i = First; i < Next; i++)
                    AppendShifted(expanded, original[i], pitch * copy);
            }
            for (int i = Next; i < original.Count; i++)
                AppendShifted(expanded, original[i], pitch * repeats);
            bottom.localPosition = originalBottom + Vector3.up * (pitch * repeats);
            route.Spline = expanded;
        }

        private static void AppendShifted(Spline path, BezierKnot knot, float height)
        {
            knot.Position.y += height;
            path.Add(knot, TangentMode.Broken);
        }
    }
}
