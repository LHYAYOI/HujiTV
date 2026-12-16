//-----------------------------------------------
// SplineSeTrigger.cs
// 制作日：2026/12/16
// 概要：スプライン上のギミック通過時（HitReceiverController.m_onHit 等）に指定 SE を再生する汎用コンポーネント
//-----------------------------------------------
using UnityEngine;

public class SplineSeTrigger : MonoBehaviour
{
    [Header("再生 SE 設定")]
    [Tooltip("AudioManager の m_seDataList に登録された SE の ID")]
    [SerializeField] private string m_seId = string.Empty;

    [Tooltip("再生開始までの追加遅延時間（秒）")]
    [SerializeField, Min(0f)] private float m_delaySeconds = 0f;

    [Tooltip("一度だけ発火させるか（重複ヒット防止）")]
    [SerializeField] private bool m_triggerOnceFlag = true;

    private bool m_hasTriggeredFlag = false;

    // 引数なしの UnityEvent やコードから直接呼び出す用
    public void TriggerSe()
    {
        if (m_triggerOnceFlag && m_hasTriggeredFlag)
        {
            return;
        }

        if (string.IsNullOrEmpty(m_seId) || AudioManager.Instance == null)
        {
            return;
        }

        m_hasTriggeredFlag = true;
        AudioManager.Instance.PlaySE(m_seId, transform.position, m_delaySeconds);
    }

    // HitReceiverController.m_onHit（HitData 引数）接続用
    public void TriggerSeOnHit(HitData hitData)
    {
        TriggerSe();
    }

    // 再度発火できるように状態をリセットする
    public void ResetTriggerFlag()
    {
        m_hasTriggeredFlag = false;
    }
}
