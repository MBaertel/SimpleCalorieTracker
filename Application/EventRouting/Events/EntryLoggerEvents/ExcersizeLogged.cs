using ApplicationServices.EventRouting.Types;
using Domain.Tracking;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ApplicationServices.EventRouting.Events.EntryLoggerEvents
{
    public class ExcersizeLogged : EventBase
    {
        public ExcersizeEntry Entry { get; }
        public ExcersizeLogged(ExcersizeEntry entry)
        {
            Entry = entry;
        }
    }
}
