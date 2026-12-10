using Domain.Health;

namespace ApplicationLibrary.Persistence.Health
{
    /// <summary>Stores the single <see cref="HealthProfile"/>.</summary>
    public interface IHealthProfileRepository
    {
        /// <summary>The saved profile, or null if the user hasn't set one up.</summary>
        Task<HealthProfile?> Get();
        Task<bool> Save(HealthProfile profile);
    }
}
