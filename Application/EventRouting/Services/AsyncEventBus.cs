using ApplicationServices.EventRouting.Types;
using System.Collections.Concurrent;

namespace ApplicationServices.EventRouting.Services
{
    public class AsyncEventBus : IEventBus
    {
        private readonly ConcurrentDictionary<Type, List<Func<IEvent, Task>>> _handlers
            = new();
        public async Task PublishAsync<TEvent>(TEvent evt) where TEvent : IEvent
        {
            if (!_handlers.TryGetValue(typeof(TEvent), out var handlers))
                return;

            List<Func<IEvent, Task>> snapshot;

            lock (handlers)
            {
                snapshot = handlers.ToList();
            }

            var tasks = snapshot.Select(h => h(evt));
            await Task.WhenAll(tasks);
        }

        public void Subscribe<TEvent>(Func<TEvent, Task> handler) where TEvent : IEvent
        {
            var handlers = _handlers.GetOrAdd(typeof(TEvent), _ => new List<Func<IEvent, Task>>());

            lock(handlers)
            {
                handlers.Add(e => handler((TEvent)e));
            }
        }
    }
}
