using CalorieTracker.Application.Goals;
using CalorieTracker.Application.Preferences;
using Microsoft.Maui.Storage;
using System;
using System.Collections.Generic;
using System.Text;

namespace CalorieTracker.MauiApp.Services
{
    public class PreferenceService : IPreferenceManager
    {
        private static string SCHEDULE_KEY => "ActiveScheduleId";

        public Task<Guid?> GetActiveScheduleId()
        {
            var idString = Preferences.Get(SCHEDULE_KEY, string.Empty);
            if (!string.IsNullOrEmpty(idString))
                return Task.FromResult<Guid?>(Guid.Parse(idString));
            return Task.FromResult<Guid?>(null);
        }

        public Task<bool> SetActiveScheduleId(Guid scheduleId)
        {
            Preferences.Set(SCHEDULE_KEY, scheduleId.ToString());
            return Task.FromResult(true);
        }
    }
}
