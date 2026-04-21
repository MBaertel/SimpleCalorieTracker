using ApplicationServices.EventRouting.Types;
using Domain.Foods;
using Domain.Tracking;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ApplicationServices.EventRouting.Events.EntryLoggerEvents
{
    public class IntakeLogged : EventBase, IEvent
    {
        public IntakeEntry Entry { get; }

        public IntakeLogged(IntakeEntry entry)
        {
            Entry = entry;
        }
    }
}
