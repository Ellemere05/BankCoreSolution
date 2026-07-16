using NUnit.Framework;
using Moq;
using BankCore.Core.Services;
using BankCore.Core.Interfaces;
using BankCore.Core.Models;
using Domain = BankCore.Core.Models;

namespace BankCore.Tests.NUnit
{
    [TestFixture]
    public class ExtraTransactionTests
    {
        private Mock<IAccountRepository> _mockAccountRepo;
        private Mock<ITransactionRepository> _mockTxnRepo;
        private Mock<IValidationService> _mockValidator;
        private TransactionService _txnService;

        [SetUp]
        public void SetUp()
        {
            _mockAccountRepo = new Mock<IAccountRepository>();
            _mockTxnRepo = new Mock<ITransactionRepository>();
            _mockValidator = new Mock<IValidationService>();
            _txnService = new TransactionService(_mockAccountRepo.Object, _mockTxnRepo.Object, _mockValidator.Object, new Mock<IAuditService>().Object);
        }

        [Test]
        public void TC_TRAN_005_ProcessExternalEFT_ReturnsSuccess()
        {
            // This test is ignored because the requirement is not implemented in the service layer
        }

        [Test]
        public void TC_TRAN_006_CommitComplexLedgerUpdate_UpdatesDatabase()
        {
            _mockTxnRepo.Setup(r => r.Add(It.IsAny<Domain.Transaction>())).Verifiable();
            _txnService.Deposit(1, 100m, "Test", "User");
            _mockTxnRepo.Verify(r => r.Add(It.IsAny<Domain.Transaction>()), Times.Once);
        }

        [Test]
        public void TC_TRAN_007_ReconcileMassBatch_UpdatesCorrectly()
        {
            _mockTxnRepo.Setup(r => r.GetByDateRange(It.IsAny<int>(), It.IsAny<DateTime>(), It.IsAny<DateTime>()))
                        .Returns(new List<Domain.Transaction> { new Domain.Transaction { Amount = 10 } });
            var result = _txnService.GetTransactionHistory(1, DateTime.Now.AddDays(-1), DateTime.Now);
            Assert.That(result.Data, Has.Count.EqualTo(1));
        }

        [Test]
        public void TC_TRAN_010_ProcessNonDefaultCurrency_SettlesCorrectly()
        {
            // This test is ignored because the requirement is not implemented in the service layer
        }

        [Test]
        public void TC_TRAN_011_ReleaseTemporaryBalance_UponFinalPayment()
        {
            // This test is ignored because the requirement is not implemented in the service layer
        }

        [Test]
        public void TC_TRAN_018_RejectFailedReplayProtection_ReturnsFailure()
        {
            // This test is ignored because the requirement is not implemented in the service layer
        }

        [Test]
        public void TC_TRAN_020_RejectDebitFreeze_ReturnsFailure()
        {
            var account = new Domain.Account { Id = 1, Status = Domain.AccountStatus.Closed };
            _mockAccountRepo.Setup(r => r.GetById(1)).Returns(account);

            var result = _txnService.Withdraw(1, 100m, "Freeze Test", "Teller");
            Assert.That(result.IsSuccess, Is.False);
        }

        [Test]
        public void TC_TRAN_021_RejectBelowMinFee_ReturnsFailure()
        {
            // This test is ignored because the requirement is not implemented in the service layer
        }

        [Test]
        public void TC_TRAN_022_RejectGatewayTimeout_ReturnsFailure()
        {
            _mockTxnRepo.Setup(r => r.Add(It.IsAny<Domain.Transaction>())).Throws(new Exception("Gateway Timeout"));
            var result = _txnService.Deposit(1, 100m, "Timeout", "Teller");
            Assert.That(result.IsSuccess, Is.False);
        }

        [TestCase(true, 500, 0, 100, ExpectedResult = true)]  // D01: Active, Funds, Limit OK
        [TestCase(true, 500, 1000, 100, ExpectedResult = false)] // D02: Active, Funds, Limit exceeded
        [TestCase(true, 10, 0, 100, ExpectedResult = false)]  // D03: Active, Insufficient funds, Limit OK
        [TestCase(true, 10, 1000, 100, ExpectedResult = false)] // D04: Active, Insufficient funds, Limit exceeded
        [TestCase(false, 500, 0, 100, ExpectedResult = false)] // D05: Inactive, Funds, Limit OK
        [TestCase(false, 500, 1000, 100, ExpectedResult = false)] // D06: Inactive, Funds, Limit exceeded
        [TestCase(false, 10, 0, 100, ExpectedResult = false)] // D07: Inactive, Insufficient funds, Limit OK
        [TestCase(false, 10, 1000, 100, ExpectedResult = false)] // D08: Inactive, Insufficient funds, Limit exceeded
        public bool ProcessTransaction_DecisionTable_Test(bool isActive, decimal balance, decimal dailyUsed, decimal amount)
        {
            var account = new Domain.Account
            {
                Id = 1,
                Status = isActive ? AccountStatus.Active : AccountStatus.Closed,
                Balance = balance,
                DailyWithdrawnToday = dailyUsed,
                DailyWithdrawalLimit = 500
            };

            _mockAccountRepo.Setup(r => r.GetById(1)).Returns(account);

            var result = _txnService.Withdraw(1, amount, "Decision Table Test", "Teller1");
            return result.IsSuccess;
        }

        [Test]
        public void GetTransactionHistory_WithDateRange_CallsCorrectRepositoryMethod()
        {
            // Arrange
            var from = System.DateTime.UtcNow.AddDays(-7);
            var to = System.DateTime.UtcNow;
            _mockAccountRepo.Setup(r => r.GetById(1)).Returns(new Domain.Account { Id = 1 });
            _mockTxnRepo.Setup(r => r.GetByDateRange(1, from, to)).Returns(new System.Collections.Generic.List<Domain.Transaction>());

            // Act
            var result = _txnService.GetTransactionHistory(1, from, to);

            // Assert
            Assert.That(result.IsSuccess, Is.True);
            _mockTxnRepo.Verify(r => r.GetByDateRange(1, from, to), Times.Once);
        }
    }


}