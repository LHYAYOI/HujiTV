using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace YasudaHaruto.Tutorial.Editor
{
    /// <summary>通常の移動処理を呼び出す専用窓。ゲーム中のキーボード入力は占有しない。</summary>
    public sealed class RideChapterWindow : EditorWindow
    {
        private Vector2 m_scroll;
        private static readonly string[] Seats = { "2人", "P1 のみ", "P2 のみ" };

        private static readonly string[] Stops = { "利き手", "本を開く", "ページジャンプ", "自由な魔法", "弱点を調べる", "絵本導入" };

        [MenuItem("Tools/YasudaHaruto/Ride Chapters")]
        private static void Open() => GetWindow<RideChapterWindow>("チャプター移動");

        private void OnInspectorUpdate() => Repaint();

        private void OnGUI()
        {
            var flow = RideSceneFlow.Instance;
            var scene = SceneManager.GetActiveScene();
            if (!Application.isPlaying || !flow || !RideSceneFlow.IsPresentation(scene))
            {
                EditorGUILayout.HelpBox("YasudaGameScene を再生してください。", MessageType.Info);
                return;
            }

            m_scroll = EditorGUILayout.BeginScrollView(m_scroll);
            using (new EditorGUI.DisabledScope(!flow.CanJump))
            {
                Jump("タイトル", RideStop.Title);
                if (scene.path == RideSceneFlow.Game)
                {
                    int mode = EditorGUILayout.Popup("次の練習の参加者", flow.PracticePlayers % 3, Seats);
                    flow.PracticePlayers = mode == 0 ? 3 : mode;
                    flow.PracticeStart = 1 + EditorGUILayout.Popup("練習の開始地点", flow.PracticeStart - 1, Stops);
                    if (GUILayout.Button("チュートリアル", GUILayout.Height(26)))
                        flow.JumpTo(RideStop.Title, true);
                    var room = flow.ActivePractice;
                    if (room)
                    {
                        GUILayout.Label($"練習中   {room.Step}");
                        using (new EditorGUILayout.HorizontalScope())
                        {
                            Test(room, PLAYER_SLOT.PLAYER1);
                            Test(room, PLAYER_SLOT.PLAYER2);
                        }
                    }
                }

                EditorGUILayout.Space();
                Jump("寝室・冒頭", RideStop.Bedroom);
                Jump("寝室・話し声", RideStop.Voices);
                Jump("寝室・キャッチボール", RideStop.CatchBall);
                Jump("廊下・入口", RideStop.Hall);
                Jump("廊下・群れ", RideStop.HallCrowd);
                Jump("オバケマエストロ", RideStop.Maestro);
                Jump("ドア選択", RideStop.Doors);
                Jump("迫るカベ", RideStop.Wall);
                Jump("迫るカベ・後退後", RideStop.WallReturned);
                Jump("リザルト", RideStop.Result);
            }
            EditorGUILayout.EndScrollView();

            void Jump(string label, RideStop stop)
            {
                if (GUILayout.Button(label, GUILayout.Height(26))) flow.JumpTo(stop);
            }
        }

        // タブレットがなくても、達成フラグを直接書き換えずに各席の判定を試せる。
        private static void Test(PracticeRoom room, PLAYER_SLOT seat)
        {
            int bit = (int)seat;
            if ((room.Players & bit) == 0 || (room.Completed & bit) != 0 ||
                room.Step == PRACTICE_STEP.READY || room.Step == PRACTICE_STEP.EXIT) return;
            if (room.Ride.Moving || room.Step == PRACTICE_STEP.STORY || room.Step == PRACTICE_STEP.CAVE) return;
            bool guide = room.Step == PRACTICE_STEP.GUIDE || (room.Story && !room.Shooting);
            if (!GUILayout.Button($"P{bit} " + (guide ? "操作テスト" : "命中テスト"))) return;
            if (guide)
            {
                room.TryRead(seat);
                return;
            }

            bool door = room.Step == PRACTICE_STEP.DOOR;
            var page = door ? room.Lesson.Open :
                (room.Step == PRACTICE_STEP.WEAKNESS || room.Step == PRACTICE_STEP.HIT) ? room.Lesson.Smell : room.Lesson.Ball;
            room.TryShot(seat, page.Action.MagicData.MagicId, door ? MAGIC_CAST_DIRECTION.CENTER :
                bit == 1 ? MAGIC_CAST_DIRECTION.LEFT : MAGIC_CAST_DIRECTION.RIGHT);
        }
    }
}
