//-----------------------------------------------
// BedRoomPortraitDirector.cs
// 概要：寝室の額縁（③角で談笑 → ステルス完了後に見送りつつ気づいて上経由で④上壁へ逃走
//       → ④一時停止中に⑤ベッド上下運動開始＆その後⑤上空から⑦次部屋へ移動）を制御するクラス
//-----------------------------------------------
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public enum BEDROOM_PORTRAIT_PHASE_TYPE // 寝室額縁の進行フェーズ
{
    CORNER_CHATTING,    // ③角でミニオバケと談笑中
    ESCAPING_TO_TOP,    // ③→④上側ルートで移動中
    TOP_WALL_WAITING,   // ④上壁で待機・注目中
    ESCAPING_TO_EXIT,   // ④→⑤上空→⑦次部屋へ移動中
    LEFT_ROOM           // 退場完了
}

public class BedRoomPortraitDirector : MonoBehaviour
{
    [Header("額縁オブジェクト")]
    [SerializeField] private Transform m_portraitRoot;

    [Header("配置・移動経路")]
    [Tooltip("③初期位置（左下角の壁）")]
    [SerializeField] private Transform m_cornerRestPoint;

    [Tooltip("③→④の上側逃走ルート（途中点を含めて複数指定可、末尾を m_topWallPoint へ接続）")]
    [SerializeField] private List<Transform> m_upperEscapeWaypoints = new List<Transform>();

    [Tooltip("④上壁での停止位置")]
    [SerializeField] private Transform m_topWallPoint;

    [Tooltip("④→⑤上空→⑦次部屋への移動ルート")]
    [SerializeField] private List<Transform> m_exitEscapeWaypoints = new List<Transform>();

    [Header("③完了後の額縁見送り・トロッコ再開連携")]
    [Tooltip("③ステルスのコントローラー（m_deferResumeOnCompletedFlag=true 時に逃走見送り後に再開を呼ぶ）")]
    [SerializeField] private StealthBattleController m_cornerStealthController;

    [Tooltip("③角を回り込んだ画角（23.92m等）で停止して逃走を見送る用の停止ギミック（任意）")]
    [SerializeField] private GimmickSplineStop m_cornerEscapeSplineStop;

    [Tooltip("③完了後、額縁が逃げる間カメラを額縁へ向け続けて見送るか")]
    [SerializeField] private bool m_watchCornerEscapeFlag = true;

    [Tooltip("逃走中の額縁をカメラで追従するか（falseなら角の画角を固定したまま見送る）")]
    [SerializeField] private bool m_trackEscapingPortraitFlag = false;

    [Tooltip("額縁逃走の見送り終了後にFPSCameraへ戻すか（falseにすると次のLookZone_ClockへBattleCameraのまま滑らかに振り向く）")]
    [SerializeField] private bool m_returnToFpsAfterCornerEscapeFlag = false;

    [Tooltip("額縁が逃げ始めてからトロッコを再開するまでの見送り時間（秒）")]
    [SerializeField, Min(0f)] private float m_cornerEscapeWatchDuration = 2.85f;

    [Tooltip("見送りを遮る家具。空の場合は従来の固定時間を使う。")]
    [SerializeField] private Renderer[] m_watchOccluders;

    [Tooltip("額縁注目時のカメラ補間時間（秒）")]
    [SerializeField, Min(0f)] private float m_cornerWatchLookDuration = 0.5f;

    [Tooltip("額縁を追う際の注視オフセット")]
    [SerializeField] private Vector3 m_portraitLookOffset = new Vector3(0f, 0.35f, 0f);

    [Header("気づき・移動パラメータ")]
    [Tooltip("③でプレイヤーに気づいた時のリアクション時間（秒）")]
    [SerializeField, Min(0f)] private float m_noticeDuration = 0.65f;

    [Tooltip("③→④の移動時間（秒）")]
    [SerializeField, Min(0.2f)] private float m_escapeToTopDuration = 2.35f;

