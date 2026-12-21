public record MemberListItem(int Id, string FullName, string Phone, bool IsActive, string status
    , DateOnly? EndDate = null, decimal AmountOwed = 0m);