using UnityEngine;

[CreateAssetMenu(fileName = "MagicData", menuName = "Book/Magic Data")]
public class MagicData : ScriptableObject
{
    [SerializeField]
    private byte m_magicId;
    [SerializeField]
    private string m_displayName;
    [SerializeField]
    private MAGIC_TYPE m_magicType;
    [SerializeField] 
    private bool m_isAttackMagic; // 攻撃魔法かどうかを示すフラグ
    [SerializeField]
    private MAGIC_AIM_TYPE m_aimType = MAGIC_AIM_TYPE.THREE_DIRECTIONS;
    [Tooltip("Projectile flies from the book; Instant activates the rune in place.")]
    [SerializeField]
    private MAGIC_CAST_TYPE m_castType = MAGIC_CAST_TYPE.PROJECTILE;
    [Tooltip("INSTANTで生成・実行する魔法のPrefab。InstantMagicBaseを継承したコンポーネントを設定します。")]
    [SerializeField]
    private InstantMagicBase m_instantMagicPrefab;
    [Tooltip("着弾時に表示する固定ルーン画像。未設定の場合はルーン画像の演出を省略します。")]
    [SerializeField]
    private Sprite m_impactRuneTexture;
    [Tooltip("着弾ルーン画像に掛ける色。白にすると画像本来の色で表示します。")]
    [SerializeField]
    private Color m_impactRuneColor = Color.white;

    public byte MagicId => m_magicId;

    public string DisplayName => m_displayName;

    public MAGIC_TYPE MagicType => m_magicType;

    public bool IsAttackMagic => m_isAttackMagic;

    public MAGIC_AIM_TYPE AimType => m_aimType;

    public MAGIC_CAST_TYPE CastType => m_castType;

    public InstantMagicBase InstantMagicPrefab => m_instantMagicPrefab;

    public Sprite ImpactRuneTexture => m_impactRuneTexture;

    public Color ImpactRuneColor => m_impactRuneColor;
}
