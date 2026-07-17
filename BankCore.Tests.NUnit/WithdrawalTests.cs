using BankCore.Core.Interfaces;
using BankCore.Core.Services;
using Moq;
using NUnit.Framework;
using Domain = BankCore.Core.Models;
using System;
using System.Collections.Generic;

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
            _mockTransactionRepo = new Mock<ITransactionRepository>();
            _txnService = new TransactionService(
                _mockAccountRepo.Object,
                _mockTransactionRepo.Object,
                new Mock<IValidationService>().Object,
                new Mock<IAuditService>().Object
            );
        }

        [Test]
        public void TC_TRAN_025_withdraw_exactbalance_returntrue()
        {
            var account = new Domain.Account { Id = 1, Status = Domain.AccountStatus.Active, Balance = 100 };
            _mockAccountRepo.Setup(r => r.GetById(1)).Returns(account);
            var result = _txnService.Withdraw(1, 100, "Boundary Test", "Teller1");
            Assert.That(result.IsSuccess, Is.True);
        }

        [Test]
        public void TC_TRAN_026_withdraw_overmarginbyonecent_returnfailure()
        {
            var account = new Domain.Account { Id = 1, Status = Domain.AccountStatus.Active, Balance = 100 };
            _mockAccountRepo.Setup(r => r.GetById(1)).Returns(account);
            var result = _txnService.Withdraw(1, 100.01m, "Boundary Test", "Teller1");
            Assert.That(result.IsSuccess, Is.False);
        }

        [Test]
        public void TC_TRAN_031_withdraw_exactlimit_returntrue()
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
        public void TC_TRAN_015_withdraw_invalidamounts_returnfailure(decimal amount, string expectedError)
        {
            var result = _txnService.Withdraw(1, amount, "Test", "Teller");
            Assert.Multiple(() =>
            {
                Assert.That(result.IsSuccess, Is.False);
                Assert.That(result.Message, Is.EqualTo(expectedError));
            });
        }

        [Test]
        public void TC_TRAN_014_withdraw_accountnotfound_returnfailure()
        {
            _mockAccountRepo.Setup(r => r.GetById(99)).Returns((Domain.Account?)null);
            var result = _txnService.Withdraw(99, 500m, "Test", "Teller");
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Message, Is.EqualTo("Account not found."));
        }

        [Test]
        public void TC_TRAN_033_dailylimit_resetsonnewdate_returntrue()
        {
            int accountId = 1;
            _mockTransactionRepo.Setup(r => r.GetByDateRange(accountId, DateTime.Today, It.IsAny<DateTime>()))
                .Returns(new List<Domain.Transaction>());
            _mockTransactionRepo.Setup(r => r.GetByDateRange(accountId, It.Is<DateTime>(d => d < DateTime.Today), It.IsAny<DateTime>()))
                .Returns(new List<Domain.Transaction> { new Domain.Transaction { Amount = 5000.00m, Timestamp = DateTime.Today.AddDays(-1) } });
            var result = _txnService.Withdraw(accountId, 100.00m, "Test Withdrawal", "Teller1");
            Assert.That(result.IsSuccess, Is.True);
        }
    }
}