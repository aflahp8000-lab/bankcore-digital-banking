using BankCore.Domain;
using Xunit;
public class LedgerTests {
 [Fact] public void TransferPreservesTotal(){var a=new Account();var b=new Account();a.Credit(500);b.Credit(100);a.Debit(200);b.Credit(200);Assert.Equal(600m,a.Balance+b.Balance);Assert.Equal(300m,a.Balance);Assert.Equal(300m,b.Balance);}
 [Fact] public void InsufficientFunds(){var a=new Account();a.Credit(10);Assert.Throws<BusinessException>(()=>a.Debit(11));Assert.Equal(10m,a.Balance);}
 [Theory][InlineData(0)][InlineData(-1)][InlineData(1.001)] public void InvalidAmount(double amount)=>Assert.Throws<BusinessException>(()=>Money.Validate((decimal)amount));
 [Fact] public void BalancedJournal(){var j=Journal.Create(Guid.NewGuid(),"key",Guid.NewGuid(),Guid.NewGuid(),50);Assert.Equal(j.Entries.Sum(e=>e.Debit),j.Entries.Sum(e=>e.Credit));Assert.Equal(2,j.Entries.Count);}
 [Fact] public void SelfTransferRejected(){var id=Guid.NewGuid();Assert.Throws<BusinessException>(()=>Journal.Create(Guid.NewGuid(),"key",id,id,10));}
 [Fact] public void TopUpBalanced(){var j=Journal.Create(Guid.NewGuid(),"key",null,Guid.NewGuid(),50);Assert.Null(j.Entries[0].AccountId);Assert.Equal(50m,j.Entries.Sum(e=>e.Debit));Assert.Equal(50m,j.Entries.Sum(e=>e.Credit));}
}
