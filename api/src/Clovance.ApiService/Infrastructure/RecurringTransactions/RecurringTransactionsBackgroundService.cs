using Microsoft.Extensions.Options;

namespace Clovance.ApiService.Infrastructure.RecurringTransactions;

public sealed class RecurringTransactionsBackgroundService : BackgroundService
{
    private readonly IRecurringTransactionProcessor _processor;
    private readonly RecurringTransactionsOptions _options;
    private readonly ILogger<RecurringTransactionsBackgroundService> _logger;

    public RecurringTransactionsBackgroundService(
        IRecurringTransactionProcessor processor,
        IOptions<RecurringTransactionsOptions> options,
        ILogger<RecurringTransactionsBackgroundService> logger)
    {
        _processor = processor;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            _logger.LogInformation("Recurring transactions background generation is disabled.");
            return;
        }

        var interval = TimeSpan.FromMinutes(Math.Max(1, _options.CheckIntervalMinutes));

        await RunOnceAsync(stoppingToken);

        using var timer = new PeriodicTimer(interval);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            await RunOnceAsync(stoppingToken);
        }
    }

    private async Task RunOnceAsync(CancellationToken stoppingToken)
    {
        try
        {
            await _processor.ProcessDueAsync(stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Normal host shutdown.
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Recurring transactions processing failed.");
        }
    }
}
