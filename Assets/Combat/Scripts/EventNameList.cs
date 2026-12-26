
namespace GameUtility
{
    public static class EventNames
    {
        // UI Events
        public const string ResourceUIUpdate = "ResourceUIUpdate";
        public const string UnitClicked = "UnitClicked";
        public const string CancelClicked = "CancelClicked";
        public const string CancelBtnSetup = "CancelBtnSetup";
        public const string RequestResourceUpdate = "RequestResourceUpdate";
        public const string RequestTarget = "RequestTarget";
        public const string EndTurn = "EndTurn";
        public const string Confirm = "Confirm";
        public const string EndTurnSetup = "EndTurnSetup";
        public const string ConfirmBtnSetup = "ConfirmBtnSetup";
        public const string ToggleRightSideBtn = "ToggleRightSideBtn";
        public const string ToggleLeftSideBtn = "ToggleLeftSideBtn";
        public const string AcquireSideButtonLock = "AcquireSideButtonLock";
        public const string ReleaseSideButtonLock = "ReleaseSideButtonLock";
        // Gameplay Events
        public const string BeforeDamageTaken = "BeforeDamageTaken";
        public const string AfterDamageTaken = "AfterDamageTaken";
        public const string BeforeHealingApplied = "BeforeHealingApplied";
        public const string AfterHealingApplied = "AfterHealingApplied";
        public const string BeforeStatusApplied = "BeforeStatusApplied";
        public const string AfterStatusApplied = "AfterStatusApplied";
        public const string BeforeTurnStart = "BeforeTurnStart";
        public const string AfterTurnStart = "AfterTurnStart";
        public const string BeforeTurnEnd = "BeforeTurnEnd";
        public const string AfterTurnEnd = "AfterTurnEnd";
        public const string BeforeSkillActivate = "BeforeSkillActivate";
        public const string AfterSkillActivate = "AfterSkillActivate";
        public const string BeforeResourceGain = "BeforeResourceGain";
        public const string AfterResourceGain = "AfterResourceGain";
        public const string BeforeUnitAttack = "BeforeUnitAttack";
        public const string AfterUnitAttack = "AfterUnitAttack";
        public const string BeforeUnitDeath = "BeforeUnitDeath";
        public const string AfterUnitDeath = "AfterUnitDeath";
        public const string BeforeResourceUpdate = "BeforeResourceUpdate";
        public const string AfterResourceUpdate = "AfterResourceUpdate";
        // Dice Events
        public const string SetUpDice = "SetUpDice";
        public const string LaunchDice = "LaunchDice";
        public const string BeforeDiceRoll = "BeforeDiceRoll";
        public const string BeforeResourceDiceRoll = "BeforeResourceDiceRoll";
        public const string AfterDiceRoll = "AfterDiceRoll";
        public const string AfterResourceDiceRoll = "AfterResourceDiceRoll";
        public const string EnableDiceLaunch = "EnableDiceLaunch";
        public const string DisableDiceLaunch = "DisableDiceLaunch";
        // Map Events
        public const string TraversalRollCompleted = "TraversalRollCompleted";
        public const string MapCombatRequested = "MapCombatRequested";
    }
}
