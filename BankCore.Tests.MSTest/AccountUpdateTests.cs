using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using BankCore.Core.Services;
using BankCore.Core.Interfaces;
using BankCore.Core.Models;

namespace BankCore.Tests.MSTest
{
    [TestClass]
    public class AccountUpdateTests
    {
        private Mock<IAccountRepository> _mockAccountRepo;
        private Mock<IValidationService> _mockValidator;
        private Mock<IAuditService> _mockAudit;
        private AccountService _accountService;

        [TestInitialize]
        public void TestInitialize()
        {
            _mockAccountRepo = new Mock<IAccountRepository>();
            _mockValidator = new Mock<IValidationService>();
            _mockAudit = new Mock<IAuditService>();
            _mockValidator.Setup(v => v.IsValidName(It.IsAny<string>())).Returns(true);
            _mockValidator.Setup(v => v.IsValidBranchCode(It.IsAny<string>())).Returns(true);
            _mockAccountRepo.Setup(r => r.Update(It.IsAny<Account>()));
            _mockAudit.Setup(a => a.Log(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<string>()));
            _accountService = new AccountService(_mockAccountRepo.Object, _mockValidator.Object, _mockAudit.Object);
        }

        [TestCleanup]
        public void TestCleanup()
        {
            _accountService = null;
        }

        [TestMethod]
        public void TC_ACCT_006_updateaccount_validdata_returntrue()
        {
            int targetAccountId = 1;
            string newOwnerName = "Amy Baker";
            string newBranchCode = "051001";
            var existingAccount = new Account { Id = targetAccountId, OwnerName = "Amy-Lee Baker", BranchCode = "632005", Status = AccountStatus.Active };
            _mockAccountRepo.Setup(r => r.GetById(targetAccountId)).Returns(existingAccount);
            var result = _accountService.UpdateAccount(targetAccountId, newOwnerName, newBranchCode);
            Assert.IsTrue(result.IsSuccess);
            Assert.IsNotNull(result.Data);
            Assert.AreEqual(newOwnerName, result.Data.OwnerName);
            Assert.AreEqual(newBranchCode, result.Data.BranchCode);
            _mockAccountRepo.Verify(r => r.Update(It.Is<Account>(a => a.Id == targetAccountId)), Times.Once);
        }

        [TestMethod]
        public void TC_ACCT_017_updateaccount_closedaccount_returnfailure()
        {
            int targetAccountId = 5;
            string newOwnerName = "New Name";
            string newBranchCode = "051001";
            var closedAccount = new Account { Id = targetAccountId, OwnerName = "Old Name", BranchCode = "632005", Status = AccountStatus.Closed };
            _mockAccountRepo.Setup(r => r.GetById(targetAccountId)).Returns(closedAccount);
            var result = _accountService.UpdateAccount(targetAccountId, newOwnerName, newBranchCode);
            Assert.IsFalse(result.IsSuccess);
            Assert.IsFalse(string.IsNullOrEmpty(result.Message));
            Assert.AreEqual("Old Name", closedAccount.OwnerName);
            _mockAccountRepo.Verify(r => r.Update(It.IsAny<Account>()), Times.Never);
        }

        [TestMethod]
        [TestCategory("Functional")]
        public void updateaccount_accountnotfound_returnfailure()
        {
            _mockAccountRepo.Setup(r => r.GetById(99)).Returns((Account?)null);
            var result = _accountService.UpdateAccount(99, "New Name", "BR001");
            Assert.IsFalse(result.IsSuccess);
            Assert.AreEqual("Account not found.", result.Message);
        }

        [TestMethod]
        [TestCategory("Functional")]
        public void updateaccount_invalidownername_returnfailure()
        {
            var account = new Account { Id = 1, Status = AccountStatus.Active };
            _mockAccountRepo.Setup(r => r.GetById(1)).Returns(account);
            _mockValidator.Setup(v => v.IsValidName("")).Returns(false);
            var result = _accountService.UpdateAccount(1, "", "BR001");
            Assert.IsFalse(result.IsSuccess);
            Assert.AreEqual("Invalid owner name.", result.Message);
        }

        [TestMethod]
        [TestCategory("Functional")]
        public void updateaccount_invalidbranchcode_returnfailure()
        {
            var account = new Account { Id = 1, Status = AccountStatus.Active };
            _mockAccountRepo.Setup(r => r.GetById(1)).Returns(account);
            _mockValidator.Setup(v => v.IsValidName("Valid Name")).Returns(true);
            _mockValidator.Setup(v => v.IsValidBranchCode("INVALID")).Returns(false);
            var result = _accountService.UpdateAccount(1, "Valid Name", "INVALID");
            Assert.IsFalse(result.IsSuccess);
            Assert.AreEqual("Invalid branch code.", result.Message);
        }
    }
}