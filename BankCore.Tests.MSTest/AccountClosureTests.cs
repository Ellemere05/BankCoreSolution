using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using Moq;
using BankCore.Core.Services;
using BankCore.Core.Interfaces;
using BankCore.Core.Models;

namespace BankCore.Tests.MSTest
{
    [TestClass]
    public class AccountClosureTests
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
        public void TC_ACCT_007_closeaccount_zerobalance_returntrue()
        {
            int targetAccountId = 1;
            string requestedBy = "manager";
            var existingAccount = new Account { Id = targetAccountId, Balance = 0m, Status = AccountStatus.Active, DateClosed = null };
            _mockAccountRepo.Setup(r => r.GetById(targetAccountId)).Returns(existingAccount);
            var result = _accountService.CloseAccount(targetAccountId, requestedBy);
            Assert.IsTrue(result.IsSuccess);
            Assert.IsNotNull(result.Data);
            Assert.AreEqual(AccountStatus.Closed, result.Data.Status);
            Assert.IsNotNull(result.Data.DateClosed);
            _mockAccountRepo.Verify(r => r.Update(It.Is<Account>(a => a.Id == targetAccountId && a.Status == AccountStatus.Closed)), Times.Once);
        }

        [TestMethod]
        public void TC_ACCT_011_setdormant_activeaccount_returntrue()
        {
            _mockAccountRepo.Setup(r => r.GetById(1)).Returns(new Account { Id = 1, Status = AccountStatus.Active });
            var result = _accountService.SetDormant(1);
            Assert.IsTrue(result.IsSuccess);
        }

        [TestMethod]
        public void TC_ACCT_012_reactivateaccount_validdeposit_returntrue()
        {
            _mockAccountRepo.Setup(r => r.GetById(1)).Returns(new Account { Id = 1, Status = AccountStatus.Dormant });
            var result = _accountService.ReactivateAccount(1, 50m);
            Assert.IsTrue(result.IsSuccess);
        }

        [TestMethod]
        public void TC_ACCT_018_closeaccount_positivebalance_returnfailure()
        {
            int targetAccountId = 1;
            string requestedBy = "teller";
            var existingAccount = new Account { Id = targetAccountId, Balance = 500m, Status = AccountStatus.Active };
            _mockAccountRepo.Setup(r => r.GetById(targetAccountId)).Returns(existingAccount);
            var result = _accountService.CloseAccount(targetAccountId, requestedBy);
            Assert.IsFalse(result.IsSuccess);
            Assert.IsFalse(string.IsNullOrEmpty(result.Message));
            Assert.AreEqual(AccountStatus.Active, existingAccount.Status);
            _mockAccountRepo.Verify(r => r.Update(It.IsAny<Account>()), Times.Never);
        }

        [TestMethod]
        public void TC_ACCT_019_closeaccount_alreadyclosed_returnfailure()
        {
            int targetAccountId = 3;
            string requestedBy = "admin";
            var alreadyClosedAccount = new Account { Id = targetAccountId, Balance = 0m, Status = AccountStatus.Closed };
            _mockAccountRepo.Setup(r => r.GetById(targetAccountId)).Returns(alreadyClosedAccount);
            var result = _accountService.CloseAccount(targetAccountId, requestedBy);
            Assert.IsFalse(result.IsSuccess);
            Assert.IsFalse(string.IsNullOrEmpty(result.Message));
            _mockAccountRepo.Verify(r => r.Update(It.IsAny<Account>()), Times.Never);
        }

        [TestMethod]
        public void TC_ACCT_020_setdormant_closedaccount_returnfailure()
        {
            _mockAccountRepo.Setup(r => r.GetById(1)).Returns(new Account { Id = 1, Status = AccountStatus.Closed });
            try { _accountService.SetDormant(1); }
            catch (InvalidOperationException) { return; }
            Assert.Fail("An InvalidOperationException should have been thrown.");
        }

        [TestMethod]
        public void TC_ACCT_021_reactivateaccount_activeaccount_returnfailure()
        {
            _mockAccountRepo.Setup(r => r.GetById(1)).Returns(new Account { Id = 1, Status = AccountStatus.Active });
            var result = _accountService.ReactivateAccount(1, 100m);
            Assert.IsFalse(result.IsSuccess);
        }

        [TestMethod]
        public void TC_ACCT_022_reactivateaccount_deposittoolow_returnfailure()
        {
            _mockAccountRepo.Setup(r => r.GetById(1)).Returns(new Account { Id = 1, Status = AccountStatus.Dormant });
            var result = _accountService.ReactivateAccount(1, 49.99m);
            Assert.IsFalse(result.IsSuccess);
        }

        [TestMethod]
        public void TC_ACCT_030_closeaccount_negativebalance_returnfailure()
        {
            int targetAccountId = 1;
            string requestedBy = "teller";
            var existingAccount = new Account { Id = targetAccountId, Balance = -500m, Status = AccountStatus.Active };
            _mockAccountRepo.Setup(r => r.GetById(targetAccountId)).Returns(existingAccount);
            var result = _accountService.CloseAccount(targetAccountId, requestedBy);
            Assert.IsFalse(result.IsSuccess);
            Assert.IsFalse(string.IsNullOrEmpty(result.Message));
            Assert.AreEqual(AccountStatus.Active, existingAccount.Status);
            _mockAccountRepo.Verify(r => r.Update(It.IsAny<Account>()), Times.Never);
        }

        [TestMethod]
        public void TC_ACCT_029_closeaccount_balanceonecent_boundarytest()
        {
            int targetAccountId = 2;
            string requestedBy = "teller";
            var boundaryAccount = new Account { Id = targetAccountId, Balance = 0.01m, Status = AccountStatus.Active };
            _mockAccountRepo.Setup(r => r.GetById(targetAccountId)).Returns(boundaryAccount);
            var result = _accountService.CloseAccount(targetAccountId, requestedBy);
            Assert.IsFalse(result.IsSuccess);
            Assert.IsFalse(string.IsNullOrEmpty(result.Message));
            Assert.AreEqual(AccountStatus.Active, boundaryAccount.Status);
            _mockAccountRepo.Verify(r => r.Update(It.IsAny<Account>()), Times.Never);
        }

        [TestMethod]
        public void closeaccount_accountnotfound_returnfailure()
        {
            _mockAccountRepo.Setup(r => r.GetById(99)).Returns((Account?)null);
            var result = _accountService.CloseAccount(99, "Admin");
            Assert.IsFalse(result.IsSuccess);
            Assert.AreEqual("Account not found.", result.Message);
        }

        [TestMethod]
        public void setdormant_accountnotfound_returnfailure()
        {
            _mockAccountRepo.Setup(r => r.GetById(99)).Returns((Account?)null);
            var result = _accountService.SetDormant(99);
            Assert.IsFalse(result.IsSuccess);
            Assert.AreEqual("Account not found.", result.Message);
        }

        [TestMethod]
        public void reactivateaccount_accountnotfound_returnfailure()
        {
            _mockAccountRepo.Setup(r => r.GetById(99)).Returns((Account?)null);
            var result = _accountService.ReactivateAccount(99, 100m);
            Assert.IsFalse(result.IsSuccess);
            Assert.AreEqual("Account not found.", result.Message);
        }
    }
}