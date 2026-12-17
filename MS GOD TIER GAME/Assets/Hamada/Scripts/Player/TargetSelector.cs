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

    // 各プレイヤーの選択状態を保持する構造体
    private struct PlayerSelectionState
    {
        public TargetableObject m_selectedTarget;
        public TargetInfo m_selectedTargetInfo;
        public bool m_hasAimingPlayer;
    }

    [Header("参照")]
    [SerializeField] private float m_targetRange = 10.0f;

    [Header("疑似レティクル設定")]
    [SerializeField, Range(0.0f, 1.0f)] private float m_reticlePositionX = 0.5f;
    [SerializeField, Range(0.0f, 1.0f)] private float m_player2ReticlePositionX = 0.5f;
    [SerializeField, Range(0.0f, 0.2f)] private float m_switchHysteresis = 0.03f;
    [SerializeField] private float m_sameXThreshold = 0.03f;

    [Header("デバッグ設定")]
    [SerializeField] private bool m_drawDebugReticle = true;
    [SerializeField] private Color m_debugReticleColor = Color.red;
    [SerializeField] private Color m_player2DebugReticleColor = Color.cyan;
    [SerializeField] private bool m_useMouseDebug = false;
    [SerializeField] private bool m_useKeyDebug = true;
    [SerializeField] private float m_debugKeyMoveSpeed = 0.8f;
    [SerializeField] private bool m_forceEnablePlayer2ForDebug = false;
    [SerializeField] private KeyCode m_player2DebugLeftKey = KeyCode.Comma;
    [SerializeField] private KeyCode m_player2DebugRightKey = KeyCode.Period;

    List<TargetableObject> m_allTargetList = new List<TargetableObject>();
    List<TargetInfo> m_targetList = new List<TargetInfo>();
    List<TargetableObject> m_inRangeTargetList = new List<TargetableObject>();

    PlayerSelectionState m_player1State;
    PlayerSelectionState m_player2State;

    float m_defaultTargetRange;
    bool m_isSubscribedServer = false;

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

    //タブレットから0〜1のX座標を受け取って各プレイヤーの疑似レティクルを動かす
    private void OnReceiveCastAim(PLAYER_SLOT slot, float aimX)
    {
        if (slot != PLAYER_SLOT.PLAYER1 && slot != PLAYER_SLOT.PLAYER2)
        {
            return;
        }

        if (slot == PLAYER_SLOT.PLAYER2 && !IsPlayerActive(PLAYER_SLOT.PLAYER2))
        {
            return;
        }

        if (slot == PLAYER_SLOT.PLAYER2)
        {
            m_player2State.m_hasAimingPlayer = true;
        }
        else
        {
            m_player1State.m_hasAimingPlayer = true;
        }

        SetReticlePositionX(slot, aimX);
    }

    //デバッグ用にマウスやキーで疑似レティクルを動かす
    private void UpdateDebugReticleInput()
    {
        if (m_useMouseDebug && Screen.width > 0)
        {
            m_reticlePositionX = Mathf.Clamp01(Input.mousePosition.x / Screen.width);
        }

        if (m_useKeyDebug)
        {
            if (!m_useMouseDebug)
            {
                float moveInput1P = 0.0f;

                if (Input.GetKey(KeyCode.A))
                {
                    moveInput1P -= 1.0f;
                }

                if (Input.GetKey(KeyCode.D))
                {
                    moveInput1P += 1.0f;
                }

                if (moveInput1P != 0.0f)
                {
                    m_reticlePositionX = Mathf.Clamp01(m_reticlePositionX + moveInput1P * m_debugKeyMoveSpeed * Time.deltaTime);
                }
            }

            if (IsPlayerActive(PLAYER_SLOT.PLAYER2))
            {
                float moveInput2P = 0.0f;

                if (Input.GetKey(m_player2DebugLeftKey))
                {
                    moveInput2P -= 1.0f;
                }

                if (Input.GetKey(m_player2DebugRightKey))
                {
                    moveInput2P += 1.0f;
                }

                if (moveInput2P != 0.0f)
                {
                    m_player2ReticlePositionX = Mathf.Clamp01(m_player2ReticlePositionX + moveInput2P * m_debugKeyMoveSpeed * Time.deltaTime);
                }
            }
        }
    }

    private static PLAYER_SLOT NormalizeSlot(PLAYER_SLOT slot)
    {
        return slot == PLAYER_SLOT.PLAYER2 ? PLAYER_SLOT.PLAYER2 : PLAYER_SLOT.PLAYER1;
    }

    //2Pはサーバー接続中（またはデバッグ強制有効時）のみ稼働させる
    public bool IsPlayerActive(PLAYER_SLOT slot)
    {
        if (slot == PLAYER_SLOT.NONE)
        {
            return false;
        }

        if (NormalizeSlot(slot) == PLAYER_SLOT.PLAYER2)
        {
            if (m_forceEnablePlayer2ForDebug)
            {
                return true;
            }

            return Application.isPlaying
                && BookNetworkServer.Instance != null
                && BookNetworkServer.Instance.IsPlayerConnected(PLAYER_SLOT.PLAYER2);
        }

        return true;
    }

    //タブレットからターゲットを照準中（CAST_AIM受信〜発射/キャンセルまで）かどうか
    public bool IsPlayerAiming(PLAYER_SLOT slot)
    {
        if (slot == PLAYER_SLOT.NONE || !IsPlayerActive(slot))
        {
            return false;
        }

        PLAYER_SLOT normalizedSlot = NormalizeSlot(slot);
        return Application.isPlaying
            && BookNetworkServer.Instance != null
            && BookNetworkServer.Instance.IsPlayerAiming(normalizedSlot);
    }

    public void SetReticlePositionX(float positionX)
    {
        SetReticlePositionX(PLAYER_SLOT.PLAYER1, positionX);
    }

    public void SetReticlePositionX(PLAYER_SLOT slot, float positionX)
    {
        PLAYER_SLOT normalizedSlot = NormalizeSlot(slot);

        if (normalizedSlot == PLAYER_SLOT.PLAYER2)
        {
            if (!IsPlayerActive(PLAYER_SLOT.PLAYER2))
            {
                return;
            }

            m_player2ReticlePositionX = Mathf.Clamp01(positionX);
        }
        else
        {
            m_reticlePositionX = Mathf.Clamp01(positionX);
        }

        SortTargets();
    }

    public float GetReticlePositionX()
    {
        return GetReticlePositionX(PLAYER_SLOT.PLAYER1);
    }

    public float GetReticlePositionX(PLAYER_SLOT slot)
    {
        return NormalizeSlot(slot) == PLAYER_SLOT.PLAYER2 ? m_player2ReticlePositionX : m_reticlePositionX;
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

        //各プレイヤーの疑似レティクルに近いターゲットをロックオン
        SelectNearestTarget(PLAYER_SLOT.PLAYER1, m_reticlePositionX, ref m_player1State);

        if (IsPlayerActive(PLAYER_SLOT.PLAYER2))
        {
            SelectNearestTarget(PLAYER_SLOT.PLAYER2, m_player2ReticlePositionX, ref m_player2State);
        }
        else
        {
            m_player2State.m_selectedTarget = null;
            m_player2State.m_selectedTargetInfo = default;
            m_player2State.m_hasAimingPlayer = false;
        }
    }

    private void SelectNearestTarget(PLAYER_SLOT slot, float reticlePositionX, ref PlayerSelectionState state)
    {
        TargetableObject previousTarget = state.m_selectedTarget;
        state.m_selectedTarget = null;
        state.m_selectedTargetInfo = default;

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
                previousDistanceX = Mathf.Abs(info.m_screenPos.x - reticlePositionX);
                previousTargetInfo = info;
                break;
            }
        }

        //疑似レティクルのX座標に最も近いターゲットを探す
        TargetInfo bestTarget = m_targetList[0];
        float bestDistanceX = Mathf.Abs(bestTarget.m_screenPos.x - reticlePositionX);

        for (int i = 1; i < m_targetList.Count; i++)
        {
            TargetInfo candidate = m_targetList[i];
            float candidateDistanceX = Mathf.Abs(candidate.m_screenPos.x - reticlePositionX);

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

        state.m_selectedTarget = bestTarget.m_target;
        state.m_selectedTargetInfo = bestTarget;

        //ロックオン対象が切り替わったら該当プレイヤーのタブレットに通知
        if (Application.isPlaying && state.m_selectedTarget != null && state.m_selectedTarget != previousTarget && state.m_hasAimingPlayer && BookNetworkServer.Instance != null)
        {
            BookNetworkServer.Instance.NotifyTargetSelected(slot);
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
        return GetSelectedTarget(PLAYER_SLOT.PLAYER1);
    }

    public TargetableObject GetSelectedTarget(PLAYER_SLOT slot)
    {
        if (NormalizeSlot(slot) == PLAYER_SLOT.PLAYER2)
        {
            return IsPlayerActive(PLAYER_SLOT.PLAYER2) ? m_player2State.m_selectedTarget : null;
        }

        return m_player1State.m_selectedTarget;
    }

    public List<TargetableObject> GetInRangeTargetList()
    {
        return m_inRangeTargetList;
    }

    public TargetableObject GetSelectedTarget(MAGIC_CAST_DIRECTION index)
    {
        return GetSelectedTarget(PLAYER_SLOT.PLAYER1);
    }

    //疑似レティクルの位置から魔法弾のカーブ方向を返す
    public MAGIC_CAST_DIRECTION GetReticleDirection()
    {
        return GetReticleDirection(PLAYER_SLOT.PLAYER1);
    }

    public MAGIC_CAST_DIRECTION GetReticleDirection(PLAYER_SLOT slot)
    {
        PLAYER_SLOT normalizedSlot = NormalizeSlot(slot);
        PlayerSelectionState state = normalizedSlot == PLAYER_SLOT.PLAYER2 ? m_player2State : m_player1State;
        float reticlePositionX = normalizedSlot == PLAYER_SLOT.PLAYER2 ? m_player2ReticlePositionX : m_reticlePositionX;

        float x = state.m_selectedTarget != null ? state.m_selectedTargetInfo.m_screenPos.x : reticlePositionX;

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

        DrawDebugReticle(PLAYER_SLOT.PLAYER1, m_reticlePositionX, m_player1State.m_selectedTarget, m_debugReticleColor, 12.0f);

        if (IsPlayerActive(PLAYER_SLOT.PLAYER2))
        {
            DrawDebugReticle(PLAYER_SLOT.PLAYER2, m_player2ReticlePositionX, m_player2State.m_selectedTarget, m_player2DebugReticleColor, 58.0f);
        }
    }

    public void SetTargetRange(float range)
    {
        m_targetRange = range;
    }

    public void Resetrange()
    {
        m_targetRange = m_defaultTargetRange;
    }

    private void DrawDebugReticle(PLAYER_SLOT slot, float reticlePositionX, TargetableObject selectedTarget, Color reticleColor, float labelY)
    {
        float screenX = reticlePositionX * Screen.width;
        float centerY = Screen.height * 0.5f;

        Color oldColor = GUI.color;

        //疑似レティクルのX軸ライン
        GUI.color = new Color(reticleColor.r, reticleColor.g, reticleColor.b, 0.5f);
        GUI.DrawTexture(new Rect(screenX - 1.5f, 0.0f, 3.0f, Screen.height), Texture2D.whiteTexture);

        //中央のレティクルマーカー（十字）
        GUI.color = reticleColor;
        GUI.DrawTexture(new Rect(screenX - 14.0f, centerY - 2.0f, 28.0f, 4.0f), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(screenX - 2.0f, centerY - 14.0f, 4.0f, 28.0f), Texture2D.whiteTexture);

        //位置情報ラベル
        string playerLabel = slot == PLAYER_SLOT.PLAYER2 ? "2P" : "1P";
        string targetName = selectedTarget != null ? selectedTarget.name : "None";
        string labelText = $"{playerLabel} Reticle X: {reticlePositionX:F2}\nTarget: {targetName}";
        float labelX = Mathf.Clamp(screenX + 10.0f, 8.0f, Mathf.Max(8.0f, Screen.width - 180.0f));
        GUI.color = Color.white;
        GUI.Label(new Rect(labelX, labelY, 180.0f, 40.0f), labelText);

        GUI.color = oldColor;
    }
}
