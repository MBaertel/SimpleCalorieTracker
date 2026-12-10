using ApplicationServices.EventRouting.Types;
using Domain.Tracking;

namespace ApplicationServices.EventRouting.Events.PlanEvents
{
    /// <summary>Who changed the targets.</summary>
    public enum ChangeSource
    {
        /// <summary>The setup wizard applied a plan.</summary>
        Wizard,
        /// <summary>The plan recalculated itself (e.g. after a weigh-in).</summary>
        Auto,
        /// <summary>The user set a target by hand.</summary>
        Manual,
        /// <summary>The in-app assistant changed it on the user's behalf.</summary>
        Assistant,
    }

    /// <summary>The user's targets (or the plan behind them) changed.</summary>
    public class GoalsChanged : EventBase
    {
        public UserGoals Goals { get; }
        public ChangeSource Source { get; }

        public GoalsChanged(UserGoals goals, ChangeSource source)
        {
            Goals = goals;
            Source = source;
        }
    }
}
