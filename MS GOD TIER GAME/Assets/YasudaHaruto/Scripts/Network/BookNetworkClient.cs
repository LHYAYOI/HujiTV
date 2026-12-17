//-----------------------------------------------
// BookNetworkClient.cs
// ������F2026/09/11
// ����ҁF���c���l
// �T�v�F�{�̃y�[�W�߂����Unity Transport���g�p���ăT�[�o�[�ɑ��M����N���C�A���g
//-----------------------------------------------
using System;
using Unity.Collections;
using Unity.Networking.Transport;
using Unity.Networking.Transport.Utilities;
using UnityEngine;

public class BookNetworkClient : MonoBehaviour
{
    private static BookNetworkClient s_instance;


    public static BookNetworkClient Instance => s_instance;

    [SerializeField] private float m_connectionTimeoutSeconds = 5.0f;

    private const ushort Port = ServerDiscoveryProtocol.GamePort;

    private NetworkDriver m_driver;
    private NetworkConnection m_connection;
    private NetworkPipeline m_reliablePipeline;

    private PLAYER_SLOT m_playerSlot = PLAYER_SLOT.NONE;

    private float m_connectionDeadline;
    private NetworkEndpoint m_endpoint;
    private bool m_shouldReconnect;
    private float m_nextReconnectTime;
    private float m_reconnectDelay = 1f;

    private bool m_transportConnected;

    public PLAYER_SLOT PlayerSlot => m_playerSlot;
    private float m_aimPosition = 0.5f;
    private float m_nextAimSend;
    private bool m_aimPending;

    // Keep the release position even if a preview packet could not be queued.
    public bool SendCastAim(float position)
    {
        if (float.IsNaN(position) || float.IsInfinity(position)) return false;
        m_aimPosition = Mathf.Clamp01(position);
        m_aimPending = CanSend();
        return m_aimPending;
    }

    // Coalesce touch samples to keep reliable queue space for the release packet.
    private void FlushAim()
    {
        if (!m_aimPending || Time.unscaledTime < m_nextAimSend || !CanSend() ||
            m_driver.BeginSend(m_reliablePipeline, m_connection, out var writer) != 0) return;
        writer.WriteByte((byte)BOOK_MESSAGE_TYPE.CAST_AIM);
        writer.WriteFloat(m_aimPosition);
        if (m_driver.EndSend(writer) >= 0)
        {
            m_aimPending = false;
            m_nextAimSend = Time.unscaledTime + 1f / 30f;
        }
    }

    public bool HasGameStarted
    {
        get; private set;
    }

    public string LastConnectionError
    {
        get; private set;
    }
    private readonly System.Collections.Generic.List<byte> m_guideOrder = new();
    public System.Collections.Generic.IReadOnlyList<byte> GuideOrder => m_guideOrder;
    public byte RevealedGuideMask { get; private set; }
    public event Action GameStarted;
    public event Action GameSessionChanged;
    private ulong? m_gameSessionId;


    public bool IsReconnecting => m_shouldReconnect && ConnectionState != BOOK_CONNECTION_STATE.CONNECTED;


    public BOOK_CONNECTION_STATE ConnectionState { get; private set; } = BOOK_CONNECTION_STATE.DISCONNECTED;

    public event Action<BOOK_CONNECTION_STATE> OnConnectionStateChanged;
    public event System.Action<uint, byte> ObstacleReceived;
    public event System.Action<float> TemporaryInkReceived;
    public event System.Action<float, Color32> TintedInkReceived;



    private void Awake()
    {
        if (s_instance != null && s_instance != this)
        {
            Destroy(gameObject);
            return;
        }

        s_instance = this;

        DontDestroyOnLoad(gameObject);
    }


    private void Start()
    {
        InitializeDriver();
    }


    private void InitializeDriver()
    {
        if (m_driver.IsCreated)
            return;
        m_driver = NetworkDriver.Create();
        m_reliablePipeline = m_driver.CreatePipeline(typeof(ReliableSequencedPipelineStage));
    }


