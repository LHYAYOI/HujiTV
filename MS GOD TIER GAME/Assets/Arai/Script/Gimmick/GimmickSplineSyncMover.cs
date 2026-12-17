using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Splines;

/// <summary>
/// トロッコの「レール上の進んだ距離」に同期して、別の Spline (本の道) 上でオブジェクトを動かすギミック。
///
/// 同期ポイント (Vector2) を並べてタイミングを決める。
///   x = 自分のスプライン (レール) 上の距離 (m)   … トロッコがここに来た時
///   y = 相手のスプライン (本の道) 上の距離 (m)   … 本はここにいる
/// 時間ではなく距離で動かすので、トロッコの速度が変わっても / 止まっても この関係は必ず守られる。
///
/// ・x の小さい順に並べる
/// ・y が同じポイントを2つ続けると、その間は本が待機する
/// ・y を減らすと本は道を戻る
/// </summary>
public class GimmickSplineSyncMover : GimmickSpline
{
    // ―――――――――――――――――――――――――――――――――――――
    // Propaty
    // ―――――――――――――――――――――――――――――――――――――
    [Header("Mover")]
    [Tooltip("動かすオブジェクト (FlyObject は この子 に付ける)")]
    [SerializeField] private Transform m_target;
    [Tooltip("動かす道。このギミックの子にしないこと (GimmickPoint 変更時に一緒に動くため)")]
    [SerializeField] private SplineContainer m_path;

    [Header("Sync Points  (x = レールの距離m / y = 本の道の距離m)")]
    [SerializeField] private List<Vector2> m_syncPoints = new List<Vector2>();
    [Tooltip("ポイント間をなめらかに加減速する")]
    [SerializeField] private bool m_smooth = false;

    [Header("Rotation")]
    [SerializeField] private bool m_faceForward = true;
    [Tooltip("向きの追従速度 (0 以下で即時)")]
    [SerializeField] private float m_rotationSpeed = 10.0f;

    [Header("Visibility")]
    [Tooltip("最初のポイントより前は非表示")]
    [SerializeField] private bool m_hideBeforeStart = true;
    [Tooltip("最後のポイントを過ぎたら非表示")]
    [SerializeField] private bool m_hideAfterEnd = false;

    [Header("Events")]
    [SerializeField] private UnityEvent m_onStart;
    [SerializeField] private UnityEvent m_onEnd;

    // 旧形式 (開始 = GimmickPoint / 終了 = m_endPoint) からの自動変換用
    [SerializeField, HideInInspector] private float m_endPoint = 0.0f;

#if UNITY_EDITOR
    [Header("Editor Preview")]
    [Tooltip("トロッコの位置をシミュレート (最初のポイント~最後のポイント)")]
    [Range(0.0f, 1.0f)]
    [SerializeField] private float m_previewProgress = 0.5f;
#endif

    private CartController m_cart;
    private float m_lastDistance = float.NaN;


    // ―――――――――――――――――――――――――――――――――――――
    // Public Propaty
    // ―――――――――――――――――――――――――――――――――――――
    public IReadOnlyList<Vector2> SyncPoints => m_syncPoints;


    // ―――――――――――――――――――――――――――――――――――――
    // Unity Event
    // ―――――――――――――――――――――――――――――――――――――
#if UNITY_EDITOR
    private void OnValidate()
    {
        FindSplineController();
        MigrateLegacy();
    }
#endif

    private void Start()
    {
        MigrateLegacy();
        m_cart = FindFirstObjectByType<CartController>();

        if (m_hideBeforeStart && m_target != null)
        {
            m_target.gameObject.SetActive(false);
        }
    }

    private void Update()
    {
        if (m_cart == null || m_target == null || m_path == null || Spline == null || m_syncPoints.Count == 0)
        {
            return;
        }

        // トロッコが別のレールにいる間は何もしない
        if (m_cart.CurrentSpline != Spline)
        {
            return;
        }

        float distance = m_cart.SplineOffset;
        float first = m_syncPoints[0].x;
        float last = m_syncPoints[m_syncPoints.Count - 1].x;

        // イベント (前進で最初 / 最後のポイントを通過した瞬間)
        float prev = m_lastDistance;
        m_lastDistance = distance;
        if (!float.IsNaN(prev) && distance > prev)
        {
            if (prev < first && distance >= first) m_onStart?.Invoke();
            if (prev < last && distance >= last) m_onEnd?.Invoke();
        }

        // 表示切り替え
        bool visible = !(distance < first && m_hideBeforeStart) && !(distance > last && m_hideAfterEnd);
        if (m_target.gameObject.activeSelf != visible)
        {
            m_target.gameObject.SetActive(visible);
        }
        if (!visible)
        {
            return;
        }

        // 移動
        float pathLength = m_path.CalculateLength();
        float pathDist = EvaluatePathDistance(distance);
        float t = PathT(pathDist, pathLength);
        m_path.Evaluate(0, t, out float3 position, out float3 tangent, out float3 up);
        m_target.position = position;

        // 回転
        if (m_faceForward && math.lengthsq(tangent) > 0.0001f)
        {
            Vector3 dir = tangent;
            // 道を戻っている区間は向きを反転
            if (EvaluatePathDistance(distance + 0.05f) < pathDist) dir = -dir;

            Quaternion targetRot = Quaternion.LookRotation(dir, up);
            m_target.rotation = m_rotationSpeed > 0.0f
                ? Quaternion.Slerp(m_target.rotation, targetRot, Time.deltaTime * m_rotationSpeed)
                : targetRot;
        }
    }


