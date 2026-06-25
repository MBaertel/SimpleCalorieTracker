using CalorieTracker.Domain.Tracking;
using System;
using System.Collections.Generic;
using System.Text;

namespace CalorieTracker.Application.Common.Events
{
    public class ScheduleUpdated(WeeklySchedule schedule) : EventBase
    {
        public WeeklySchedule Schedule { get; } = schedule;
    }
}
