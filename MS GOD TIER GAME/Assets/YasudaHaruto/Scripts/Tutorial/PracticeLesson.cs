using UnityEngine;

namespace YasudaHaruto.Tutorial
{
    // 既存のデモ用 LESSON_STEP と重複しない通信値。順序はページの解放順でもある。
    public enum PRACTICE_STEP : byte
    {
        READY = 32, BALL, RESIST, GUIDE, WEAKNESS, DOOR, EXIT,
        // 旧練習室と別の通信範囲。従来のシーンは以前の順序を使う。
        CAVE = 40, HAND, COVER, MENU, TARGET, READ, HIT, STORY
    }

    /// <summary>上画面と本で同じページ資産を参照する。ページIDと魔法IDは別なので区別する。</summary>
    public sealed class PracticeLesson : ScriptableObject
    {
        [Header("練習で使うページ")]
        public PageData Ball, Ghost, Smell, Open;

        [Header("暗闇の練習・上画面と本")]
        public string RightHand = "右利き";
        public string LeftHand = "左利き";
        public string Choose = "ルーンを書く手をえらぼう";
        public string Cover = "表紙を左にめくって、本を開こう";
        public string Jump = "右上のメニューから「ボールを投げる」にジャンプしよう";
        public string Shoot = "好きなジュモンを自分の的に当てよう";
        public string Read = "左上のしおりからオバケ大全を開いて、青いゴーストの弱点を調べよう";
        public string Return = "ジュモン大全にもどって、青いゴーストの苦手な魔法を当てよう";
        public string[] StoryLines = { "お母さんとけんかをした男の子。", "だいじな花びんを割ってしまって……", "泣いて、", "泣いて、泣いて……", "そして、眠りました。", "そして……", "目を覚ますと……" };
        [Min(5)] public float StorySeconds = 15;
        public static bool IsCave(byte step) => step >= (byte)PRACTICE_STEP.CAVE && step <= (byte)PRACTICE_STEP.STORY;

        [Header("乗車画面・上部の見出し")]
        [InspectorName("導入"), TextArea(1, 3)] public string Welcome = "ようこそ！　ふたりで魔法を練習しよう";
        [InspectorName("赤白の的"), TextArea(1, 3)] public string First = "ボールのルーンをなぞって、自分の的に当てよう！";
        [InspectorName("ゴーストの的"), TextArea(1, 3)] public string Again = "青いお化けだ！　もう一度ボールを当ててみよう";
        [InspectorName("大全を開く"), TextArea(1, 3)] public string Hint = "効かないみたい…　左上の栞からオバケ大全を開こう";
        [InspectorName("弱点を狙う"), TextArea(1, 3)] public string Solve = "ジュモン大全に戻って、青いお化けの苦手な魔法を当てよう";
        [InspectorName("扉を開ける"), TextArea(1, 3)] public string Door = "最後は「開ける」を真ん中の扉に当てよう！";
        [InspectorName("寝室へ出発"), TextArea(1, 3)] public string Exit = "おみごと！　いってらっしゃい！";

        [System.Serializable]
        public sealed class SeatsText
        {
            [InspectorName("P1 の接頭辞"), TextArea(1, 3)] public string LeftPrefix = "P1　";
            [InspectorName("P2 の接頭辞"), TextArea(1, 3)] public string RightPrefix = "P2　";
            [InspectorName("導入"), TextArea(1, 3)] public string OpenBook = "本を開こう";
            [InspectorName("左の的"), TextArea(1, 3)] public string LeftTarget = "左の的";
            [InspectorName("右の的"), TextArea(1, 3)] public string RightTarget = "右の的";
            [InspectorName("大全を開く"), TextArea(1, 3)] public string OpenGuide = "左上の栞をタップ";
            [InspectorName("扉を開ける"), TextArea(1, 3)] public string Door = "上へ　開ける";
            [InspectorName("達成"), TextArea(1, 3)] public string Done = "できた！";
        }

        [InspectorName("乗車画面・席別の案内")] public SeatsText Seats = new();

        [System.Serializable]
        public sealed class FeedbackText
        {
            [InspectorName("左に誘導"), TextArea(1, 3)] public string AimLeft = "左の矢印を使おう";
            [InspectorName("右に誘導"), TextArea(1, 3)] public string AimRight = "右の矢印を使おう";
            [InspectorName("上に誘導"), TextArea(1, 3)] public string AimUp = "上の矢印を使おう";
            [InspectorName("魔法が違う"), TextArea(1, 3)] public string WrongSpell = "別の魔法を試そう";
            [InspectorName("ボールが効かない"), TextArea(1, 3)] public string Resisted = "効かない…！";
        }

