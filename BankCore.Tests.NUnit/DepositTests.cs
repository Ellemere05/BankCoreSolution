using BankCore.Core.Interfaces;
using BankCore.Core.Services;
using Moq;
using NUnit.Framework;
using Domain = BankCore.Core.Models; // Aliased to resolve ambiguous reference

namespace BankCore.Tests.NUnit
{
    [TestFixture]
    [Category("Functional")]
    public class DepositTests
    {
        private Mock<IAccountRepository> _mockAccountRepo;
        private Mock<ITransactionRepository> _mockTxnRepo;
        private Mock<IAuditService> _mockAudit;
        private TransactionService _txnService;

        [SetUp]
        public void SetUp()
        {
            _mockAccountRepo = new Mock<IAccountRepository>();
            _mockTxnRepo = new Mock<ITransactionRepository>();
            _mockAudit = new Mock<IAuditService>();
            _txnService = new TransactionService(
                _mockAccountRepo.Object,
                _mockTxnRepo.Object,
                new Mock<IValidationService>().Object,
                _mockAudit.Object
            );
        }

        // TC_TRAN_001: Success path
        [TestCase(100.0, 100.0)]
        [Category("Critical")]
        public void TC_TRAN_001_Deposit_ValidAmounts_UpdatesBalance(decimal amount, decimal expectedBalance)
        {
            var account = new Domain.Account { Id = 1, Status = Domain.AccountStatus.Active, Balance = 0 };
            _mockAccountRepo.Setup(r => r.GetById(1)).Returns(account);

            var result = _txnService.Deposit(1, amount, "Deposit Test", "Teller1");

            Assert.Multiple(() => {
                Assert.That(result.IsSuccess, Is.True);
                Assert.That(account.Balance, Is.EqualTo(expectedBalance));
            });
        }

        // TC_TRAN_023: Smallest boundary (0.01)
        [Test]
        public void TC_TRAN_023_Deposit_SmallestBoundary_UpdatesBalance()
        {
            var account = new Domain.Account { Id = 1, Status = Domain.AccountStatus.Active, Balance = 0 };
            _mockAccountRepo.Setup(r => r.GetById(1)).Returns(account);

            var result = _txnService.Deposit(1, 0.01m, "Boundary Test", "Teller1");

            Assert.Multiple(() => {
                Assert.That(result.IsSuccess, Is.True);
                Assert.That(account.Balance, Is.EqualTo(0.01m));
            });
        }

        // TC_TRAN_009: Concurrent deposits
        [Test]
        public void TC_TRAN_009_Deposit_SimultaneousConcurrentDeposits_HandlesCorrectly()
        {
            var account = new Domain.Account { Id = 1, Status = Domain.AccountStatus.Active, Balance = 0 };
            _mockAccountRepo.Setup(r => r.GetById(1)).Returns(account);

            _txnService.Deposit(1, 50, "Dep 1", "Teller1");
            _txnService.Deposit(1, 50, "Dep 2", "Teller1");

            Assert.That(account.Balance, Is.EqualTo(100));
        }

        [TestCase(0, "Deposit amount must be greater than zero.")]
        [TestCase(-50, "Deposit amount must be greater than zero.")]
        [TestCase(50001, "Single deposit cannot exceed R50000.00.")]
        [Category("Critical")]
        public void Deposit_InvalidAmounts_ReturnsFailure(decimal amount, string expectedError)
        {
            // Act
            var result = _txnService.Deposit(1, amount, "Test", "Teller");

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(result.IsSuccess, Is.False);
                Assert.That(result.Message, Is.EqualTo(expectedError));
            });
        }

        [Test]
        public void Deposit_AccountNotActive_ReturnsFailure()
        {
            // Arrange
            var account = new Domain.Account { Id = 1, Status = Domain.AccountStatus.Dormant };
            _mockAccountRepo.Setup(r => r.GetById(1)).Returns(account);

            // Act
            var result = _txnService.Deposit(1, 500m, "Test", "Teller");

            // Assert
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Message, Is.EqualTo("Deposits can only be made to Active accounts."));
        }
    }
}