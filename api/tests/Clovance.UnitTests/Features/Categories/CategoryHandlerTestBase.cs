using Clovance.ApiService.Domain.Categories;
using Clovance.ApiService.Domain.Transactions;
using Clovance.ApiService.Infrastructure.Database;
using Microsoft.AspNetCore.Http;
using NSubstitute;

namespace Clovance.UnitTests.Features.Categories;

public abstract class CategoryHandlerTestBase : FeatureTestBase
{
    protected ClovanceDbContext Context { get; }

    protected IHttpContextAccessor HttpContextAccessor { get; }

    protected CategoryHandlerTestBase()
    {
        Context = TestDbContextFactory.CreateInMemoryDbContext();
        HttpContextAccessor = Substitute.For<IHttpContextAccessor>();
    }

    protected void Authenticate(Guid userId)
    {
        FeatureTestBase.Authenticate(HttpContextAccessor, userId);
    }

    protected static Category CreateCategory(
        string name,
        CategoryType type = CategoryType.Expense,
        Category? parent = null,
        int sortOrder = 0,
        Guid? createdBy = null)
    {
        return Category.Create(
            CategoryName.Create(name),
            type,
            parent,
            color: null,
            sortOrder,
            createdBy ?? Guid.CreateVersion7());
    }

    protected static Transaction CreateTransaction(
        decimal amount,
        TransactionType type,
        Guid? categoryId = null,
        Guid? createdBy = null)
    {
        var userId = createdBy ?? Guid.CreateVersion7();

        var transaction = Transaction.Create(
            amount,
            type,
            "Test transaction",
            Guid.CreateVersion7(),
            DateOnly.FromDateTime(DateTime.UtcNow),
            userId);

        if (categoryId.HasValue)
        {
            transaction.ChangeCategory(CategoryId.Create(categoryId.Value), userId);
        }

        return transaction;
    }
}
