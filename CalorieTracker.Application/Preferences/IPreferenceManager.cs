using System;
using System.Collections.Generic;
using System.Text;

namespace CalorieTracker.Application.Preferences
{
    public interface IPreferenceManager
    {
        Task<Guid?> GetActiveScheduleId();
        Task<bool> SetActiveScheduleId(Guid scheduleId);
    }
}
