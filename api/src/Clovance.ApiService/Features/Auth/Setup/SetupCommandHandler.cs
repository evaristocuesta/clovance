using System.Globalization;
using Clovance.ApiService.Features.Categories;
using Clovance.ApiService.Features.Shared;
using Clovance.ApiService.Infrastructure.Database;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Clovance.ApiService.Features.Auth.RegisterAdmin;

public sealed class SetupCommandHandler : IHandler<SetupCommand, Result>
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ISetupTransactionProvider _setupTransactionProvider;
    private readonly ClovanceDbContext _dbContext;

    public SetupCommandHandler(
        UserManager<ApplicationUser> userManager,
        ISetupTransactionProvider setupTransactionProvider,
        ClovanceDbContext dbContext)
    {
        _userManager = userManager;
        _setupTransactionProvider = setupTransactionProvider;
        _dbContext = dbContext;
    }

    public async Task<Result> HandleAsync(SetupCommand command, CancellationToken cancellationToken)
    {
        await using var transaction = await _setupTransactionProvider.BeginSetupTransactionAsync(cancellationToken);

        if (await _userManager.Users.AnyAsync(cancellationToken))
        {
            return Result<Result>.Failure(AppErrors.Auth.SetupAlreadyBeenCompleted());
        }

        var user = new ApplicationUser
        {
            UserName = command.Email,
            Email = command.Email,
            EmailConfirmed = true,
            FirstName = command.FirstName,
            LastName = command.LastName,
        };

        var createResult = await _userManager.CreateAsync(user, command.Password);

        if (!createResult.Succeeded)
        {
            var errors = string.Join(", ", createResult.Errors.Select(e => e.Description));
            return Result<Result>.Failure(AppErrors.Auth.UserCreationFailed(errors));
        }

        var roleResult = await _userManager.AddToRoleAsync(user, "Admin");
        
        if (!roleResult.Succeeded)
        {
            var errors = string.Join(", ", roleResult.Errors.Select(e => e.Description));
            return Result<Result>.Failure(AppErrors.Auth.UserCreationFailed(errors));
        }

        var categories = CategorySeedData.Create(
            CultureInfo.CurrentUICulture.TwoLetterISOLanguageName,
            user.Id);

        await _dbContext.Categories.AddRangeAsync(categories, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return Result.Success();
    }
}
