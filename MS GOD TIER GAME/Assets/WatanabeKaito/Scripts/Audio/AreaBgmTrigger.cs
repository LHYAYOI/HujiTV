//-----------------------------------------------
// AreaBgmTrigger.cs
// 制作日：2026/12/08
// 概要：エリア開始時や SwitchPoint 通過時に AudioManager の BGM をシームレス（クロスフェード／フェードアウト）に切り替えるコンポーネント
//-----------------------------------------------
using UnityEngine;
using UnityEngine.Splines;
using YasudaHaruto;

public class AreaBgmTrigger : MonoBehaviour
{
    [Header("BGM 設定")]
    [Tooltip("再生する BGM の ID（AudioManager の m_bgmDataList に登録された m_id）")]
    [SerializeField] private string m_bgmId = string.Empty;

    [Tooltip("クロスフェード／フェードアウトにかける時間（秒。0で即時切り替え）")]
    [SerializeField, Min(0f)] private float m_fadeDuration = 1.5f;

    [Tooltip("ON にすると再生ではなく現在再生中の BGM をフェードアウト停止する")]
    [SerializeField] private bool m_stopBgmModeFlag = false;

    [Header("クロスフェード詳細設定")]
    [Tooltip("クロスフェード方式（EQUAL_POWER：無音なしの滑らかな同時クロスフェード／DIP_LOGARITHMIC：重なり調整＋対数カーブ）")]
    [SerializeField] private BGM_CROSSFADE_MODE_TYPE m_crossFadeModeType = BGM_CROSSFADE_MODE_TYPE.EQUAL_POWER;

    [Tooltip("DIP_LOGARITHMIC 時の新旧BGM重なり率（1=全期間同時、0=重なりなし、負の値=静寂の間を挟む）")]
    [SerializeField, Range(-0.5f, 1f)] private float m_overlapRatio = 1.0f;

    [Tooltip("DIP_LOGARITHMIC 時の対数（dB）フェード下限値")]
    [SerializeField, Range(-80f, -20f)] private float m_minFadeDecibels = -40f;

    [Tooltip("フェード中にローパスフィルタで旧曲をこもらせ、新曲を開けながら立ち上げるか")]
    [SerializeField] private bool m_useLowPassFilterFlag = true;

    [Tooltip("ローパスフィルタで最もこもるカットオフ周波数（Hz）")]
    [SerializeField, Range(200f, 5000f)] private float m_lowPassMinCutoffHz = 1000f;

    [Header("2段階アトラクション遷移（漏れ音プレビュー → 本開け）")]
    [Tooltip("漏れ音プレビューへ切り替える際のフェード時間（秒）")]
    [SerializeField, Min(0f)] private float m_previewFadeDuration = 4.0f;

    [Tooltip("漏れ音プレビュー時の音量倍率（元音量の 0.05〜1.0 倍）")]
    [SerializeField, Range(0.05f, 1f)] private float m_previewVolumeMultiplier = 0.28f;

    [Tooltip("漏れ音プレビュー時のこもりカットオフ周波数（Hz）")]
    [SerializeField, Range(200f, 3000f)] private float m_previewLowPassCutoffHz = 550f;

    [Tooltip("本開け時のローパス開けカーブ（1.0=均等、1.4前後=前半こもり維持→後半で一気に開く）")]
    [SerializeField, Range(0.5f, 3f)] private float m_revealLowPassCurvePower = 1.4f;

    [Header("発火条件")]
    [Tooltip("Start() で自動的に BGM を切り替えるか（開始エリア用）")]
    [SerializeField] private bool m_playOnStartFlag = false;

    [Tooltip("Start() で即再生せず、CartController が対象スプラインに入ったタイミングで再生するか")]
    [SerializeField] private bool m_playOnEnterSplineFlag = false;

    [Tooltip("進入を監視する SplineController2（未設定時は同一 GameObject から自動取得）")]
    [SerializeField] private SplineController2 m_targetSplineController;

    [Tooltip("進入を監視する CartController（未設定時はシーンから自動取得）")]
    [SerializeField] private CartController m_targetCart;

    [Tooltip("一度だけ発火させるか（SwitchPoint 重複ヒット防止）")]
    [SerializeField] private bool m_triggerOnceFlag = true;

    private bool m_hasTriggeredFlag = false;
    private bool m_hasPreviewTriggeredFlag = false;
    private bool m_waitForSplineEntryFlag = false;

    private void Start()
    {
        bool waitForSplineEntryFlag = m_playOnEnterSplineFlag;
        if (!waitForSplineEntryFlag && m_playOnStartFlag && RideSceneFlow.IsPresentation(gameObject.scene))
        {
            waitForSplineEntryFlag = ResolveTargetSplineContainer() != null;
        }

        if (waitForSplineEntryFlag)
        {
            m_waitForSplineEntryFlag = true;
            return;
        }

        if (m_playOnStartFlag)
        {
            TriggerBgm();
        }
    }

