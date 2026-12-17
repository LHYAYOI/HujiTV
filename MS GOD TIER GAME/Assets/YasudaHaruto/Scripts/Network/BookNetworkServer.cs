//-----------------------------------------------
// BookNetworkServer.cs
// 制作日：2026/09/11
// 制作者：安田晴人
// 概要：本のページめくりをUnity Transportを使用して受信するサーバー
//-----------------------------------------------
using Unity.Collections;
using System.Collections.Generic;
using Unity.Networking.Transport;
using Unity.Networking.Transport.Utilities;
using UnityEngine;

public class BookNetworkServer : MonoBehaviour
{
    [SerializeField] private MagicManager m_magicManager;
    [Tooltip("Start the book session when this gameplay scene is launched directly.")]
    [SerializeField] private bool m_startSessionOnListen;

    private static BookNetworkServer s_instance;

    public static BookNetworkServer Instance => s_instance;

    private BookNetworkServer Owner => s_instance != null ? s_instance : this;
    // Upper-screen targeting subscribes here. Coordinates span the visible book from left to right.
    public event System.Action<PLAYER_SLOT, float> CastAimChanged
    {
        add => Owner.m_aimChanged += value;
        remove => Owner.m_aimChanged -= value;
    }
    private System.Action<PLAYER_SLOT, float> m_aimChanged;
    private readonly HashSet<PLAYER_SLOT> m_targetFeedbackSlots = new();

    // Call once when the selected target changes, for the tablet that is aiming.
    public bool NotifyTargetSelected(PLAYER_SLOT slot)
    {
        if (Owner != this) return Owner.NotifyTargetSelected(slot);
        if (!m_isGameStarted || slot == PLAYER_SLOT.NONE || !m_targetFeedbackSlots.Contains(slot)) return false;
        foreach (var pair in m_playerSlots)
        {
            if (pair.Value != slot || !IsConnectionAlive(pair.Key)) continue;
            if (m_driver.BeginSend(m_reliablePipeline, pair.Key, out var writer) != 0) return false;
            writer.WriteByte((byte)BOOK_MESSAGE_TYPE.TARGET_SELECTED);
            return m_driver.EndSend(writer) >= 0;
        }
        return false;
    }

    private bool m_isListening;
    private bool m_bookReady;
    private bool m_isGameStarted;
    private bool m_isRestartingGame;
    private ulong m_gameSessionId;
    private readonly List<byte> m_guideSnapshots = new();
    private readonly Dictionary<NetworkConnection, byte> m_sentGuides = new();

    public void RevealGuide(byte pageId)
    {
        if (pageId < 20 || pageId > 25) return;
        var snapshots = Owner.m_guideSnapshots;
        int previous = snapshots.Count == 0 ? 0 : snapshots[snapshots.Count - 1];
        byte next = (byte)(previous | (1 << (pageId - 20)));
        if (previous != next) snapshots.Add(next);
    }

    private void SyncGuideResults(NetworkConnection connection)
    {
        m_sentGuides.TryGetValue(connection, out byte sentCount);
        if (sentCount >= m_guideSnapshots.Count) return;
        if (m_driver.BeginSend(m_reliablePipeline, connection, out var writer) != 0) return;
        writer.WriteByte((byte)BOOK_MESSAGE_TYPE.GUIDE_RESULTS);
        writer.WriteByte(m_guideSnapshots[sentCount]);
        if (m_driver.EndSend(writer) >= 0) m_sentGuides[connection] = (byte)(sentCount + 1);
    }

    // Reliable snapshots are cached per connection, so a reconnected tablet gets
    // its own completion flag even when the other player has already finished.
    private readonly Dictionary<NetworkConnection, int> m_sentLesson = new();
    private byte m_lessonStep;
    private int m_lessonMask;
    public event System.Action<PLAYER_SLOT, byte> LessonAction;

