//-----------------------------------------------
// AreaBgmTrigger.cs
// 制作日：2026/12/08
// 概要：エリア開始時や SwitchPoint 通過時に AudioManager の BGM をシームレス（クロスフェード／フェードアウト）に切り替えるコンポーネント
//-----------------------------------------------
using UnityEngine;

public class AreaBgmTrigger : MonoBehaviour
{
    [Header("BGM 設定")]
    [Tooltip("再生する BGM の ID（AudioManager の m_bgmDataList に登録された m_id）")]
    [SerializeField] private string m_bgmId = string.Empty;

    [Tooltip("クロスフェード／フェードアウトにかける時間（秒。0で即時切り替え）")]
    [SerializeField, Min(0f)] private float m_fadeDuration = 1.5f;

    [Tooltip("ON にすると再生ではなく現在再生中の BGM をフェードアウト停止する")]
    [SerializeField] private bool m_stopBgmModeFlag = false;

    [Header("発火条件")]
    [Tooltip("Start() で自動的に BGM を切り替えるか（開始エリア用）")]
    [SerializeField] private bool m_playOnStartFlag = false;

    [Tooltip("一度だけ発火させるか（SwitchPoint 重複ヒット防止）")]
    [SerializeField] private bool m_triggerOnceFlag = true;

    private bool m_hasTriggeredFlag = false;

    private void Start()
    {
        if (m_playOnStartFlag)
        {
            TriggerBgm();
        }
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

        AudioManager.Instance.PlayBGMCrossFade(m_bgmId, m_fadeDuration);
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
    }
}
