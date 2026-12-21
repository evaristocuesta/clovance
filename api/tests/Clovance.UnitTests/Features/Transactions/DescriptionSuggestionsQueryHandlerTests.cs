using Clovance.ApiService.Domain.Transactions;
using Clovance.ApiService.Features.Transactions.DescriptionSuggestions;
using Clovance.ApiService.Infrastructure.Database;
using NSubstitute;

namespace Clovance.UnitTests.Features.Transactions;

public class DescriptionSuggestionsQueryHandlerTests
{
    private readonly ITransactionDescriptionSearch _descriptionSearch = Substitute.For<ITransactionDescriptionSearch>();
    private readonly DescriptionSuggestionsQueryHandler _handler;

    public DescriptionSuggestionsQueryHandlerTests()
    {
        _handler = new DescriptionSuggestionsQueryHandler(_descriptionSearch);
    }

    [Fact]
    public async Task HandleAsync_WhenSuggestionsExist_ReturnsMappedSuggestions()
    {
        _descriptionSearch
            .FindSuggestionsAsync("merc", TransactionType.Expense, false, 8, Arg.Any<CancellationToken>())
            .Returns(new List<DescriptionSuggestionRow>
            {
                new()
                {
                    Description = "Mercadona",
                    LastUsed = new DateOnly(2026, 12, 1),
                    UsageCount = 14
                },
                new()
                {
                    Description = "Mercado",
                    LastUsed = new DateOnly(2026, 11, 20),
                    UsageCount = 3
                }
            });

        var result = await _handler.HandleAsync(
            new DescriptionSuggestionsQuery("  merc  ", TransactionType.Expense, 8),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Collection(
            result.Value,
            first =>
            {
                Assert.Equal("Mercadona", first.Description);
                Assert.Equal(new DateOnly(2026, 12, 1), first.LastUsed);
                Assert.Equal(14, first.UsageCount);
            },
            second => Assert.Equal("Mercado", second.Description));

        await _descriptionSearch.Received(1).FindSuggestionsAsync(
            "merc",
            TransactionType.Expense,
            false,
            8,
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleAsync_WhenNoSuggestionsExist_ReturnsEmptyCollection()
    {
        _descriptionSearch
            .FindSuggestionsAsync(
                Arg.Any<string>(),
                Arg.Any<TransactionType?>(),
                Arg.Any<bool>(),
                Arg.Any<int>(),
                Arg.Any<CancellationToken>())
            .Returns(Array.Empty<DescriptionSuggestionRow>());

        var result = await _handler.HandleAsync(
            new DescriptionSuggestionsQuery("zzz", null, 8),
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value);
    }
}