    public void SetLessonState(byte step, int completedMask)
    {
        m_lessonStep = step;
        m_lessonMask = completedMask;
    }

    private bool SyncLesson(NetworkConnection connection, PLAYER_SLOT slot)
    {
        int done = (m_lessonMask >> ((int)slot - 1)) & 1;
        int state = (m_lessonStep << 1) | done;
        if (m_sentLesson.TryGetValue(connection, out int previous) && previous == state)
            return true;
        if (m_driver.BeginSend(m_reliablePipeline, connection, out DataStreamWriter writer) != 0)
            return false;
        writer.WriteByte((byte)BOOK_MESSAGE_TYPE.LESSON_STATE);
        writer.WriteByte(m_lessonStep);
        writer.WriteByte((byte)done);
        if (m_driver.EndSend(writer) < 0)
            return false;
        m_sentLesson[connection] = state;
        return true;
    }

    public bool IsListening => Owner.m_isListening;

    public bool IsGameStarted => Owner.m_isGameStarted;
    private readonly Dictionary<NetworkConnection, BOOK_MESSAGE_TYPE> m_registrationReplies = new();
    private readonly HashSet<NetworkConnection> m_startNotified = new();
    private readonly List<NetworkConnection> m_replyBuffer = new();
    private System.Action<PLAYER_SLOT, byte, MAGIC_CAST_DIRECTION> m_castMagicReceived;

    private readonly HashSet<PLAYER_SLOT> m_castSelectingPlayers = new();
    private System.Action<PLAYER_SLOT, bool> m_castSelectionChanged;

    public event System.Action<PLAYER_SLOT, bool> CastSelectionChanged
    {
        add
        {
            Owner.m_castSelectionChanged += value;
        }
        remove
        {
            Owner.m_castSelectionChanged -= value;
        }
    }


    public bool IsPlayerSelectingCast(PLAYER_SLOT slot) => Owner.m_castSelectingPlayers.Contains(slot);

    public bool IsPlayerAiming(PLAYER_SLOT slot) =>
        Owner.m_targetFeedbackSlots.Contains(slot) && Owner.m_castSelectingPlayers.Contains(slot);


    private readonly Dictionary<PLAYER_SLOT, byte> m_aimMagic = new();
    public bool IsAimingMagic(PLAYER_SLOT slot, byte magicId) =>
        Owner.m_targetFeedbackSlots.Contains(slot) && Owner.m_castSelectingPlayers.Contains(slot) &&
        (!Owner.m_aimMagic.TryGetValue(slot, out byte selectedId) || selectedId == magicId);

    private void SetCastSelection(PLAYER_SLOT slot, bool active)
    {
        if (!active)
        {
            m_aimMagic.Remove(slot);
            m_targetFeedbackSlots.Remove(slot);
        }
        bool changed = active ? m_castSelectingPlayers.Add(slot) : m_castSelectingPlayers.Remove(slot);
        if (changed)
            m_castSelectionChanged?.Invoke(slot, active);
    }


    private void ReceiveCastSelection(NetworkConnection connection, DataStreamReader reader)
    {
        int length = reader.Length - reader.GetBytesRead();
        if (!m_isGameStarted || (length != 1 && length != 2) ||
            !m_playerSlots.TryGetValue(connection, out PLAYER_SLOT slot))
            return;
        byte active = reader.ReadByte();
        if (active > 1) return;
        m_aimMagic.Remove(slot);
        if (active == 1 && length == 2) m_aimMagic[slot] = reader.ReadByte();
        SetCastSelection(slot, active == 1);
    }


    // Scene-local servers remain as reference adapters for existing Inspector links.
    private void Awake()
    {
        if (s_instance != null && s_instance != this)
            return;
        s_instance = this;
        // Happyou 単独起動では BookSystem が子階層にある。通信本体だけを帰還後も維持する。
        if (transform.parent && gameObject.scene.path == YasudaHaruto.RideSceneFlow.Happyou)
            transform.SetParent(null, true);
        DontDestroyOnLoad(gameObject);
    }