    [Tooltip("④の黒丸でトロッコが停止して額縁を見る時間（秒・セリフ保留中の仮待機）")]
    [SerializeField, Min(0f)] private float m_topWallPauseDuration = 2.0f;

    [Tooltip("④→⑦出口の移動時間（秒）")]
    [SerializeField, Min(0.2f)] private float m_escapeToExitDuration = 2.8f;

    [Tooltip("待機中の浮遊揺れ幅（m）")]
    [SerializeField, Min(0f)] private float m_hoverAmplitude = 0.08f;

    [Tooltip("待機中の浮遊速度（rad/s）")]
    [SerializeField, Min(0f)] private float m_hoverSpeed = 2.2f;

    [Tooltip("退場完了後に額縁オブジェクトを非表示にするか")]
    [SerializeField] private bool m_hideAfterLeavingFlag = true;

    [Header("④停止ギミック・魔法演出連携（任意）")]
    [SerializeField] private GimmickSplineStop m_topWallSplineStop;
    [SerializeField] private BedRoomPortraitMagicEffect m_magicEffect;

    [Tooltip("魔法パーティクルがベッドへ届いてから額縁が飛び去りトロッコを再開するまでの余韻（秒）")]
    [SerializeField, Min(0f)] private float m_postMagicResumeDelay = 0.55f;

    [Header("将来のセリフ・魔法演出・⑤ベッド連動フック")]
    [SerializeField] private UnityEvent m_onNoticedPlayerAtCorner;
    [SerializeField] private UnityEvent m_onTopWallPauseStarted;
    [SerializeField] private UnityEvent m_onTopWallPauseFinished;

    private BEDROOM_PORTRAIT_PHASE_TYPE m_phaseType = BEDROOM_PORTRAIT_PHASE_TYPE.CORNER_CHATTING;
    private Vector3 m_anchorPosition;
    private Quaternion m_anchorRotation;
    private bool m_movingFlag;
    private bool m_cornerEscapeStopTriggeredFlag;
    private bool m_topWallPauseTriggeredFlag;
    private bool m_trackingPortraitCameraFlag;
    private GameObject m_portraitTrackLookTarget;
    private Coroutine m_moveCoroutine;
    private Coroutine m_watchResumeCoroutine;
    private CartController m_heldWatchCart;
    private Coroutine m_topWallPauseCoroutine;

    public BEDROOM_PORTRAIT_PHASE_TYPE PhaseType => m_phaseType;

    private void Start()
    {
        if (m_portraitRoot == null)
        {
            m_portraitRoot = transform;
        }

        if (m_cornerRestPoint != null)
        {
            m_portraitRoot.position = m_cornerRestPoint.position;
            m_portraitRoot.rotation = m_cornerRestPoint.rotation;
        }

        m_anchorPosition = m_portraitRoot.position;
        m_anchorRotation = m_portraitRoot.rotation;
    }

    private void Update()
    {
        if (m_portraitRoot != null && !m_movingFlag && m_phaseType != BEDROOM_PORTRAIT_PHASE_TYPE.LEFT_ROOM)
        {
            float hoverY = Mathf.Sin(Time.time * m_hoverSpeed) * m_hoverAmplitude;
            m_portraitRoot.position = m_anchorPosition + Vector3.up * hoverY;
        }

        if (m_trackingPortraitCameraFlag && m_portraitTrackLookTarget != null && m_portraitRoot != null)
        {
            m_portraitTrackLookTarget.transform.position = Vector3.Lerp(
                m_portraitTrackLookTarget.transform.position,
                m_portraitRoot.position + m_portraitLookOffset,
                1f - Mathf.Exp(-8f * Time.deltaTime));
        }
    }

    private void OnDestroy()
    {
        if (m_portraitTrackLookTarget != null)
        {
            Destroy(m_portraitTrackLookTarget);
            m_portraitTrackLookTarget = null;
        }
    }

