using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Tracking
{
    public class WeeklySchedule
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }

        public Dictionary<DayOfWeek, decimal> DailyGoals { get; set; } = new();

        public WeeklySchedule(string name,string description = null,IEnumerable<decimal> targets = null)
        {
            Name = name;
            Description = description;

            if (targets == null) return;
            var targetArray = targets.ToArray();

            for(int i = 0;i < targets.Count() && i <= 6; i++)
            {
                DailyGoals.Add((DayOfWeek)i, targetArray[i]);
            }
        }

        public DailyGoal? GetDailyGoal(DateTime date)
        {
            if(DailyGoals.TryGetValue(date.DayOfWeek, out var target))
            {
                return new DailyGoal(date, target);
            }
            else
            {
                return null;
            }
        }
    }
}
