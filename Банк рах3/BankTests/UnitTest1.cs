using System;
using BankSimulation;
using Xunit; // Якщо обрав NUnit — заміни [Fact] на [Test] і Assert.Equal на Assert.AreEqual

namespace BankSimulation.Tests
{
    public class BankTests
    {
        [Fact]
        public void Deposit_ValidAmount_IncreasesBalance()
        {
            // Arrange
            var acc = new StandardAccount("Тест", "UA1001", 1000, "1234");

            // Act
            acc.Deposit(500);

            // Assert
            Assert.Equal(1500, acc.Balance);
        }

        [Fact]
        public void Deposit_NegativeAmount_ThrowsArgumentException()
        {
            var acc = new StandardAccount("Тест", "UA1001", 1000, "1234");
            Assert.Throws<ArgumentException>(() => acc.Deposit(-100));
        }

        [Fact]
        public void Withdraw_InsufficientFunds_ThrowsInvalidOperationException()
        {
            var acc = new StandardAccount("Тест", "UA1001", 500, "1234");
            Assert.Throws<InvalidOperationException>(() => acc.Withdraw(1000));
        }

        [Fact]
        public void VerifyPin_ThreeWrongAttempts_BlocksAccount()
        {
            var acc = new StandardAccount("Тест", "UA1001", 500, "1234");

            Assert.False(acc.VerifyPin("0000"));
            Assert.False(acc.VerifyPin("0000"));
            Assert.False(acc.VerifyPin("0000"));

            Assert.True(acc.IsBlocked);
        }

        [Fact]
        public void CreditAccount_WithdrawWithCommission_CalculatesCorrectly()
        {
            // Баланс 100, знімаємо 200 (100 своїх + 100 кредитних). Комісія 3% від 100 = 3 грн.
            // Разом спишеться 203. Новий баланс: 100 - 203 = -103.
            var acc = new CreditAccount("Тест", "UA1002", 100, "1234", creditLimit: 1000, commissionRate: 3.0);

            acc.Withdraw(200);

            Assert.Equal(-103, acc.Balance);
        }

        [Fact]
        public void SavingsAccount_AddInterest_IncreasesBalance()
        {
            var acc = new SavingsAccount("Тест", "UA1003", 1000, "1234", interestRate: 10.0);

            double added = acc.AddInterest();

            Assert.Equal(100, added);
            Assert.Equal(1100, acc.Balance);
        }
    }
}
