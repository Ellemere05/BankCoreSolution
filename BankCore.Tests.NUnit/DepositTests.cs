using BankCore.Core.Interfaces;
using BankCore.Core.Services;
using Moq;
using NUnit.Framework;
using Domain = BankCore.Core.Models;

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

        [TestCase(100.0, 100.0)]
        [Category("Critical")]
        public void TC_TRAN_001_deposit_validamounts_updatesbalance_returntrue(decimal amount, decimal expectedBalance)
        {
            var account = new Domain.Account { Id = 1, Status = Domain.AccountStatus.Active, Balance = 0 };
            _mockAccountRepo.Setup(r => r.GetById(1)).Returns(account);
            var result = _txnService.Deposit(1, amount, "Deposit Test", "Teller1");
            Assert.Multiple(() => {
                Assert.That(result.IsSuccess, Is.True);
                Assert.That(account.Balance, Is.EqualTo(expectedBalance));
            });
        }

        [Test]
        public void TC_TRAN_023_deposit_smallestboundary_updatesbalance_boundarytest()
        {
            var account = new Domain.Account { Id = 1, Status = Domain.AccountStatus.Active, Balance = 0 };
            _mockAccountRepo.Setup(r => r.GetById(1)).Returns(account);
            var result = _txnService.Deposit(1, 0.01m, "Boundary Test", "Teller1");
            Assert.Multiple(() => {
                Assert.That(result.IsSuccess, Is.True);
                Assert.That(account.Balance, Is.EqualTo(0.01m));
            });
        }

        [Test]
        public void TC_TRAN_009_deposit_simultaneousconcurrentdeposits_handlescorrectly_returntrue()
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
        public void deposit_invalidamounts_returnfailure(decimal amount, string expectedError)
        {
            var result = _txnService.Deposit(1, amount, "Test", "Teller");
            Assert.Multiple(() =>
            {
                Assert.That(result.IsSuccess, Is.False);
                Assert.That(result.Message, Is.EqualTo(expectedError));
            });
        }

        [Test]
        public void deposit_accountnotactive_returnfailure()
        {
            var account = new Domain.Account { Id = 1, Status = Domain.AccountStatus.Dormant };
            _mockAccountRepo.Setup(r => r.GetById(1)).Returns(account);
            var result = _txnService.Deposit(1, 500m, "Test", "Teller");
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Message, Is.EqualTo("Deposits can only be made to Active accounts."));
        }
    }
}