    private void Update()
    {
        if (!m_driver.IsCreated)
            return;
        FlushAim();
        m_driver.ScheduleUpdate().Complete();

        // Finish processing the old connection before a retry replaces its handle.
        while (m_connection.IsCreated)
        {
            NetworkEvent.Type eventType = m_connection.PopEvent(m_driver, out DataStreamReader reader);
            if (eventType == NetworkEvent.Type.Empty)
                break;
            switch (eventType)
            {
                case NetworkEvent.Type.Connect:
                    OnConnected();
                    break;
                case NetworkEvent.Type.Data:
                    ReceiveData(reader);
                    break;
                case NetworkEvent.Type.Disconnect:
                    OnDisconnected();
                    break;
            }
        }

        if (ConnectionState == BOOK_CONNECTION_STATE.CONNECTING && Time.unscaledTime >= m_connectionDeadline)
        {
            Debug.LogWarning("Book server connection timed out; retry scheduled.");
            CloseConnection();
            OnDisconnected();
        }
        else if (ConnectionState == BOOK_CONNECTION_STATE.DISCONNECTED && m_shouldReconnect &&
                 Time.unscaledTime >= m_nextReconnectTime)
        {
            BeginConnection();
        }
    }


    public void Connect(string ipAddress, PLAYER_SLOT playerSlot)
    {
        if (ConnectionState != BOOK_CONNECTION_STATE.DISCONNECTED)
        {
            Debug.LogWarning("���łɐڑ����A�܂��͐ڑ��ς݂ł�");
            return;
        }

        if (playerSlot != PLAYER_SLOT.PLAYER1 && playerSlot != PLAYER_SLOT.PLAYER2)
        {
            Debug.LogWarning("Player���I������Ă��܂���");
            return;
        }

        if (string.IsNullOrWhiteSpace(ipAddress))
        {
            Debug.LogWarning("IP�A�h���X����͂��Ă�������");
            return;
        }

        // �O��̋󔒂��폜
        ipAddress = ipAddress.Trim();

        // ���[�U�[���͂Ȃ̂�Parse�ł͂Ȃ�TryParse���g��
        if (!NetworkEndpoint.TryParse(ipAddress, Port, out NetworkEndpoint endpoint, NetworkFamily.Ipv4))
        {
            Debug.LogWarning($"IP�A�h���X���s���ł� : {ipAddress}");
            return;
        }

        InitializeDriver();
        LastConnectionError = null;
        m_playerSlot = playerSlot;
        m_endpoint = endpoint;
        m_shouldReconnect = true;
        m_reconnectDelay = 1f;
        BeginConnection();
    }


    private void BeginConnection()
    {
        m_transportConnected = false;
        HasGameStarted = false;
        m_connection = m_driver.Connect(m_endpoint);
        m_connectionDeadline = Time.unscaledTime + Mathf.Max(0.1f, m_connectionTimeoutSeconds);
        if (!m_connection.IsCreated)
        {
            OnDisconnected();
            return;
        }
        SetConnectionState(BOOK_CONNECTION_STATE.CONNECTING);
    }


    public void Disconnect()
    {
        // Explicit disconnect also cancels all future retries.
        m_shouldReconnect = false;
        HasGameStarted = false;
        m_transportConnected = false;
        CloseConnection();
        SetConnectionState(BOOK_CONNECTION_STATE.DISCONNECTED);
    }


    private void CloseConnection()
    {
        if (m_driver.IsCreated && m_connection.IsCreated)
        {
            m_driver.Disconnect(m_connection);
            m_driver.ScheduleUpdate().Complete();
        }
        m_connection = default;
    }


    private void OnConnected()
    {
        m_transportConnected = true;
        m_connectionDeadline = Time.unscaledTime + Mathf.Max(0.1f, m_connectionTimeoutSeconds);
        SendRegisterController();
    }


