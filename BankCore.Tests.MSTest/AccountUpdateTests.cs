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
            // Initialize the mocks
            _mockAccountRepo = new Mock<IAccountRepository>();
            _mockValidator = new Mock<IValidationService>();
            _mockAudit = new Mock<IAuditService>();

            // Setup default successful validation
            _mockValidator.Setup(v => v.IsValidName(It.IsAny<string>())).Returns(true);
            _mockValidator.Setup(v => v.IsValidBranchCode(It.IsAny<string>())).Returns(true);

            // Allow repository update to succeed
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
        // POSITIVE TEST CASES
        // ==========================================

        // TC-ACCT-006: Update Account Owner Name and Branch Code with Valid Formatted Data (Positive)
        [TestMethod]
        public void TC_ACCT_006_UpdateAccount_ValidData_ReturnsSuccess()
        {
            // Arrange
            int targetAccountId = 1;
            string newOwnerName = "Amy Baker";
            string newBranchCode = "051001";

            // Mock an existing active account in the repository
            var existingAccount = new Account
            {
                Id = targetAccountId,
                OwnerName = "Amy-Lee Baker",
                BranchCode = "632005",
                Status = AccountStatus.Active
            };

            _mockAccountRepo.Setup(r => r.GetById(targetAccountId)).Returns(existingAccount);

            // Act
            var result = _accountService.UpdateAccount(targetAccountId, newOwnerName, newBranchCode);

            // Assert
            Assert.IsTrue(result.IsSuccess, "The update operation should succeed.");
            Assert.IsNotNull(result.Data, "The updated account should be returned.");
            Assert.AreEqual(newOwnerName, result.Data.OwnerName, "The owner name should be updated.");
            Assert.AreEqual(newBranchCode, result.Data.BranchCode, "The branch code should be updated.");

            // Verify that the repository's Update method was actually called
            _mockAccountRepo.Verify(r => r.Update(It.Is<Account>(a => a.Id == targetAccountId)), Times.Once);
        }

        // ==========================================
        // NEGATIVE TEST CASES 
        // ==========================================

        // TC-ACCT-017: Update Account Details Fails for Invalidation of a Closed Account Entity (Negative)
        [TestMethod]
        public void TC_ACCT_017_UpdateAccount_ClosedAccount_ReturnsFailure()
        {
            // Arrange
            int targetAccountId = 5;
            string newOwnerName = "New Name";
            string newBranchCode = "051001"; // Keeping a valid branch code to isolate the status failure

            // Mock an existing CLOSED account in the repository
            var closedAccount = new Account
            {
                Id = targetAccountId,
                OwnerName = "Old Name",
                BranchCode = "632005",
                Status = AccountStatus.Closed
            };

            _mockAccountRepo.Setup(r => r.GetById(targetAccountId)).Returns(closedAccount);

            // Act
            var result = _accountService.UpdateAccount(targetAccountId, newOwnerName, newBranchCode);

            // Assert
            Assert.IsFalse(result.IsSuccess, "The update operation should fail for closed accounts.");
            Assert.IsFalse(string.IsNullOrEmpty(result.Message), "An error message should be provided explaining why it failed.");

            // Confirm the name was NOT changed on the entity
            Assert.AreEqual("Old Name", closedAccount.OwnerName, "The account details should remain unchanged.");

            // Verify that the repository's Update method was NEVER called
            _mockAccountRepo.Verify(r => r.Update(It.IsAny<Account>()), Times.Never);
        }

        [TestMethod]
        [TestCategory("Functional")]
        public void UpdateAccount_AccountNotFound_ReturnsFailure()
        {
            // Arrange
            _mockAccountRepo.Setup(r => r.GetById(99)).Returns((Account?)null);

            // Act
            var result = _accountService.UpdateAccount(99, "New Name", "BR001");

            // Assert
            Assert.IsFalse(result.IsSuccess);
            Assert.AreEqual("Account not found.", result.Message);
        }

        [TestMethod]
        [TestCategory("Functional")]
        public void UpdateAccount_InvalidOwnerName_ReturnsFailure()
        {
            // Arrange
            var account = new Account { Id = 1, Status = AccountStatus.Active };
            _mockAccountRepo.Setup(r => r.GetById(1)).Returns(account);
            _mockValidator.Setup(v => v.IsValidName("")).Returns(false);

            // Act
            var result = _accountService.UpdateAccount(1, "", "BR001");

            // Assert
            Assert.IsFalse(result.IsSuccess);
            Assert.AreEqual("Invalid owner name.", result.Message);
        }

        [TestMethod]
        [TestCategory("Functional")]
        public void UpdateAccount_InvalidBranchCode_ReturnsFailure()
        {
            // Arrange
            var account = new Account { Id = 1, Status = AccountStatus.Active };
            _mockAccountRepo.Setup(r => r.GetById(1)).Returns(account);
            _mockValidator.Setup(v => v.IsValidName("Valid Name")).Returns(true);
            _mockValidator.Setup(v => v.IsValidBranchCode("INVALID")).Returns(false);

            // Act
            var result = _accountService.UpdateAccount(1, "Valid Name", "INVALID");

            // Assert
            Assert.IsFalse(result.IsSuccess);
            Assert.AreEqual("Invalid branch code.", result.Message);
        }
    }
}