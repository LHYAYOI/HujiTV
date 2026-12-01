//-----------------------------------------------
// PlayerSlot.cs
// 制作日：2026/09/15
// 制作者：安田晴人
// 概要：プレイヤーのスロットを表す列挙型
//-----------------------------------------------
public enum PLAYER_SLOT : byte
{
    NONE = 0,

    PLAYER1 = 1,
    PLAYER2 = 2,
}

// Keep the assignment in one place for the lobby, inventory and tutorial.
public static class BookRoles
{
    public const PLAYER_SLOT SpellSlot = PLAYER_SLOT.PLAYER1;
    public static bool IsSpell(PLAYER_SLOT slot) => slot == SpellSlot;
}
