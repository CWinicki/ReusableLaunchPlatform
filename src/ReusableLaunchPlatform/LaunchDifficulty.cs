using ReusableLaunchPlatform.Core;

namespace ReusableLaunchPlatform
{
    /// <summary>
    /// The optional rules in the game's difficulty settings, stored per save. All are off unless
    /// the player turns them up.
    /// </summary>
    public class LaunchDifficulty : GameParameters.CustomParameterNode
    {
        public override string Title => "Automated launches";
        public override string Section => "Reusable Launch Platform";
        public override string DisplaySection => "Reusable Launch Platform";
        public override int SectionOrder => 1;
        public override GameParameters.GameMode GameMode => GameParameters.GameMode.ANY;
        public override bool HasPresets => false;

        [GameParameters.CustomFloatParameterUI("Launch price premium (%)", minValue = 0, maxValue = 100, stepCount = 201,
            displayFormat = "N1", addTextField = true, toolTip = "Added to the launch price of each delivery. Try 20 to 50.")]
        public float premium = 0;

        [GameParameters.CustomFloatParameterUI("Launch failure chance (%)", minValue = 0, maxValue = 20, stepCount = 201,
            displayFormat = "N1", addTextField = true, 
            toolTip = "The delivery and its price are lost, but the crew return safely. Try 5 to 10.")]
        public float failureChance = 0;

        [GameParameters.CustomFloatParameterUI("Catastrophic failure chance (%)", minValue = 0, maxValue = 10, stepCount = 101,
            displayFormat = "N1", addTextField = true, 
            toolTip = "Everyone aboard is killed. Added on top of the failure chance. Try 1 to 5.")]
        public float catastropheChance = 0;

        [GameParameters.CustomParameterUI("Routes become more reliable",
            toolTip = "Each successful delivery lowers that route's chances of failure.")]
        public bool improves = true;

        [GameParameters.CustomFloatParameterUI("Improvement per delivery (%)", minValue = 1, maxValue = 25, stepCount = 49,
            displayFormat = "N1", addTextField = true, 
            toolTip = "Share of the remaining risk removed each time, down to a quarter of the starting risk.")]
        public float improvement = 10;

        internal static LaunchDifficulty Current =>
            HighLogic.CurrentGame?.Parameters.CustomParams<LaunchDifficulty>() ?? new LaunchDifficulty();

        internal double PriceMultiplier => 1 + premium / 100.0;

        internal double FailureOdds(int successes) => Odds(failureChance, successes);

        internal double CatastropheOdds(int successes) => Odds(catastropheChance, successes);

        private double Odds(float percent, int successes) =>
            Reliability.Odds(percent / 100.0, successes, improves ? improvement / 100.0 : 0);
    }
}
