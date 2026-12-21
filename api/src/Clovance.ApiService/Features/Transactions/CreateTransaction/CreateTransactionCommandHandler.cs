using System.Security.Claims;
using Clovance.ApiService.Domain.Transactions;
using Clovance.ApiService.Features.Shared;
using Clovance.ApiService.Infrastructure.Database;

namespace Clovance.ApiService.Features.Transactions.CreateTransaction;

public class CreateTransactionCommandHandler : IHandler<CreateTransactionCommand, Result<CreateTransactionResult>>
{
    private readonly ClovanceDbContext _context;
    private readonly IHttpContextAccessor _contextAccessor;

    public CreateTransactionCommandHandler(ClovanceDbContext context, IHttpContextAccessor contextAccessor)
    {
        _context = context;
        _contextAccessor = contextAccessor;
    }

    public async Task<Result<CreateTransactionResult>> HandleAsync(CreateTransactionCommand command, CancellationToken cancellationToken)
    {
        var userId = Guid.TryParse(
            _contextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var parsedUserId) ?
                parsedUserId :
                Guid.Empty;

        if (userId == Guid.Empty)
        {
            return Result<CreateTransactionResult>.Failure(AppErrors.Auth.UserNotAuthenticated());
        }

        var creationResult = await TransactionCreation.CreateSingleAsync(
            _context,
            command.Type,
            command.Amount,
            command.Description,
            command.AccountId,
            command.CategoryId,
            command.Date,
            userId,
            cancellationToken);

        if (creationResult.IsFailure)
        {
            return Result<CreateTransactionResult>.Failure(creationResult.Error!);
        }

        var created = creationResult.Value;

        await _context.Transactions.AddAsync(created.Transaction, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return Result<CreateTransactionResult>.Success(
            new CreateTransactionResult(created.Transaction.ToDto(category: created.Category)));
    }
}