    public bool IsPlayerConnected(PLAYER_SLOT slot)
    {
        if (Owner != this)
            return Owner.IsPlayerConnected(slot);
        foreach (var pair in m_playerSlots)
            if (pair.Value == slot && IsConnectionAlive(pair.Key))
                return true;
        return false;
    }


    private bool IsConnectionAlive(NetworkConnection connection) => m_driver.IsCreated &&
        connection.IsCreated && m_driver.GetConnectionState(connection) == NetworkConnection.State.Connected;


    // Called by the game flow only after the PC game scene has loaded.
    public void BeginNewRide()
    {
        if (Owner != this) { Owner.BeginNewRide(); return; }
        ResetRideInput();
        BeginGame();
    }

    public void ResetRideInput()
    {
        if (Owner != this) { Owner.ResetRideInput(); return; }
        m_isGameStarted = false;
        m_bookReady = false;
        m_startNotified.Clear();
        m_cursorPosition = Vector2.zero;
        SetCastSelection(PLAYER_SLOT.PLAYER1, false);
        SetCastSelection(PLAYER_SLOT.PLAYER2, false);
    }

    public void BeginGame()
    {
        if (Owner != this)
        {
            Owner.BeginGame();
            return;
        }
        if (!m_isListening || m_isGameStarted || m_isRestartingGame)
            return;
        if (!m_bookReady) PrepareBookSession();
        m_isGameStarted = true;
    }

    // タイトルで本だけ先に開く。魔法の受信は寝室で BeginGame するまで無効。
    public void OpenBookAtTitle()
    {
        if (Owner != this) { Owner.OpenBookAtTitle(); return; }
        ResetRideInput();
        PrepareBookSession();
    }

    private void PrepareBookSession()
    {
        m_gameSessionId = System.BitConverter.ToUInt64(System.Guid.NewGuid().ToByteArray(), 0);
        m_guideSnapshots.Clear();
        m_sentGuides.Clear();
        m_bookReady = true;
    }

#if UNITY_EDITOR
    public bool CanRestartActiveGameScene => Owner == this && m_isListening && !m_isRestartingGame &&
        (m_isGameStarted || GetComponent<BookServerGameFlow>() == null);


