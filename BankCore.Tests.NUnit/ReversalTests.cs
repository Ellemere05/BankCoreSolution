using NUnit.Framework;
using Moq;
using BankCore.Core.Services;
using BankCore.Core.Interfaces;
using Domain = BankCore.Core.Models;

namespace BankCore.Tests.NUnit
{
    [TestFixture]
    [Category("Functional")]
    public class ReversalTests
    {
        private Mock<ITransactionRepository> _mockTxnRepo;
        private Mock<IAccountRepository> _mockAccRepo;
        private TransactionService _txnService;

        [SetUp]
        public void SetUp()
        {
            _mockTxnRepo = new Mock<ITransactionRepository>();
            _mockAccRepo = new Mock<IAccountRepository>();
            _txnService = new TransactionService(
                _mockAccRepo.Object,
                _mockTxnRepo.Object,
                new Mock<IValidationService>().Object,
                new Mock<IAuditService>().Object
            );
        }

        [Test]
        [Retry(3)]
        public void TC_TRAN_012_reversetransaction_validwindow_returntrue()
        {
            string txnRef = "TXN-1";
            var originalTxn = new Domain.Transaction
            {
                Id = 1,
                Type = Domain.TransactionType.Deposit,
                Amount = 100,
                AccountId = 1,
                Status = Domain.TransactionStatus.Completed,
                Timestamp = System.DateTime.UtcNow.AddHours(-1)
            };
            var acc = new Domain.Account { Id = 1, Balance = 100 };
            _mockTxnRepo.Setup(r => r.GetByReference(txnRef)).Returns(originalTxn);
            _mockAccRepo.Setup(r => r.GetById(1)).Returns(acc);
            var result = _txnService.ReverseTransaction(txnRef, "Correction requested by admin", "Admin1");
            Assert.Multiple(() => {
                Assert.That(result.IsSuccess, Is.True);
                Assert.That(originalTxn.Status, Is.EqualTo(Domain.TransactionStatus.Reversed));
            });
        }

        [Test]
        public void reversetransaction_emptyreference_returnfailure()
        {
            var result = _txnService.ReverseTransaction("", "Mistake", "Admin");
            Assert.That(result.IsSuccess, Is.False);
        }

        [Test]
        public void reversetransaction_transactionnotfound_returnfailure()
        {
            _mockTxnRepo.Setup(r => r.GetByReference("TXN-123")).Returns((Domain.Transaction?)null);
            var result = _txnService.ReverseTransaction("TXN-123", "Mistake", "Admin");
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Message, Is.EqualTo("Transaction not found."));
        }

        [Test]
        public void reversetransaction_alreadyreversed_returnfailure()
        {
            var txn = new Domain.Transaction { Status = Domain.TransactionStatus.Reversed };
            _mockTxnRepo.Setup(r => r.GetByReference("TXN-123")).Returns(txn);
            var result = _txnService.ReverseTransaction("TXN-123", "Mistake", "Admin");
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Message, Is.EqualTo("Transaction has already been reversed."));
        }

        [Test]
        public void reversetransaction_notcompleted_returnfailure()
        {
            var txn = new Domain.Transaction { Status = Domain.TransactionStatus.Pending };
            _mockTxnRepo.Setup(r => r.GetByReference("TXN-123")).Returns(txn);
            var result = _txnService.ReverseTransaction("TXN-123", "Mistake", "Admin");
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Message, Is.EqualTo("Only Completed transactions can be reversed."));
        }

        [Test]
        public void reversetransaction_outsidetimewindow_returnfailure()
        {
            var txn = new Domain.Transaction { Status = Domain.TransactionStatus.Completed, Timestamp = System.DateTime.UtcNow.AddHours(-48) };
            _mockTxnRepo.Setup(r => r.GetByReference("TXN-123")).Returns(txn);
            var result = _txnService.ReverseTransaction("TXN-123", "Mistake", "Admin");
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Message, Does.Contain("expired"));
        }

        [Test]
        public void reversetransaction_insufficientfundstoreversedeposit_returnfailure()
        {
            var txn = new Domain.Transaction { Status = Domain.TransactionStatus.Completed, Timestamp = System.DateTime.UtcNow, Type = Domain.TransactionType.Deposit, Amount = 500m, AccountId = 1 };
            var account = new Domain.Account { Id = 1, Balance = 100m };
            _mockTxnRepo.Setup(r => r.GetByReference("TXN-123")).Returns(txn);
            _mockAccRepo.Setup(r => r.GetById(1)).Returns(account);
            var result = _txnService.ReverseTransaction("TXN-123", "Mistake", "Admin");
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Message, Is.EqualTo("Insufficient funds to reverse this deposit."));
        }

        [Test]
        public void reversetransaction_withdrawal_increasesbalance_returntrue()
        {
            var txn = new Domain.Transaction { Status = Domain.TransactionStatus.Completed, Timestamp = System.DateTime.UtcNow, Type = Domain.TransactionType.Withdrawal, Amount = 500m, AccountId = 1 };
            var account = new Domain.Account { Id = 1, Balance = 100m };
            _mockTxnRepo.Setup(r => r.GetByReference("TXN-123")).Returns(txn);
            _mockAccRepo.Setup(r => r.GetById(1)).Returns(account);
            var result = _txnService.ReverseTransaction("TXN-123", "Mistake", "Admin");
            Assert.Multiple(() =>
            {
                Assert.That(result.IsSuccess, Is.True);
                Assert.That(account.Balance, Is.EqualTo(600m));
                _mockTxnRepo.Verify(r => r.Update(It.IsAny<Domain.Transaction>()), Times.Once);
            });
        }
    }
}