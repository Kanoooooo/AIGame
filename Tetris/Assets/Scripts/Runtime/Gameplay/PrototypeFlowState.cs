namespace AIGame.Tetris
{
    public enum PrototypeFlowPhase
    {
        Lobby,
        Guide,
        RoundSetup,
        Battle,
        RoundResult,
        MatchResult
    }

    public enum PlayerDecisionType
    {
        None,
        ChoosePriorityCategory,
        ChooseFirstTurnForSelf,
        ChooseMap,
        ChooseLineup,
        ConfirmLineup
    }
}
