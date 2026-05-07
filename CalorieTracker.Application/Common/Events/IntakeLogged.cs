using CalorieTracker.Domain.Tracking;

namespace CalorieTracker.Application.Common.Events;

public class IntakeLogged(IntakeEntry entry) : EventBase
{
    public IntakeEntry Entry { get; } = entry;
}