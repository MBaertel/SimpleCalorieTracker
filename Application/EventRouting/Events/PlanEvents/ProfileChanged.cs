using ApplicationServices.EventRouting.Types;
using Domain.Health;

namespace ApplicationServices.EventRouting.Events.PlanEvents
{
    /// <summary>The health profile was saved (plan settings, check-ins, reminders).</summary>
    public class ProfileChanged : EventBase
    {
        public HealthProfile Profile { get; }

        public ProfileChanged(HealthProfile profile) => Profile = profile;
    }
}
