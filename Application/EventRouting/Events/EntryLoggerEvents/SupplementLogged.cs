using ApplicationServices.EventRouting.Types;
using Domain.Tracking;

namespace ApplicationServices.EventRouting.Events.EntryLoggerEvents
{
    public class SupplementLogged : EventBase
    {
        public SupplementEntry Entry { get; }

        public SupplementLogged(SupplementEntry entry)
        {
            Entry = entry;
        }
    }
}
