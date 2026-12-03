using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
public class TargetSelector : MonoBehaviour
{
    public static TargetSelector Instance { get; private set; }

    private struct TargetInfo
    {
        public TargetableObject m_target;
        public Vector3 m_screenPos;

        public TargetInfo(TargetableObject target, Vector3 screenPos)
        {
            m_target = target;
            m_screenPos = screenPos;
        }
    }

    [Header("参照")]
    [SerializeField] private float m_targetRange = 10.0f;

    [Header("疑似レティクル設定")]
    [SerializeField, Range(0.0f, 1.0f)] private float m_reticlePositionX = 0.5f;
    [SerializeField, Range(0.0f, 0.2f)] private float m_switchHysteresis = 0.03f;
    [SerializeField] private float m_sameXThreshold = 0.03f;

    [Header("デバッグ設定")]
    [SerializeField] private bool m_drawDebugReticle = true;
    [SerializeField] private Color m_debugReticleColor = Color.red;
    [SerializeField] private bool m_useMouseDebug = false;
    [SerializeField] private bool m_useKeyDebug = true;
    [SerializeField] private float m_debugKeyMoveSpeed = 0.8f;

    List<TargetableObject> m_allTargetList = new List<TargetableObject>();
    List<TargetInfo> m_targetList = new List<TargetInfo>();
    List<TargetableObject> m_inRangeTargetList = new List<TargetableObject>();

    TargetableObject m_selectedTarget;
    TargetInfo m_selectedTargetInfo;

    float m_defaultTargetRange;
    bool m_isSubscribedServer = false;
    bool m_hasAimingPlayer = false;
    PLAYER_SLOT m_aimingPlayerSlot = PLAYER_SLOT.PLAYER1;

    private void Awake()
    {
        Instance = this;
        m_defaultTargetRange = m_targetRange;
    }

    private void OnEnable()
    {
        SubscribeServerEvents();
    }

    private void Start()
    {
        SubscribeServerEvents();
    }

    private void OnDisable()
    {
        UnsubscribeServerEvents();
    }

    private void Update()
    {
        if (Application.isPlaying)
        {
            if (!m_isSubscribedServer)
            {
                SubscribeServerEvents();
            }

            UpdateDebugReticleInput();
        }

        //狙えるターゲットがあるならUIを表示する
        SortTargets();
    }

    //サーバーに接続している場合はタブレットからの入力を受け取る
    private void SubscribeServerEvents()
    {
        if (!Application.isPlaying || m_isSubscribedServer)
        {
            return;
        }

        if (BookNetworkServer.Instance == null)
        {
            return;
        }

        //タブレットからの入力を受け取る
        BookNetworkServer.Instance.CastAimChanged += OnReceiveCastAim;
        m_isSubscribedServer = true;
    }

    //サーバーからのイベントを解除する
    private void UnsubscribeServerEvents()
    {
        if (!m_isSubscribedServer)
        {
            return;
        }

        if (BookNetworkServer.Instance != null)
        {
            BookNetworkServer.Instance.CastAimChanged -= OnReceiveCastAim;
        }

        m_isSubscribedServer = false;
    }

    //タブレットから0〜1のX座標を受け取って疑似レティクルを動かす
    private void OnReceiveCastAim(PLAYER_SLOT slot, float aimX)
    {
        m_aimingPlayerSlot = slot;
        m_hasAimingPlayer = true;
        SetReticlePositionX(aimX);
    }

    //デバッグ用にマウスやA/Dキーで疑似レティクルを動かす
    private void UpdateDebugReticleInput()
    {
        if (m_useMouseDebug && Screen.width > 0)
        {
            m_reticlePositionX = Mathf.Clamp01(Input.mousePosition.x / Screen.width);
            return;
        }

        if (m_useKeyDebug)
        {
            float moveInput = 0.0f;

            if (Input.GetKey(KeyCode.A))
            {
                moveInput -= 1.0f;
            }

            if (Input.GetKey(KeyCode.D))
            {
                moveInput += 1.0f;
            }

            if (moveInput != 0.0f)
            {
                m_reticlePositionX = Mathf.Clamp01(m_reticlePositionX + moveInput * m_debugKeyMoveSpeed * Time.deltaTime);
            }
        }
    }

    public void SetReticlePositionX(float positionX)
    {
        m_reticlePositionX = Mathf.Clamp01(positionX);
        SortTargets();
    }

    public float GetReticlePositionX()
    {
        return m_reticlePositionX;
    }

    public void RegisterTarget(TargetableObject targetable)
    {
        if (targetable == null)
        {
            return;
        }

        if (m_allTargetList.Contains(targetable))
        {
            return;
        }

        m_allTargetList.Add(targetable);
    }

    public void UnregisterTarget(TargetableObject targetable)
    {
        if (targetable == null)
        {
            return;
        }

        if (!m_allTargetList.Contains(targetable))
        {
            return;
        }

        m_allTargetList.Remove(targetable);
    }

    public void SortTargets()
    {
        m_targetList.Clear();
        m_inRangeTargetList.Clear();

        //範囲に入った敵をリストに保管
        CheckIfAddToTargetList();

        //疑似レティクルに近いターゲットをロックオン
        SelectNearestTarget();
    }

