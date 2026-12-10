using ApplicationServices.EventRouting.Events.EntryLoggerEvents;
using ApplicationServices.EventRouting.Services;
using Domain.Tracking;
using System.Diagnostics;

namespace ApplicationLibrary.HealthPlan
{
    /// <summary>Keeps the plan current: recalculates the targets whenever the weight log changes.</summary>
    public sealed class HealthPlanCoordinator
    {
        private readonly IEventBus _eventBus;
        private readonly IHealthPlanService _plan;
        private bool _started;

        public HealthPlanCoordinator(IEventBus eventBus, IHealthPlanService plan)
        {
            _eventBus = eventBus;
            _plan = plan;
        }

        /// <summary>Subscribes once; call at startup.</summary>
        public void Start()
        {
            if (_started) return;
            _started = true;
            _eventBus.Subscribe<WeightLogged>(_ => RecalculateAsync());
            _eventBus.Subscribe<EntryDeleted>(e => e.Entry is WeightEntry ? RecalculateAsync() : Task.CompletedTask);
        }

        private async Task RecalculateAsync()
        {
            try
            {
                await _plan.RecalculateAsync();
            }
            catch (Exception ex)
            {
                // Logging a weight must not fail because the plan couldn't update.
                Debug.WriteLine($"Health plan recalculation failed: {ex}");
            }
        }
    }
}
