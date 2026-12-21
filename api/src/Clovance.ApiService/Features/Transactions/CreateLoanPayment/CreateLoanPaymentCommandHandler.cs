using System.Security.Claims;
using Clovance.ApiService.Features.Shared;
using Clovance.ApiService.Infrastructure.Database;

namespace Clovance.ApiService.Features.Transactions.CreateLoanPayment;

public class CreateLoanPaymentCommandHandler : IHandler<CreateLoanPaymentCommand, Result<CreateLoanPaymentResult>>
{
    private readonly ClovanceDbContext _context;
    private readonly IHttpContextAccessor _contextAccessor;

    public CreateLoanPaymentCommandHandler(ClovanceDbContext context, IHttpContextAccessor contextAccessor)
    {
        _context = context;
        _contextAccessor = contextAccessor;
    }

    public async Task<Result<CreateLoanPaymentResult>> HandleAsync(CreateLoanPaymentCommand command, CancellationToken cancellationToken)
    {
        var userId = Guid.TryParse(
            _contextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var parsedUserId) ?
                parsedUserId :
                Guid.Empty;

        if (userId == Guid.Empty)
        {
            return Result<CreateLoanPaymentResult>.Failure(AppErrors.Auth.UserNotAuthenticated());
        }

        var creationResult = await TransactionCreation.CreateLoanPaymentAsync(
            _context,
            command.Amount,
            command.PrincipalAmount,
            command.Description,
            command.FromAccountId,
            command.ToAccountId,
            command.CategoryId,
            command.Date,
            userId,
            cancellationToken);

        if (creationResult.IsFailure)
        {
            return Result<CreateLoanPaymentResult>.Failure(creationResult.Error!);
        }

        var created = creationResult.Value;
        var loanPayment = created.Payment;

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        await _context.Transactions.AddRangeAsync([loanPayment.From, loanPayment.To], cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        loanPayment.From.ChangeRelatedTransactionId(loanPayment.To.Id);
        loanPayment.To.ChangeRelatedTransactionId(loanPayment.From.Id);

        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Result<CreateLoanPaymentResult>.Success(
            new CreateLoanPaymentResult(
                loanPayment.From.ToDto(category: created.Category),
                loanPayment.To.ToDto(category: created.Category)));
    }
}
