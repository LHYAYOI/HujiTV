using UnityEngine;

namespace YasudaHaruto.Tutorial
{
    // Non-interactive overlay: all pointer events still reach the existing book canvas.
    internal static class LessonCaption
    {
        public static void Draw(string caption)
        {
            var style = new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true,
                fontSize = Mathf.Clamp(Screen.height / 32, 16, 38)
            };
            GUI.Box(new Rect(Screen.width * .06f, Screen.height * .025f,
                Screen.width * .88f, Screen.height * .115f), caption, style);
        }
    }
}
