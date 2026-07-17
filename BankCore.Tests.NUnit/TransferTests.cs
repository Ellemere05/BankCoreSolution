using BankCore.Core.Interfaces;
using BankCore.Core.Services;
using Moq;
using NUnit.Framework;
using Domain = BankCore.Core.Models;
using System.Collections.Generic;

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

        [Test, Category("Performance")]
        public void TC_TRAN_003_transfer_validaccounts_returntrue()
        {
            var fromAcc = new Domain.Account { Id = 1, Balance = 1000, Status = Domain.AccountStatus.Active };
            var toAcc = new Domain.Account { Id = 2, Balance = 500, Status = Domain.AccountStatus.Active };
            _mockAccountRepo.Setup(r => r.GetById(1)).Returns(fromAcc);
            _mockAccountRepo.Setup(r => r.GetById(2)).Returns(toAcc);
            var result = _txnService.Transfer(1, 2, 200, "Transfer Test", "Teller1");
            Assert.Multiple(() => {
                Assert.That(result.IsSuccess, Is.True);
                Assert.That(fromAcc.Balance, Is.EqualTo(800));
                Assert.That(toAcc.Balance, Is.EqualTo(700));
            });
        }

        [Test]
        public void TC_TRAN_019_transfer_identicalaccounts_returnfailure()
        {
            var result = _txnService.Transfer(1, 1, 100, "Invalid Transfer", "Teller1");
            Assert.That(result.IsSuccess, Is.False);
        }

        [Test]
        public void TC_TRAN_017_transfer_rollbackonfailure_returntrue()
        {
            var fromAcc = new Domain.Account { Id = 1, Balance = 1000, Status = Domain.AccountStatus.Active };
            _mockAccountRepo.Setup(r => r.GetById(1)).Returns(fromAcc);
            _mockAccountRepo.Setup(r => r.GetById(2)).Returns((Domain.Account)null);
            var result = _txnService.Transfer(1, 2, 200, "Transfer Fail Test", "Teller1");
            Assert.Multiple(() => {
                Assert.That(result.IsSuccess, Is.False);
                Assert.That(fromAcc.Balance, Is.EqualTo(1000));
            });
        }

        [TestCase(0, "Transfer amount must be greater than zero.")]
        [TestCase(50001, "Single transfer cannot exceed R50000.00.")]
        [Category("Critical")]
        public void transfer_invalidamounts_returnfailure(decimal amount, string expectedError)
        {
            var result = _txnService.Transfer(1, 2, amount, "Test", "Teller");
            Assert.Multiple(() =>
            {
                Assert.That(result.IsSuccess, Is.False);
                Assert.That(result.Message, Is.EqualTo(expectedError));
            });
        }

        [Test]
        public void TC_TRAN_016_transfer_sourceaccountnotfound_returnfailure()
        {
            _mockAccountRepo.Setup(r => r.GetById(99)).Returns((Domain.Account?)null);
            var result = _txnService.Transfer(99, 2, 500m, "Test", "Teller");
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Message, Is.EqualTo("Source account not found."));
        }

        [Test]
        public void transfer_sourceaccountnotactive_returnfailure()
        {
            var fromAcc = new Domain.Account { Id = 1, Status = Domain.AccountStatus.Dormant };
            var toAcc = new Domain.Account { Id = 2, Status = Domain.AccountStatus.Active };
            _mockAccountRepo.Setup(r => r.GetById(1)).Returns(fromAcc);
            _mockAccountRepo.Setup(r => r.GetById(2)).Returns(toAcc);
            var result = _txnService.Transfer(1, 2, 500m, "Test", "Teller");
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Message, Is.EqualTo("Source account is not Active."));
        }

        [Test]
        public void TC_TRAN_015_transfer_insufficientfunds_returnfailure()
        {
            var fromAcc = new Domain.Account { Id = 1, Status = Domain.AccountStatus.Active, Balance = 100m };
            var toAcc = new Domain.Account { Id = 2, Status = Domain.AccountStatus.Active };
            _mockAccountRepo.Setup(r => r.GetById(1)).Returns(fromAcc);
            _mockAccountRepo.Setup(r => r.GetById(2)).Returns(toAcc);
            var result = _txnService.Transfer(1, 2, 500m, "Test", "Teller");
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Message, Is.EqualTo("Insufficient funds in source account."));
        }

        [Test]
        public void TC_TRAN_032_transfer_toinactiveaccount_returnfailure()
        {
            int sourceAccountId = 1;
            int destAccountId = 2;
            decimal amount = 100m;
            var sourceAccount = new Domain.Account { Id = sourceAccountId, Status = Domain.AccountStatus.Active, Balance = 1000m };
            var destAccount = new Domain.Account { Id = destAccountId, Status = Domain.AccountStatus.Closed, Balance = 0m };
            _mockAccountRepo.Setup(r => r.GetById(sourceAccountId)).Returns(sourceAccount);
            _mockAccountRepo.Setup(r => r.GetById(destAccountId)).Returns(destAccount);
            var result = _txnService.Transfer(sourceAccountId, destAccountId, amount, "Test Transfer", "Teller1");
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Message, Does.Contain("destination account"));
        }
    }
}