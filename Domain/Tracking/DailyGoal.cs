using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Tracking
{
    public class DailyGoal
    {
        public DateTime Date { get; set; }
        public decimal CalorieTarget { get; set; }

        public DailyGoal(DateTime date, decimal calorieTarget)
        {
            Date = date;
            CalorieTarget = calorieTarget;
        }
    }
}