    public bool RestartActiveGameScene()
    {
        if (!CanRestartActiveGameScene)
            return false;

        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (!scene.isLoaded || string.IsNullOrEmpty(scene.path))
            return false;

        AsyncOperation operation;
        try
        {
            operation = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(scene.path,
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
        }
        catch (System.Exception exception)
        {
            Debug.LogException(exception, this);
            return false;
        }
        if (operation == null)
            return false;

        m_isRestartingGame = true;
        ResetRideInput();
        StartCoroutine(FinishGameRestart(operation));
        return true;
    }


    private System.Collections.IEnumerator FinishGameRestart(AsyncOperation operation)
    {
        yield return operation;
        yield return null;
        m_isRestartingGame = false;
        BeginGame();
    }
#endif

    private const ushort Port = ServerDiscoveryProtocol.GamePort;
    private ServerDiscoveryResponder m_discovery;

    private NetworkDriver m_driver;
    private NativeList<NetworkConnection> m_connections;

    private NetworkPipeline m_reliablePipeline;

    private readonly Dictionary<NetworkConnection, PLAYER_SLOT> m_playerSlots = new();

    private Vector2 m_cursorPosition;

    public event System.Action<PLAYER_SLOT, byte, MAGIC_CAST_DIRECTION> CastMagicReceived
    {
        add
        {
            Owner.m_castMagicReceived += value;
        }
        remove
        {
            Owner.m_castMagicReceived -= value;
        }
    }


    private void Start()
    {
        if (Owner != this)
            return;
        m_driver = NetworkDriver.Create();

        // Clientと同じPipelineを同じ順番で作る
        m_reliablePipeline = m_driver.CreatePipeline(typeof(ReliableSequencedPipelineStage));

        m_connections = new NativeList<NetworkConnection>(Allocator.Persistent);

        NetworkEndpoint endpoint = NetworkEndpoint.AnyIpv4.WithPort(Port);

        int bindResult = m_driver.Bind(endpoint);

        if (bindResult != 0)
        {
            Debug.LogError($"Bind失敗 : {bindResult}");

            return;
        }

        int listenResult = m_driver.Listen();

        if (listenResult != 0)
        {
            Debug.LogError($"Listen失敗 : {listenResult}");

            return;
        }

        m_isListening = true;
        if (m_startSessionOnListen) BeginGame();
        m_discovery = gameObject.AddComponent<ServerDiscoveryResponder>();
        m_discovery.BeginResponding();

        Debug.Log($"Book Network Server開始 : Port {Port}");
    }


    private void Update()
    {
        if (Owner != this || !m_driver.IsCreated)
        {
            return;
        }

        // タイトルの出発キーではテスト用の汚れを送らない。
        if (m_isGameStarted && Input.GetKeyDown(KeyCode.Space))
        {
            SendDirt(PLAYER_SLOT.PLAYER1, 1);
        }

        m_driver.ScheduleUpdate().Complete();

        RemoveDisconnectedClients();
        AcceptClients();
        ProcessEvents();
        SendSessionMessages();
    }


    private void RemoveDisconnectedClients()
    {
        for (int i = 0; i < m_connections.Length; i++)
        {
            if (!m_connections[i].IsCreated)
            {
                m_connections.RemoveAtSwapBack(i);
                i--;
            }
        }
    }


    private void AcceptClients()
    {
        NetworkConnection connection;

        while ((connection = m_driver.Accept()) != default)
        {
            m_connections.Add(connection);

            Debug.Log("Book Clientが接続しました");
        }
    }


    private void ProcessEvents()
    {
        for (int i = 0; i < m_connections.Length; i++)
        {
            NetworkConnection connection = m_connections[i];
            NetworkEvent.Type eventType;

            while ((eventType = m_driver.PopEventForConnection(connection, out DataStreamReader reader)) != NetworkEvent.Type.Empty)
            {
                switch (eventType)
                {
                    case NetworkEvent.Type.Data:
                        ReceiveData(connection, reader);
                        break;

                    case NetworkEvent.Type.Disconnect:

                        if (m_playerSlots.TryGetValue(connection, out PLAYER_SLOT playerSlot))
                        {
                            Debug.Log($"{playerSlot}が切断しました");

                            SetCastSelection(playerSlot, false);
                            m_playerSlots.Remove(connection);
                        }
                        else
                        {
                            Debug.Log("未登録Clientが切断しました");
                        }

                        m_registrationReplies.Remove(connection);
                        m_sentLesson.Remove(connection);
                        m_sentGuides.Remove(connection);
                        m_startNotified.Remove(connection);
                        m_connections[i] = default;
                        break;
                }
            }
        }
    }

    // One reliable visual-only notification per registered book.
    public void SendTemporaryInk(float seconds, Color32? tint = null)
    {
        if (Owner != this) { Owner.SendTemporaryInk(seconds, tint); return; }
        if (m_isRestartingGame || !m_driver.IsCreated) return;
        foreach (var pair in m_playerSlots)
        {
            if (!pair.Key.IsCreated || m_driver.BeginSend(m_reliablePipeline, pair.Key, out DataStreamWriter writer) != 0) continue;
            writer.WriteByte((byte)BOOK_MESSAGE_TYPE.TEMPORARY_INK);
            writer.WriteFloat(seconds);
            // Ordinary ink retains its original packet. Tinted ink appends RGBA bytes.
            if (tint.HasValue)
            {
                Color32 color = tint.Value;
                writer.WriteByte(color.r);
                writer.WriteByte(color.g);
                writer.WriteByte(color.b);
                writer.WriteByte(color.a);
            }
            m_driver.EndSend(writer);
        }
    }

    private uint m_obstacleEvent;

    // Compatibility for previous callers: old Rub=1, old Ink=2.
    public bool SendObstacle(PLAYER_SLOT playerSlot, byte obstacleId)
    {
        // 発表用の被弾は DamageTaken から一時的な墨だけを送る。常駐サーバーでも現在のシーンで判定する。
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path == YasudaHaruto.RideSceneFlow.Happyou)
            return false;
        return (obstacleId == 1 || obstacleId == 2) && SendDirt(playerSlot, obstacleId);
    }


