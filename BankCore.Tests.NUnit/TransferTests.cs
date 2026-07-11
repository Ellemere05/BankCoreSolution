using NUnit.Framework;
using Moq;
using BankCore.Core.Services;
using BankCore.Core.Interfaces;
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
    }
}