    private void SelectNearestTarget()
    {
        TargetableObject previousTarget = m_selectedTarget;
        m_selectedTarget = null;
        m_selectedTargetInfo = default;

        if (m_targetList.Count == 0)
        {
            return;
        }

        //現在ロックオン中のターゲットがまだ有効範囲内にいるか確認
        bool hasPreviousInList = false;
        float previousDistanceX = float.MaxValue;
        TargetInfo previousTargetInfo = default;

        foreach (TargetInfo info in m_targetList)
        {
            if (info.m_target == previousTarget)
            {
                hasPreviousInList = true;
                previousDistanceX = Mathf.Abs(info.m_screenPos.x - m_reticlePositionX);
                previousTargetInfo = info;
                break;
            }
        }

        //疑似レティクルのX座標に最も近いターゲットを探す
        TargetInfo bestTarget = m_targetList[0];
        float bestDistanceX = Mathf.Abs(bestTarget.m_screenPos.x - m_reticlePositionX);

        for (int i = 1; i < m_targetList.Count; i++)
        {
            TargetInfo candidate = m_targetList[i];
            float candidateDistanceX = Mathf.Abs(candidate.m_screenPos.x - m_reticlePositionX);

            if (IsBetterTarget(candidate, candidateDistanceX, bestTarget, bestDistanceX))
            {
                bestTarget = candidate;
                bestDistanceX = candidateDistanceX;
            }
        }

        //境界でのチラつき防止
        if (hasPreviousInList && bestTarget.m_target != previousTarget)
        {
            if (bestDistanceX > previousDistanceX - m_switchHysteresis)
            {
                bestTarget = previousTargetInfo;
            }
        }

        m_selectedTarget = bestTarget.m_target;
        m_selectedTargetInfo = bestTarget;

        //ロックオン対象が切り替わったらタブレットに通知
        if (Application.isPlaying && m_selectedTarget != null && m_selectedTarget != previousTarget && m_hasAimingPlayer && BookNetworkServer.Instance != null)
        {
            BookNetworkServer.Instance.NotifyTargetSelected(m_aimingPlayerSlot);
        }
    }

    private bool IsBetterTarget(TargetInfo candidate, float candidateDistanceX, TargetInfo currentBest, float currentBestDistanceX)
    {
        //X軸上の距離がほぼ同じなら手前（カメラに近い方）を優先
        if (Mathf.Abs(candidateDistanceX - currentBestDistanceX) <= m_sameXThreshold)
        {
            return candidate.m_screenPos.z < currentBest.m_screenPos.z;
        }

        return candidateDistanceX < currentBestDistanceX;
    }

    private void CheckIfAddToTargetList()
    {
        if (Camera.main == null)
        {
            return;
        }

        foreach (TargetableObject target in m_allTargetList)
        {
            if (target == null)
            {
                continue;
            }

            if (!target.IsTargetable())
            {
                continue;
            }

            Vector3 viewPos = Camera.main.WorldToViewportPoint(target.gameObject.transform.position);

            //範囲内か
            if (IsInsideScreen(viewPos) && IsTargetInRange(target.gameObject))
            {
                m_targetList.Add(new TargetInfo(target, viewPos));
                m_inRangeTargetList.Add(target);
            }
        }
    }

    private bool IsTargetInRange(GameObject target)
    {
        float distance = Vector3.Distance(Camera.main.transform.position, target.transform.position);

        return distance <= m_targetRange;
    }

    //画面内かどうか調べる関数
    private bool IsInsideScreen(Vector3 targetViewPos)
    {
        if (targetViewPos.x > 0 && targetViewPos.x <= 1 && targetViewPos.y > 0 && targetViewPos.y <= 1 && targetViewPos.z > 0)
        {
            return true;
        }

        return false;
    }

    public TargetableObject GetSelectedTarget()
    {
        return m_selectedTarget;
    }

    public List<TargetableObject> GetInRangeTargetList()
    {
        return m_inRangeTargetList;
    }

    public TargetableObject GetSelectedTarget(MAGIC_CAST_DIRECTION index)
    {
        return m_selectedTarget;
    }

    //疑似レティクルの位置から魔法弾のカーブ方向を返す
    public MAGIC_CAST_DIRECTION GetReticleDirection()
    {
        float x = m_selectedTarget != null ? m_selectedTargetInfo.m_screenPos.x : m_reticlePositionX;

        if (x < 0.33f)
        {
            return MAGIC_CAST_DIRECTION.LEFT;
        }

        if (x > 0.66f)
        {
            return MAGIC_CAST_DIRECTION.RIGHT;
        }

        return MAGIC_CAST_DIRECTION.CENTER;
    }

    private void OnGUI()
    {
        if (!m_drawDebugReticle)
        {
            return;
        }

        DrawDebugReticle();
    }

    public void SetTargetRange(float range)
    {
        m_targetRange = range;
    }

    public void Resetrange()
    {
        m_targetRange = m_defaultTargetRange;
    }

    private void DrawDebugReticle()
    {
        float screenX = m_reticlePositionX * Screen.width;
        float centerY = Screen.height * 0.5f;

        Color oldColor = GUI.color;

        //疑似レティクルのX軸ライン
        GUI.color = new Color(m_debugReticleColor.r, m_debugReticleColor.g, m_debugReticleColor.b, 0.5f);
        GUI.DrawTexture(new Rect(screenX - 1.5f, 0.0f, 3.0f, Screen.height), Texture2D.whiteTexture);

        //中央のレティクルマーカー（十字）
        GUI.color = m_debugReticleColor;
        GUI.DrawTexture(new Rect(screenX - 14.0f, centerY - 2.0f, 28.0f, 4.0f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(screenX - 2.0f, centerY - 14.0f, 4.0f, 28.0f), Texture2D.whiteTexture);

        //位置情報ラベル
        string targetName = m_selectedTarget != null ? m_selectedTarget.name : "None";
        string labelText = $"Reticle X: {m_reticlePositionX:F2}\nTarget: {targetName}";
        float labelX = Mathf.Clamp(screenX + 10.0f, 8.0f, Mathf.Max(8.0f, Screen.width - 180.0f));
        GUI.color = Color.white;
        GUI.Label(new Rect(labelX, 12.0f, 180.0f, 40.0f), labelText);

        GUI.color = oldColor;
    }
}
