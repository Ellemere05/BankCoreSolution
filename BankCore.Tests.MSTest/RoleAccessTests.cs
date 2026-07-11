using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using Moq;
using BankCore.Core.Services;
using BankCore.Core.Interfaces;
using BankCore.Core.Models;

namespace BankCore.Tests.MSTest
{
    [TestClass]
    public class RoleAccessTests
    {
        private Mock<IUserRepository> _mockUserRepo;
        private Mock<ISessionRepository> _mockSessionRepo;
        private Mock<IPasswordHasher> _mockHasher;
        private Mock<IAuditService> _mockAudit;
        private Mock<IValidationService> _mockValidator;

        private AuthService _authService;

        [TestInitialize]
        public void TestInitialize()
        {
            _mockUserRepo = new Mock<IUserRepository>();
            _mockSessionRepo = new Mock<ISessionRepository>();
            _mockHasher = new Mock<IPasswordHasher>();
            _mockAudit = new Mock<IAuditService>();
            _mockValidator = new Mock<IValidationService>();

            _authService = new AuthService(
                _mockUserRepo.Object,
                _mockSessionRepo.Object,
                _mockHasher.Object,
                _mockAudit.Object,
                _mockValidator.Object
            );
        }

        [TestCleanup]
        public void TestCleanup()
        {
            _authService = null;
        }

        // ==========================================
        // POSITIVE TEST CASES
        // ==========================================

        // TC-AUTH-004: Allow access to admin functions for a user with admin roles (Positive)
        [TestMethod]
        public void TC_AUTH_004_HasPermission_AdminUser_AdminOperation_ReturnsTrue()
        {
            // Arrange
            string adminToken = "admin-session-token-123";
            string adminOperation = "AdminConfig"; // Simulating a restricted method signature

            var adminSession = new Session
            {
                Token = adminToken,
                UserId = 1,
                Username = "admin_user",
                Role = UserRole.Admin,
                IsActive = true,
                ExpiresAt = DateTime.UtcNow.AddMinutes(15)
            };

            _mockSessionRepo.Setup(s => s.GetByToken(adminToken)).Returns(adminSession);

            // Act
            var result = _authService.HasPermission(adminToken, adminOperation);

            // Assert
            Assert.IsTrue(result, "The system should authorize the operation and execute the method successfully for an Admin role.");
        }

        // TC-AUTH-005: Allow access to teller actions for user with teller roles (Positive)
        [TestMethod]
        public void TC_AUTH_005_HasPermission_TellerUser_TellerOperation_ReturnsTrue()
        {
            // Arrange
            string tellerToken = "teller-session-token-456";
            string tellerOperation = "ProcessDeposit"; // Simulating a teller-specific method signature

            var tellerSession = new Session
            {
                Token = tellerToken,
                UserId = 2,
                Username = "teller_user",
                Role = UserRole.Teller,
                IsActive = true,
                ExpiresAt = DateTime.UtcNow.AddMinutes(15)
            };

            _mockSessionRepo.Setup(s => s.GetByToken(tellerToken)).Returns(tellerSession);

            // Act
            var result = _authService.HasPermission(tellerToken, tellerOperation);

            // Assert
            Assert.IsTrue(result, "The system should allow the teller action to be executed with a Teller role token.");
        }

        // ==========================================
        // NEGATIVE TEST CASES
        // ==========================================

        // TC-AUTH-014: Deny teller role user access to the admin configs (Negative)
        [TestMethod]
        public void TC_AUTH_014_HasPermission_TellerUser_AdminOperation_ReturnsFalse()
        {
            // Arrange
            string tellerToken = "teller-session-token-456";
            string restrictedAdminOperation = "AdminConfig"; // A target endpoint the teller should be blocked from

            var tellerSession = new Session
            {
                Token = tellerToken,
                UserId = 2,
                Username = "teller_user",
                Role = UserRole.Teller,
                IsActive = true,
                ExpiresAt = DateTime.UtcNow.AddMinutes(15)
            };

            _mockSessionRepo.Setup(s => s.GetByToken(tellerToken)).Returns(tellerSession);

            // Act
            var result = _authService.HasPermission(tellerToken, restrictedAdminOperation);

            // Assert
            Assert.IsFalse(result, "The system should return a false result, indicating a lack of permissions to execute admin configs.");
        }
    }
}