    // ③ステルス終了時（撃破・時間切れ共通）にカメラの注視を角の額縁へ揃えておく（額縁はまだ移動しない）
    public void FocusCornerPortraitOnCamera()
    {
        if (m_phaseType != BEDROOM_PORTRAIT_PHASE_TYPE.CORNER_CHATTING || CameraManager.Instance == null)
        {
            return;
        }

        if (m_portraitTrackLookTarget == null)
        {
            m_portraitTrackLookTarget = new GameObject("PortraitEscapeLookTarget");
        }

        Vector3 focusPos = m_portraitRoot != null
            ? m_portraitRoot.position + m_portraitLookOffset
            : (m_cornerRestPoint != null ? m_cornerRestPoint.position + m_portraitLookOffset : transform.position);
        m_portraitTrackLookTarget.transform.position = focusPos;

        CameraManager.Instance.RegisterLookTarget(m_portraitTrackLookTarget);
        CameraManager.Instance.SetLookTarget(m_cornerWatchLookDuration);
        CameraManager.Instance.SwitchCamera("BattleCamera");
    }

    // ③角を回り込んだ画角の停止トリガー（HitReceiverController.m_onHit 向け）
    public void OnCornerEscapeStopHit(HitData hitData)
    {
        if (m_cornerEscapeStopTriggeredFlag)
        {
            return;
        }

        // 遮蔽で見送りを終える区間では、実際に到着した乗車ワゴンだけが停止を開始する。
        bool holdForVisibility = m_watchCornerEscapeFlag && m_watchOccluders != null &&
            m_watchOccluders.Length > 0 && m_cornerEscapeSplineStop != null &&
            m_phaseType == BEDROOM_PORTRAIT_PHASE_TYPE.CORNER_CHATTING;
        var arrivingCart = hitData?.GetHitObjectComponent<CartController>();
        if (holdForVisibility && !arrivingCart) return;
        m_cornerEscapeStopTriggeredFlag = true;

        if (m_cornerEscapeSplineStop != null && hitData != null)
        {
            m_cornerEscapeSplineStop.StopHit(hitData);
            // 撃破後に残っている加速が速度ゼロを上書きしても、視線が外れるまでは進ませない。
            if (holdForVisibility && arrivingCart.enabled)
            {
                m_heldWatchCart = arrivingCart;
                arrivingCart.enabled = false;
            }
        }

        TriggerEscapeToTopWall();
    }

    // ③ステルス完了時（または23.92mの停止地点到達時）に呼び出す
    public void TriggerEscapeToTopWall()
    {
        if (m_phaseType != BEDROOM_PORTRAIT_PHASE_TYPE.CORNER_CHATTING)
        {
            return;
        }

        m_phaseType = BEDROOM_PORTRAIT_PHASE_TYPE.ESCAPING_TO_TOP;

        if (m_moveCoroutine != null)
        {
            StopCoroutine(m_moveCoroutine);
        }

        m_moveCoroutine = StartCoroutine(EscapeToTopWallRoutine());

        if (m_watchCornerEscapeFlag)
        {
            if (m_watchResumeCoroutine != null)
            {
                StopCoroutine(m_watchResumeCoroutine);
            }

            m_watchResumeCoroutine = StartCoroutine(WatchCornerEscapeAndResumeRoutine());
        }
        else if (m_cornerStealthController != null)
        {
            m_cornerStealthController.ResumeFromExternalEvent();
        }
    }

    // ④上壁の黒丸停止トリガー（HitReceiverController.m_onHit 向け）
    public void OnTopWallStopHit(HitData hitData)
    {
        if (m_topWallPauseTriggeredFlag)
        {
            return;
        }

        m_topWallPauseTriggeredFlag = true;

        if (m_topWallSplineStop != null && hitData != null)
        {
            m_topWallSplineStop.StopHit(hitData);
        }

        if (m_topWallPauseCoroutine != null)
        {
            StopCoroutine(m_topWallPauseCoroutine);
        }

        m_topWallPauseCoroutine = StartCoroutine(TopWallPauseRoutine());
    }