        [InspectorName("乗車画面・着弾時の反応")] public FeedbackText Feedback = new();

        [System.Serializable]
        public sealed class TabletText
        {
            [InspectorName("ルーンを描く"), TextArea(1, 3)] public string Trace = "ルーンの線を端からなぞろう";
            [InspectorName("左に発射"), TextArea(1, 3)] public string CastLeft = "完成したルーンを左の矢印まで動かして離そう";
            [InspectorName("右に発射"), TextArea(1, 3)] public string CastRight = "完成したルーンを右の矢印まで動かして離そう";
            [InspectorName("上に発射"), TextArea(1, 3)] public string CastUp = "完成したルーンを上の矢印まで動かして離そう";
            [InspectorName("大全を開く"), TextArea(1, 3)] public string OpenGuide = "左上の紫の栞からオバケ大全を開こう";
            [InspectorName("弱点を読む"), TextArea(1, 3)] public string ReadHint = "青いお化けのヒントを読もう";
            [InspectorName("呪文に戻る"), TextArea(1, 3)] public string BackToSpells = "左上のオレンジの栞からジュモン大全に戻ろう";
            [InspectorName("においを探す"), TextArea(1, 3)] public string FindSmell = "ページをめくって「におい」を探そう";
            [InspectorName("開けるを探す"), TextArea(1, 3)] public string FindOpen = "「開ける」のページにめくろう";
            [InspectorName("達成"), TextArea(1, 3)] public string Done = "できた！";
        }

        [InspectorName("本・操作案内")] public TabletText Tablet = new();

        [Header("進行時間（秒）")]
        [Min(.1f)] public float IntroSeconds = 2.8f;
        [Min(.1f)] public float ReadSeconds = 3f;

        public static bool IsPractice(byte step) => IsCave(step) || step >= (byte)PRACTICE_STEP.READY && step <= (byte)PRACTICE_STEP.EXIT;
        public static PracticeLesson Load() => Resources.Load<PracticeLesson>("PracticeLesson");

        // 空欄の案内では席番号だけが残らないよう、行ごと隠す。
        public string SeatPrompt(PRACTICE_STEP step, bool left, bool done, string feedback)
        {
            string prompt = feedback ?? (done ? Seats.Done : step switch
            {
                PRACTICE_STEP.READY => Seats.OpenBook,
                PRACTICE_STEP.GUIDE => Seats.OpenGuide,
                PRACTICE_STEP.DOOR => Seats.Door,
                _ => left ? Seats.LeftTarget : Seats.RightTarget
            });
            if (string.IsNullOrWhiteSpace(prompt)) return null;
            return (left ? Seats.LeftPrefix : Seats.RightPrefix) + prompt;
        }

        // ページを探す案内を優先し、正しいページでは記入と発射の状態を見分ける。
        public string BookPrompt(PRACTICE_STEP step, PageData page, bool done, bool awaitingCast, PLAYER_SLOT seat)
        {
            if (step == PRACTICE_STEP.READY || step == PRACTICE_STEP.EXIT) return null;
            if (done) return step == PRACTICE_STEP.GUIDE ? Tablet.ReadHint : Tablet.Done;
            if (step == PRACTICE_STEP.GUIDE) return page == Ghost ? Tablet.ReadHint : Tablet.OpenGuide;
            if (page == Ghost) return Tablet.BackToSpells;
            if (step == PRACTICE_STEP.DOOR && page != Open) return Tablet.FindOpen;
            if (step == PRACTICE_STEP.WEAKNESS && page != Smell) return Tablet.FindSmell;
            if (!awaitingCast) return Tablet.Trace;
            if (step == PRACTICE_STEP.DOOR) return Tablet.CastUp;
            return seat == PLAYER_SLOT.PLAYER1 ? Tablet.CastLeft : Tablet.CastRight;
        }

        public string Caption(PRACTICE_STEP step) => step switch
        {
            PRACTICE_STEP.CAVE => null,
            PRACTICE_STEP.HAND => Choose,
            PRACTICE_STEP.COVER => Cover,
            PRACTICE_STEP.MENU => Jump,
            PRACTICE_STEP.TARGET => Shoot,
            PRACTICE_STEP.READ => Read,
            PRACTICE_STEP.HIT => Return,
            PRACTICE_STEP.STORY => null,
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
