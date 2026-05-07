namespace CalorieTracker.Application.Foods;

public interface IFoodService
{
    Task<IReadOnlyList<FoodResultDto>> SearchAsync(SearchFoodsQuery query, CancellationToken ct = default);
    Task<FoodResultDto?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Guid> AddAsync(AddFoodCommand command, CancellationToken ct = default);
}