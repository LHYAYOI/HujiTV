using UnityEngine;

[CreateAssetMenu(fileName = "Spider_Damageable", menuName = "Scriptable Objects/Spider/Spider_Damageable")]
public class Spider_Damageable : StateBase
{
    [SerializeField] float m_damageableDuration = 10;
    SpiderController m_controller;

    float m_damageableTime;

    public float DamageableDuration => m_damageableDuration;

    public override void Awake()
    {
    }

    public override void Start()
    {
        m_controller = m_stateOwner.GetComponent<SpiderController>();
    }

    public override void EnterState()
    {
        if (m_controller == null)
        {
            m_controller = m_stateOwner.GetComponent<SpiderController>();
        }

        m_damageableTime = 0;
        m_controller.GetAnimator().SetTrigger("Stun");
        m_controller.SetCollidersTargetableFlag(true);
        m_controller.SetStunEffectActive(true);
    }

    public override void UpdateState()
    {
        if (m_controller == null)
        {
            return;
        }

        // 外部ステルス戦闘コントローラー側がピヨり制限時間（30秒）を管理している場合はそちらに任せる
        if (m_controller.UseExternalStealthControl)
        {
            return;
        }

        m_damageableTime += Time.deltaTime;

        if (m_damageableTime >= m_damageableDuration)
        {
            m_controller.SetCollidersTargetableFlag(false);
            m_controller.TriggerWakeUpAndAttack();
        }
    }

    public override void ExitState()
    {
        if (m_controller != null)
        {
            m_controller.SetCollidersTargetableFlag(false);
            m_controller.SetStunEffectActive(false);
        }
    }
}
