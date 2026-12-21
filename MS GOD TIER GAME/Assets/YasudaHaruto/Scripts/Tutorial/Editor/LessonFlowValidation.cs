using System;
using Unity.Collections;
using Unity.Networking.Transport;
using Unity.Networking.Transport.Utilities;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace YasudaHaruto.Tutorial.Editor
{
    /// <summary>実機を占有せず、PC側の進行と実際の通信形式をまとめて検証する。
    /// 2つの通信相手が同じ段階を受け取ってから、それぞれ操作結果を返す。</summary>
    [InitializeOnLoad]
    public static class LessonFlowValidation
    {
        private const string Running = "Yasuda.TutorialFlow.Batch";
        private static Peer[] s_peers;
        private static double s_deadline;
        private static bool s_enteredPortal;
        private static BookNetworkServer s_server;
        private static bool s_receivedAim;

        private static void OnAim(PLAYER_SLOT slot, float aim)
        {
            if (slot == BookRoles.SpellSlot && Mathf.Approximately(aim, .375f))
            {
                s_receivedAim = true;
                s_server.NotifyTargetSelected(slot);
            }
        }

        static LessonFlowValidation()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (!SessionState.GetBool(Running, false)) return;
                if (state == PlayModeStateChange.ExitingPlayMode && !Application.isBatchMode)
                {
                    ReleasePeers();
                    RestoreStartScene();
                    SessionState.EraseBool(Running);
                    return;
                }
                if (state != PlayModeStateChange.EnteredPlayMode) return;
                s_enteredPortal = s_receivedAim = false;
                s_deadline = EditorApplication.timeSinceStartup + 120;
                s_peers = new[] { new Peer(PLAYER_SLOT.PLAYER1), new Peer(PLAYER_SLOT.PLAYER2) };
                EditorApplication.update += Tick;
            };
        }

        // Play Mode start scene keeps the developer's open, possibly unsaved scene intact.
        [MenuItem("Tools/Yasuda/Tutorial/Verify two-player ride")]
        public static void RunInEditor()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var previous = EditorSceneManager.playModeStartScene;
            SessionState.SetString(Running + ".Previous", previous ? AssetDatabase.GetAssetPath(previous) : "");
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(
                "Assets/YasudaHaruto/Scenes/Yasuda_RideDemo.unity");
            SessionState.SetBool(Running, true);
            EditorApplication.EnterPlaymode();
        }

        public static void RunBatch()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Batch editor only.");
            EditorSceneManager.OpenScene("Assets/YasudaHaruto/Scenes/Yasuda_RideDemo.unity");
            SessionState.SetBool(Running, true);
            EditorApplication.EnterPlaymode();
        }

        private static void Tick()
        {
            try
            {
                if (EditorApplication.timeSinceStartup > s_deadline)
                    throw new TimeoutException("Last scene: " + SceneManager.GetActiveScene().name);
                if (!s_server && BookNetworkServer.Instance)
                {
                    s_server = BookNetworkServer.Instance;
                    s_server.CastAimChanged += OnAim;
                }
                foreach (Peer peer in s_peers) peer.Pump();
                if (s_peers[0].Step != s_peers[1].Step) return;
                if (s_peers[0].Step == LESSON_STEP.ENTER_BOOK) s_enteredPortal = true;
                foreach (Peer peer in s_peers) peer.Act();
                if (s_enteredPortal && SceneManager.GetActiveScene().name == "YasudaGameScene" &&
                    s_peers[0].Step == LESSON_STEP.NONE)
                {
                    foreach (var peer in s_peers)
                        if (peer.ReceivedSelection != BookRoles.IsSpell(peer.Slot) || !s_receivedAim)
                            throw new InvalidOperationException("Aim/selection round trip did not match the tablet role.");
                    Debug.Log("LessonFlowValidation PASS: both peers completed the lesson and returned to gameplay.");
                    Finish(0);
                }
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                Finish(1);
            }
        }

        private static void Finish(int code)
        {
            ReleasePeers();
            SessionState.EraseBool(Running);
            if (Application.isBatchMode) EditorApplication.Exit(code);
            else
            {
                RestoreStartScene();
                EditorApplication.ExitPlaymode();
            }
        }

        private static void ReleasePeers()
        {
            if (s_server) s_server.CastAimChanged -= OnAim;
            s_server = null;
            EditorApplication.update -= Tick;
            if (s_peers == null) return;
            foreach (Peer peer in s_peers) peer.Dispose();
            s_peers = null;
        }

        private static void RestoreStartScene()
        {
            var previous = SessionState.GetString(Running + ".Previous", "");
            EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(previous) ? null :
                AssetDatabase.LoadAssetAtPath<SceneAsset>(previous);
        }

        private sealed class Peer : IDisposable
        {
            private NetworkDriver m_driver;
            private NetworkPipeline m_pipeline;
            private NetworkConnection m_connection;
            private readonly PLAYER_SLOT m_slot;
            private bool m_sent;
            public PLAYER_SLOT Slot => m_slot;
            public bool ReceivedSelection { get; private set; }
            public LESSON_STEP Step { get; private set; }

            public Peer(PLAYER_SLOT slot)
            {
                m_slot = slot;
                m_driver = NetworkDriver.Create();
                m_pipeline = m_driver.CreatePipeline(typeof(ReliableSequencedPipelineStage));
                m_connection = m_driver.Connect(NetworkEndpoint.LoopbackIpv4.WithPort(ServerDiscoveryProtocol.GamePort));
            }

            public void Pump()
            {
                m_driver.ScheduleUpdate().Complete();
                NetworkEvent.Type type;
                while ((type = m_connection.PopEvent(m_driver, out DataStreamReader reader)) != NetworkEvent.Type.Empty)
                {
                    if (type == NetworkEvent.Type.Connect)
                        Send(BOOK_MESSAGE_TYPE.REGISTER_CONTROLLER, (byte)m_slot);
                    if (type != NetworkEvent.Type.Data) continue;
                    var message = (BOOK_MESSAGE_TYPE)reader.ReadByte();
                    if (message == BOOK_MESSAGE_TYPE.TARGET_SELECTED) ReceivedSelection = true;
                    if (message != BOOK_MESSAGE_TYPE.LESSON_STATE) continue;
                    var next = (LESSON_STEP)reader.ReadByte();
                    if (Step != next)
                    {
                        Debug.Log($"LessonFlowValidation {m_slot}: {next}");
                        m_sent = false;
                        Step = next;
                    }
                }
            }

            public void Act()
            {
                if (m_sent || !RideLesson.IsResponsible(Step, m_slot)) return;
                switch (Step)
                {
                    case LESSON_STEP.TURN_RIGHT:
                    case LESSON_STEP.TURN_LEFT:
                    case LESSON_STEP.BALL_PAGE:
                    case LESSON_STEP.GUIDE_PAGE:
                    case LESSON_STEP.FIRE_PAGE:
                        m_sent = Send(BOOK_MESSAGE_TYPE.LESSON_ACTION, (byte)Step);
                        break;
                    case LESSON_STEP.BALL_CAST:
                    case LESSON_STEP.IMMUNE:
                    case LESSON_STEP.FIRE_CAST:
                        if (!Send(BOOK_MESSAGE_TYPE.CAST_SELECTION, 1)) return;
                        if (m_driver.BeginSend(m_pipeline, m_connection, out var aim) != 0) return;
                        aim.WriteByte((byte)BOOK_MESSAGE_TYPE.CAST_AIM);
                        aim.WriteFloat(.375f);
                        m_driver.EndSend(aim);
                        var content = RideLesson.Load();
                        var page = Step == LESSON_STEP.FIRE_CAST ? content.Fire : content.Ball;
                        m_sent = Send(BOOK_MESSAGE_TYPE.CAST_MAGIC, page.Action.MagicData.MagicId,
                            (byte)MAGIC_CAST_DIRECTION.CENTER);
                        break;
                }
            }

            private bool Send(BOOK_MESSAGE_TYPE type, byte value, byte? direction = null)
            {
                if (m_driver.BeginSend(m_pipeline, m_connection, out DataStreamWriter writer) != 0) return false;
                writer.WriteByte((byte)type);
                writer.WriteByte(value);
                if (direction.HasValue)
                {
                    writer.WriteByte(direction.Value);
                    writer.WriteFloat(.5f);
                }
                return m_driver.EndSend(writer) >= 0;
            }

            public void Dispose() => m_driver.Dispose();
        }
    }
}