    private void OnDisconnected()
    {
        m_aimPending = false;
        m_transportConnected = false;
        HasGameStarted = false;
        m_connection = default;
        m_nextReconnectTime = Time.unscaledTime + m_reconnectDelay;
        m_reconnectDelay = Mathf.Min(8f, m_reconnectDelay * 2f);
        SetConnectionState(BOOK_CONNECTION_STATE.DISCONNECTED);
    }


    private void SetConnectionState(BOOK_CONNECTION_STATE state)
    {
        if (ConnectionState == state)
        {
            return;
        }

        // �ڑ���Ԃ��X�V
        ConnectionState = state;

        // �ڑ���ԕύX�C�x���g��ʒm
        OnConnectionStateChanged?.Invoke(state);
    }



    private void SendRegisterController()
    {
        if (!m_driver.IsCreated || !m_connection.IsCreated || !m_transportConnected)
        {
            return;
        }

        int beginResult = m_driver.BeginSend(m_reliablePipeline, m_connection, out DataStreamWriter writer);

        if (beginResult != 0)
        {
            Debug.LogError($"RegisterController BeginSend���s : {beginResult}");

            return;
        }

        writer.WriteByte((byte)BOOK_MESSAGE_TYPE.REGISTER_CONTROLLER);

        writer.WriteByte((byte)m_playerSlot);

        int endResult = m_driver.EndSend(writer);

        if (endResult < 0)
        {
            Debug.LogError($"RegisterController EndSend���s : {endResult}");
            return;
        }

        Debug.Log($"Controller�o�^���M : {m_playerSlot}");
    }


    public void SendTestPing(int value)
    {
        if (!CanSend())
        {
            Debug.LogWarning("���ڑ��̂���TestPing�𑗐M�ł��܂���");
            return;
        }

        int beginResult = m_driver.BeginSend(m_reliablePipeline, m_connection, out DataStreamWriter writer);

        if (beginResult != 0)
        {
            Debug.LogError($"TestPing BeginSend���s : {beginResult}");

            return;
        }

        writer.WriteByte((byte)BOOK_MESSAGE_TYPE.TEST_PING);

        writer.WriteInt(value);

        int endResult = m_driver.EndSend(writer);

        if (endResult < 0)
        {
            Debug.LogError($"TestPing EndSend���s : {endResult}");

            return;
        }

        Debug.Log($"TestPing���M : {value}");
    }


    // CastSkill���b�Z�[�W�𑗐M����
    public byte LessonStep { get; private set; }
    public bool LessonActionDone { get; private set; }
    public event Action LessonChanged;

    public bool ReportLessonAction(byte step)
    {
        if (!CanSend() || step != LessonStep ||
            m_driver.BeginSend(m_reliablePipeline, m_connection, out DataStreamWriter writer) != 0)
            return false;
        writer.WriteByte((byte)BOOK_MESSAGE_TYPE.LESSON_ACTION);
        writer.WriteByte(step);
        return m_driver.EndSend(writer) >= 0;
    }

    public bool SendCastSelection(bool active, byte magicId = 0)
    {
        if (!active) m_aimPending = false;
        if (!CanSend())
            return false;
        int result = m_driver.BeginSend(m_reliablePipeline, m_connection, out DataStreamWriter writer);
        if (result != 0)
            return false;
        writer.WriteByte((byte)BOOK_MESSAGE_TYPE.CAST_SELECTION);
        writer.WriteByte(active ? (byte)1 : (byte)0);
        if (active && magicId != 0) writer.WriteByte(magicId);
        return m_driver.EndSend(writer) >= 0;
    }


