using System;
using UnityEngine;

namespace YasudaHaruto.Tutorial
{
    // PC・タブレット間で送る値。既存の値は固定し、新しい段階は末尾に足す。
    public enum LESSON_STEP : byte
    {
        NONE = 0, BOARD = 1, APPROACH = 2, TURN_RIGHT = 3, TURN_LEFT = 4,
        ENCOUNTER = 5, BALL_PAGE = 6, BALL_CAST = 7, SECOND_ENCOUNTER = 8,
        IMMUNE = 9, GUIDE_PAGE = 10, FIRE_PAGE = 11, FIRE_CAST = 12, ENTER_BOOK = 13
    }

    /// <summary>PCの舞台と2台の本が参照する教材。セリフ・自動演出の尺・教材ページをまとめる。</summary>
    public sealed class RideLesson : ScriptableObject
    {
        [Serializable]
        private struct Cue
        {
            public LESSON_STEP Step;
            [TextArea] public string Caption;
            [Tooltip("自動演出の秒数。攻略ページでは図鑑役が開いてから読む時間。操作待ちの段階では使用しない。")]
            [Min(0f)] public float Seconds;
        }

        [Header("役割別の本で練習に使うページ")]
        public PageData Ball;
        public PageData Fire;
        public PageData Guide;
        [Header("乗車デモ・練習の舞台")]
        public GameObject GhostModel;
        public GameObject WagonModel;
        public RuntimeAnimatorController Idle;
        [SerializeField] private Cue[] m_cues;

        // Inspectorで並べ替えても、通信の段階番号と字幕の対応が変わらないようにする。
        private Cue Find(LESSON_STEP step)
        {
            foreach (var cue in m_cues)
                if (cue.Step == step) return cue;
            return default;
        }

        public string Caption(LESSON_STEP step) => Find(step).Caption ?? step.ToString();
        public float Duration(LESSON_STEP step) => Mathf.Max(.01f, Find(step).Seconds);
        public static bool IsCastStep(LESSON_STEP step) =>
            step == LESSON_STEP.BALL_CAST || step == LESSON_STEP.IMMUNE || step == LESSON_STEP.FIRE_CAST;

        public static bool IsResponsible(LESSON_STEP step, PLAYER_SLOT player)
        {
            if (step == LESSON_STEP.GUIDE_PAGE) return !BookRoles.IsSpell(player);
            if (IsCastStep(step) || step == LESSON_STEP.BALL_PAGE || step == LESSON_STEP.FIRE_PAGE)
                return BookRoles.IsSpell(player);
            return true;
        }

        public static RideLesson Load() => Resources.Load<RideLesson>("RideLesson");
    }
}
