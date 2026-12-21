using Microsoft.Extensions.Options;

namespace Clovance.ApiService.Infrastructure.RecurringTransactions;

public sealed class RecurringTransactionClock
{
    private readonly TimeProvider _timeProvider;
    private readonly TimeZoneInfo _timeZone;

    public RecurringTransactionClock(TimeProvider timeProvider, IOptions<RecurringTransactionsOptions> options)
    {
        _timeProvider = timeProvider;
        var timeZoneId = string.IsNullOrWhiteSpace(options.Value.TimeZone)
            ? "UTC"
            : options.Value.TimeZone;

        try
        {
            _timeZone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (Exception exception) when (exception is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            throw new InvalidOperationException($"Unknown recurring transactions time zone '{timeZoneId}'.", exception);
        }
    }

    public DateOnly Today =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(_timeProvider.GetUtcNow(), _timeZone).DateTime);
}
