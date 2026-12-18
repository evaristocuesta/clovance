namespace Clovance.ApiService.Features.Accounts.GetAccountTotals;

public sealed record GetAccountTotalsQuery(string Currency);

public sealed record GetAccountTotalsResult(
    string Currency,
    decimal NetWorth,
    decimal Assets,
    decimal Liabilities);
