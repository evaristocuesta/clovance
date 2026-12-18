using Clovance.ApiService.Domain.Accounts;

namespace Clovance.ApiService.Features.Accounts;

public static class AccountMappers
{
    public static AccountDto ToDto(
        this Account account,
        decimal balance = 0m)
    {
        return new(
            account.Id.Value,
            account.Name.Value,
            account.Type,
            account.Currency.Code, 
            account.IsDeleted,
            account.Xmin,
            balance);
    }

    public static Account ToDomain(
        this AccountDto accountDto, 
        Guid createdBy)
    {
        return Account.Create(
            AccountName.Create(accountDto.Name), 
            accountDto.Type,
            Currency.Create(accountDto.Currency), 
            createdBy);
    }
}
