public record LastSubscriptionInfo(int subscriptionId, string PlanName, DateOnly StartDate, DateOnly EndDate,
    decimal PriceCharged, decimal AmountOwed);