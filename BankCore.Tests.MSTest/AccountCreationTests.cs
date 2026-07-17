using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using Moq;
using BankCore.Core.Services;
using BankCore.Core.Interfaces;
using BankCore.Core.Models;

namespace BankCore.Tests.MSTest
{
    [TestClass]
    public class AccountCreationTests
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
            _mockValidator.Setup(v => v.IsValidSouthAfricanIdNumber(It.IsAny<string>())).Returns(true);
            _mockValidator.Setup(v => v.IsValidBranchCode(It.IsAny<string>())).Returns(true);
            _mockAccountRepo.Setup(r => r.Add(It.IsAny<Account>()));
            _mockAudit.Setup(a => a.Log(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<string>()));
            _accountService = new AccountService(_mockAccountRepo.Object, _mockValidator.Object, _mockAudit.Object);
        }

        [TestCleanup]
        public void TestCleanup()
        {
            _accountService = null;
        }

        [TestMethod]
        public void TC_ACCT_001_createsavingsaccount_exactminimumdeposit_returntrue()
        {
            string ownerName = "Amy-Lee Baker";
            string ownerIdNumber = "0504140422081";
            decimal initialDeposit = 100m;
            string branchCode = "632005";
            var result = _accountService.CreateAccount(ownerName, ownerIdNumber, AccountType.Savings, initialDeposit, branchCode);
            Assert.IsTrue(result.IsSuccess);
            Assert.IsNotNull(result.Data);
            Assert.AreEqual(AccountType.Savings, result.Data.Type);
            Assert.AreEqual(AccountStatus.Active, result.Data.Status);
            Assert.AreEqual(100m, result.Data.Balance);
        }

        [TestMethod]
        public void TC_ACCT_002_createcurrentaccount_exactminimumdeposit_returntrue()
        {
            string ownerName = "Daniel Bornman";
            string ownerIdNumber = "0410295055082";
            decimal initialDeposit = 500m;
            string branchCode = "051001";
            var result = _accountService.CreateAccount(ownerName, ownerIdNumber, AccountType.Current, initialDeposit, branchCode);
            Assert.IsTrue(result.IsSuccess);
            Assert.IsNotNull(result.Data);
            Assert.AreEqual(AccountType.Current, result.Data.Type);
            Assert.AreEqual(500m, result.Data.Balance);
        }

        [TestMethod]
        public void TC_ACCT_003_createfixeddepositaccount_exactminimumdeposit_returntrue()
        {
            string ownerName = "Jenny Botha";
            string ownerIdNumber = "7712035012083";
            decimal initialDeposit = 1000m;
            string branchCode = "632005";
            var result = _accountService.CreateAccount(ownerName, ownerIdNumber, AccountType.FixedDeposit, initialDeposit, branchCode);
            Assert.IsTrue(result.IsSuccess);
            Assert.IsNotNull(result.Data);
            Assert.AreEqual(AccountType.FixedDeposit, result.Data.Type);
            Assert.AreEqual(1000m, result.Data.Balance);
        }

        [TestMethod]
        public void TC_ACCT_004_createnoticeaccount_exactminimumdeposit_returntrue()
        {
            string ownerName = "Flint Lockwood";
            string ownerIdNumber = "0004185192087";
            decimal initialDeposit = 500m;
            string branchCode = "632005";
            var result = _accountService.CreateAccount(ownerName, ownerIdNumber, AccountType.Notice, initialDeposit, branchCode);
            Assert.IsTrue(result.IsSuccess);
            Assert.IsNotNull(result.Data);
            Assert.AreEqual(AccountType.Notice, result.Data.Type);
            Assert.AreEqual(500m, result.Data.Balance);
        }

        [TestMethod]
        public void TC_ACCT_005_createsavingsaccount_substantialinitialsurplusdeposit_returntrue()
        {
            string ownerName = "Rebecca Jones";
            string ownerIdNumber = "8804106123082";
            decimal initialDeposit = 25000m;
            string branchCode = "210554";
            var result = _accountService.CreateAccount(ownerName, ownerIdNumber, AccountType.Savings, initialDeposit, branchCode);
            Assert.IsTrue(result.IsSuccess);
            Assert.IsNotNull(result.Data);
            Assert.AreEqual(25000m, result.Data.Balance);
        }

        [TestMethod]
        public void TC_ACCT_013_createsavingsaccount_invalidname_returnfailure()
        {
            string emptyName = "";
            _mockValidator.Setup(v => v.IsValidName(emptyName)).Returns(false);
            var result = _accountService.CreateAccount(emptyName, "0504140422081", AccountType.Savings, 100m, "632005");
            Assert.IsFalse(result.IsSuccess);
            Assert.IsFalse(string.IsNullOrEmpty(result.Message));
            _mockAccountRepo.Verify(r => r.Add(It.IsAny<Account>()), Times.Never);
        }

        [TestMethod]
        public void TC_ACCT_014_createsavingsaccount_invalididnumber_returnfailure()
        {
            string invalidId = "12345";
            _mockValidator.Setup(v => v.IsValidSouthAfricanIdNumber(invalidId)).Returns(false);
            var result = _accountService.CreateAccount("Jane Doe", invalidId, AccountType.Savings, 100m, "632005");
            Assert.IsFalse(result.IsSuccess);
            Assert.IsFalse(string.IsNullOrEmpty(result.Message));
            _mockAccountRepo.Verify(r => r.Add(It.IsAny<Account>()), Times.Never);
        }

        [TestMethod]
        public void TC_ACCT_015_createsavingsaccount_invalidbranchcode_returnfailure()
        {
            string invalidBranch = "ABCDEF";
            _mockValidator.Setup(v => v.IsValidBranchCode(invalidBranch)).Returns(false);
            var result = _accountService.CreateAccount("Jane Doe", "0504140422081", AccountType.Savings, 100m, invalidBranch);
            Assert.IsFalse(result.IsSuccess);
            Assert.IsFalse(string.IsNullOrEmpty(result.Message));
        }

        [TestMethod]
        public void TC_ACCT_016_createcurrentaccount_depositbelowlimit_returnfailure()
        {
            decimal insufficientDeposit = 499.99m;
            var result = _accountService.CreateAccount("John Walker", "8501015009087", AccountType.Current, insufficientDeposit, "632005");
            Assert.IsFalse(result.IsSuccess);
            Assert.IsFalse(string.IsNullOrEmpty(result.Message));
            _mockAccountRepo.Verify(r => r.Add(It.IsAny<Account>()), Times.Never);
        }

        [TestMethod]
        public void TC_ACCT_023_createsavingsaccount_lowerboundarydeposit_boundarytest()
        {
            decimal boundaryDeposit = 100m;
            var result = _accountService.CreateAccount("Jane Doe", "0504140422081", AccountType.Savings, boundaryDeposit, "632005");
            Assert.IsTrue(result.IsSuccess);
            Assert.IsNotNull(result.Data);
            Assert.AreEqual(100m, result.Data.Balance);
        }

        [TestMethod]
        public void TC_ACCT_024_createsavingsaccount_depositjustbelowboundary_returnfailure()
        {
            decimal belowBoundaryDeposit = 99.99m;
            var result = _accountService.CreateAccount("Jane Doe", "0504140422081", AccountType.Savings, belowBoundaryDeposit, "632005");
            Assert.IsFalse(result.IsSuccess);
            Assert.IsFalse(string.IsNullOrEmpty(result.Message));
            _mockAccountRepo.Verify(r => r.Add(It.IsAny<Account>()), Times.Never);
        }

        [TestMethod]
        public void TC_ACCT_025_createcurrentaccount_lowerboundarydeposit_boundarytest()
        {
            decimal boundaryDeposit = 500m;
            var result = _accountService.CreateAccount("Jane Doe", "0504140422081", AccountType.Current, boundaryDeposit, "632005");
            Assert.IsTrue(result.IsSuccess);
            Assert.AreEqual(500m, result.Data.Balance);
        }

        [TestMethod]
        public void TC_ACCT_026_createfixeddepositaccount_lowerboundarydeposit_boundarytest()
        {
            decimal boundaryDeposit = 1000m;
            var result = _accountService.CreateAccount("Jane Doe", "0504140422081", AccountType.FixedDeposit, boundaryDeposit, "632005");
            Assert.IsTrue(result.IsSuccess);
            Assert.AreEqual(1000m, result.Data.Balance);
        }

        [TestMethod]
        public void createaccount_invalidaccounttypecast_returnfailure()
        {
            _mockValidator.Setup(v => v.IsValidName(It.IsAny<string>())).Returns(true);
            _mockValidator.Setup(v => v.IsValidSouthAfricanIdNumber(It.IsAny<string>())).Returns(true);
            _mockValidator.Setup(v => v.IsValidBranchCode(It.IsAny<string>())).Returns(true);
            var result = _accountService.CreateAccount("John Doe", "9001015009087", (AccountType)999, 50m, "BR001");
            Assert.IsFalse(result.IsSuccess);
            Assert.IsTrue(result.Message.Contains("Minimum opening deposit"));
        }
    }
}