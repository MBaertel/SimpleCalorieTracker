using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Infrastructure.EventRouting.Types
{
    public interface IEvent
    {
        public Guid Id { get; }
    }

    public abstract class Event : IEvent
    {
        public Guid Id { get; } = Guid.NewGuid();
    }
}
