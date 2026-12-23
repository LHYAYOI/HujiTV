using UnityEngine;

namespace YasudaHaruto.Tutorial
{
    // 既存のデモ用 LESSON_STEP と重複しない通信値。順序はページの解放順でもある。
    public enum PRACTICE_STEP : byte
    {
        READY = 32, BALL, RESIST, GUIDE, WEAKNESS, DOOR, EXIT
    }

    /// <summary>上画面と本で同じページ資産を参照する。ページIDと魔法IDは別なので区別する。</summary>
    public sealed class PracticeLesson : ScriptableObject
    {
        public PageData Ball, Ghost, Smell, Open;
        [TextArea] public string Welcome = "ようこそ！　ふたりで魔法を練習しよう";
        [TextArea] public string First = "ボールのルーンをなぞって、自分の的に当てよう！";
        [TextArea] public string Again = "青いお化けだ！　もう一度ボールを当ててみよう";
        [TextArea] public string Hint = "効かないみたい…　左上の栞からオバケ大全を開こう";
        [TextArea] public string Solve = "ジュモン大全に戻って、青いお化けの苦手な魔法を当てよう";
        [TextArea] public string Door = "最後は「開ける」を真ん中の扉に当てよう！";
        [TextArea] public string Exit = "おみごと！　いってらっしゃい！";
        [Min(.1f)] public float IntroSeconds = 2.8f;
        [Min(.1f)] public float ReadSeconds = 3f;

        public static bool IsPractice(byte step) => step >= (byte)PRACTICE_STEP.READY && step <= (byte)PRACTICE_STEP.EXIT;
        public static PracticeLesson Load() => Resources.Load<PracticeLesson>("PracticeLesson");

        public string Caption(PRACTICE_STEP step) => step switch
        {
            PRACTICE_STEP.READY => Welcome,
            PRACTICE_STEP.BALL => First,
            PRACTICE_STEP.RESIST => Again,
            PRACTICE_STEP.GUIDE => Hint,
            PRACTICE_STEP.WEAKNESS => Solve,
            PRACTICE_STEP.DOOR => Door,
            _ => Exit
        };
    }
}
