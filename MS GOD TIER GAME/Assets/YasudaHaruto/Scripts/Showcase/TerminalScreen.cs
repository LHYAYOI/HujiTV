using UnityEngine;

namespace YasudaHaruto
{
    /// <summary>帰還時と同じ停車位置から、ホームと線路を見渡すタイトル画面。</summary>
    public sealed class TerminalScreen : MonoBehaviour
    {
        private GUIStyle m_heading;
        private GUIStyle m_action;
        private Font m_font;

        private void Start()
        {
            var platform = FindFirstObjectByType<TerminalTrack>();
            var eye = Camera.main.transform;
            eye.position = platform.Berth + platform.transform.up * 1.7f;
            eye.LookAt(platform.transform.TransformPoint(new Vector3(.01f, 1.6f, 4.71f)), platform.transform.up);
        }

        private void OnGUI()
        {
            var flow = RideSceneFlow.Instance;
            if (!flow) return;
            if (m_heading == null)
            {
                m_font = Font.CreateDynamicFontFromOSFont(new[] { "Yu Mincho", "Meiryo", "Arial" }, 40);
                m_heading = new GUIStyle(GUI.skin.label) { font = m_font, alignment = TextAnchor.MiddleCenter };
                m_action = new GUIStyle(GUI.skin.button) { font = m_font };
            }
            float unit = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            m_heading.fontSize = Mathf.RoundToInt(54 * unit);
            m_action.fontSize = Mathf.RoundToInt(25 * unit);
            float y = Screen.height * .84f;
            Color previous = GUI.color;
            GUI.color = new Color(.055f, .042f, .085f, .87f);
            GUI.DrawTexture(new Rect(0, y - 92 * unit, Screen.width, Screen.height - y + 92 * unit),
                Texture2D.whiteTexture);
            GUI.color = previous;
            GUI.Label(new Rect(0, y - 85 * unit, Screen.width, 75 * unit),
                "わんすあぽんあライド", m_heading);
            if (GUI.Button(new Rect((Screen.width - 300 * unit) / 2, y, 300 * unit, 60 * unit),
                "出発する", m_action))
                flow.Go(RideStop.Bedroom);
        }

        private void OnDestroy() { if (m_font) Destroy(m_font); }
    }
}
