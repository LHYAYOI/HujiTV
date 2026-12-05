using UnityEngine;
using UnityEngine.Splines;

namespace YasudaHaruto
{
    /// <summary>中央の一周分を複製し、既存のトロッコが連続した一本のスプラインを走れるようにする。</summary>
    internal static class SpiralStairRoute
    {
        // Yasuda_GameScene の中央階段一周。次区画の先頭ノットは複製に含めない。
        private const int First = 52, Next = 78;
        public static void Extend(SplineContainer route, float distance)
        {
            var center = route.transform.parent.Find("center");
            var bottom = route.transform.parent.Find("under");
            var original = route.Spline;
            if (!center || !bottom || original.Count <= Next)
                throw new System.InvalidOperationException("中央階段と対応する下降スプラインを確認してください。");

            float length = route.CalculateLength();
            float begin = original.ConvertIndexUnit(First, PathIndexUnit.Knot, PathIndexUnit.Normalized) * length;
            float end = original.ConvertIndexUnit(Next, PathIndexUnit.Knot, PathIndexUnit.Normalized) * length;
            int repeats = Mathf.Max(0, Mathf.CeilToInt((distance + 18f - end) / (end - begin)));
            if (repeats == 0) return;

            var expanded = new Spline();
            float pitch = original[Next].Position.y - original[First].Position.y;
            for (int i = 0; i < Next; i++) expanded.Add(original[i], TangentMode.Broken);
            for (int copy = 1; copy <= repeats; copy++)
            {
                var segment = Object.Instantiate(center, center.parent);
                segment.localPosition = center.localPosition + Vector3.up * (pitch * copy);
                for (int i = First; i < Next; i++)
                    AppendShifted(expanded, original[i], pitch * copy);
            }
            for (int i = Next; i < original.Count; i++)
                AppendShifted(expanded, original[i], pitch * repeats);
            bottom.localPosition += Vector3.up * (pitch * repeats);
            route.Spline = expanded;
        }

        private static void AppendShifted(Spline path, BezierKnot knot, float height)
        {
            knot.Position.y += height;
            path.Add(knot, TangentMode.Broken);
        }
    }
}
