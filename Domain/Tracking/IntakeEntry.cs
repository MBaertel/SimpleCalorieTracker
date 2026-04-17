using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Tracking
{
    public class IntakeEntry : TimeSeriesEntry
    {
        public Guid? ConsumableId { get; set; }
        public decimal? AmountGrams { get; set; }
        public decimal? CaloriesConsumed { get; set; }
    }
}
