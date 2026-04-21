
using ApplicationServices.EventRouting.Types;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ApplicationServices.EventRouting.Services
{
    public interface IEventBus
    {
        void Subscribe<TEvent>(Func<TEvent, Task> handler)
            where TEvent : IEvent;

        Task PublishAsync<TEvent>(TEvent evt)
            where TEvent : IEvent;
    }
}
