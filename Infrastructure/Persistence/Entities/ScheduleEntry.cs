using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Infrastructure.Persistence.Entities
{
    internal class ScheduleEntry
    {
        public Guid ScheduleId { get; set; }
        public DayOfWeek Day { get; set; }
        public decimal Target { get; set; }
    }
}
