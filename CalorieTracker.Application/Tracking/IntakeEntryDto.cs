using CalorieTracker.Domain.Types;

namespace CalorieTracker.Application.Tracking;

public record IntakeEntryDto(
    DateTime  Timestamp,
    Guid?     ConsumableId,
    string?   ConsumableName,
    decimal?  AmountGrams,
    Nutrition? Nutrition
);