    public bool SendCastSkill(byte skillId, MAGIC_CAST_DIRECTION direction)
    {
        if (!CanSend())
        {// �ڑ���Ԃ�CONNECTED�łȂ��ꍇ�͑��M�ł��Ȃ�
            Debug.LogWarning("���ڑ��̂���Skill�𑗐M�ł��܂���");
            return false;
        }

        if (skillId == 0)
        {// SkillId��0�̏ꍇ�͖����Ȓl�Ƃ��đ��M���Ȃ�
            Debug.LogWarning("SkillId 0�͖����ł�");
            return false;
        }

        // CastSkill���b�Z�[�W�̑��M���J�n
        int beginResult = m_driver.BeginSend(m_reliablePipeline, m_connection, out DataStreamWriter writer);

        if (beginResult != 0)
        {// ���M�J�n�Ɏ��s�����ꍇ�̓G���[���O���o�͂���false��Ԃ�
            Debug.LogError($"CastSkill BeginSend���s : {beginResult}");
            return false;
        }

        // CastSkill���b�Z�[�W�̑��M
        m_aimPending = false;
        writer.WriteByte((byte)BOOK_MESSAGE_TYPE.CAST_MAGIC);
        writer.WriteByte(skillId);
        writer.WriteByte((byte)direction);
        writer.WriteFloat(m_aimPosition);

        // ���M���I��
        int endResult = m_driver.EndSend(writer);

        if (endResult < 0)
        {// ���M�I���Ɏ��s�����ꍇ�̓G���[���O���o�͂���false��Ԃ�
            Debug.LogError($"CastSkill EndSend���s : {endResult}");
            return false;
        }

        Debug.Log($"CastSkill���M : SkillId={skillId}");

        return true;
    }


    public void SendVector2(Vector2 value)
    {
        if (!CanSend())
        {
            return;
        }

        int beginResult = m_driver.BeginSend(m_connection, out DataStreamWriter writer);

        if (beginResult != 0)
        {
            Debug.LogError($"Vector2 BeginSend���s : {beginResult}");
            return;
        }

        writer.WriteByte((byte)BOOK_MESSAGE_TYPE.CURSOR_POSITION);
        writer.WriteFloat(value.x);
        writer.WriteFloat(value.y);

        int endResult = m_driver.EndSend(writer);

        if (endResult < 0)
        {
            Debug.LogError($"Vector2 EndSend���s : {endResult}");
            return;
        }

        Debug.Log($"Vector2���M : {value}");
    }


    private bool CanSend()
    {
        // �ڑ���Ԃ�CONNECTED�ł���A�ڑ����쐬����Ă���ꍇ�ɑ��M�\
        return m_driver.IsCreated && ConnectionState == BOOK_CONNECTION_STATE.CONNECTED && m_connection.IsCreated;
    }


