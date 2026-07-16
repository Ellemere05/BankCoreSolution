using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Collections.Generic;
using Moq;
using BankCore.Core.Services;
using BankCore.Core.Interfaces;
using BankCore.Core.Models;

namespace BankCore.Tests.MSTest
{
    [TestClass]
    public class AccountQueryTests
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

            // Inject the mock objects into the AccountService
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

        // ==========================================
        // POSITIVE TEST CASES (Retrieval)
        // ==========================================

        // TC-ACCT-008: Retrieve Existing Account Profile via Valid Internal Account ID Reference (Positive)
        [TestMethod]
        public void TC_ACCT_008_GetAccount_ValidId_ReturnsAccount()
        {
            // Arrange
            int targetAccountId = 1;

            var existingAccount = new Account
            {
                Id = targetAccountId,
                OwnerName = "Amy-Lee Baker",
                Status = AccountStatus.Active
            };

            _mockAccountRepo.Setup(r => r.GetById(targetAccountId)).Returns(existingAccount);

            // Act
            var result = _accountService.GetAccount(targetAccountId);

            // Assert
            Assert.IsTrue(result.IsSuccess, "The retrieval operation should succeed.");
            Assert.IsNotNull(result.Data, "The requested account should be returned.");
            Assert.AreEqual(targetAccountId, result.Data.Id, "The returned account ID should match the requested ID.");

            // Verify that the repository's GetById method was actually called
            _mockAccountRepo.Verify(r => r.GetById(targetAccountId), Times.Once);
        }

        // TC-ACCT-009: Retrieve Existing Account PROFILE VIA Valid Structured Account Number (Positive)
        [TestMethod]
        public void TC_ACCT_009_GetAccountByNumber_ValidAccountNumber_ReturnsAccount()
        {
            // Arrange
            string targetAccountNumber = "BC1000000002";

            var existingAccount = new Account
            {
                Id = 2,
                AccountNumber = targetAccountNumber,
                OwnerName = "Daniel Bornman",
                Status = AccountStatus.Active
            };

            _mockAccountRepo.Setup(r => r.GetByAccountNumber(targetAccountNumber)).Returns(existingAccount);

            // Act
            var result = _accountService.GetAccountByNumber(targetAccountNumber);

            // Assert
            Assert.IsTrue(result.IsSuccess, "The retrieval operation by account number should succeed.");
            Assert.IsNotNull(result.Data, "The requested account should be returned.");
            Assert.AreEqual(targetAccountNumber, result.Data.AccountNumber, "The returned account number should match the requested number.");

            // Verify that the repository's GetByAccountNumber method was called
            _mockAccountRepo.Verify(r => r.GetByAccountNumber(targetAccountNumber), Times.Once);
        }

        // TC-ACCT-010: Fetch Complete List of Mapped Accounts Linked to a Valid South African ID Number (Positive)
        [TestMethod]
        public void TC_ACCT_010_GetAccountsByOwner_ValidIdNumber_ReturnsAccountList()
        {
            // Arrange
            string targetIdNumber = "0504140422081";

            var mockAccountList = new List<Account>
            {
                new Account { Id = 1, OwnerIdNumber = targetIdNumber, AccountNumber = "BC1000000001", Type = AccountType.Savings },
                new Account { Id = 3, OwnerIdNumber = targetIdNumber, AccountNumber = "BC1000000003", Type = AccountType.Current }
            };

            _mockAccountRepo.Setup(r => r.GetByOwnerIdNumber(targetIdNumber)).Returns(mockAccountList);

            // Act
            var result = _accountService.GetAccountsByOwner(targetIdNumber);

            // Assert
            Assert.IsTrue(result.IsSuccess, "The multi-account retrieval operation should succeed.");
            Assert.IsNotNull(result.Data, "A list of accounts should be returned.");
            Assert.AreEqual(2, result.Data.Count, "The correct number of linked accounts should be returned.");
            Assert.IsTrue(result.Data.TrueForAll(a => a.OwnerIdNumber == targetIdNumber), "All returned accounts must match the target ID number.");

            // Verify that the repository's GetByOwnerIdNumber method was called
            _mockAccountRepo.Verify(r => r.GetByOwnerIdNumber(targetIdNumber), Times.Once);
        }

        [TestMethod]
        [TestCategory("Functional")]
        public void GetAccountByNumber_ValidNumber_AccountExists_ReturnsSuccess()
        {
            // Arrange
            string validAccNum = "BC1000000001";
            var mockAccount = new Account { AccountNumber = validAccNum, OwnerName = "John Doe" };

            _mockValidator.Setup(v => v.IsValidAccountNumber(validAccNum)).Returns(true);
            _mockAccountRepo.Setup(r => r.GetByAccountNumber(validAccNum)).Returns(mockAccount);

            // Act
            var result = _accountService.GetAccountByNumber(validAccNum);

            // Assert
            Assert.IsTrue(result.IsSuccess);
            Assert.IsNotNull(result.Data);
            Assert.AreEqual(validAccNum, result.Data.AccountNumber);
        }

        [TestMethod]
        [TestCategory("Functional")]
        public void GetAccountByNumber_ValidNumber_AccountNotFound_ReturnsFailure()
        {
            // Arrange
            string validAccNum = "BC9999999999";
            _mockValidator.Setup(v => v.IsValidAccountNumber(validAccNum)).Returns(true);
            _mockAccountRepo.Setup(r => r.GetByAccountNumber(validAccNum)).Returns((Account?)null);

            // Act
            var result = _accountService.GetAccountByNumber(validAccNum);

            // Assert
            Assert.IsFalse(result.IsSuccess);
            Assert.AreEqual("Account not found.", result.Message);
        }

        [TestMethod]
        [TestCategory("Functional")]
        public void GetAccountsByOwner_ValidId_ReturnsAccountList()
        {
            // Arrange
            string validId = "9001015009087";
            var mockList = new List<Account> { new Account { OwnerIdNumber = validId } };

            _mockValidator.Setup(v => v.IsValidSouthAfricanIdNumber(validId)).Returns(true);
            _mockAccountRepo.Setup(r => r.GetByOwnerIdNumber(validId)).Returns(mockList);

            // Act
            var result = _accountService.GetAccountsByOwner(validId);

            // Assert
            Assert.IsTrue(result.IsSuccess);
            Assert.AreEqual(1, result.Data.Count);
        }

        [TestMethod]
        [TestCategory("Functional")]
        public void GetAccount_NonExistentId_ReturnsFailure()
        {
            // Arrange
            int accId = 99;
            _mockAccountRepo.Setup(r => r.GetById(accId)).Returns((Account?)null);

            // Act
            var result = _accountService.GetAccount(accId);

            // Assert
            Assert.IsFalse(result.IsSuccess);
            Assert.AreEqual("Account not found.", result.Message);
        }
    }
}