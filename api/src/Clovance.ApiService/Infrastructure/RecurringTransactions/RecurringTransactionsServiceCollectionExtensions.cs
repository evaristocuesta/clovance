using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Clovance.ApiService.Infrastructure.RecurringTransactions;

public static class RecurringTransactionsServiceCollectionExtensions
{
    public static IServiceCollection AddRecurringTransactions(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services
            .AddOptions<RecurringTransactionsOptions>()
            .Bind(configuration.GetSection(RecurringTransactionsOptions.SectionName))
            .Validate(
                options => options.CheckIntervalMinutes > 0,
                $"{RecurringTransactionsOptions.SectionName}:CheckIntervalMinutes must be greater than 0.")
            .Validate(
                options => options.MaxOccurrencesPerRulePerRun > 0,
                $"{RecurringTransactionsOptions.SectionName}:MaxOccurrencesPerRulePerRun must be greater than 0.")
            .Validate(
                options => IsValidTimeZone(options.TimeZone),
                $"{RecurringTransactionsOptions.SectionName}:TimeZone must be a valid time zone identifier.")
            .ValidateOnStart();

        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<RecurringTransactionClock>();
        services.AddSingleton<IRecurringTransactionProcessor, RecurringTransactionProcessor>();
        services.AddHostedService<RecurringTransactionsBackgroundService>();

        return services;
    }

    private static bool IsValidTimeZone(string? timeZone)
    {
        if (string.IsNullOrWhiteSpace(timeZone))
        {
            return false;
        }

        try
        {
            TimeZoneInfo.FindSystemTimeZoneById(timeZone);
            return true;
        }
        catch (Exception exception) when (exception is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            return false;
        }
    }
}