    private void ReceiveData(DataStreamReader reader)
    {
        if (reader.Length < 1)
        {
            return;
        }

        BOOK_MESSAGE_TYPE messageType =
            (BOOK_MESSAGE_TYPE)reader.ReadByte();

        switch (messageType)
        {
            case BOOK_MESSAGE_TYPE.REGISTRATION_ACCEPTED:
                if (reader.Length != 1 || !m_transportConnected || ConnectionState != BOOK_CONNECTION_STATE.CONNECTING)
                    break;
                m_reconnectDelay = 1f;
                SetConnectionState(BOOK_CONNECTION_STATE.CONNECTED);
                break;
            case BOOK_MESSAGE_TYPE.REGISTRATION_REJECTED:
                if (reader.Length != 1 || !m_transportConnected)
                    break;
                LastConnectionError = "Player slot is already in use. Select another Player.";
                Disconnect();
                break;
            case BOOK_MESSAGE_TYPE.TARGET_SELECTED:
                if (reader.Length == reader.GetBytesRead() && HasGameStarted)
                    BookHaptics.Play(BOOK_HAPTIC.DIRECTION);
                break;
            case BOOK_MESSAGE_TYPE.LESSON_STATE:
                if (reader.Length == 3)
                {
                    LessonStep = reader.ReadByte();
                    LessonActionDone = reader.ReadByte() != 0;
                    LessonChanged?.Invoke();
                }
                break;
            case BOOK_MESSAGE_TYPE.GAME_SESSION:
                if (reader.Length == 1 + sizeof(ulong) && CanSend())
                    ReceiveGameSession(reader.ReadULong());
                break;
            case BOOK_MESSAGE_TYPE.GAME_STARTED:
                if (reader.Length != 1 || !CanSend() || HasGameStarted)
                    break;
                HasGameStarted = true;
                GameStarted?.Invoke();
                break;
            case BOOK_MESSAGE_TYPE.TEST_PONG:
                ReceiveTestPong(reader);
                break;

            case BOOK_MESSAGE_TYPE.APPLY_OBSTACLE:
                if (reader.Length - reader.GetBytesRead() < 5)
                {
                    Debug.LogWarning("Truncated obstacle packet.");
                    break;
                }
                uint eventId = reader.ReadUInt();
                byte obstacleId = reader.ReadByte();
                // Legacy types 1 and 2 used one and two slots respectively.
                if (obstacleId == 1 || obstacleId == 2)
                    ObstacleReceived?.Invoke(eventId, obstacleId);
                break;
            case BOOK_MESSAGE_TYPE.TEMPORARY_INK:
                int inkBytes = reader.Length - reader.GetBytesRead();
                if (inkBytes != 4 && inkBytes != 8) break;
                float seconds = reader.ReadFloat();
                if (!(seconds > 0f) || float.IsInfinity(seconds)) break;
                if (inkBytes == 4)
                    TemporaryInkReceived?.Invoke(seconds);
                else
                {
                    var color = new Color32(reader.ReadByte(), reader.ReadByte(), reader.ReadByte(), reader.ReadByte());
                    TintedInkReceived?.Invoke(seconds, color);
                }
                break;
            case BOOK_MESSAGE_TYPE.APPLY_DIRT:
                if (reader.Length - reader.GetBytesRead() != 5)
                {
                    Debug.LogWarning("Invalid dirt packet.");
                    break;
                }
                uint dirtEventId = reader.ReadUInt();
                byte slotCount = reader.ReadByte();
                if (slotCount >= 1 && slotCount <= 4)
                    ObstacleReceived?.Invoke(dirtEventId, slotCount);
                break;
            case BOOK_MESSAGE_TYPE.GUIDE_RESULTS:
                if (reader.Length == 2 && HasGameStarted)
                {
                    byte snapshot = reader.ReadByte();
                    for (byte id = 20; id <= 25; id++)
                        if (((snapshot & ~RevealedGuideMask) & (1 << (id - 20))) != 0)
                            m_guideOrder.Add(id);
                    RevealedGuideMask |= snapshot;
                }
                break;
            case BOOK_MESSAGE_TYPE.ADD_PAGE:
                // Retired message ID: role books already contain their full catalog.
                break;

            default:
                Debug.LogWarning(
                    $"���Ή�Message : {messageType}");
                break;
        }
    }


    private void ReceiveGameSession(ulong sessionId)
    {
        if (m_gameSessionId == sessionId)
            return;

        bool hadSession = m_gameSessionId.HasValue;
        m_gameSessionId = sessionId;
        RevealedGuideMask = 0;
        m_guideOrder.Clear();
        HasGameStarted = false;
        if (!hadSession)
            return;

        GameSessionChanged?.Invoke();
    }


    private void ReceiveTestPong(DataStreamReader reader)
    {
        int remainingBytes =
            reader.Length - reader.GetBytesRead();

        if (remainingBytes < 4)
        {
            Debug.LogWarning(
                "TestPong�̃f�[�^���s�����Ă��܂�");

            return;
        }

        int value = reader.ReadInt();

        Debug.Log($"TestPong��M : {value}");
    }


    private void OnDestroy()
    {
        if (s_instance != this)
        {
            return;
        }

        m_shouldReconnect = false;
        HasGameStarted = false;
        m_transportConnected = false;
        SetConnectionState(BOOK_CONNECTION_STATE.DISCONNECTED);
        s_instance = null;

        if (!m_driver.IsCreated)
        {
            return;
        }

        if (m_connection.IsCreated)
        {
            m_driver.Disconnect(m_connection);
            m_driver.ScheduleUpdate().Complete();
        }

        m_driver.Dispose();
    }
}
