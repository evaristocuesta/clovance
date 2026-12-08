using System.Net;
using System.Net.Http.Json;
using Clovance.ApiService.Domain.Categories;
using Clovance.ApiService.Features.Categories;
using Clovance.ApiService.Features.Categories.CreateCategory;
using Clovance.IntegrationTests.Features.Accounts;
using Microsoft.AspNetCore.Mvc;

namespace Clovance.IntegrationTests.Features.Categories;

public abstract class CategoryIntegrationTestBase : AccountIntegrationTestBase
{
    protected CategoryIntegrationTestBase(AspireFixture fixture) : base(fixture)
    {
    }

    protected async Task<CategoryDto> CreateCategoryAsync(
        string? name = null,
        CategoryType type = CategoryType.Expense,
        Guid? parentId = null,
        string? color = null)
    {
        var command = new CreateCategoryCommand(
            Name: name ?? $"Category-{Guid.CreateVersion7()}",
            Type: type,
            ParentId: parentId,
            Color: color);

        var response = await Client.PostAsJsonAsync(
            "/api/categories",
            command,
            TestContext.Current.CancellationToken);

        response.EnsureSuccessStatusCode();

        var category = await ReadJsonAsync<CategoryDto>(response.Content);
        Assert.NotNull(category);

        return category!;
    }

    protected async Task<List<CategoryDto>> GetCategoriesAsync(bool includeArchived = false)
    {
        var response = await Client.GetAsync(
            $"/api/categories?includeArchived={includeArchived}",
            TestContext.Current.CancellationToken);

        response.EnsureSuccessStatusCode();

        var categories = await ReadJsonAsync<List<CategoryDto>>(response.Content);
        Assert.NotNull(categories);

        return categories!;
    }

    protected static async Task<string?> GetErrorCodeAsync(HttpResponseMessage response)
    {
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(
            TestContext.Current.CancellationToken);

        return problem?.Extensions["errorCode"]?.ToString();
    }

    protected static void AssertStatusCode(HttpStatusCode expected, HttpResponseMessage response)
    {
        Assert.Equal(expected, response.StatusCode);
    }
}
