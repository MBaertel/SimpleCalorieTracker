using CalorieTracker.Domain.Tracking;

namespace CalorieTracker.Application.Common.Events;

public class WeightLogged(WeightEntry entry) : EventBase
{
    public WeightEntry Entry { get; } = entry;
}