using UnityEngine;

[CreateAssetMenu(fileName = "Spider_Sleep", menuName = "Scriptable Objects/Spider/Spider_Sleep")]
public class Spider_Sleep : StateBase
{
    [Header("睡眠中の回転設定")]
    [SerializeField] float m_rotateSpeed = 20f;
    [SerializeField, Min(0f)] float m_returnRotateSpeed = 360f;

    SpiderController m_controller;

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

        m_controller.GetAnimator().SetTrigger("Sleep");
        m_controller.StartSleepRotation(m_rotateSpeed, m_returnRotateSpeed);
        m_controller.SetSleepEffectActive(true);
    }

    public override void UpdateState()
    {
        
    }

    public override void ExitState()
    {
        if (m_controller != null)
        {
            m_controller.StopSleepRotation();
            m_controller.SetSleepEffectActive(false);
        }
    }
}
