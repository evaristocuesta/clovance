using System.Security.Claims;
using Clovance.ApiService.Features.Shared;
using Clovance.ApiService.Infrastructure.Database;

namespace Clovance.ApiService.Features.Transactions.CreateTranfer;

public class CreateTransferCommandHandler : IHandler<CreateTransferCommand, Result<CreateTransferResult>>
{
    private readonly ClovanceDbContext _context;
    private readonly IHttpContextAccessor _contextAccessor;

    public CreateTransferCommandHandler(ClovanceDbContext context, IHttpContextAccessor contextAccessor)
    {
        _context = context;
        _contextAccessor = contextAccessor;
    }

    public async Task<Result<CreateTransferResult>> HandleAsync(CreateTransferCommand command, CancellationToken cancellationToken)
    {
        var userId = Guid.TryParse(
            _contextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var parsedUserId) ?
                parsedUserId :
                Guid.Empty;

        if (userId == Guid.Empty)
        {
            return Result<CreateTransferResult>.Failure(AppErrors.Auth.UserNotAuthenticated());
        }

        var creationResult = await TransactionCreation.CreateTransferAsync(
            _context,
            command.Amount,
            command.Description,
            command.FromAccountId,
            command.ToAccountId,
            command.Date,
            userId,
            cancellationToken);

        if (creationResult.IsFailure)
        {
            return Result<CreateTransferResult>.Failure(creationResult.Error!);
        }

        var transfer = creationResult.Value;

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        await _context.Transactions.AddRangeAsync([transfer.From, transfer.To], cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        transfer.From.ChangeRelatedTransactionId(transfer.To.Id);
        transfer.To.ChangeRelatedTransactionId(transfer.From.Id);
        await _context.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return Result<CreateTransferResult>.Success(
            new CreateTransferResult(
                transfer.From.ToDto(),
                transfer.To.ToDto()));
    }
}
