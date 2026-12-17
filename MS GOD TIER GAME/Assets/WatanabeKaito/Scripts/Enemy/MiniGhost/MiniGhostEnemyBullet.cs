using UnityEngine;

public class MiniGhostEnemyBullet : MonoBehaviour
{
    private Vector3 m_moveDirection;

    // 計算された水平速度と垂直速度、および専用の重力
    private float m_horizontalSpeed;
    private float m_verticalVelocity;
    private float m_gravity;

    private bool m_isInitializedFlag = false;

    [Header("最小回転速度 (度/秒)")]
    [SerializeField] private float m_minRotationSpeed = 300f;

    [Header("最大回転速度 (度/秒)")]
    [SerializeField] private float m_maxRotationSpeed = 1000f;

    [Header("ヒット SE 設定")]
    [Tooltip("投げたものがプレイヤーへ当たった時に鳴らす SE ID")]
    [SerializeField] private string m_hitSeId = "GhostThrowHit_SE";

    [Header("飛翔 SE 設定")]
    [Tooltip("投げたものが飛んでいる間に鳴らす SE ID（キャッチボールでは鳴らない）")]
    [SerializeField] private string m_flySeId = "GhostThrowFly_SE";

    private AudioSource m_flyAudioSource;

    private Vector3 m_randomRotationAxis; // ランダムな回転軸
    private float m_randomRotationSpeed; // ランダムな回転速度

    private byte m_attackValue;

    // 引数に「発射角度（angle）」を追加
    public void SetTarget(Vector3 targetPosition, float bulletSpeed, float angle)
    {
        Vector3 currentPos = transform.position;
        Vector3 diff = targetPosition - currentPos;
        Vector3 diffXZ = new Vector3(diff.x, 0, diff.z);

        float distance = diffXZ.magnitude;
        m_moveDirection = diffXZ.normalized;

        // 角度（度数法）をラジアンに変換
        float rad = angle * Mathf.Deg2Rad;

        // スピードと角度から、最初の「水平方向の速さ」と「上方向の速さ」を計算
        m_horizontalSpeed = bulletSpeed * Mathf.Cos(rad);
        m_verticalVelocity = bulletSpeed * Mathf.Sin(rad);

        // 角度が90度（真上）など、水平に進まない設定にされた場合のエラー回避
        if (m_horizontalSpeed <= 0.001f)
        {
            m_horizontalSpeed = bulletSpeed;
            m_verticalVelocity = 0f;
            m_gravity = 0f;
            m_isInitializedFlag = true;
            // 回転を初期化
            InitializeRotation();
            PlayFlySe();
            return;
        }

        // ターゲットの真上に到達するまでの時間
        float timeToReach = distance / m_horizontalSpeed;

        // 指定したスピードと角度で、ターゲットの高さに到達するための専用の重力を計算
        float heightDiff = diff.y;
        m_gravity = 2f * (m_verticalVelocity * timeToReach - heightDiff) / (timeToReach * timeToReach);

        m_isInitializedFlag = true;
        Destroy(gameObject, 10.0f);

        // 回転を初期化
        InitializeRotation();
        PlayFlySe();
    }

    // 回転の初期化
    private void InitializeRotation()
    {
        m_randomRotationAxis = Random.onUnitSphere; // 単位球面上のランダムな点（軸）を生成
        m_randomRotationSpeed = Random.Range(m_minRotationSpeed, m_maxRotationSpeed); // ランダムな回転速度を決定
    }

    private void PlayFlySe()
    {
        if (string.IsNullOrEmpty(m_flySeId) || AudioManager.Instance == null)
        {
            return;
        }

        if (!AudioManager.Instance.TryGetSeSoundData(m_flySeId, out SoundData soundData) || soundData == null)
        {
            return;
        }

        AudioClip clip = soundData.GetClip();
        if (clip == null)
        {
            return;
        }

        if (m_flyAudioSource == null)
        {
            m_flyAudioSource = gameObject.AddComponent<AudioSource>();
            m_flyAudioSource.playOnAwake = false;
        }

        m_flyAudioSource.clip = clip;
        m_flyAudioSource.volume = soundData.m_volume;
        m_flyAudioSource.loop = soundData.m_loop;
        m_flyAudioSource.spatialBlend = soundData.m_spatialBlend;
        m_flyAudioSource.outputAudioMixerGroup = AudioManager.Instance.SeMixerGroup;

        float randomPitch = Random.Range(-soundData.m_pitchVariance, soundData.m_pitchVariance);
        m_flyAudioSource.pitch = Mathf.Clamp(soundData.m_pitch + randomPitch, 0.1f, 3f);

        if (soundData.m_delay > 0f)
        {
            m_flyAudioSource.PlayDelayed(soundData.m_delay);
        }
        else
        {
            m_flyAudioSource.Play();
        }
    }

    private void StopFlySe()
    {
        if (m_flyAudioSource != null)
        {
            m_flyAudioSource.Stop();
        }
    }

    private void OnDisable()
    {
        StopFlySe();
    }

    public void SetAttackValue(byte value)
    {
        m_attackValue = value;
    }

    void Update()
    {
        if (!m_isInitializedFlag) return;

        // 逆算した専用の重力を使って落下させる
        m_verticalVelocity -= m_gravity * Time.deltaTime;

        // 水平方向と垂直方向の移動量を合成
        Vector3 moveDelta = (m_moveDirection * m_horizontalSpeed) + (Vector3.up * m_verticalVelocity);

        transform.position += moveDelta * Time.deltaTime;

        // ランダムに回転させる
        transform.Rotate(m_randomRotationAxis, m_randomRotationSpeed * Time.deltaTime, Space.Self);
    }

    public void HitProcess(HitData data) 
    {
        if (data.GetHitObject.CompareTag("Player")) 
        {
            StopFlySe();

            if (!string.IsNullOrEmpty(m_hitSeId) && AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySE(m_hitSeId, transform.position);
            }

            PlayerController.Instance.TakeDamage(1);

            Destroy(gameObject);

        }
    }
}