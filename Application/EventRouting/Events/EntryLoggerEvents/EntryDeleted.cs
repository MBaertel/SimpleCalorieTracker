using ApplicationServices.EventRouting.Types;
using Domain.Tracking;

namespace ApplicationServices.EventRouting.Events.EntryLoggerEvents
{
    public class EntryDeleted : EventBase
    {
        public TimeSeriesEntry Entry { get; }

        public EntryDeleted(TimeSeriesEntry entry)
        {
            Entry = entry;
        }
    }
}
