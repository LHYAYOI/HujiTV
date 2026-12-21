using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;

namespace YasudaHaruto
{
    public enum RideStop { Title = 1, Bedroom, Voices, CatchBall, Hall, HallCrowd, Maestro, Doors, Wall, WallReturned, Result }

    /// <summary>上画面専用の移動窓口。シーン読み込み中も暗転とサーバー接続を維持する。</summary>
    public sealed partial class RideSceneFlow : MonoBehaviour
    {
        public const string Title = "Assets/YasudaHaruto/Scenes/Yasuda_Terminal.unity";
        public const string Game = "Assets/YasudaHaruto/Scenes/YasudaGameScene.unity";
        public const string Happyou = "Assets/Main/Main_Game_Scene_Happyou.unity";
        // BookNetworkServer の Awake からも参照されるため、OnEnable 前でも判定できる設定値を使う。
        private static RideCheckpoints s_checkpoints;

        private static RideCheckpoints Checkpoints(Scene scene)
        {
            if (s_checkpoints && s_checkpoints.gameObject.scene == scene && s_checkpoints.enabled &&
                s_checkpoints.gameObject.activeInHierarchy)
                return s_checkpoints;
            foreach (var entry in FindObjectsByType<RideCheckpoints>(FindObjectsSortMode.None))
                if (entry.gameObject.scene == scene && entry.enabled && entry.gameObject.activeInHierarchy)
                    return s_checkpoints = entry;
            return null;
        }

        public static bool IsPresentation(Scene scene)
        {
            var entry = Checkpoints(scene);
            return entry && entry.StartsAtTitle;
        }

        internal static bool UsesObservatory(Scene scene)
        {
            var entry = Checkpoints(scene);
            return entry && entry.UseObservatoryPresentation;
        }

        private const string Lobby = "Assets/YasudaHaruto/Scenes/BookServerLobby.unity";
        public static RideSceneFlow Instance { get; private set; }
        public RideStop? PendingStop { get; private set; }
        public bool StartsNewSession { get; private set; }
        private bool m_loading;
        private float m_black;
        private readonly List<ENCOUNTER_SPECIES> m_history = new();
        private InputAction m_jump;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            SceneManager.sceneLoaded -= OnLoaded;
            SceneManager.sceneLoaded += OnLoaded;
        }

        private static void OnLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.path != Lobby && scene.path != Title && !IsPresentation(scene)) return;
            if (Instance) return;
            Instance = new GameObject("上画面のシーン進行").AddComponent<RideSceneFlow>();
            DontDestroyOnLoad(Instance.gameObject);
        }

        private void OnEnable()
        {
            m_jump = new InputAction("上画面の区間選択", InputActionType.Button);
            for (int i = 0; i <= 9; i++) m_jump.AddBinding($"<Keyboard>/{i}");
            m_jump.AddBinding("<Keyboard>/minus");
            m_jump.performed += OnJump;
            m_jump.Enable();
        }

        private void OnDisable()
        {
            StopDigest();
            m_jump.performed -= OnJump;
            m_jump.Dispose();
        }

        private void OnJump(InputAction.CallbackContext input)
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != Title && scene.path != Lobby && !IsPresentation(scene)) return;
            if (m_digest) return;
            if ((m_atTitle || scene.path == Title) && input.control is KeyControl { keyCode: Key.Digit2 }) return;
            if (input.control is KeyControl key)
                Go(key.keyCode switch
                {
                    Key.Minus => RideStop.Result,
                    Key.Digit0 => RideStop.WallReturned,
                    _ => (RideStop)((int)key.keyCode - (int)Key.Digit1 + 1)
                });
        }

        public void Go(RideStop stop)
        {
            if (m_loading) return;
            m_history.Clear();
            var scene = SceneManager.GetActiveScene();
            bool presentation = IsPresentation(scene);
            if (presentation && m_atTitle && stop <= RideStop.Bedroom)
            {
                if (stop == RideStop.Bedroom) Depart();
                return;
            }
            m_atTitle = false;
            m_logoAlpha = 0;
            StartsNewSession = stop == RideStop.Bedroom || !presentation;
            if (!StartsNewSession && stop > RideStop.Bedroom)
                m_history.AddRange(EncounterDefeatRecord.DefeatOrder);
            PendingStop = stop == RideStop.Title ? null : stop;
            // 単独のロビー・旧タイトルから入る場合だけ既定の行き先を使う。
            string destination = presentation ? scene.path : scene.path == Lobby ? Happyou :
                stop == RideStop.Title ? Title : Game;
            StartCoroutine(Change(destination));
        }

        // Startの実行順をStageSplineと寝室の見回しの間に置いた受け側が一度だけ消費する。
        public void ConsumeStop()
        {
            PendingStop = null;
            foreach (var species in m_history) EncounterDefeatRecord.Record(species);
            m_history.Clear();
        }

        private static AsyncOperation Load(string path)
        {
            try
            {
#if UNITY_EDITOR
                if (!Application.CanStreamedLevelBeLoaded(path))
                    return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(path,
                        new LoadSceneParameters(LoadSceneMode.Single));
#endif
                return SceneManager.LoadSceneAsync(path);
            }
            catch (System.Exception error) { Debug.LogException(error); return null; }
        }

        private IEnumerator Change(string path)
        {
            m_loading = true;
            yield return Fade(1f);
            var load = Load(path);
            if (load != null) yield return load;
            else { PendingStop = null; m_history.Clear(); }
            yield return null;
            yield return Fade(0f);
            m_loading = false;
        }

        private IEnumerator Fade(float target)
        {
            while (m_black != target)
            {
                m_black = Mathf.MoveTowards(m_black, target, Time.unscaledDeltaTime / .45f);
                yield return null;
            }
        }

        private void OnGUI()
        {
            if (m_digest) { DrawDigest(); return; }
            DrawStation();
            if (m_black <= 0f) return;
            GUI.depth = -10000;
            var old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, m_black);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}