    // ―――――――――――――――――――――――――――――――――――――
    // Private Event
    // ―――――――――――――――――――――――――――――――――――――

    /// <summary>
    /// 旧形式 (GimmickPoint ~ m_endPoint で道の始点 ~ 終点) を同期ポイント2つに変換する
    /// </summary>
    private void MigrateLegacy()
    {
        if (m_syncPoints.Count > 0 || Mathf.Approximately(m_endPoint, 0.0f) || m_path == null)
        {
            return;
        }

        m_syncPoints.Add(new Vector2(GimmickPoint, 0.0f));
        m_syncPoints.Add(new Vector2(m_endPoint, m_path.CalculateLength()));
        m_endPoint = 0.0f;
    }

    /// <summary> レールの距離 (x) → 本の道の距離 (y) </summary>
    private float EvaluatePathDistance(float railDistance)
    {
        int count = m_syncPoints.Count;
        if (count == 0) return 0.0f;

        if (railDistance <= m_syncPoints[0].x) return m_syncPoints[0].y;
        if (railDistance >= m_syncPoints[count - 1].x) return m_syncPoints[count - 1].y;

        for (int i = 0; i < count - 1; i++)
        {
            Vector2 a = m_syncPoints[i];
            Vector2 b = m_syncPoints[i + 1];
            if (railDistance < a.x || railDistance > b.x) continue;

            float local = Mathf.Approximately(a.x, b.x) ? 1.0f : Mathf.InverseLerp(a.x, b.x, railDistance);
            if (m_smooth) local = local * local * (3.0f - 2.0f * local);

            return Mathf.Lerp(a.y, b.y, local);
        }

        return m_syncPoints[count - 1].y;
    }

    private static float PathT(float pathDistance, float pathLength)
    {
        return pathLength > 0.0001f ? Mathf.Clamp01(pathDistance / pathLength) : 0.0f;
    }

    private Vector3 RailPosition(float distance)
    {
        SplineContainer spline = Spline;
        return spline.EvaluatePosition(distance / spline.CalculateLength());
    }


    // ―――――――――――――――――――――――――――――――――――――
    // Editor
    // ―――――――――――――――――――――――――――――――――――――
#if UNITY_EDITOR
    /// <summary> 本の道の点 (ノット) 1つにつき1ポイント、GimmickPoint から 5m 間隔で作り直す </summary>
    [ContextMenu("Auto Sync Points (道の点ごとに作成)")]
    private void AutoSyncPoints()
    {
        if (m_path == null)
        {
            return;
        }

        UnityEditor.Undo.RecordObject(this, "Auto Sync Points");
        m_syncPoints.Clear();

        Spline path = m_path.Spline;
        float length = m_path.CalculateLength();
        for (int i = 0; i < path.Count; i++)
        {
            float y = path.CurveToSplineT(i) * length;
            m_syncPoints.Add(new Vector2(GimmickPoint + 5.0f * i, y));
        }
        UnityEditor.EditorUtility.SetDirty(this);
    }

    private void OnDrawGizmos()
    {
        if (Spline == null || m_syncPoints.Count == 0)
        {
            return;
        }

        float first = m_syncPoints[0].x;
        float last = m_syncPoints[m_syncPoints.Count - 1].x;

        // レール上の同期範囲
        Gizmos.color = Color.cyan;
        const int STEP = 30;
        for (int i = 0; i < STEP; i++)
        {
            Gizmos.DrawLine(
                RailPosition(Mathf.Lerp(first, last, (float)i / STEP)),
                RailPosition(Mathf.Lerp(first, last, (float)(i + 1) / STEP)));
        }

        if (m_path == null)
        {
            return;
        }

        float pathLength = m_path.CalculateLength();

        // 同期ポイント: レールの地点 ↔ 本の道の地点
        for (int i = 0; i < m_syncPoints.Count; i++)
        {
            Vector2 p = m_syncPoints[i];
            Vector3 rail = RailPosition(p.x);
            Vector3 book = m_path.EvaluatePosition(PathT(p.y, pathLength));

            Gizmos.color = Color.cyan;
            Gizmos.DrawSphere(rail, 0.15f);
            Gizmos.color = new Color(1.0f, 0.6f, 0.0f, 0.8f);
            Gizmos.DrawLine(rail, book);
            Gizmos.DrawWireSphere(book, 0.15f);

            UnityEditor.Handles.Label(rail + Vector3.up * 0.4f, $"[{i}] x {p.x:0.#}m");
            UnityEditor.Handles.Label(book + Vector3.up * 0.4f, $"[{i}] y {p.y:0.#}m");
        }

        // プレビュー
        float previewDist = Mathf.Lerp(first, last, m_previewProgress);
        Vector3 cartPreview = RailPosition(previewDist);
        Vector3 bookPreview = m_path.EvaluatePosition(PathT(EvaluatePathDistance(previewDist), pathLength));

        Gizmos.color = Color.red;
        Gizmos.DrawCube(cartPreview, Vector3.one * 0.25f);
        Gizmos.color = Color.magenta;
        Gizmos.DrawSphere(bookPreview, 0.2f);
        Gizmos.DrawLine(cartPreview, bookPreview);
    }
#endif
}
