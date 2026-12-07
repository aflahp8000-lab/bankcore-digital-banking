using MediatR;
using BankCore.Domain;
namespace BankCore.Application;
public record CustomerDto(Guid Id,string Name,string Email);
public record AccountDto(Guid Id,decimal Balance);
public record Receipt(Guid Id,Guid? Sender,Guid Receiver,decimal Amount,DateTime CreatedUtc);
public record Register(string Name,string Email,string Password):IRequest<CustomerDto>;
public record Login(string Email,string Password):IRequest<string>;
public record Profile(Guid CustomerId):IRequest<CustomerDto>;
public record OpenAccount(Guid CustomerId):IRequest<AccountDto>;
public record GetAccounts(Guid CustomerId):IRequest<List<AccountDto>>;
public record Transfer(Guid CustomerId,Guid Sender,Guid Receiver,decimal Amount,string Key):IRequest<Receipt>;
public record TopUp(Guid CustomerId,Guid AccountId,decimal Amount,string Key):IRequest<Receipt>;
public record History(Guid CustomerId,Guid AccountId):IRequest<List<Receipt>>;
public interface IBanking { Task<CustomerDto> Register(Register x,CancellationToken ct); Task<string> Login(Login x,CancellationToken ct); Task<CustomerDto> Profile(Guid id,CancellationToken ct); Task<AccountDto> Open(Guid id,CancellationToken ct); Task<List<AccountDto>> Accounts(Guid id,CancellationToken ct); Task<Receipt> Post(Guid customer,Guid? sender,Guid receiver,decimal amount,string key,CancellationToken ct); Task<List<Receipt>> History(Guid customer,Guid account,CancellationToken ct); }
public sealed class BankingHandlers(IBanking bank):IRequestHandler<Register,CustomerDto>,IRequestHandler<Login,string>,IRequestHandler<Profile,CustomerDto>,IRequestHandler<OpenAccount,AccountDto>,IRequestHandler<GetAccounts,List<AccountDto>>,IRequestHandler<Transfer,Receipt>,IRequestHandler<TopUp,Receipt>,IRequestHandler<History,List<Receipt>> {
 public Task<CustomerDto> Handle(Register x,CancellationToken ct)=>bank.Register(x,ct);
 public Task<string> Handle(Login x,CancellationToken ct)=>bank.Login(x,ct);
 public Task<CustomerDto> Handle(Profile x,CancellationToken ct)=>bank.Profile(x.CustomerId,ct);
 public Task<AccountDto> Handle(OpenAccount x,CancellationToken ct)=>bank.Open(x.CustomerId,ct);
 public Task<List<AccountDto>> Handle(GetAccounts x,CancellationToken ct)=>bank.Accounts(x.CustomerId,ct);
 public Task<Receipt> Handle(Transfer x,CancellationToken ct)=>bank.Post(x.CustomerId,x.Sender,x.Receiver,x.Amount,x.Key,ct);
 public Task<Receipt> Handle(TopUp x,CancellationToken ct)=>bank.Post(x.CustomerId,null,x.AccountId,x.Amount,x.Key,ct);
 public Task<List<Receipt>> Handle(History x,CancellationToken ct)=>bank.History(x.CustomerId,x.AccountId,ct);
}
