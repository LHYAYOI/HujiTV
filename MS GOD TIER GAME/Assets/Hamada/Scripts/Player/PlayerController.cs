using UnityEngine;

public class PlayerController : MonoBehaviour
{
    public static PlayerController Instance { get; private set; }
    public event System.Action DamageTaken;

    [SerializeField] private MagicBulletManager m_bulletManager;
    [SerializeField] private InstantMagicManager m_instantMagicManager;
    [SerializeField] private MagicDatabase m_magicDatabase;
    [SerializeField] private TargetSelector m_targetSelector;
    [SerializeField] private ScreenEffectManager m_screenEffectManager;

    [SerializeField] private MagicData magicDataLeft;
    [SerializeField] private MagicData magicDataCenter;
    [SerializeField] private MagicData magicDataRight;

    [Header("2Pデバッグ発射キー")]
    [SerializeField] private bool m_usePlayer2DebugKey = true;
    [SerializeField] private KeyCode m_player2FireLeftKey = KeyCode.Alpha1;
    [SerializeField] private KeyCode m_player2FireCenterKey = KeyCode.Alpha2;
    [SerializeField] private KeyCode m_player2FireRightKey = KeyCode.Alpha3;

    private bool m_isSubscribedServer = false;

    private void Awake()
    {
        Instance = this;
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

    private void SubscribeServerEvents()
    {
        if (m_isSubscribedServer || BookNetworkServer.Instance == null)
        {
            return;
        }

        BookNetworkServer.Instance.CastMagicReceived += OnReceiveCastMagic;
        m_isSubscribedServer = true;
    }

    private void UnsubscribeServerEvents()
    {
        if (!m_isSubscribedServer)
        {
            return;
        }

        if (BookNetworkServer.Instance != null)
        {
            BookNetworkServer.Instance.CastMagicReceived -= OnReceiveCastMagic;
        }

        m_isSubscribedServer = false;
    }

    // Update is called once per frame
    void Update()
    {
        if (!m_isSubscribedServer)
        {
            SubscribeServerEvents();
        }

        if (Input.GetKeyDown(KeyCode.LeftArrow))
        {
            FireBullet(PLAYER_SLOT.PLAYER1, magicDataLeft, MAGIC_CAST_DIRECTION.LEFT);
        }

        if (Input.GetKeyDown(KeyCode.UpArrow))
        {
            FireBullet(PLAYER_SLOT.PLAYER1, magicDataCenter, MAGIC_CAST_DIRECTION.CENTER);
        }

        if (Input.GetKeyDown(KeyCode.RightArrow))
        {
            FireBullet(PLAYER_SLOT.PLAYER1, magicDataRight, MAGIC_CAST_DIRECTION.RIGHT);
        }

        if (m_usePlayer2DebugKey && IsPlayer2Active())
        {
            if (Input.GetKeyDown(m_player2FireLeftKey))
            {
                FireBullet(PLAYER_SLOT.PLAYER2, magicDataLeft, MAGIC_CAST_DIRECTION.LEFT);
            }

            if (Input.GetKeyDown(m_player2FireCenterKey))
            {
                FireBullet(PLAYER_SLOT.PLAYER2, magicDataCenter, MAGIC_CAST_DIRECTION.CENTER);
            }

            if (Input.GetKeyDown(m_player2FireRightKey))
            {
                FireBullet(PLAYER_SLOT.PLAYER2, magicDataRight, MAGIC_CAST_DIRECTION.RIGHT);
            }
        }
    }

    private bool IsPlayer2Active()
    {
        if (m_targetSelector != null)
        {
            return m_targetSelector.IsPlayerActive(PLAYER_SLOT.PLAYER2);
        }

        return BookNetworkServer.Instance != null && BookNetworkServer.Instance.IsPlayerConnected(PLAYER_SLOT.PLAYER2);
    }

    //ダメージ処理
    public void TakeDamage(byte dirtAmount) 
    {
        //汚れの付着
        BookNetworkServer server = BookNetworkServer.Instance;

        if (server != null) 
        {
            if (server.IsPlayerConnected(PLAYER_SLOT.PLAYER1))
            {
                server.SendObstacle(PLAYER_SLOT.PLAYER1, dirtAmount);
            }

            if (server.IsPlayerConnected(PLAYER_SLOT.PLAYER2))
            {
                server.SendObstacle(PLAYER_SLOT.PLAYER2, dirtAmount);
            }
        }

        //ダメージエフェクト
        DamageTaken?.Invoke();
        m_screenEffectManager.DoDamageScreen();

        //シェイク
        CameraManager.Instance.ShakeCamera(.5f, 10);

        //音再生
    }

    //弾の発射イベント
    private void OnReceiveCastMagic(PLAYER_SLOT slot, byte id, MAGIC_CAST_DIRECTION direction)
    {
        if (m_magicDatabase == null)
        {
            return;
        }

        MagicData data = m_magicDatabase.Find(id);
        FireBullet(slot, data, direction);
    }

    //弾の発射（後方互換：PLAYER1として発射）
    public void FireBullet(MagicData magicData, MAGIC_CAST_DIRECTION direction)
    {
        FireBullet(PLAYER_SLOT.PLAYER1, magicData, direction);
    }

    //プレイヤー指定での弾の発射
    public void FireBullet(PLAYER_SLOT slot, MagicData magicData, MAGIC_CAST_DIRECTION direction)
    {
        if (magicData == null || m_bulletManager == null)
        {
            return;
        }

        PLAYER_SLOT shooterSlot = slot == PLAYER_SLOT.PLAYER2 ? PLAYER_SLOT.PLAYER2 : PLAYER_SLOT.PLAYER1;

        if (shooterSlot == PLAYER_SLOT.PLAYER2 && !IsPlayer2Active())
        {
            return;
        }

        // その場で発動する魔法はターゲット未選択でも発動する
        if (magicData.CastType == MAGIC_CAST_TYPE.INSTANT)
        {
            m_instantMagicManager.Execute(shooterSlot, magicData);
            return;
        }

        TargetableObject target = m_targetSelector.GetSelectedTarget(shooterSlot);

        if (target == null) 
        {
            return;
        }

        if (direction == MAGIC_CAST_DIRECTION.NONE)
        {
            direction = m_targetSelector.GetReticleDirection(shooterSlot);
        }

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySE("MagicShoot");
        }

        m_bulletManager.FireBullet(shooterSlot, magicData, direction, target);
    }
}
