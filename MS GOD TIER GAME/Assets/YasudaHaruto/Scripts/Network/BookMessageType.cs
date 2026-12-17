//-----------------------------------------------
// BookMessageType.cs
// 制作日：2026/09/10
// 制作者：安田晴人
// 概要： Unity Transportを使用したクライアントとサーバー間の通信で使用するメッセージタイプの定義
//-----------------------------------------------
public enum BOOK_MESSAGE_TYPE : byte
{
    REGISTER_CONTROLLER,
    TEST_PING,
    TEST_PONG,
    CAST_MAGIC,
    ADD_PAGE,
    CURSOR_POSITION,
    // Reserved APPLY_OBSTACLE = 6,
    REGISTRATION_ACCEPTED = 7,
    REGISTRATION_REJECTED = 8,
    GAME_STARTED = 9,
    // Reserved APPLY_DIRT = 10,
    CAST_SELECTION = 11,
    GAME_SESSION = 12,
    LESSON_STATE = 13,
    LESSON_ACTION = 14,
    CAST_AIM = 15,
    TARGET_SELECTED = 16,
    TEMPORARY_INK = 17,
    GUIDE_RESULTS = 18,
}
