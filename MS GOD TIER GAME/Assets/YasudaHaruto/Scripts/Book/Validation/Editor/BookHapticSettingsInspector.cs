using System.Text;
using UnityEditor;
using UnityEditor.Networking.PlayerConnection;
using UnityEngine;

[CustomEditor(typeof(BookHapticSettings))]
internal sealed class BookHapticSettingsInspector : Editor
{
    private void OnEnable() => EditorConnection.instance.Initialize();

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        EditorGUILayout.Space();
        var connection = EditorConnection.instance;
        using (new EditorGUI.DisabledScope(connection.ConnectedPlayers.Count == 0))
        {
            if (GUILayout.Button("接続中の開発ビルドに反映"))
            {
                byte[] data = Encoding.UTF8.GetBytes(JsonUtility.ToJson(target));
                connection.Send(BookHapticSettings.TuningMessage, data);
            }
        }
        EditorGUILayout.HelpBox("Android の Development Build を Player Connection で接続すると、再ビルドせずに次の操作から試せます。", MessageType.Info);
    }
}
