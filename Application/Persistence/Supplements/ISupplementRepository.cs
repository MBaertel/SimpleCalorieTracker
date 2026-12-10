using Domain.Foods;

namespace ApplicationLibrary.Persistence.Supplements
{
    /// <summary>Write side for supplements. For listing use <see cref="ISupplementQueries"/>.</summary>
    public interface ISupplementRepository
    {
        Task<Supplement?> Get(Guid id);
        Task<bool> Add(Supplement supplement);
        Task<bool> Update(Supplement supplement);
        Task<bool> Delete(Guid id);
    }
}
