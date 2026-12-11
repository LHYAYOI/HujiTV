using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;

namespace YasudaHaruto
{
    public enum RideStop { Title = 1, Bedroom, CatchBall, Maestro, Doors, Wall, Result }

    /// <summary>上画面専用の移動窓口。シーン読み込み中も暗転とサーバー接続を維持する。</summary>
    public sealed class RideSceneFlow : MonoBehaviour
    {
        public const string Title = "Assets/YasudaHaruto/Scenes/Yasuda_Terminal.unity";
        public const string Game = "Assets/YasudaHaruto/Scenes/Yasuda_GameScene.unity";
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
            if (scene.path != Lobby && scene.path != Title && scene.path != Game) return;
            if (Instance) return;
            Instance = new GameObject("上画面のシーン進行").AddComponent<RideSceneFlow>();
            DontDestroyOnLoad(Instance.gameObject);
        }

        private void OnEnable()
        {
            m_jump = new InputAction("上画面の区間選択", InputActionType.Button);
            for (int i = 1; i <= 7; i++) m_jump.AddBinding($"<Keyboard>/{i}");
            m_jump.performed += OnJump;
            m_jump.Enable();
        }

        private void OnDisable()
        {
            m_jump.performed -= OnJump;
            m_jump.Dispose();
        }

        private void OnJump(InputAction.CallbackContext input)
        {
            string scene = SceneManager.GetActiveScene().path;
            if (scene != Title && scene != Game && scene != Lobby) return;
            if (input.control is KeyControl key)
                Go((RideStop)((int)key.keyCode - (int)Key.Digit1 + 1));
        }

        public void Go(RideStop stop)
        {
            if (m_loading) return;
            m_history.Clear();
            StartsNewSession = stop == RideStop.Bedroom || SceneManager.GetActiveScene().path != Game;
            if (!StartsNewSession && stop > RideStop.Bedroom)
                m_history.AddRange(EncounterDefeatRecord.DefeatOrder);
            PendingStop = stop == RideStop.Title ? null : stop;
            StartCoroutine(Change(stop == RideStop.Title ? Title : Game));
        }

        // Startの実行順をStageSplineと寝室の見回しの間に置いた受け側が一度だけ消費する。
        public void ConsumeStop()
        {
            PendingStop = null;
            foreach (var species in m_history) EncounterDefeatRecord.Record(species);
            m_history.Clear();
        }

        private IEnumerator Change(string path)
        {
            m_loading = true;
            yield return Fade(1f);
            AsyncOperation load = null;
            try
            {
#if UNITY_EDITOR
                if (!Application.CanStreamedLevelBeLoaded(path))
                    load = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(path,
                        new LoadSceneParameters(LoadSceneMode.Single));
                else
#endif
                    load = SceneManager.LoadSceneAsync(path);
            }
            catch (System.Exception error) { Debug.LogException(error); }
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
            if (m_black <= 0f) return;
            GUI.depth = -10000;
            var old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, m_black);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}
