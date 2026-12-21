public record LastSubscriptionInfo(string PlanName, DateOnly StartDate, DateOnly EndDate,
    decimal PriceCharged, decimal AmountOwed);