    public bool SendDirt(PLAYER_SLOT playerSlot, byte slotCount = 1)
    {
        if (Owner != this)
            return Owner.SendDirt(playerSlot, slotCount);
        if (m_isRestartingGame || slotCount < 1 || slotCount > 4 || !m_driver.IsCreated)
            return false;
        foreach (var pair in m_playerSlots)
        {
            if (pair.Value != playerSlot || !pair.Key.IsCreated)
                continue;
            if (m_driver.BeginSend(m_reliablePipeline, pair.Key, out DataStreamWriter writer) != 0)
                return false;
            writer.WriteByte((byte)BOOK_MESSAGE_TYPE.APPLY_DIRT);
            writer.WriteUInt(++m_obstacleEvent);
            writer.WriteByte(slotCount);
            return m_driver.EndSend(writer) >= 0;
        }
        return false;
    }

    private void ReceiveData(NetworkConnection connection, DataStreamReader reader)
    {
        if (reader.Length < 1)
        {
            return;
        }

        BOOK_MESSAGE_TYPE messageType = (BOOK_MESSAGE_TYPE)reader.ReadByte();

        switch (messageType)
        {
            case BOOK_MESSAGE_TYPE.LESSON_ACTION:
                if (reader.Length == 2 && m_isGameStarted && m_playerSlots.TryGetValue(connection, out var player))
                    LessonAction?.Invoke(player, reader.ReadByte());
                break;

            case BOOK_MESSAGE_TYPE.REGISTER_CONTROLLER:
                ReceiveRegisterController(connection, reader);
                break;

            case BOOK_MESSAGE_TYPE.TEST_PING:
                ReceiveTestPing(connection, reader);
                break;

            case BOOK_MESSAGE_TYPE.CAST_MAGIC:
                ReceiveCastMagic(connection, reader);
                break;

            case BOOK_MESSAGE_TYPE.CAST_AIM:
                if (m_isGameStarted && reader.Length - reader.GetBytesRead() == sizeof(float) &&
                    m_playerSlots.TryGetValue(connection, out var aimSlot) && m_castSelectingPlayers.Contains(aimSlot))
                {
                    float aim = reader.ReadFloat();
                    if (aim >= 0f && aim <= 1f)
                    {
                        m_targetFeedbackSlots.Add(aimSlot);
                        m_aimChanged?.Invoke(aimSlot, aim);
                    }
                }
                break;
            case BOOK_MESSAGE_TYPE.CAST_SELECTION:
                ReceiveCastSelection(connection, reader);
                break;

            case BOOK_MESSAGE_TYPE.CURSOR_POSITION:
                ReceiveVector2(connection, reader);
                break;

            default:
                Debug.LogWarning($"未対応Message : {messageType}");
                break;
        }
    }


    private void ReceiveTestPing(NetworkConnection connection, DataStreamReader reader)
    {
        int remainingBytes = reader.Length - reader.GetBytesRead();

        if (remainingBytes < 4)
        {
            Debug.LogWarning("TestPingのデータが不足しています");

            return;
        }

        int value = reader.ReadInt();

        if (!m_playerSlots.TryGetValue(connection, out PLAYER_SLOT playerSlot))
        {
            Debug.LogWarning("未登録ControllerからTestPingを受信しました");

            return;
        }

        Debug.Log($"TestPing受信 : {playerSlot} / {value}");

        SendTestPong(connection, value + 1);
    }



