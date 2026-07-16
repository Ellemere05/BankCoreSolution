using BankCore.Core.Interfaces;
using BankCore.Core.Services;
using Moq;
using NUnit.Framework;
using Domain = BankCore.Core.Models; // Aliased to resolve ambiguous reference

namespace BankCore.Tests.NUnit
{
    [TestFixture]
    [Category("Functional")]
    public class WithdrawalTests
    {
        private Mock<IAccountRepository> _mockAccountRepo;
        private TransactionService _txnService;
        private Mock<ITransactionRepository> _mockTransactionRepo;

        [SetUp]
        public void SetUp()
        {
            _mockAccountRepo = new Mock<IAccountRepository>();
            _txnService = new TransactionService(
                _mockAccountRepo.Object,
                _mockTransactionRepo.Object,
                new Mock<IValidationService>().Object,
                new Mock<IAuditService>().Object
            );
        }

        // TC_TRAN_025: Boundary - Perfect remainder match
        [Test]
        public void TC_TRAN_025_Withdraw_ExactBalance_ReturnsSuccess()
        {
            var account = new Domain.Account { Id = 1, Status = Domain.AccountStatus.Active, Balance = 100 };
            _mockAccountRepo.Setup(r => r.GetById(1)).Returns(account);

            var result = _txnService.Withdraw(1, 100, "Boundary Test", "Teller1");

            Assert.That(result.IsSuccess, Is.True);
        }

        // TC_TRAN_026: Boundary - Outpace margin by one cent
        [Test]
        public void TC_TRAN_026_Withdraw_OverMarginByOneCent_ReturnsFailure()
        {
            var account = new Domain.Account { Id = 1, Status = Domain.AccountStatus.Active, Balance = 100 };
            _mockAccountRepo.Setup(r => r.GetById(1)).Returns(account);

            var result = _txnService.Withdraw(1, 100.01m, "Boundary Test", "Teller1");

            Assert.That(result.IsSuccess, Is.False);
        }

        [Test]
        public void TC_TRAN_031_Withdraw_ExactLimit_ReturnsSuccess()
        {
            var account = new Domain.Account { Id = 1, Status = Domain.AccountStatus.Active, Balance = 100 };
            _mockAccountRepo.Setup(r => r.GetById(1)).Returns(account);

            var result = _txnService.Withdraw(1, 100m, "Boundary Test", "Teller1");

            Assert.That(result.IsSuccess, Is.True);
        }

        [TestCase(0, "Withdrawal amount must be greater than zero.")]
        [TestCase(-10, "Withdrawal amount must be greater than zero.")]
        [TestCase(50001, "Single withdrawal cannot exceed R50000.00.")]
        [Category("Critical")]
        public void TC_TRAN_015_Withdraw_InvalidAmounts_ReturnsFailure(decimal amount, string expectedError)
        {
            // Act
            var result = _txnService.Withdraw(1, amount, "Test", "Teller");

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(result.IsSuccess, Is.False);
                Assert.That(result.Message, Is.EqualTo(expectedError));
            });
        }

        [Test]
        public void TC_TRAN_014_Withdraw_AccountNotFound_ReturnsFailure()
        {
            // Arrange
            _mockAccountRepo.Setup(r => r.GetById(99)).Returns((Domain.Account?)null);

            // Act
            var result = _txnService.Withdraw(99, 500m, "Test", "Teller");

            // Assert
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Message, Is.EqualTo("Account not found."));
        }

        [Test]
        public void TC_TRAN_033_DailyLimit_ResetsOnNewDate()
        {
            // Arrange
            int accountId = 1;

            // We want to mock a scenario where the user has already withdrawn 5000 yesterday.
            // The service should ONLY look at transactions from today to calculate the daily limit.
            _mockTransactionRepo.Setup(r => r.GetByDateRange(
                accountId,
                DateTime.Today,
                It.IsAny<DateTime>())) // Querying from today onwards
                .Returns(new List<Domain.Transaction>()); // Returns empty for today

            // We also need to setup the mock for the previous day if the service logic 
            // happens to query the repository for the full history
            _mockTransactionRepo.Setup(r => r.GetByDateRange(
                accountId,
                It.Is<DateTime>(d => d < DateTime.Today),
                It.IsAny<DateTime>()))
                .Returns(new List<Domain.Transaction> {
            new Domain.Transaction { Amount = 5000.00m, Timestamp = DateTime.Today.AddDays(-1) }
                });

            // Act
            var result = _txnService.Withdraw(accountId, 100.00m, "Test Withdrawal", "Teller1");

            // Assert
            // Because we mocked today's transactions as empty, the daily limit should be reset.
            Assert.That(result.IsSuccess, Is.True, "Withdrawal should succeed on the new day because the limit should reset.");
        }
    }
}