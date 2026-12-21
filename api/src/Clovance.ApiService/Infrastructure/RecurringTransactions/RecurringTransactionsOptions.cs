namespace Clovance.ApiService.Infrastructure.RecurringTransactions;

public sealed class RecurringTransactionsOptions
{
    public const string SectionName = "RecurringTransactions";

    public bool Enabled { get; set; } = true;

    public int CheckIntervalMinutes { get; set; } = 15;

    public string TimeZone { get; set; } = "UTC";

    public int MaxOccurrencesPerRulePerRun { get; set; } = 120;
}
