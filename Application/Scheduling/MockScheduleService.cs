using Domain.Tracking;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ApplicationLibrary.Scheduling
{
    public class MockScheduleService : IScheduleService
    {
        public DailyGoal GetTarget(DateTime day) =>
            new DailyGoal(day.Date,1500);
    }
}
