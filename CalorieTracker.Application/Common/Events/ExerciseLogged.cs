using CalorieTracker.Domain.Tracking;

namespace CalorieTracker.Application.Common.Events;

public class ExerciseLogged(ExerciseEntry entry) : EventBase
{
    public ExerciseEntry Entry { get; } = entry;
}