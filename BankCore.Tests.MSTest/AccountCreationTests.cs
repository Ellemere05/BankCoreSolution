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

            _accountService = new AccountService(
                _mockAccountRepo.Object,
                _mockValidator.Object,
                _mockAudit.Object
            );
        }

        [TestCleanup]
        public void TestCleanup()
        {
            _accountService = null;
        }


        // TC-ACCT-001: Create Savings Account with Exact Minimum Base Deposit (Positive)
        [TestMethod]
        public void TC_ACCT_001_CreateSavingsAccount_ExactMinimumDeposit_ReturnsSuccess()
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

        // TC-ACCT-002: Create Current Account with Exact Minimum Base Deposit (Positive)
        [TestMethod]
        public void TC_ACCT_002_CreateCurrentAccount_ExactMinimumDeposit_ReturnsSuccess()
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

        // TC-ACCT-003: Create Fixed Deposit Account with Exact Minimum Base Deposit (Positive)
        [TestMethod]
        public void TC_ACCT_003_CreateFixedDepositAccount_ExactMinimumDeposit_ReturnsSuccess()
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

        // TC-ACCT-004: Create Notice Account with Exact Minimum Base Deposit (Positive)
        [TestMethod]
        public void TC_ACCT_004_CreateNoticeAccount_ExactMinimumDeposit_ReturnsSuccess()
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

        // TC-ACCT-005: Create Savings Account with Substantial Initial Surplus Deposit (Positive)
        [TestMethod]
        public void TC_ACCT_005_CreateSavingsAccount_SubstantialDeposit_ReturnsSuccess()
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


        // TC-ACCT-013: Create Savings Account Fails due to Invalid Name (Negative)
        [TestMethod]
        public void TC_ACCT_013_CreateSavingsAccount_InvalidName_ReturnsFailure()
        {
            string emptyName = "";
            _mockValidator.Setup(v => v.IsValidName(emptyName)).Returns(false); // Override mock to fail

            var result = _accountService.CreateAccount(emptyName, "0504140422081", AccountType.Savings, 100m, "632005");

            Assert.IsFalse(result.IsSuccess);
            Assert.IsFalse(string.IsNullOrEmpty(result.Message), "An error message should be provided for an invalid name.");
            _mockAccountRepo.Verify(r => r.Add(It.IsAny<Account>()), Times.Never); // Ensure account wasn't saved
        }

        // TC-ACCT-014: Create Savings Account Fails due to invalid South African ID Number (Negative)
        [TestMethod]
        public void TC_ACCT_014_CreateSavingsAccount_InvalidIdNumber_ReturnsFailure()
        {
            string invalidId = "12345";
            _mockValidator.Setup(v => v.IsValidSouthAfricanIdNumber(invalidId)).Returns(false);

            var result = _accountService.CreateAccount("Jane Doe", invalidId, AccountType.Savings, 100m, "632005");

            Assert.IsFalse(result.IsSuccess);
            Assert.IsFalse(string.IsNullOrEmpty(result.Message));
            _mockAccountRepo.Verify(r => r.Add(It.IsAny<Account>()), Times.Never);
        }

        // TC-ACCT-015: Create Savings Account Fails due to Non-Existent Branch Code (Negative)
        [TestMethod]
        public void TC_ACCT_015_CreateSavingsAccount_InvalidBranchCode_ReturnsFailure()
        {
            string invalidBranch = "ABCDEF";
            _mockValidator.Setup(v => v.IsValidBranchCode(invalidBranch)).Returns(false);

            var result = _accountService.CreateAccount("Jane Doe", "0504140422081", AccountType.Savings, 100m, invalidBranch);

            Assert.IsFalse(result.IsSuccess);
            Assert.IsFalse(string.IsNullOrEmpty(result.Message));
        }

        // TC-ACCT-016: Create Current Account Fails due to Initial Deposit Falling Below Limit (Negative)
        [TestMethod]
        public void TC_ACCT_016_CreateCurrentAccount_DepositBelowLimit_ReturnsFailure()
        {
            decimal insufficientDeposit = 499.99m;

            var result = _accountService.CreateAccount("John Walker", "8501015009087", AccountType.Current, insufficientDeposit, "632005");

            Assert.IsFalse(result.IsSuccess);
            Assert.IsFalse(string.IsNullOrEmpty(result.Message));
            _mockAccountRepo.Verify(r => r.Add(It.IsAny<Account>()), Times.Never);
        }


        // TC-ACCT-023: Create Savings Account with Exact Lower Boundary Deposit (Boundary / Positive)
        [TestMethod]
        public void TC_ACCT_023_CreateSavingsAccount_LowerBoundaryDeposit_ReturnsSuccess()
        {
            decimal boundaryDeposit = 100m;

            var result = _accountService.CreateAccount("Jane Doe", "0504140422081", AccountType.Savings, boundaryDeposit, "632005");

            Assert.IsTrue(result.IsSuccess);
            Assert.IsNotNull(result.Data);
            Assert.AreEqual(100m, result.Data.Balance);
        }

        // TC-ACCT-024: Create Savings Account with Deposit of R99.99 (Boundary / Negative)
        [TestMethod]
        public void TC_ACCT_024_CreateSavingsAccount_DepositJustBelowBoundary_ReturnsFailure()
        {
            decimal belowBoundaryDeposit = 99.99m;

            var result = _accountService.CreateAccount("Jane Doe", "0504140422081", AccountType.Savings, belowBoundaryDeposit, "632005");

            Assert.IsFalse(result.IsSuccess);
            Assert.IsFalse(string.IsNullOrEmpty(result.Message));
            _mockAccountRepo.Verify(r => r.Add(It.IsAny<Account>()), Times.Never);
        }

        // TC-ACCT-025: Create Current Account with Exact Lower Boundary Deposit of R500 (Boundary / Positive)
        [TestMethod]
        public void TC_ACCT_025_CreateCurrentAccount_LowerBoundaryDeposit_ReturnsSuccess()
        {
            decimal boundaryDeposit = 500m;

            var result = _accountService.CreateAccount("Jane Doe", "0504140422081", AccountType.Current, boundaryDeposit, "632005");

            Assert.IsTrue(result.IsSuccess);
            Assert.AreEqual(500m, result.Data.Balance);
        }

        // TC-ACCT-026: Create Fixed Deposit Account with Exact Lower Boundary Deposit of R1000 (Boundary / Positive)
        [TestMethod]
        public void TC_ACCT_026_CreateFixedDepositAccount_LowerBoundaryDeposit_ReturnsSuccess()
        {
            decimal boundaryDeposit = 1000m;

            var result = _accountService.CreateAccount("Jane Doe", "0504140422081", AccountType.FixedDeposit, boundaryDeposit, "632005");

            Assert.IsTrue(result.IsSuccess);
            Assert.AreEqual(1000m, result.Data.Balance);
        }

        [TestMethod]
        [TestCategory("Boundary")]
        public void CreateAccount_InvalidAccountTypeCast_FallsBackToDefaultMinDeposit()
        {
            // Arrange
            _mockValidator.Setup(v => v.IsValidName(It.IsAny<string>())).Returns(true);
            _mockValidator.Setup(v => v.IsValidSouthAfricanIdNumber(It.IsAny<string>())).Returns(true);
            _mockValidator.Setup(v => v.IsValidBranchCode(It.IsAny<string>())).Returns(true);

            // Act - Cast an undefined integer to AccountType to trigger the `_ => 100m` switch arm
            var result = _accountService.CreateAccount("John Doe", "9001015009087", (AccountType)999, 50m, "BR001");

            // Assert - Since default min deposit is 100m, a 50m deposit should fail
            Assert.IsFalse(result.IsSuccess);
            Assert.IsTrue(result.Message.Contains("Minimum opening deposit"));
        }
    }
}