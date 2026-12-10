using Domain.Tracking;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Infrastructure.Persistence.Entities
{
    internal class ScheduleEntity
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public List<ScheduleEntry> Targets { get; set; } = new();

        public WeeklySchedule ToDomain()
        {
            return new WeeklySchedule(Name, Description, Targets.Select(x => x.Target));
        }
    }
}
