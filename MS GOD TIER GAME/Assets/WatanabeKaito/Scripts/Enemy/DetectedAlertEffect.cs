//-----------------------------------------------
// DetectedAlertEffect.cs
// 制作日：2026/12/08
// 概要：敵がプレイヤーに気づいたタイミングで World Space UI のびっくりマークを斜め飛び出し→定位置戻り→フェードアウト表示する汎用コンポーネント
//-----------------------------------------------
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class DetectedAlertEffect : MonoBehaviour
{
    [Serializable]
    public class AlertUISlot
    {
        [Tooltip("判別用ラベル（例：右上・左真ん中・右下）")]
        public string m_label = "右上";

        [Tooltip("World Space Canvas 上に配置したびっくりマークの Image")]
        public Image m_targetImage;

        [Tooltip("出現時に飛び出す方向（キャンバス上の X=右, Y=上。自動正規化）")]
        public Vector2 m_popDirection = new Vector2(0.55f, 0.83f);

        [Tooltip("m_useListOrderDelayFlag が OFF のときに使用する個別の表示遅延時間（秒）")]
        [Min(0f)] public float m_customDelaySeconds = 0.0f;
    }

    private class CachedSlotPose
    {
        public AlertUISlot Slot;
        public RectTransform RectTransform;
        public Vector2 BaseAnchoredPosition;
        public Vector3 BaseLocalScale;
        public Color BaseColor;
    }

    [Header("World Space UI キャンバス設定")]
    [Tooltip("びっくりマークを配置した World Space Canvas の Transform（向きをカメラに合わせる場合に使用）")]
    [SerializeField] private Transform m_alertCanvasTransform;

    [Tooltip("表示中にキャンバスをカメラ正面へ向けるか（OFF時はシーン配置の向きをそのまま維持）")]
    [SerializeField] private bool m_faceCameraFlag = true;

    [Tooltip("実行開始時にマークを自動非表示にするか（Edit Mode では表示したまま位置調整可能）")]
    [SerializeField] private bool m_hideOnStartFlag = true;

    [Header("表示順・時間差設定")]
    [Tooltip("ON時は m_alertSlots の並び順（上から順）に m_staggerInterval 間隔で表示する（ドラッグで表示順を変更可能）")]
    [SerializeField] private bool m_useListOrderDelayFlag = true;

    [Tooltip("1つ目のマークが出るまでの初期待機（秒）")]
    [SerializeField, Min(0f)] private float m_initialDelay = 0.08f;

    [Tooltip("リスト順で時間差表示する際の間隔（秒）")]
    [SerializeField, Min(0f)] private float m_staggerInterval = 0.08f;

    [Tooltip("表示する World Space UI スロット（初期順：右上 → 左真ん中 → 右下）")]
    [SerializeField] private List<AlertUISlot> m_alertSlots = new List<AlertUISlot>();

    [Header("飛び出し・引き戻し・消滅演出")]
    [Tooltip("0% → オーバーシュート倍率へ拡大しながら外斜め上へ飛び出す時間（秒）")]
    [SerializeField, Min(0.02f)] private float m_popOutDuration = 0.12f;

    [Tooltip("オーバーシュート位置から定位置・100%へ引き戻されて着地する時間（秒）")]
    [SerializeField, Min(0.02f)] private float m_pullBackDuration = 0.12f;

    [Tooltip("飛び出しピーク時の拡大倍率（1.14 = 114%）")]
    [SerializeField, Min(1.0f)] private float m_overshootScale = 1.14f;

    [Tooltip("各スロットの m_popDirection 方向へ飛び出す距離（ワールド空間の m）")]
    [SerializeField, Min(0f)] private float m_popOutDistance = 0.22f;

    [Tooltip("定位置で静止表示を維持する時間（秒）")]
    [SerializeField, Min(0f)] private float m_holdDuration = 0.32f;

    [Tooltip("スッと素早くフェードアウトする時間（秒）")]
    [SerializeField, Min(0.01f)] private float m_fadeOutDuration = 0.08f;

    [Header("SE 設定")]
    [Tooltip("びっくりマーク表示時に SE を鳴らすか")]
    [SerializeField] private bool m_playAlertSeFlag = true;

    [Tooltip("びっくりマーク表示時に鳴らす SE ID")]
    [SerializeField] private string m_alertSeId = "GhostSurprised_SE";

    [Tooltip("複数マーク同時表示時の多重爆音を防ぐ最小再生間隔（秒）")]
    [SerializeField, Min(0f)] private float m_alertSeMinInterval = 0.06f;

    private static float g_lastAlertSeTime = -999f;

    private readonly List<CachedSlotPose> m_cachedPoses = new List<CachedSlotPose>();
    private readonly List<Coroutine> m_activeCoroutines = new List<Coroutine>();
    private bool m_hasCachedPosesFlag = false;
    private int m_runningMarkCount = 0;

    public int SlotCount => m_alertSlots != null ? m_alertSlots.Count : 0;

    private void Awake()
    {
        CacheInitialSlotPoses();

        if (m_hideOnStartFlag)
        {
            HideAllMarks();
        }
    }

    private void OnDisable()
    {
        StopAndHideAlerts();
    }

    private void LateUpdate()
    {
        if (m_runningMarkCount > 0 && m_faceCameraFlag)
        {
            FaceCanvasToCamera();
        }
    }

    // 気づきイベントや各敵スクリプトから呼び出す（全スロットを設定タイミングで再生）
    public void PlayDetectedAlerts()
    {
        PlayDetectedAlerts(m_playAlertSeFlag, 0f);
    }

    // 追加遅延を指定して全スロットを再生する（複数体での時間差びっくり演出用）
    public void PlayDetectedAlerts(float extraDelaySeconds)
    {
        PlayDetectedAlerts(m_playAlertSeFlag, extraDelaySeconds);
    }

    // SE 再生有無を指定して全スロットを再生する（はてなマーク等での SE 抑止用）
    public void PlayDetectedAlerts(bool playSeFlag)
    {
        PlayDetectedAlerts(playSeFlag, 0f);
    }

    // SE 再生有無と追加遅延を指定して全スロットを再生する
    public void PlayDetectedAlerts(bool playSeFlag, float extraDelaySeconds)
    {
        if (!m_hasCachedPosesFlag)
        {
            CacheInitialSlotPoses();
        }

        if (m_cachedPoses.Count == 0)
        {
            Debug.LogWarning("[DetectedAlertEffect] 表示対象の UI Image が設定されていません。", this);
            return;
        }

        StopAndHideAlerts();

        if (m_faceCameraFlag)
        {
            FaceCanvasToCamera();
        }

        float safeExtraDelay = Mathf.Max(0f, extraDelaySeconds);
        for (int i = 0; i < m_cachedPoses.Count; i++)
        {
            CachedSlotPose pose = m_cachedPoses[i];
            if (pose.Slot == null || pose.Slot.m_targetImage == null)
            {
                continue;
            }

            float delay = m_useListOrderDelayFlag
                ? m_initialDelay + m_staggerInterval * i
                : m_initialDelay + Mathf.Max(0f, pose.Slot.m_customDelaySeconds);
            delay += safeExtraDelay;

            m_runningMarkCount++;
            Coroutine routine = StartCoroutine(PlaySingleAlertRoutine(pose, delay, playSeFlag));
            m_activeCoroutines.Add(routine);
        }
    }

    // グループ連動ウェーブ表示の前にキャンバス向きを合わせ、表示状態を初期化する
    public void PrepareForWaveAlerts()
    {
        if (!m_hasCachedPosesFlag)
        {
            CacheInitialSlotPoses();
        }

        StopAndHideAlerts();

        if (m_faceCameraFlag)
        {
            FaceCanvasToCamera();
        }
    }

    // 指定スロットの表示遅延秒数（m_initialDelay / m_staggerInterval / m_customDelaySeconds 準拠）を取得する
    public float GetSlotDelaySeconds(int slotIndex)
    {
        if (m_alertSlots == null || slotIndex < 0 || slotIndex >= m_alertSlots.Count)
        {
            return m_initialDelay;
        }

        AlertUISlot slot = m_alertSlots[slotIndex];
        if (m_useListOrderDelayFlag || slot == null)
        {
            return m_initialDelay + m_staggerInterval * slotIndex;
        }

        return m_initialDelay + Mathf.Max(0f, slot.m_customDelaySeconds);
    }

    // 指定スロットの基準ワールド座標を取得する（近傍オバケ分類用）
    public bool TryGetSlotWorldPosition(int slotIndex, out Vector3 worldPosition)
    {
        worldPosition = Vector3.zero;
        if (!m_hasCachedPosesFlag)
        {
            CacheInitialSlotPoses();
        }

        CachedSlotPose pose = FindCachedPoseBySlotIndex(slotIndex);
        if (pose == null || pose.RectTransform == null)
        {
            return false;
        }

        worldPosition = pose.RectTransform.position;
        return true;
    }

    // 指定スロット 1 つだけを即時再生する（対応グループの振り向き完了時に呼ぶ）
    public void PlaySingleSlotAlert(int slotIndex)
    {
        if (!m_hasCachedPosesFlag)
        {
            CacheInitialSlotPoses();
        }

        CachedSlotPose pose = FindCachedPoseBySlotIndex(slotIndex);
        if (pose == null || pose.Slot == null || pose.Slot.m_targetImage == null)
        {
            return;
        }

        if (m_faceCameraFlag)
        {
            FaceCanvasToCamera();
        }

        m_runningMarkCount++;
        Coroutine routine = StartCoroutine(PlaySingleAlertRoutine(pose, 0f, m_playAlertSeFlag));
        m_activeCoroutines.Add(routine);
    }

    private CachedSlotPose FindCachedPoseBySlotIndex(int slotIndex)
    {
        if (m_alertSlots == null || slotIndex < 0 || slotIndex >= m_alertSlots.Count)
        {
            return null;
        }

        AlertUISlot targetSlot = m_alertSlots[slotIndex];
        for (int i = 0; i < m_cachedPoses.Count; i++)
        {
            if (m_cachedPoses[i].Slot == targetSlot)
            {
                return m_cachedPoses[i];
            }
        }

        return null;
    }

    // 表示中のマークをすべて停止して非表示に戻す
    public void StopAndHideAlerts()
    {
        for (int i = 0; i < m_activeCoroutines.Count; i++)
        {
            if (m_activeCoroutines[i] != null)
            {
                StopCoroutine(m_activeCoroutines[i]);
            }
        }
        m_activeCoroutines.Clear();
        m_runningMarkCount = 0;

        HideAllMarks();
    }

    private void CacheInitialSlotPoses()
    {
        m_cachedPoses.Clear();
        if (m_alertSlots == null)
        {
            m_hasCachedPosesFlag = true;
            return;
        }

        for (int i = 0; i < m_alertSlots.Count; i++)
        {
            AlertUISlot slot = m_alertSlots[i];
            if (slot == null || slot.m_targetImage == null)
            {
                continue;
            }

            RectTransform rect = slot.m_targetImage.rectTransform;
            m_cachedPoses.Add(new CachedSlotPose
            {
                Slot = slot,
                RectTransform = rect,
                BaseAnchoredPosition = rect.anchoredPosition,
                BaseLocalScale = rect.localScale,
                BaseColor = slot.m_targetImage.color
            });

            if (m_alertCanvasTransform == null)
            {
                Canvas parentCanvas = slot.m_targetImage.canvas;
                if (parentCanvas != null)
                {
                    m_alertCanvasTransform = parentCanvas.transform;
                }
            }
        }

        m_hasCachedPosesFlag = true;
    }

    private void HideAllMarks()
    {
        for (int i = 0; i < m_cachedPoses.Count; i++)
        {
            CachedSlotPose pose = m_cachedPoses[i];
            if (pose.Slot == null || pose.Slot.m_targetImage == null)
            {
                continue;
            }

            RestorePose(pose);
            pose.Slot.m_targetImage.gameObject.SetActive(false);
        }
    }

    private void RestorePose(CachedSlotPose pose)
    {
        if (pose.RectTransform != null)
        {
            pose.RectTransform.anchoredPosition = pose.BaseAnchoredPosition;
            pose.RectTransform.localScale = pose.BaseLocalScale;
        }

        if (pose.Slot != null && pose.Slot.m_targetImage != null)
        {
            pose.Slot.m_targetImage.color = pose.BaseColor;
        }
    }

    private IEnumerator PlaySingleAlertRoutine(CachedSlotPose pose, float delaySeconds, bool playSeFlag)
    {
        if (delaySeconds > 0f)
        {
            yield return new WaitForSeconds(delaySeconds);
        }

        Image image = pose.Slot.m_targetImage;
        RectTransform rect = pose.RectTransform;
        if (image == null || rect == null)
        {
            m_runningMarkCount = Mathf.Max(0, m_runningMarkCount - 1);
            yield break;
        }

        float parentLossyScale = rect.parent != null ? Mathf.Abs(rect.parent.lossyScale.y) : 1f;
        float localPopDistance = parentLossyScale > 0.0001f ? m_popOutDistance / parentLossyScale : m_popOutDistance;

        Vector2 popDir = pose.Slot.m_popDirection;
        if (popDir.sqrMagnitude > 0.0001f)
        {
            popDir.Normalize();
        }
        else
        {
            popDir = new Vector2(pose.BaseLocalScale.x < 0f ? -0.60f : 0.60f, 0.80f).normalized;
        }

        Vector2 peakPosition = pose.BaseAnchoredPosition + popDir * localPopDistance;

        image.color = pose.BaseColor;
        rect.anchoredPosition = pose.BaseAnchoredPosition;
        rect.localScale = new Vector3(0f, 0f, pose.BaseLocalScale.z);
        image.gameObject.SetActive(true);

        if (playSeFlag)
        {
            TryPlayAlertSe(rect.position);
        }

        // 1. 飛び出し（0% → 114%、外斜め上方向へ勢いよく飛び出す）
        float popElapsed = 0f;
        while (popElapsed < m_popOutDuration)
        {
            float u = Mathf.Clamp01(popElapsed / m_popOutDuration);
            float easeOutQuad = 1f - (1f - u) * (1f - u);
            float easeOutCubic = 1f - (1f - u) * (1f - u) * (1f - u);

            float scaleMul = Mathf.Lerp(0f, m_overshootScale, easeOutQuad);
            rect.anchoredPosition = Vector2.Lerp(pose.BaseAnchoredPosition, peakPosition, easeOutCubic);
            rect.localScale = new Vector3(
                pose.BaseLocalScale.x * scaleMul,
                pose.BaseLocalScale.y * scaleMul,
                pose.BaseLocalScale.z);

            popElapsed += Time.deltaTime;
            yield return null;
        }

        rect.anchoredPosition = peakPosition;
        rect.localScale = new Vector3(
            pose.BaseLocalScale.x * m_overshootScale,
            pose.BaseLocalScale.y * m_overshootScale,
            pose.BaseLocalScale.z);

        // 2. 引き戻し（頂点でわずかに溜めてから定位置・100%へスッと戻る）
        float pullElapsed = 0f;
        while (pullElapsed < m_pullBackDuration)
        {
            float u = Mathf.Clamp01(pullElapsed / m_pullBackDuration);

            // スケールは前半〜中盤で滑らかに 100% へ収束
            float scaleT = Mathf.Clamp01(u / 0.72f);
            float smoothScaleT = scaleT * scaleT * (3f - 2f * scaleT);
            float scaleMul = Mathf.Lerp(m_overshootScale, 1f, smoothScaleT);

            // 位置は頂点でわずかに溜めたあと定位置へスッと引き戻す（動画 0.20→0.24→0.32s 準拠）
            float posT = u * u;
            rect.anchoredPosition = Vector2.Lerp(peakPosition, pose.BaseAnchoredPosition, posT);
            rect.localScale = new Vector3(
                pose.BaseLocalScale.x * scaleMul,
                pose.BaseLocalScale.y * scaleMul,
                pose.BaseLocalScale.z);

            pullElapsed += Time.deltaTime;
            yield return null;
        }

        rect.anchoredPosition = pose.BaseAnchoredPosition;
        rect.localScale = pose.BaseLocalScale;

        // 3. 定位置で静止保持
        if (m_holdDuration > 0f)
        {
            yield return new WaitForSeconds(m_holdDuration);
        }

        // 4. 素早くフェードアウト（位置・スケールは維持）
        float fadeElapsed = 0f;
        while (fadeElapsed < m_fadeOutDuration)
        {
            float t = Mathf.Clamp01(fadeElapsed / m_fadeOutDuration);
            Color fadedColor = pose.BaseColor;
            fadedColor.a = pose.BaseColor.a * (1f - t);
            image.color = fadedColor;

            fadeElapsed += Time.deltaTime;
            yield return null;
        }

        RestorePose(pose);
        image.gameObject.SetActive(false);
        m_runningMarkCount = Mathf.Max(0, m_runningMarkCount - 1);
    }

    private void FaceCanvasToCamera()
    {
        if (m_alertCanvasTransform == null || Camera.main == null)
        {
            return;
        }

        Transform camTransform = Camera.main.transform;
        m_alertCanvasTransform.rotation = Quaternion.LookRotation(camTransform.forward, camTransform.up);
    }

    private void TryPlayAlertSe(Vector3 worldPosition)
    {
        if (string.IsNullOrEmpty(m_alertSeId) || AudioManager.Instance == null)
        {
            return;
        }

        if (m_alertSeMinInterval > 0f && Time.unscaledTime - g_lastAlertSeTime < m_alertSeMinInterval)
        {
            return;
        }

        g_lastAlertSeTime = Time.unscaledTime;
        AudioManager.Instance.PlaySE(m_alertSeId, worldPosition);
    }
}