    // 受信したCastMagicのデータを処理する
    private void ReceiveCastMagic(NetworkConnection connection, DataStreamReader reader)
    {
        if (!m_isGameStarted)
            return;
        // CastMagicのデータはSkillId(1byte) + CastDirection(1byte) = 2byte
        int remainingBytes = reader.Length - reader.GetBytesRead();

        if (remainingBytes != 2 && remainingBytes != 2 + sizeof(float))
        {// 2byte以外は不正データとして無視する
            Debug.LogWarning($"CastMagicのデータ長が不正です : {remainingBytes}");
            return;
        }

        if (!m_playerSlots.TryGetValue(connection, out PLAYER_SLOT playerSlot))
        {// 未登録ControllerからのCastMagicは無視する
            Debug.LogWarning("未登録ControllerからCastMagicを受信しました");
            return;
        }

        // SkillIdとCastDirectionを読み取る
        byte skillId = reader.ReadByte();
        MAGIC_CAST_DIRECTION direction = (MAGIC_CAST_DIRECTION)reader.ReadByte();

        if (skillId == 0)
        {// SkillId 0は無効な値として無視する
            Debug.LogWarning("無効なSkillIdを受信しました");
            return;
        }

        if (direction != MAGIC_CAST_DIRECTION.NONE && direction != MAGIC_CAST_DIRECTION.LEFT && direction != MAGIC_CAST_DIRECTION.CENTER && direction != MAGIC_CAST_DIRECTION.RIGHT)
        {// CastDirectionが不正な値の場合は無視する
            Debug.LogWarning($"不正なCastDirection : {direction}");
            return;
        }

        // CastMagicの受信を通知する
        Debug.Log($"CastMagic受信 : {playerSlot} / SkillId={skillId} / Direction={direction}");
        if (remainingBytes > 2)
        {
            float aim = reader.ReadFloat();
            if (!(aim >= 0f && aim <= 1f)) return;
            if (direction != MAGIC_CAST_DIRECTION.NONE)
            {
                if (m_castSelectingPlayers.Contains(playerSlot))
                    m_targetFeedbackSlots.Add(playerSlot);
                else
                    m_targetFeedbackSlots.Remove(playerSlot);
                m_aimChanged?.Invoke(playerSlot, aim);
            }
        }
        SetCastSelection(playerSlot, false);
        m_castMagicReceived?.Invoke(playerSlot, skillId, direction);
    }



    private void ReceiveVector2(NetworkConnection connection, DataStreamReader reader)
    {
        int remainingBytes = reader.Length - reader.GetBytesRead();

        // float × 2 = 8byte
        if (remainingBytes < 8)
        {
            Debug.LogWarning("Vector2Dataのデータが不足しています");
            return;
        }

        float x = reader.ReadFloat();
        float y = reader.ReadFloat();

        Vector2 value = new Vector2(x, y);

        m_cursorPosition = value;

        if (m_playerSlots.TryGetValue(connection, out PLAYER_SLOT playerSlot))
        {
            Debug.Log($"{playerSlot} Vector2受信 : {value}");
        }
        else
        {
            Debug.LogWarning($"未登録ClientからVector2を受信 : {value}");
        }
    }


    public Vector2 GetCursorPosition()
    {
        return Owner.m_cursorPosition;
    }


