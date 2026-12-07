using BankCore.Application;
using BankCore.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
namespace BankCore.Infrastructure;
public record JwtOptions(string Key,string Issuer,string Audience);
public sealed class BankingService(BankDb db,JwtOptions jwt):IBanking {
 private readonly PasswordHasher<Customer> hasher=new();
 private static CustomerDto Dto(Customer c)=>new(c.Id,c.Name,c.Email);
 private static Receipt Map(Journal j)=>new(j.Id,j.Sender,j.Receiver,j.Amount,j.CreatedUtc);
 public async Task<CustomerDto> Register(Register x,CancellationToken ct){
 var email=x.Email?.Trim().ToLowerInvariant()??""; if(email.Length>254 || !System.Net.Mail.MailAddress.TryCreate(email,out _) || string.IsNullOrWhiteSpace(x.Name)||x.Name.Length>100||x.Password is null||x.Password.Length<12||x.Password.Length>128)throw new BusinessException("Valid name, email and password of 12–128 characters required");
 if(await db.Customers.AnyAsync(c=>c.Email==email,ct))throw new BusinessException("Email already registered"); var c=new Customer{Name=x.Name.Trim(),Email=email}; c.PasswordHash=hasher.HashPassword(c,x.Password);db.Customers.Add(c);await db.SaveChangesAsync(ct);return Dto(c); }
 public async Task<string> Login(Login x,CancellationToken ct){var email=x.Email?.Trim().ToLowerInvariant();var c=await db.Customers.SingleOrDefaultAsync(v=>v.Email==email,ct);if(c==null||x.Password==null||hasher.VerifyHashedPassword(c,c.PasswordHash,x.Password)==PasswordVerificationResult.Failed)throw new UnauthorizedAccessException();var token=new JwtSecurityToken(jwt.Issuer,jwt.Audience,[new Claim(JwtRegisteredClaimNames.Sub,c.Id.ToString())],expires:DateTime.UtcNow.AddMinutes(30),signingCredentials:new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),SecurityAlgorithms.HmacSha256)); return new JwtSecurityTokenHandler().WriteToken(token);}
 public async Task<CustomerDto> Profile(Guid id,CancellationToken ct)=>Dto(await db.Customers.FindAsync([id],ct)??throw new BusinessException("Customer not found"));
 public async Task<AccountDto> Open(Guid id,CancellationToken ct){await Profile(id,ct);var a=new Account{CustomerId=id};db.Accounts.Add(a);await db.SaveChangesAsync(ct);return new(a.Id,a.Balance);}
 public Task<List<AccountDto>> Accounts(Guid id,CancellationToken ct)=>db.Accounts.AsNoTracking().Where(a=>a.CustomerId==id).Select(a=>new AccountDto(a.Id,a.Balance)).ToListAsync(ct);
 public async Task<Receipt> Post(Guid customer,Guid? sender,Guid receiver,decimal amount,string key,CancellationToken ct){
 Money.Validate(amount);if(string.IsNullOrWhiteSpace(key)||key.Length>100)throw new BusinessException("Idempotency-Key required (max 100 characters)"); if(sender==receiver)throw new BusinessException("Accounts must differ");
 await using var tx=await db.Database.BeginTransactionAsync(ct);
 var previous=await db.Journals.AsNoTracking().SingleOrDefaultAsync(j=>j.CustomerId==customer&&j.Key==key,ct);
 if(previous!=null){if(previous.Sender!=sender||previous.Receiver!=receiver||previous.Amount!=amount)throw new BusinessException("Idempotency key reused with different request");return Map(previous);}
 var target=await db.Accounts.SingleOrDefaultAsync(a=>a.Id==receiver,ct)??throw new BusinessException("Receiver not found");
 if(sender is Guid source){var from=await db.Accounts.SingleOrDefaultAsync(a=>a.Id==source&&a.CustomerId==customer,ct)??throw new BusinessException("Sender not found or not owned");from.Debit(amount);}else if(target.CustomerId!=customer)throw new BusinessException("Account not owned");
 target.Credit(amount);var journal=Journal.Create(customer,key,sender,receiver,amount);db.Journals.Add(journal);await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);return Map(journal);
 }
 public async Task<List<Receipt>> History(Guid customer,Guid account,CancellationToken ct){if(!await db.Accounts.AnyAsync(a=>a.Id==account&&a.CustomerId==customer,ct))throw new BusinessException("Account not owned");return await db.Journals.AsNoTracking().Where(j=>j.Sender==account||j.Receiver==account).OrderByDescending(j=>j.CreatedUtc).Take(100).Select(j=>new Receipt(j.Id,j.Sender,j.Receiver,j.Amount,j.CreatedUtc)).ToListAsync(ct);}
}
