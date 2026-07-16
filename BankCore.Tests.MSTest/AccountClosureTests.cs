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

            // Setup default successful updates and logging
            _mockAccountRepo.Setup(r => r.Update(It.IsAny<Account>()));
            _mockAudit.Setup(a => a.Log(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<string>()));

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
        // POSITIVE TEST CASES (State Transition)
        // ==========================================

        // TC-ACCT-007: Close Active Account with an Explicit Zero Balance (Positive)
        [TestMethod]
        public void TC_ACCT_007_CloseAccount_ZeroBalance_ReturnsSuccess()
        {
            // Arrange
            int targetAccountId = 1;
            string requestedBy = "manager";

            var existingAccount = new Account 
            { 
                Id = targetAccountId, 
                Balance = 0m, 
                Status = AccountStatus.Active,
                DateClosed = null
            };
            
            _mockAccountRepo.Setup(r => r.GetById(targetAccountId)).Returns(existingAccount);

            // Act
            var result = _accountService.CloseAccount(targetAccountId, requestedBy);

            // Assert
            Assert.IsTrue(result.IsSuccess, "The closure operation should succeed for an account with a zero balance.");
            Assert.IsNotNull(result.Data, "The closed account should be returned.");
            Assert.AreEqual(AccountStatus.Closed, result.Data.Status, "The account status should be transitioned to Closed.");
            Assert.IsNotNull(result.Data.DateClosed, "The DateClosed property should be populated with a timestamp.");
            
            // Verify that the repository's Update method was actually called
            _mockAccountRepo.Verify(r => r.Update(It.Is<Account>(a => a.Id == targetAccountId && a.Status == AccountStatus.Closed)), Times.Once);
        }

        // --- DORMANCY & REACTIVATION TESTS ---
        [TestMethod] // TC-ACCT-011
        public void TC_ACCT_011_SetDormant_ActiveAccount_ReturnsSuccess()
        {
            _mockAccountRepo.Setup(r => r.GetById(1)).Returns(new Account { Id = 1, Status = AccountStatus.Active });
            var result = _accountService.SetDormant(1);
            Assert.IsTrue(result.IsSuccess);
        }

        [TestMethod] // TC-ACCT-012
        public void TC_ACCT_012_ReactivateAccount_ValidDeposit_ReturnsSuccess()
        {
            _mockAccountRepo.Setup(r => r.GetById(1)).Returns(new Account { Id = 1, Status = AccountStatus.Dormant });
            var result = _accountService.ReactivateAccount(1, 50m);
            Assert.IsTrue(result.IsSuccess);
        }

        // ==========================================
        // NEGATIVE TEST CASES
        // ==========================================

        // TC-ACCT-018: Close Account Fails with Remaining Positive Balance (Negative)
        [TestMethod]
        public void TC_ACCT_018_CloseAccount_PositiveBalance_ReturnsFailure()
        {
            // Arrange
            int targetAccountId = 1;
            string requestedBy = "teller";

            var existingAccount = new Account 
            { 
                Id = targetAccountId, 
                Balance = 500m, // Positive balance
                Status = AccountStatus.Active 
            };
            
            _mockAccountRepo.Setup(r => r.GetById(targetAccountId)).Returns(existingAccount);

            // Act
            var result = _accountService.CloseAccount(targetAccountId, requestedBy);

            // Assert
            Assert.IsFalse(result.IsSuccess, "The closure operation should fail if funds are remaining.");
            Assert.IsFalse(string.IsNullOrEmpty(result.Message), "An error message should be provided explaining funds must be cleared to zero.");
            Assert.AreEqual(AccountStatus.Active, existingAccount.Status, "The account status should remain Active.");
            
            // Verify that the repository's Update method was NOT called
            _mockAccountRepo.Verify(r => r.Update(It.IsAny<Account>()), Times.Never);
        }

        // TC-ACCT-019: Close Account Fails because Target Account Entity is Already Closed (Negative)
        [TestMethod]
        public void TC_ACCT_019_CloseAccount_AlreadyClosed_ReturnsFailure()
        {
            // Arrange
            int targetAccountId = 3;
            string requestedBy = "admin";

            var alreadyClosedAccount = new Account 
            { 
                Id = targetAccountId, 
                Balance = 0m, 
                Status = AccountStatus.Closed 
            };
            
            _mockAccountRepo.Setup(r => r.GetById(targetAccountId)).Returns(alreadyClosedAccount);

            // Act
            var result = _accountService.CloseAccount(targetAccountId, requestedBy);

            // Assert
            Assert.IsFalse(result.IsSuccess, "The closure operation should fail if the account is already closed.");
            Assert.IsFalse(string.IsNullOrEmpty(result.Message), "An error message should be provided stating the account is already closed.");
            
            // Verify that the repository's Update method was NOT called
            _mockAccountRepo.Verify(r => r.Update(It.IsAny<Account>()), Times.Never);
        }

        [TestMethod]
        public void TC_ACCT_020_SetDormant_ClosedAccount_ThrowsException()
        {
            // Arrange
            _mockAccountRepo.Setup(r => r.GetById(1)).Returns(new Account { Id = 1, Status = AccountStatus.Closed });

            // Act
            try
            {
                _accountService.SetDormant(1);
            }
            catch (InvalidOperationException)
            {
                // Assert: Exception caught successfully
                return;
            }

            // Assert: If we reach here, the exception was not thrown
            Assert.Fail("An InvalidOperationException should have been thrown.");
        }

        [TestMethod] // TC-ACCT-021
        public void TC_ACCT_021_ReactivateAccount_ActiveAccount_ReturnsFailure()
        {
            _mockAccountRepo.Setup(r => r.GetById(1)).Returns(new Account { Id = 1, Status = AccountStatus.Active });
            var result = _accountService.ReactivateAccount(1, 100m);
            Assert.IsFalse(result.IsSuccess);
        }

        [TestMethod] // TC-ACCT-022
        public void TC_ACCT_022_ReactivateAccount_DepositTooLow_ReturnsFailure()
        {
            _mockAccountRepo.Setup(r => r.GetById(1)).Returns(new Account { Id = 1, Status = AccountStatus.Dormant });
            var result = _accountService.ReactivateAccount(1, 49.99m);
            Assert.IsFalse(result.IsSuccess);
        }

        [TestMethod]
        public void TC_ACCT_030_CloseAccount_NegativeBalance_ReturnsFailure()
        {
            // Arrange
            int targetAccountId = 1;
            string requestedBy = "teller";

            var existingAccount = new Account
            {
                Id = targetAccountId,
                Balance = -500m,
                Status = AccountStatus.Active
            };

            _mockAccountRepo.Setup(r => r.GetById(targetAccountId)).Returns(existingAccount);

            // Act
            var result = _accountService.CloseAccount(targetAccountId, requestedBy);

            // Assert
            Assert.IsFalse(result.IsSuccess, "The closure operation should fail if funds are remaining.");
            Assert.IsFalse(string.IsNullOrEmpty(result.Message), "An error message should be provided explaining funds must be cleared to zero.");
            Assert.AreEqual(AccountStatus.Active, existingAccount.Status, "The account status should remain Active.");

            _mockAccountRepo.Verify(r => r.Update(It.IsAny<Account>()), Times.Never);
        }

        // ==========================================
        // BOUNDARY VALUE TEST CASES
        // ==========================================

        // TC-ACCT-029: Close Account with a balance of R0.01 (Boundary / Negative)
        [TestMethod]
        public void TC_ACCT_029_CloseAccount_BalanceOneCent_ReturnsFailure()
        {
            // Arrange
            int targetAccountId = 2;
            string requestedBy = "teller";

            var boundaryAccount = new Account 
            { 
                Id = targetAccountId, 
                Balance = 0.01m, // Boundary value: exactly 1 cent above 0
                Status = AccountStatus.Active 
            };
            
            _mockAccountRepo.Setup(r => r.GetById(targetAccountId)).Returns(boundaryAccount);

            // Act
            var result = _accountService.CloseAccount(targetAccountId, requestedBy);

            // Assert
            Assert.IsFalse(result.IsSuccess, "The closure operation should fail for an account with exactly R0.01 remaining.");
            Assert.IsFalse(string.IsNullOrEmpty(result.Message), "An error message should be provided.");
            Assert.AreEqual(AccountStatus.Active, boundaryAccount.Status, "The account status should remain unchanged.");
            
            // Verify that the repository's Update method was NOT called
            _mockAccountRepo.Verify(r => r.Update(It.IsAny<Account>()), Times.Never);
        }

        [TestMethod]
        [TestCategory("Functional")]
        public void CloseAccount_AccountNotFound_ReturnsFailure()
        {
            // Arrange
            _mockAccountRepo.Setup(r => r.GetById(99)).Returns((Account?)null);

            // Act
            var result = _accountService.CloseAccount(99, "Admin");

            // Assert
            Assert.IsFalse(result.IsSuccess);
            Assert.AreEqual("Account not found.", result.Message);
        }

        [TestMethod]
        [TestCategory("Functional")]
        public void SetDormant_AccountNotFound_ReturnsFailure()
        {
            // Arrange
            _mockAccountRepo.Setup(r => r.GetById(99)).Returns((Account?)null);

            // Act
            var result = _accountService.SetDormant(99);

            // Assert
            Assert.IsFalse(result.IsSuccess);
            Assert.AreEqual("Account not found.", result.Message);
        }

        [TestMethod]
        [TestCategory("Functional")]
        public void ReactivateAccount_AccountNotFound_ReturnsFailure()
        {
            // Arrange
            _mockAccountRepo.Setup(r => r.GetById(99)).Returns((Account?)null);

            // Act
            var result = _accountService.ReactivateAccount(99, 100m);

            // Assert
            Assert.IsFalse(result.IsSuccess);
            Assert.AreEqual("Account not found.", result.Message);
        }
    }
}