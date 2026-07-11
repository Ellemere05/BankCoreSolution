using NUnit.Framework;
using Moq;
using BankCore.Core.Services;
using BankCore.Core.Interfaces;
using Domain = BankCore.Core.Models; // Aliased to resolve ambiguous reference

namespace BankCore.Tests.NUnit
{
    [TestFixture]
    [Category("Functional")]
    public class WithdrawalTests
    {
        private Mock<IAccountRepository> _mockAccountRepo;
        private TransactionService _txnService;

        [SetUp]
        public void SetUp()
        {
            _mockAccountRepo = new Mock<IAccountRepository>();
            _txnService = new TransactionService(
                _mockAccountRepo.Object,
                new Mock<ITransactionRepository>().Object,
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
    }
}