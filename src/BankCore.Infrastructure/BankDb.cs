using BankCore.Domain;
using Microsoft.EntityFrameworkCore;
namespace BankCore.Infrastructure;
public sealed class BankDb(DbContextOptions<BankDb> options):DbContext(options){
 public DbSet<Customer> Customers=>Set<Customer>(); public DbSet<Account> Accounts=>Set<Account>(); public DbSet<Journal> Journals=>Set<Journal>(); public DbSet<LedgerEntry> LedgerEntries=>Set<LedgerEntry>();
 protected override void OnModelCreating(ModelBuilder b){
 b.Entity<Customer>().HasIndex(x=>x.Email).IsUnique(); b.Entity<Customer>().Property(x=>x.Email).HasMaxLength(254); b.Entity<Customer>().Property(x=>x.Name).HasMaxLength(100);
 b.Entity<Account>().HasOne<Customer>().WithMany().HasForeignKey(x=>x.CustomerId).OnDelete(DeleteBehavior.Restrict); b.Entity<Account>().Property(x=>x.Version).IsRowVersion(); b.Entity<Account>().Property(x=>x.Balance).HasPrecision(19,2);
 b.Entity<Journal>().HasIndex(x=>new{x.CustomerId,x.Key}).IsUnique(); b.Entity<Journal>().Property(x=>x.Key).HasMaxLength(100); b.Entity<Journal>().Property(x=>x.Amount).HasPrecision(19,2); b.Entity<Journal>().HasMany(x=>x.Entries).WithOne().HasForeignKey(x=>x.JournalId); b.Entity<LedgerEntry>().Property(x=>x.Debit).HasPrecision(19,2); b.Entity<LedgerEntry>().Property(x=>x.Credit).HasPrecision(19,2); b.Entity<LedgerEntry>().HasOne<Account>().WithMany().HasForeignKey(x=>x.AccountId).OnDelete(DeleteBehavior.Restrict);
 }
}
