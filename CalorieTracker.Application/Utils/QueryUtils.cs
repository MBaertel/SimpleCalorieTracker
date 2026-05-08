using CalorieTracker.Application.Tracking;
using System;
using System.Collections.Generic;
using System.Text;

namespace CalorieTracker.Application.Utils
{
    public static class QueryUtils
    {
        public static GetDailySummaryQuery CreateDailySummaryQuery(DateTime? inputDate = null)
        {
            var date = inputDate ?? DateTime.Today;
            var dateOnly = new DateOnly(date.Year, date.Month, date.Day);
            return new GetDailySummaryQuery(dateOnly);
        }
    }
}
