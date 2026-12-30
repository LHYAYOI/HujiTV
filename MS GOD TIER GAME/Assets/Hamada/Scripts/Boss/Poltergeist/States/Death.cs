using System.Collections;
using UnityEngine;

//ポルターガイスト撃破時の演出（上を向く→一個ずつ自由落下）を制御するステート
[CreateAssetMenu(fileName = "Death", menuName = "Scriptable Objects/Poltergeist/Death")]
public class Death : StateBase
{
    [Header("撃破演出開始までの待機（秒）")]
    [SerializeField] float m_preLookUpDelay = 0.3f;

    [Header("額縁が上を向く演出設定")]
    [SerializeField] float m_lookUpDuration = 0.8f;
    [SerializeField] float m_lookUpAngleX = 55.0f;
    [SerializeField] float m_lookUpStaggerInterval = 0.08f;
    [SerializeField] float m_lookUpTiltAngleZ = 14.0f;
    [SerializeField] float m_lookUpYawAngleY = 12.0f;
    [SerializeField] float m_lookUpBobAmplitudeY = 0.15f;
    [SerializeField] float m_lookUpBobFrequency = 2.2f;

    [Header("上を向いてから落下開始までの一拍（秒）")]
    [SerializeField] float m_waitBeforeFall = 1.0f;

    [Header("額縁が一個ずつ下に落下する設定")]
    [SerializeField] float m_fallInterval = 0.25f;
    [SerializeField] float m_fallGravity = 28.0f;
    [SerializeField] float m_fallInitialVelocityY = 0.5f;
    [SerializeField] float m_fallSpinSpeed = 25.0f;
    [SerializeField] float m_fallDistance = 18.0f;
    [SerializeField] bool m_randomizeFallOrder = false;

    PoltergeistController m_controller;
    Coroutine m_deathRoutine;
    public bool IsFinished { get; private set; }

    public override void Awake()
    {
        m_deathRoutine = null;
        IsFinished = false;
    }

    public override void Start()
    {
        if (m_stateOwner != null)
        {
            m_controller = m_stateOwner.GetComponent<PoltergeistController>();
        }
    }

    //撃破ステート開始時：当たり判定を全て無効化し、撃破演出ルーチンを開始する
    public override void EnterState()
    {
        if (m_controller == null && m_stateOwner != null)
        {
            m_controller = m_stateOwner.GetComponent<PoltergeistController>();
        }

        if (m_controller == null)
        {
            return;
        }

        StopDeathRoutine();
        IsFinished = false;

        m_controller.SelectStateCollidersActivateFlag(false);
        m_controller.StunStateCollidersActivateFlag(false);

        if (RoutineRunner.instance != null)
        {
            m_deathRoutine = RoutineRunner.instance.RunRoutine(DeathRoutine());
        }
    }

    public override void UpdateState()
    {

    }

    //ステート終了時：実行中の撃破ルーチンが残っていれば安全に停止する
    public override void ExitState()
    {
        StopDeathRoutine();
    }

    //実行中の撃破演出コルーチンを停止して参照をクリアする
    private void StopDeathRoutine()
    {
        if (m_deathRoutine == null)
        {
            return;
        }

        if (RoutineRunner.instance != null)
        {
            RoutineRunner.instance.StopRoutine(m_deathRoutine);
        }

        m_deathRoutine = null;
    }

    //ポルターガイスト撃破演出のメインルーチン
    private IEnumerator DeathRoutine()
    {
        //1. 上を向く前の待機（脱力・暗転演出などを差し込む用）
        if (m_preLookUpDelay > 0.0f)
        {
            yield return new WaitForSeconds(m_preLookUpDelay);
        }

        //2. 各額縁がそれぞれ上方向を向く
        yield return m_controller.LookUpAllBodyPartsForDeathRoutine(m_lookUpDuration, m_lookUpAngleX, m_lookUpStaggerInterval, m_lookUpTiltAngleZ, m_lookUpYawAngleY, m_lookUpBobAmplitudeY, m_lookUpBobFrequency);

        //3. 一拍おく（霊魂が上へ抜けていく演出などを差し込む用）
        if (m_waitBeforeFall > 0.0f)
        {
            yield return new WaitForSeconds(m_waitBeforeFall);
        }

        //4. 各額縁が一個ずつ下へ落下する
        yield return m_controller.FallBodyPartsOneByOneRoutine(m_fallInterval, m_fallGravity, m_fallInitialVelocityY, m_fallSpinSpeed, m_fallDistance, m_randomizeFallOrder);

        IsFinished = true;
        m_deathRoutine = null;
    }
}