    private void SendTestPong(NetworkConnection connection, int value)
    {
        if (!connection.IsCreated)
        {
            return;
        }

        int beginResult = m_driver.BeginSend(m_reliablePipeline, connection, out DataStreamWriter writer);

        if (beginResult != 0)
        {
            Debug.LogError($"TestPong BeginSend失敗 : {beginResult}");

            return;
        }

        writer.WriteByte((byte)BOOK_MESSAGE_TYPE.TEST_PONG);

        writer.WriteInt(value);

        int endResult = m_driver.EndSend(writer);

        if (endResult < 0)
        {
            Debug.LogError($"TestPong EndSend失敗 : {endResult}");

            return;
        }

        Debug.Log($"TestPong送信 : {value}");
    }


    private void ReceiveRegisterController(NetworkConnection connection, DataStreamReader reader)
    {
        int remainingBytes = reader.Length - reader.GetBytesRead();

        if (remainingBytes < 1)
        {
            Debug.LogWarning("RegisterControllerのデータが不足しています");
            return;
        }

        PLAYER_SLOT playerSlot = (PLAYER_SLOT)reader.ReadByte();

        if (playerSlot != PLAYER_SLOT.PLAYER1 && playerSlot != PLAYER_SLOT.PLAYER2)
        {
            Debug.LogWarning($"不正なPlayerSlotです : {playerSlot}");

            return;
        }

        // 同じPlayerがすでに使われていないか確認
        foreach (var pair in m_playerSlots)
        {
            if (pair.Value == playerSlot && !pair.Key.Equals(connection))
            {
                Debug.LogWarning($"{playerSlot}はすでに接続済みです");

                m_registrationReplies[connection] = BOOK_MESSAGE_TYPE.REGISTRATION_REJECTED;
                return;
            }
        }

        m_playerSlots[connection] = playerSlot;
        m_registrationReplies[connection] = BOOK_MESSAGE_TYPE.REGISTRATION_ACCEPTED;

        Debug.Log($"Controller登録成功 : {playerSlot}");
    }


    private bool SendSessionMessage(NetworkConnection connection, BOOK_MESSAGE_TYPE type)
    {
        if (!IsConnectionAlive(connection) ||
            m_driver.BeginSend(m_reliablePipeline, connection, out DataStreamWriter writer) != 0)
            return false;
        writer.WriteByte((byte)type);
        if (type == BOOK_MESSAGE_TYPE.GAME_SESSION)
            writer.WriteULong(m_gameSessionId);
        return m_driver.EndSend(writer) >= 0;
    }


    private void SendSessionMessages()
    {
        // Retain messages if the reliable queue is temporarily full.
        m_replyBuffer.Clear();
        foreach (var pair in m_registrationReplies)
            if (SendSessionMessage(pair.Key, pair.Value))
                m_replyBuffer.Add(pair.Key);
        foreach (var connection in m_replyBuffer)
            m_registrationReplies.Remove(connection);
        if (!m_bookReady)
            return;
        foreach (var pair in m_playerSlots)
        {
            if (m_registrationReplies.ContainsKey(pair.Key) || !SyncLesson(pair.Key, pair.Value))
                continue;
            if (m_startNotified.Contains(pair.Key))
            {
                SyncGuideResults(pair.Key);
                continue;
            }
            if (SendSessionMessage(pair.Key, BOOK_MESSAGE_TYPE.GAME_SESSION) &&
                SendSessionMessage(pair.Key, BOOK_MESSAGE_TYPE.GAME_STARTED))
            {
                m_startNotified.Add(pair.Key);
            }
        }
    }


    private void OnDestroy()
    {
        if (s_instance != this)
            return;
        s_instance = null;
        m_isListening = false;
        if (m_discovery != null)
            m_discovery.StopResponding();
        if (m_driver.IsCreated)
        {
            // Let tablets reconnect immediately when Play Mode is stopped cleanly.
            foreach (var connection in m_playerSlots.Keys)
                if (IsConnectionAlive(connection))
                    m_driver.Disconnect(connection);
            m_driver.ScheduleUpdate().Complete();
            m_driver.Dispose();
        }

        if (m_connections.IsCreated)
        {
            m_connections.Dispose();
        }
    }
}
