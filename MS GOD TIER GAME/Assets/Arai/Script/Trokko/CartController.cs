using System.Collections;
using Unity.Collections;
using Unity.Mathematics;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Splines;
using UnityEngine.UIElements;


public class CartController : MonoBehaviour
{
    private enum CartState
    {
        Idle,
        Stop,
        Move,
        Switch
    }
    private CartState m_state;


    
    [SerializeField] private bool m_movingFlag;
    [SerializeField] private float m_speed;
    private float m_baseSpeed;
    [SerializeField] private float m_switchSpeed;
    [SerializeField] private float m_rotationSpeed;
    [SerializeField] private float m_distance; // 全体の進んだ距離
    


    [SerializeField]private SplineContainer m_spline;
    
    private float m_splineAnchor = 0.0f; // 進んだ距離 - アンカーポイント
    
    private bool m_loopFlag = false;
    private bool m_suppressBattleCameraYawFollow = false;






    // ------------------------------------------------------------------------
    // Unity Event
    // ------------------------------------------------------------------------
    private void OnValidate()
    {
        // レールにマイナスがないので distance は 0 ~ ∞
        // マイナス値になったら0に戻す
        if(m_distance < 0.0f)
        {
            m_distance = 0.0f;
        }


        if(m_spline != null)
        {
            // Transform位置更新
            float value = SplineOffset / m_spline.CalculateLength();

            float3 position, tangent, up;
            m_spline.Evaluate(0, value, out position, out tangent, out up);

            transform.rotation = Quaternion.LookRotation(tangent, up);
            transform.position = position;
        }
    }

    private void Awake()
    {
        m_state = CartState.Move;

        m_baseSpeed = m_speed;
    }

    private void Update()
    {
        switch (m_state)
        {
            case CartState.Move:
                MoveUpdate();
                break;

            case CartState.Switch:
                SwitchMoveUpdate();
                break;
        }

    }

    private void MoveUpdate()
    {
        if(m_spline == null)
        {
            return;
        }

        // max なら とまるかループ
        float length = m_spline.CalculateLength();
        float splineOffset = SplineOffset;

        if(splineOffset > length)
        {
            if(m_loopFlag)
            {
                m_splineAnchor += length;
            }
            else
            {
                m_state = CartState.Stop;
            }


            return;
        }
        if(splineOffset < 0.0f)
        {
            if(m_loopFlag)
            {
                m_splineAnchor -= length;
            }
            else
            {
                m_state = CartState.Stop;
            }

            return; 
        }


        // 進む
        m_distance += m_speed * Time.deltaTime;

        // Transform位置更新
        float value = splineOffset / length;

        float3 position, tangent, up;
        m_spline.Evaluate(0, value, out position, out tangent, out up);

        // スプラインに沿った回転（坂やバンクの傾きはここから取る）
        Quaternion splineRot = Quaternion.LookRotation(tangent, up);

        // Y軸回転（左右の向き）は BattleCamera が実際に LookTarget を注視しているときだけカメラに合わせる
        // （LookAt が無い移動中はスプラインの進行方向をそのまま向くことで、カーブでの自己ロックを防ぐ）
        Vector3 euler = splineRot.eulerAngles;
        
        bool followBattleCameraYaw =
            !m_suppressBattleCameraYawFollow &&
            CameraManager.Instance != null &&
            CameraManager.Instance.GetCurrentCamera().GetCameraName() == "BattleCamera" &&
            CameraManager.Instance.IsBattleCameraLookingAtTarget() &&
            Camera.main != null;

        if (followBattleCameraYaw)
        {
            euler.y = Camera.main.transform.eulerAngles.y;
        }
        Quaternion targetRot = Quaternion.Euler(euler);

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            targetRot,
            Time.deltaTime * m_rotationSpeed);

        transform.position = position;
    }

    private void SwitchMoveUpdate()
    {
        if(m_spline == null)
        {
            return;
        }


        Vector3 start = transform.position;

        float length = m_spline.CalculateLength();
        float splineOffset = SplineOffset;
        float value = splineOffset / length;
        Vector3 end = m_spline.EvaluatePosition(value);

        Vector3 direction = end - start;
        float speed = m_switchSpeed * Time.deltaTime;
        if(direction.sqrMagnitude > speed * speed)
        {
            direction = direction.normalized * speed;
        }
        else
        {
            m_state = CartState.Move;
        }

        transform.position += direction;
    }



    // ------------------------------------------------------------------------
    // Public Event
    // ------------------------------------------------------------------------
    public void SetSpline(SplineContainer spline , float offsetDistance,bool loopFlag,bool teleport = false)
    {
        // spline1 -------- distance 
        //                |
        // spline2 offset ---・anchor

        // m_distance - m_splineAnchor 
        // -> new spline offset = 0

        // m_distance - (m_splineAnchor - offset)
        // -> new spline offset = offset
        
        m_spline = spline;
        m_splineAnchor = m_distance - offsetDistance;
        m_loopFlag = loopFlag;

        if(teleport)
        {
            // Transform位置更新
            float value = SplineOffset / m_spline.CalculateLength();

            float3 position, tangent, up;
            m_spline.Evaluate(0, value, out position, out tangent, out up);

            transform.rotation = Quaternion.LookRotation(tangent, up);
            transform.position = position;
        }


        m_state = CartState.Switch;
    }
    
    public SplineContainer CurrentSpline => m_spline;
    public float SplineOffset => m_distance - m_splineAnchor;

    public bool IsMoving => m_state == CartState.Move;
    public float BaseSpeed => m_baseSpeed;
    public float Speed => m_speed;

    /// <summary>
    /// 指定秒数後のトロッコの予測位置を返す（停止中やスプライン未設定時は現在位置）
    /// </summary>
    public Vector3 PredictPositionAfter(float seconds)
    {
        if (m_spline == null || m_state != CartState.Move || seconds <= 0.0f || Mathf.Approximately(m_speed, 0.0f))
        {
            return transform.position;
        }

        float length = m_spline.CalculateLength();
        if (length <= 0.0001f)
        {
            return transform.position;
        }

        float predictedOffset = SplineOffset + m_speed * seconds;
        if (m_loopFlag)
        {
            predictedOffset = Mathf.Repeat(predictedOffset, length);
        }
        else
        {
            predictedOffset = Mathf.Clamp(predictedOffset, 0.0f, length);
        }

        float value = predictedOffset / length;
        float3 position, tangent, up;
        m_spline.Evaluate(0, value, out position, out tangent, out up);

        return position;
    }
    public void SetSpeed(float speed)
    {
        m_speed = speed;
    }

    public void SetSuppressBattleCameraYawFollow(bool suppress)
    {
        m_suppressBattleCameraYawFollow = suppress;
    }

    public void ResetSpeed()
    {
        m_speed = m_baseSpeed;
    }

    public void AccelerateCart(float duration)
    {
        StartCoroutine(AccelerateRoutine(m_baseSpeed, duration));
    }

    private IEnumerator AccelerateRoutine(float targetSpeed, float duration)
    {
        float startSpeed = m_speed;
        float elapsedTime = 0.0f;

        // durationが0以下の場合は即座に速度を反映
        if (duration <= 0.0f)
        {
            m_speed = targetSpeed;
            yield break;
        }

        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            float t = Mathf.Clamp01(elapsedTime / duration);

            // 現在の速度から目標速度へ線形補間
            m_speed = Mathf.Lerp(startSpeed, targetSpeed, t);

            Debug.Log("加速");
            Debug.Log(m_speed);

            yield return null;
        }

        // 誤差を防ぐため最後に目標速度をきっちり代入
        m_speed = targetSpeed;
    }

}
