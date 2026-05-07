using System.Collections.Concurrent;

namespace CalorieTracker.Application.Common;

public class AsyncEventBus : IEventBus
{
    private readonly ConcurrentDictionary<Type, List<Func<IEvent, Task>>> _handlers = new();

    public async Task PublishAsync<TEvent>(TEvent evt, CancellationToken ct = default)
        where TEvent : IEvent
    {
        if (!_handlers.TryGetValue(typeof(TEvent), out var handlers))
            return;

        List<Func<IEvent, Task>> snapshot;
        lock (handlers)
            snapshot = handlers.ToList();

        await Task.WhenAll(snapshot.Select(h => h(evt)));
    }

    public void Subscribe<TEvent>(Func<TEvent, Task> handler) where TEvent : IEvent
    {
        var handlers = _handlers.GetOrAdd(typeof(TEvent), _ => new List<Func<IEvent, Task>>());
        lock (handlers)
            handlers.Add(e => handler((TEvent)e));
    }
}