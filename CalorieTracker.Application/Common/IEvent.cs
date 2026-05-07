namespace CalorieTracker.Application.Common;

public interface IEvent
{
    Guid Id { get; }
}

public abstract class EventBase : IEvent
{
    public Guid Id { get; } = Guid.NewGuid();
}