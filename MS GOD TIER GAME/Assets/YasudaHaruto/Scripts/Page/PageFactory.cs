//-----------------------------------------------
// PageFactory.cs
// 制作日：2026/09/30
// 制作者：安田晴人
// 概要： ページインスタンスを生成するファクトリークラス
//-----------------------------------------------
public class PageFactory
{
    internal bool PracticeAiming { get; set; }
    internal bool RuneOnRight { get; set; }
    private readonly RuneTraceController m_runeTraceController;
    private readonly BookInputController m_inputController;
    private readonly BookNetworkService m_networkService;


    public PageFactory(
        RuneTraceController runeTraceController, BookInputController inputController, BookNetworkService networkService)
    {
        m_runeTraceController = runeTraceController;
        m_inputController = inputController;
        m_networkService = networkService;
    }


    public PageInstance Create(PageData data)
    {
        if (data == null)
        {
            return null;
        }

        IPageCommand command = CreateCommand(data.Action);
        IPageInteraction interaction = CreateInteraction(data.Interaction, data.Action, command);
        return new PageInstance(data, interaction);
    }


    private IPageCommand CreateCommand(PageActionData data)
    {
        if (data == null)
        {
            return null;
        }

        switch (data.Type)
        {
            case PAGE_ACTION_TYPE.CAST_MAGIC:

                if (data.MagicData == null)
                {
                    return null;
                }

                return new CastMagicCommand(data.MagicData.MagicId, m_networkService);

            case PAGE_ACTION_TYPE.NONE:
            default:
                return null;
        }
    }


    private IPageInteraction CreateInteraction(PageInteractionData data, PageActionData action, IPageCommand command)
    {
        if (data == null)
        {
            return null;
        }

        switch (data.Type)
        {
            case PAGE_INTERACTION_TYPE.RUNE_TRACE:
                if (data.RuneData == null || action == null || action.Type != PAGE_ACTION_TYPE.CAST_MAGIC || action.MagicData == null || command is not ICastMagicCommand castCommand)
                {
                    return null;
                }

                // Instant spells use the upper arrow as confirmation without selecting a world target.
                var aim = PracticeAiming ? MAGIC_AIM_TYPE.THREE_DIRECTIONS : action.MagicData.CastType == MAGIC_CAST_TYPE.INSTANT ? MAGIC_AIM_TYPE.IN_PLACE : action.MagicData.AimType;
                return new RuneTraceInteraction(data.RuneData, m_runeTraceController, m_inputController, castCommand, aim);

            case PAGE_INTERACTION_TYPE.NONE:
            default:
                return null;
        }
    }
}
