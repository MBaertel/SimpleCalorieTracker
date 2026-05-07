namespace CalorieTracker.Application.Common;

public interface IEventBus
{
    void Subscribe<TEvent>(Func<TEvent, Task> handler)
        where TEvent : IEvent;

    Task PublishAsync<TEvent>(TEvent evt, CancellationToken ct = default)
        where TEvent : IEvent;
}