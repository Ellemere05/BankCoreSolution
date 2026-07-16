using BankCore.Core.Interfaces;
using BankCore.Core.Services;
using Moq;
using NUnit.Framework;
using Domain = BankCore.Core.Models; // Aliased to resolve ambiguous reference

namespace BankCore.Tests.NUnit
{
    [TestFixture]
    [Category("Functional")]
    public class TransferTests
    {
        private Mock<IAccountRepository> _mockAccountRepo;
        private Mock<ITransactionRepository> _mockTxnRepo;
        private TransactionService _txnService;

        [SetUp]
        public void SetUp()
        {
            _mockAccountRepo = new Mock<IAccountRepository>();
            _mockTxnRepo = new Mock<ITransactionRepository>();
            _txnService = new TransactionService(
                _mockAccountRepo.Object,
                _mockTxnRepo.Object,
                new Mock<IValidationService>().Object,
                new Mock<IAuditService>().Object
            );
        }

        // TC_TRAN_003: Execute inter-account transfer to active counterparty
        [Test, Category("Performance")]
        public void TC_TRAN_003_Transfer_ValidAccounts_UpdatesBalancesAtomically()
        {
            // Arrange
            var fromAcc = new Domain.Account { Id = 1, Balance = 1000, Status = Domain.AccountStatus.Active };
            var toAcc = new Domain.Account { Id = 2, Balance = 500, Status = Domain.AccountStatus.Active };
            _mockAccountRepo.Setup(r => r.GetById(1)).Returns(fromAcc);
            _mockAccountRepo.Setup(r => r.GetById(2)).Returns(toAcc);

            // Act
            var result = _txnService.Transfer(1, 2, 200, "Transfer Test", "Teller1");

            // Assert
            Assert.Multiple(() => {
                Assert.That(result.IsSuccess, Is.True);
                Assert.That(fromAcc.Balance, Is.EqualTo(800));
                Assert.That(toAcc.Balance, Is.EqualTo(700));
            });
        }

        // TC_TRAN_019: Reject inter-account transfers when target id is identical
        [Test]
        public void TC_TRAN_019_Transfer_IdenticalAccounts_ReturnsFailure()
        {
            var result = _txnService.Transfer(1, 1, 100, "Invalid Transfer", "Teller1");

            Assert.That(result.IsSuccess, Is.False);
        }

        // TC_TRAN_017: Rollback state on failure
        [Test]
        public void TC_TRAN_017_Transfer_RollbackOnFailure_EnsuresConsistency()
        {
            // Arrange: Force failure by mocking repository to return null for target
            var fromAcc = new Domain.Account { Id = 1, Balance = 1000, Status = Domain.AccountStatus.Active };
            _mockAccountRepo.Setup(r => r.GetById(1)).Returns(fromAcc);
            _mockAccountRepo.Setup(r => r.GetById(2)).Returns((Domain.Account)null); // Destination not found

            // Act
            var result = _txnService.Transfer(1, 2, 200, "Transfer Fail Test", "Teller1");

            // Assert
            Assert.Multiple(() => {
                Assert.That(result.IsSuccess, Is.False);
                Assert.That(fromAcc.Balance, Is.EqualTo(1000), "Source account balance should have rolled back.");
            });
        }

        [TestCase(0, "Transfer amount must be greater than zero.")]
        [TestCase(50001, "Single transfer cannot exceed R50000.00.")]
        [Category("Critical")]
        public void Transfer_InvalidAmounts_ReturnsFailure(decimal amount, string expectedError)
        {
            // Act
            var result = _txnService.Transfer(1, 2, amount, "Test", "Teller");

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(result.IsSuccess, Is.False);
                Assert.That(result.Message, Is.EqualTo(expectedError));
            });
        }

        [Test]
        public void TC_TRAN_016_Transfer_SourceAccountNotFound_ReturnsFailure()
        {
            // Arrange
            _mockAccountRepo.Setup(r => r.GetById(99)).Returns((Domain.Account?)null);

            // Act
            var result = _txnService.Transfer(99, 2, 500m, "Test", "Teller");

            // Assert
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Message, Is.EqualTo("Source account not found."));
        }

        [Test]
        public void TC_TRAN_016_Transfer_SourceAccountNotActive_ReturnsFailure()
        {
            // Arrange
            var fromAcc = new Domain.Account { Id = 1, Status = Domain.AccountStatus.Dormant };
            var toAcc = new Domain.Account { Id = 2, Status = Domain.AccountStatus.Active };

            _mockAccountRepo.Setup(r => r.GetById(1)).Returns(fromAcc);
            _mockAccountRepo.Setup(r => r.GetById(2)).Returns(toAcc);

            // Act
            var result = _txnService.Transfer(1, 2, 500m, "Test", "Teller");

            // Assert
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Message, Is.EqualTo("Source account is not Active."));
        }

        [Test]
        public void TC_TRAN_015_Transfer_InsufficientFunds_ReturnsFailure()
        {
            // Arrange
            var fromAcc = new Domain.Account { Id = 1, Status = Domain.AccountStatus.Active, Balance = 100m };
            var toAcc = new Domain.Account { Id = 2, Status = Domain.AccountStatus.Active };

            _mockAccountRepo.Setup(r => r.GetById(1)).Returns(fromAcc);
            _mockAccountRepo.Setup(r => r.GetById(2)).Returns(toAcc);

            // Act
            var result = _txnService.Transfer(1, 2, 500m, "Test", "Teller");

            // Assert
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Message, Is.EqualTo("Insufficient funds in source account."));
        }

        [Test]
        public void TC_TXN_032_Transfer_ToInactiveAccount_ReturnsFailure()
        {
            // Arrange
            int sourceAccountId = 1;
            int destAccountId = 2;
            decimal amount = 100m;

            // Source is active, but destination is Closed (Inactive)
            var sourceAccount = new Domain.Account { Id = sourceAccountId, Status = Domain.AccountStatus.Active, Balance = 1000m };
            var destAccount = new Domain.Account { Id = destAccountId, Status = Domain.AccountStatus.Closed, Balance = 0m };

            _mockAccountRepo.Setup(r => r.GetById(sourceAccountId)).Returns(sourceAccount);
            _mockAccountRepo.Setup(r => r.GetById(destAccountId)).Returns(destAccount);

            // Act
            var result = _txnService.Transfer(sourceAccountId, destAccountId, amount, "Test Transfer", "Teller1");

            // Assert
            // This test will FAIL until you add the status check in TransactionService.cs
            Assert.That(result.IsSuccess, Is.False, "Transfer should fail if destination account is not Active.");
            Assert.That(result.Message, Does.Contain("destination account"), "Error message should clearly state the destination account status issue.");
        }
    }
}