    // ④→⑤上空→⑦次部屋へ移動開始
    public void TriggerEscapeToNextRoom()
    {
        if (m_phaseType == BEDROOM_PORTRAIT_PHASE_TYPE.ESCAPING_TO_EXIT ||
            m_phaseType == BEDROOM_PORTRAIT_PHASE_TYPE.LEFT_ROOM)
        {
            return;
        }

        m_phaseType = BEDROOM_PORTRAIT_PHASE_TYPE.ESCAPING_TO_EXIT;

        if (m_moveCoroutine != null)
        {
            StopCoroutine(m_moveCoroutine);
        }

        m_moveCoroutine = StartCoroutine(EscapeToExitRoutine());
    }

    private IEnumerator WatchCornerEscapeAndResumeRoutine()
    {
        if (CameraManager.Instance != null && m_portraitRoot != null)
        {
            if (m_trackEscapingPortraitFlag)
            {
                if (m_portraitTrackLookTarget == null)
                {
                    m_portraitTrackLookTarget = new GameObject("PortraitEscapeLookTarget");
                }

                m_portraitTrackLookTarget.transform.position = m_portraitRoot.position + m_portraitLookOffset;
                m_trackingPortraitCameraFlag = true;

                CameraManager.Instance.RegisterLookTarget(m_portraitTrackLookTarget);
                CameraManager.Instance.SetLookTarget(m_cornerWatchLookDuration);
                CameraManager.Instance.SwitchCamera("BattleCamera");
            }
            else
            {
                // カメラは逃げる額縁を追従せず、現在の角画角を固定したまま見送る
                m_trackingPortraitCameraFlag = false;
            }
        }

        if (m_watchOccluders != null && m_watchOccluders.Length > 0 && m_portraitRoot && Camera.main)
        {
            var camera = Camera.main;
            var portrait = m_portraitRoot.GetComponentInChildren<Renderer>();
            float hidden = 0f;
            for (float t = 0; t < m_cornerEscapeWatchDuration; t += Time.deltaTime)
            {
                yield return null;
                // 注視への補間中や家具の縁をかすめた1フレームで発進しないようにする。
                if (!portrait || t < m_cornerWatchLookDuration) continue;
                Bounds frame = portrait.bounds;
                Vector3 top = Vector3.up * frame.extents.y * .8f;
                Vector3 side = camera.transform.right * Mathf.Min(frame.extents.magnitude * .4f, .35f);
                bool visible = CanSee(camera, frame.center) || CanSee(camera, frame.center + top)
                    || CanSee(camera, frame.center - top) || CanSee(camera, frame.center + side)
                    || CanSee(camera, frame.center - side);
                hidden = visible ? 0f : hidden + Time.deltaTime;
                if (hidden >= .15f) break;
            }
        }
        else if (m_cornerEscapeWatchDuration > 0f)
        {
            yield return new WaitForSeconds(m_cornerEscapeWatchDuration);
        }

        m_trackingPortraitCameraFlag = false;

        ReleaseWatchCart();
        if (m_cornerEscapeSplineStop != null)
        {
            if (m_returnToFpsAfterCornerEscapeFlag && CameraManager.Instance != null)
            {
                CameraManager.Instance.SwitchCamera("FPSCamera");
            }

            m_cornerEscapeSplineStop.Move();
        }
        else if (m_cornerStealthController != null)
        {
            m_cornerStealthController.ResumeFromExternalEvent();
        }
        else if (m_returnToFpsAfterCornerEscapeFlag && CameraManager.Instance != null)
        {
            CameraManager.Instance.SwitchCamera("FPSCamera");
        }

        m_watchResumeCoroutine = null;
    }

