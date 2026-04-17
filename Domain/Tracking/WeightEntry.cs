using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Tracking
{
    public class WeightEntry : TimeSeriesEntry
    {
        public decimal WeightKg { get; set; }
    }
}
