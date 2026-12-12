using ApplicationLibrary.HealthPlan;
using Presentation.Navigation;
using Presentation.ViewModels;

namespace Presentation.Services
{
    /// <summary>What the app does by itself when it starts for the first time.</summary>
    public sealed class Onboarding
    {
        private readonly IHealthPlanService _plan;
        private readonly INavigationService _navigation;
        private bool _checked;

        public Onboarding(IHealthPlanService plan, INavigationService navigation)
        {
            _plan = plan;
            _navigation = navigation;
        }

        /// <summary>
        /// Opens the plan builder if the user has no health profile yet (a new install). Finishing or skipping the
        /// builder saves a profile, so this happens once; later the plan is set up from Home or Profile.
        /// Checks only once per app run.
        /// </summary>
        /// <returns>True if the builder was opened.</returns>
        public async Task<bool> ShowPlanBuilderIfNewAsync()
        {
            if (_checked) return false;
            _checked = true;
            if (await _plan.GetProfileAsync() != null) return false;

            await _navigation.PushAsync<PlanSetupViewModel>(vm => vm.StartFirstRun());
            return true;
        }
    }
}
