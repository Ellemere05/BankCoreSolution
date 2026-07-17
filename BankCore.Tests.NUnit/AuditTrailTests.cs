using NUnit.Framework;
using Moq;
using BankCore.Core.Services;
using BankCore.Core.Interfaces;
using Domain = BankCore.Core.Models;

namespace BankCore.Tests.NUnit
{
    [TestFixture]
    [Category("Functional")]
    public class AuditTrailTests
    {
        private Mock<IAuditService> _mockAudit;
        private TransactionService _txnService;
        private Mock<IAccountRepository> _mockAccountRepo;

        [SetUp]
        public void SetUp()
        {
            _mockAudit = new Mock<IAuditService>();
            _mockAccountRepo = new Mock<IAccountRepository>();
            _mockAccountRepo.Setup(r => r.GetById(It.IsAny<int>()))
                .Returns(new Domain.Account { Id = 1, Status = Domain.AccountStatus.Active });
            _txnService = new TransactionService(
                _mockAccountRepo.Object,
                new Mock<ITransactionRepository>().Object,
                new Mock<IValidationService>().Object,
                _mockAudit.Object
            );
        }

        [Test]
        public void TC_TRAN_008_deposit_successfulrun_populatesaudittrail_returntrue()
        {
            _txnService.Deposit(1, 100, "Deposit Audit Test", "Teller1");
            _mockAudit.Verify(a => a.Log(
                It.Is<string>(s => s == "DEPOSIT"),
                It.Is<string>(s => s == "Teller1"),
                It.IsAny<string>(),
                It.IsAny<string>(),
                true,
                It.IsAny<string>()), Times.Once);
        }
    }
}