using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ApplicationServices.DailySummary
{
    public class DailySummary
    {
        public int CaloriesConsumed { get; set; }
        public int CaloriesBurned { get; set; }
        public int CalorieTarget { get; set; }
        public int NetCalories => CaloriesConsumed - CaloriesBurned;
    }
}
