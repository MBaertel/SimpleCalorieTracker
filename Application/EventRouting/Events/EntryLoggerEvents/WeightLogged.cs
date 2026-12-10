using ApplicationServices.EventRouting.Types;
using Domain.Tracking;

namespace ApplicationServices.EventRouting.Events.EntryLoggerEvents
{
    public class WeightLogged : EventBase
    {
        public WeightEntry Entry { get; }

        public WeightLogged(WeightEntry entry)
        {
            Entry = entry;
        }
    }
}