    private void OnDisable() => ReleaseWatchCart();

    private void ReleaseWatchCart()
    {
        if (!m_heldWatchCart) return;
        m_heldWatchCart.enabled = true;
        m_heldWatchCart = null;
    }

    private bool CanSee(Camera camera, Vector3 point)
    {
        Vector3 screen = camera.WorldToViewportPoint(point);
        if (screen.z <= 0f || screen.x < 0f || screen.x > 1f || screen.y < 0f || screen.y > 1f)
            return false;

        // 寝室のベッドにはColliderがない。回転・移動する家具のローカル描画範囲を使う。
        foreach (var furniture in m_watchOccluders)
        {
            if (!furniture || !furniture.enabled || !furniture.gameObject.activeInHierarchy) continue;
            var local = furniture.transform;
            Vector3 origin = local.InverseTransformPoint(camera.transform.position);
            Vector3 segment = local.InverseTransformPoint(point) - origin;
            if (furniture.localBounds.IntersectRay(new Ray(origin, segment.normalized), out float distance)
                && distance < segment.magnitude) return false;
        }
        return true;
    }

    private IEnumerator EscapeToTopWallRoutine()
    {
        m_movingFlag = true;
        m_onNoticedPlayerAtCorner?.Invoke();

        // 気づいてビクッと揺れてプレイヤー側へ少し向く演出
        Vector3 startPos = m_portraitRoot.position;
        Quaternion startRot = m_portraitRoot.rotation;
        CartController cart = FindFirstObjectByType<CartController>();
        Quaternion noticedRot = startRot;
        if (cart != null)
        {
            Vector3 toCart = cart.transform.position - startPos;
            toCart.y = 0f;
            if (toCart.sqrMagnitude > 0.001f)
            {
                noticedRot = Quaternion.LookRotation(toCart.normalized, Vector3.up);
            }
        }

        float noticeElapsed = 0f;
        while (noticeElapsed < m_noticeDuration)
        {
            noticeElapsed += Time.deltaTime;
            float t = Mathf.Clamp01(noticeElapsed / Mathf.Max(0.01f, m_noticeDuration));
            float hop = Mathf.Sin(Mathf.PI * t) * 0.25f;
            float shakeRoll = Mathf.Sin(noticeElapsed * 28f) * 8f * (1f - t);
            m_portraitRoot.position = startPos + Vector3.up * hop;
            m_portraitRoot.rotation = Quaternion.Slerp(startRot, noticedRot, t) * Quaternion.Euler(0f, 0f, shakeRoll);
            yield return null;
        }

        List<Vector3> path = new List<Vector3>();
        path.Add(m_portraitRoot.position);
        foreach (Transform wp in m_upperEscapeWaypoints)
        {
            if (wp != null)
            {
                path.Add(wp.position);
            }
        }
        if (m_topWallPoint != null)
        {
            path.Add(m_topWallPoint.position);
        }

        Quaternion endRot = m_topWallPoint != null ? m_topWallPoint.rotation : noticedRot;
        yield return MoveAlongPathRoutine(path, m_escapeToTopDuration, endRot);

        m_anchorPosition = m_portraitRoot.position;
        m_anchorRotation = endRot;
        m_portraitRoot.rotation = endRot;
        m_movingFlag = false;
        m_phaseType = BEDROOM_PORTRAIT_PHASE_TYPE.TOP_WALL_WAITING;
        m_moveCoroutine = null;
    }

