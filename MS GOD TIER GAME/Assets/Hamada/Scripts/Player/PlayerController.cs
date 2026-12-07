using UnityEngine;

public class PlayerController : MonoBehaviour
{
    public static PlayerController Instance { get; private set; }

    [SerializeField] private MagicBulletManager m_bulletManager;
    [SerializeField] private MagicDatabase m_magicDatabase;
    [SerializeField] private TargetSelector m_targetSelector;
    [SerializeField] private ScreenEffectManager m_screenEffectManager;

    [SerializeField] private MagicData magicDataLeft;
    [SerializeField] private MagicData magicDataCenter;
    [SerializeField] private MagicData magicDataRight;

    private void OnEnable()
    {
        if (BookNetworkServer.Instance != null)
        {
            BookNetworkServer.Instance.CastMagicReceived += OnReceiveCastMagic;
        }
    }

    private void OnDisable()
    {
        if (BookNetworkServer.Instance != null)
        {
            BookNetworkServer.Instance.CastMagicReceived -= OnReceiveCastMagic;
        }
    }

    private void Awake()
    {
        Instance = this;
    }

    // Update is called once per frame
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.LeftArrow))
        {
            FireBullet(magicDataLeft, MAGIC_CAST_DIRECTION.LEFT);
        }

        if (Input.GetKeyDown(KeyCode.UpArrow))
        {
            FireBullet(magicDataCenter, MAGIC_CAST_DIRECTION.CENTER);
        }

        if (Input.GetKeyDown(KeyCode.RightArrow))
        {
            FireBullet(magicDataRight, MAGIC_CAST_DIRECTION.RIGHT);
        }
    }

    //ダメージ処理
    public void TakeDamage(byte dirtAmount) 
    {
        //汚れの付着
        BookNetworkServer server = BookNetworkServer.Instance;

        if (server != null) 
        {
            server.SendObstacle(PLAYER_SLOT.PLAYER1, dirtAmount);
            server.SendObstacle(PLAYER_SLOT.PLAYER2, dirtAmount);
        }

        //ダメージエフェクト
        m_screenEffectManager.DoDamageScreen();

        //シェイク
        CameraManager.Instance.ShakeCamera(.5f, 10);

        //音再生
    }

    //弾の発射イベント
    private void OnReceiveCastMagic(PLAYER_SLOT slot, byte id, MAGIC_CAST_DIRECTION direction)
    {
        MagicData data = m_magicDatabase.Find(id);
        FireBullet(data, direction);
    }

    //弾の発射
    public void FireBullet(MagicData magicData, MAGIC_CAST_DIRECTION direction)
    {
        TargetableObject target = m_targetSelector.GetSelectedTarget();

        if (target == null) 
        {
            return;
        }

        if (direction == MAGIC_CAST_DIRECTION.NONE)
        {
            direction = m_targetSelector.GetReticleDirection();
        }

        AudioManager.Instance.PlaySE("MagicShoot");

        m_bulletManager.FireBullet(magicData, direction, target);
    }
}
