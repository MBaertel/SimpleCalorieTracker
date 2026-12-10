using Domain.Foods;

namespace ApplicationLibrary.Persistence.Supplements
{
    public interface ISupplementQueries
    {
        /// <summary>Every supplement, ordered by name.</summary>
        Task<IReadOnlyList<Supplement>> GetAll();
    }
}