    private void Update()
    {
        if (!m_waitForSplineEntryFlag)
        {
            return;
        }

        if (m_triggerOnceFlag && m_hasTriggeredFlag)
        {
            m_waitForSplineEntryFlag = false;
            return;
        }

        SplineContainer targetSpline = ResolveTargetSplineContainer();
        if (targetSpline == null)
        {
            return;
        }

        if (m_targetCart == null)
        {
            m_targetCart = FindFirstObjectByType<CartController>();
        }

        if (m_targetCart != null && m_targetCart.CurrentSpline == targetSpline)
        {
            m_waitForSplineEntryFlag = false;
            TriggerBgm();
        }
    }

    private SplineContainer ResolveTargetSplineContainer()
    {
        if (m_targetSplineController != null && m_targetSplineController.Spline != null)
        {
            return m_targetSplineController.Spline;
        }

        SplineController2[] controllers = GetComponents<SplineController2>();
        for (int i = 0; i < controllers.Length; i++)
        {
            if (controllers[i] != null && controllers[i].Spline != null)
            {
                m_targetSplineController = controllers[i];
                return controllers[i].Spline;
            }
        }

        return null;
    }

    // 引数なしの UnityEvent やコードから直接呼び出す用
    public void TriggerBgm()
    {
        if (m_triggerOnceFlag && m_hasTriggeredFlag)
        {
            return;
        }

        if (AudioManager.Instance == null)
        {
            Debug.LogWarning("[AreaBgmTrigger] AudioManager.Instance が見つかりません。", this);
            return;
        }

        m_hasTriggeredFlag = true;

        if (m_stopBgmModeFlag)
        {
            AudioManager.Instance.StopBGMFadeOut(m_fadeDuration);
            return;
        }

        if (string.IsNullOrEmpty(m_bgmId))
        {
            Debug.LogWarning("[AreaBgmTrigger] m_bgmId が空です。", this);
            return;
        }

        BgmCrossFadeOptions options = new BgmCrossFadeOptions
        {
            FadeModeType = m_crossFadeModeType,
            OverlapRatio = m_overlapRatio,
            MinFadeDecibels = m_minFadeDecibels,
            UseLowPassFilterFlag = m_useLowPassFilterFlag,
            LowPassMinCutoffHz = m_lowPassMinCutoffHz,
            TargetVolumeMultiplier = 1f,
            TargetLowPassCutoffHz = 22000f,
            LowPassOpenCurvePower = m_revealLowPassCurvePower
        };

        AudioManager.Instance.PlayBGMCrossFade(m_bgmId, m_fadeDuration, options);
    }

    // 第1段階：旧曲から「奥からうっすら漏れ聞こえる」小音量＆こもり状態で新BGMを先行開始する
    public void TriggerBgmPreview()
    {
        if (m_stopBgmModeFlag)
        {
            return;
        }

        if (m_triggerOnceFlag && (m_hasPreviewTriggeredFlag || m_hasTriggeredFlag))
        {
            return;
        }

        if (AudioManager.Instance == null)
        {
            Debug.LogWarning("[AreaBgmTrigger] AudioManager.Instance が見つかりません。", this);
            return;
        }

        if (string.IsNullOrEmpty(m_bgmId))
        {
            Debug.LogWarning("[AreaBgmTrigger] m_bgmId が空です。", this);
            return;
        }

        m_hasPreviewTriggeredFlag = true;

        BgmCrossFadeOptions previewOptions = new BgmCrossFadeOptions
        {
            FadeModeType = m_crossFadeModeType,
            OverlapRatio = m_overlapRatio,
            MinFadeDecibels = m_minFadeDecibels,
            UseLowPassFilterFlag = true,
            LowPassMinCutoffHz = m_previewLowPassCutoffHz,
            TargetVolumeMultiplier = m_previewVolumeMultiplier,
            TargetLowPassCutoffHz = m_previewLowPassCutoffHz,
            LowPassOpenCurvePower = 1f
        };

        AudioManager.Instance.PlayBGMCrossFade(m_bgmId, m_previewFadeDuration, previewOptions);
    }

    // HitReceiverController.m_onHit（HitData 引数）接続用：第1段階プレビュー
    public void TriggerBgmPreviewOnHit(HitData hitData)
    {
        TriggerBgmPreview();
    }

    // HitReceiverController.m_onHit（HitData 引数）接続用
    public void TriggerBgmOnHit(HitData hitData)
    {
        TriggerBgm();
    }

    // 再度発火できるように状態をリセットする
    public void ResetTriggerFlag()
    {
        m_hasTriggeredFlag = false;
        m_hasPreviewTriggeredFlag = false;
    }
}