    private IEnumerator TopWallPauseRoutine()
    {
        // まだ③から④へ移動中なら到着を待つ
        float waitSafety = 0f;
        while (m_phaseType == BEDROOM_PORTRAIT_PHASE_TYPE.ESCAPING_TO_TOP && waitSafety < 5f)
        {
            waitSafety += Time.deltaTime;
            yield return null;
        }

        m_onTopWallPauseStarted?.Invoke();

        if (m_topWallPauseDuration > 0f)
        {
            yield return new WaitForSeconds(m_topWallPauseDuration);
        }

        // キラキラ魔法パーティクルを出し、ベッドへ届いて昇降が始まってから次へ進む
        if (m_magicEffect != null)
        {
            bool magicHitBedFlag = false;
            m_magicEffect.PlayMagicCast(() => magicHitBedFlag = true);

            float magicWaitSafety = 0f;
            while (!magicHitBedFlag && magicWaitSafety < 5f)
            {
                magicWaitSafety += Time.deltaTime;
                yield return null;
            }

            if (m_postMagicResumeDelay > 0f)
            {
                yield return new WaitForSeconds(m_postMagicResumeDelay);
            }
        }

        m_onTopWallPauseFinished?.Invoke();
        TriggerEscapeToNextRoom();

        // 額縁が飛び出したのを見てからトロッコを再開
        yield return new WaitForSeconds(0.45f);
        m_topWallSplineStop?.Move();
        m_topWallPauseCoroutine = null;
    }

    private IEnumerator EscapeToExitRoutine()
    {
        m_movingFlag = true;

        List<Vector3> path = new List<Vector3>();
        path.Add(m_portraitRoot.position);
        foreach (Transform wp in m_exitEscapeWaypoints)
        {
            if (wp != null)
            {
                path.Add(wp.position);
            }
        }

        Quaternion endRot = (m_exitEscapeWaypoints != null && m_exitEscapeWaypoints.Count > 0 && m_exitEscapeWaypoints[m_exitEscapeWaypoints.Count - 1] != null)
            ? m_exitEscapeWaypoints[m_exitEscapeWaypoints.Count - 1].rotation
            : m_portraitRoot.rotation;

        yield return MoveAlongPathRoutine(path, m_escapeToExitDuration, endRot);

        m_anchorPosition = m_portraitRoot.position;
        m_anchorRotation = m_portraitRoot.rotation;
        m_movingFlag = false;
        m_phaseType = BEDROOM_PORTRAIT_PHASE_TYPE.LEFT_ROOM;

        if (m_hideAfterLeavingFlag && m_portraitRoot != null)
        {
            m_portraitRoot.gameObject.SetActive(false);
        }

        m_moveCoroutine = null;
    }

    private IEnumerator MoveAlongPathRoutine(List<Vector3> path, float duration, Quaternion targetEndRotation)
    {
        if (path == null || path.Count < 2)
        {
            yield break;
        }

        Quaternion startRot = m_portraitRoot.rotation;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float easedT = Mathf.SmoothStep(0f, 1f, t);

            Vector3 pos = EvaluatePath(path, easedT);
            pos.y += Mathf.Sin(elapsed * 4.5f) * 0.08f;
            m_portraitRoot.position = pos;
            m_portraitRoot.rotation = Quaternion.Slerp(startRot, targetEndRotation, easedT);

            yield return null;
        }

        m_portraitRoot.position = path[path.Count - 1];
        m_portraitRoot.rotation = targetEndRotation;
    }

    private static Vector3 EvaluatePath(List<Vector3> points, float normalizedT)
    {
        int segmentCount = points.Count - 1;
        float scaled = Mathf.Clamp01(normalizedT) * segmentCount;
        int idx = Mathf.Min(Mathf.FloorToInt(scaled), segmentCount - 1);
        float localT = scaled - idx;

        Vector3 p0 = points[Mathf.Max(0, idx - 1)];
        Vector3 p1 = points[idx];
        Vector3 p2 = points[Mathf.Min(points.Count - 1, idx + 1)];
        Vector3 p3 = points[Mathf.Min(points.Count - 1, idx + 2)];

        float t2 = localT * localT;
        float t3 = t2 * localT;

        return 0.5f * (
            (2f * p1) +
            (-p0 + p2) * localT +
            (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
            (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
    }
}
