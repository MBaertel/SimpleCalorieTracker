using ApplicationServices.EventRouting.Types;
using Domain.Tracking;

namespace ApplicationServices.EventRouting.Events.EntryLoggerEvents
{
    public class StepsLogged : EventBase
    {
        public StepsEntry Entry { get; }

        public StepsLogged(StepsEntry entry)
        {
            Entry = entry;
        }
    }
}
