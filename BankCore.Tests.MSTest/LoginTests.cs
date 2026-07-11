using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using Moq;
using BankCore.Core.Services;
using BankCore.Core.Interfaces;
using BankCore.Core.Models;

namespace BankCore.Tests.MSTest
{
    [TestClass]
    public class LoginTests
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

            // Setup default validation to pass
            _mockValidator.Setup(v => v.IsValidUsername(It.IsAny<string>())).Returns(true);
            _mockValidator.Setup(v => v.IsValidPassword(It.IsAny<string>())).Returns(true);

            // Allow logging to run without errors
            _mockAudit.Setup(a => a.Log(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<string>()));
            _mockSessionRepo.Setup(s => s.Add(It.IsAny<Session>()));
            _mockUserRepo.Setup(u => u.Update(It.IsAny<User>()));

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

        // TC-AUTH-001: Authenticate User with Valid Credentials (Positive)
        [TestMethod]
        public void TC_AUTH_001_Login_ValidCredentials_ReturnsSuccess()
        {
            // Arrange
            string username = "amy_baker";
            string password = "SecurePass123!";

            var user = new User { Id = 1, Username = username, PasswordHash = "hashedpw", Salt = "salt", IsLocked = false, FailedLoginAttempts = 0 };

            _mockUserRepo.Setup(u => u.GetByUsername(username)).Returns(user);
            _mockHasher.Setup(h => h.VerifyPassword(password, user.PasswordHash, user.Salt)).Returns(true);

            // Act
            var result = _authService.Login(username, password);

            // Assert
            Assert.IsTrue(result.IsSuccess, "Login should succeed with valid credentials.");
            Assert.IsNotNull(result.Data, "A session token object should be returned.");
            Assert.IsFalse(string.IsNullOrEmpty(result.Data.Token), "The session token must not be empty.");

            // Verify that the login resets any failed attempts to 0 and records last login
            _mockUserRepo.Verify(u => u.Update(It.Is<User>(us => us.FailedLoginAttempts == 0 && us.LastLoginDate.HasValue)), Times.Once);
        }

        // ==========================================
        // NEGATIVE TEST CASES
        // ==========================================

        // TC-AUTH-010: Reject authentication with valid username but incorrect password (Negative)
        [TestMethod]
        public void TC_AUTH_010_Login_IncorrectPassword_ReturnsFailure()
        {
            // Arrange
            string username = "amy_baker";
            string incorrectPassword = "WrongPass123!";

            var user = new User { Id = 1, Username = username, PasswordHash = "hashedpw", Salt = "salt", IsLocked = false, FailedLoginAttempts = 0 };

            _mockUserRepo.Setup(u => u.GetByUsername(username)).Returns(user);
            _mockHasher.Setup(h => h.VerifyPassword(incorrectPassword, user.PasswordHash, user.Salt)).Returns(false); // Fails password verify

            // Act
            var result = _authService.Login(username, incorrectPassword);

            // Assert
            Assert.IsFalse(result.IsSuccess, "Login should fail for incorrect passwords.");
            Assert.IsFalse(string.IsNullOrEmpty(result.Message), "An error message should be returned.");

            // Verify failed attempts incremented
            _mockUserRepo.Verify(u => u.Update(It.Is<User>(us => us.FailedLoginAttempts == 1)), Times.Once);
            _mockSessionRepo.Verify(s => s.Add(It.IsAny<Session>()), Times.Never, "No session should be created.");
        }

        // TC-AUTH-011: Reject authentication with non-existent username (Negative)
        [TestMethod]
        public void TC_AUTH_011_Login_NonExistentUser_ReturnsFailure()
        {
            // Arrange
            string username = "non_user";
            string password = "NoPass123!";

            _mockUserRepo.Setup(u => u.GetByUsername(username)).Returns((User?)null); // User not found

            // Act
            var result = _authService.Login(username, password);

            // Assert
            Assert.IsFalse(result.IsSuccess, "Login should fail if the user does not exist.");
            Assert.IsFalse(string.IsNullOrEmpty(result.Message), "An error message should be returned.");
            _mockSessionRepo.Verify(s => s.Add(It.IsAny<Session>()), Times.Never, "No session should be created.");
        }

        // TC-AUTH-015: Force account to lock out after consecutive failed login attempts (Negative)
        [TestMethod]
        public void TC_AUTH_015_Login_ThirdFailedAttempt_LocksAccount()
        {
            // Arrange
            string username = "amy_baker";
            string incorrectPassword = "WrongPass123!";

            var user = new User { Id = 1, Username = username, PasswordHash = "hashedpw", Salt = "salt", IsLocked = false, FailedLoginAttempts = 2 }; // Already failed twice

            _mockUserRepo.Setup(u => u.GetByUsername(username)).Returns(user);
            _mockHasher.Setup(h => h.VerifyPassword(incorrectPassword, user.PasswordHash, user.Salt)).Returns(false);

            // Act
            var result = _authService.Login(username, incorrectPassword);

            // Assert
            Assert.IsFalse(result.IsSuccess, "The third login attempt should fail.");
            Assert.IsTrue(user.IsLocked, "The account state should be updated to locked out.");
            Assert.IsNotNull(user.LockoutExpiry, "A lockout timestamp must be set.");

            _mockUserRepo.Verify(u => u.Update(It.Is<User>(us => us.IsLocked == true)), Times.Once);
        }

        // TC-AUTH-016: Deny login attempt to an account that is marked as locked out (Negative)
        [TestMethod]
        public void TC_AUTH_016_Login_LockedAccount_ReturnsFailure()
        {
            // Arrange
            string username = "locked_user";
            string password = "ValidPassword123!";

            var lockedUser = new User { Id = 2, Username = username, PasswordHash = "hashedpw", Salt = "salt", IsLocked = true, LockoutExpiry = DateTime.UtcNow.AddMinutes(15) };

            _mockUserRepo.Setup(u => u.GetByUsername(username)).Returns(lockedUser);
            // Password verification mock is irrelevant here because locked accounts should be rejected before verifying

            // Act
            var result = _authService.Login(username, password);

            // Assert
            Assert.IsFalse(result.IsSuccess, "Login should be denied if the account is locked.");
            Assert.IsFalse(string.IsNullOrEmpty(result.Message), "A message stating the account is locked out must be returned.");
            _mockSessionRepo.Verify(s => s.Add(It.IsAny<Session>()), Times.Never);
        }

        // TC-AUTH-019: Reject authentication for a user with no password input (Negative)
        [TestMethod]
        public void TC_AUTH_019_Login_EmptyPassword_ReturnsFailure()
        {
            // Arrange
            string username = "amy_baker";
            string emptyPassword = "";

            _mockValidator.Setup(v => v.IsValidPassword(emptyPassword)).Returns(false); // Override mock to fail

            // Act
            var result = _authService.Login(username, emptyPassword);

            // Assert
            Assert.IsFalse(result.IsSuccess, "Login should fail if the password is empty.");
            Assert.IsFalse(string.IsNullOrEmpty(result.Message), "A message stating the password cannot be empty must be returned.");
            _mockUserRepo.Verify(u => u.GetByUsername(It.IsAny<string>()), Times.Never, "It should fail early via the validator.");
        }

        // ==========================================
        // BOUNDARY VALUE TEST CASES
        // ==========================================

        // TC-AUTH-021: Lock account on exactly maximum failed attempts (Boundary)
        [TestMethod]
        public void TC_AUTH_021_Login_ExactlyMaxFailedAttempts_LocksAccount()
        {
            // Arrange
            string username = "amy_baker";
            string incorrectPassword = "WrongPass123!";

            var user = new User { Id = 1, Username = username, PasswordHash = "hashedpw", Salt = "salt", IsLocked = false, FailedLoginAttempts = 2 }; // Assumes 3 is max limit

            _mockUserRepo.Setup(u => u.GetByUsername(username)).Returns(user);
            _mockHasher.Setup(h => h.VerifyPassword(incorrectPassword, user.PasswordHash, user.Salt)).Returns(false);

            // Act
            var result = _authService.Login(username, incorrectPassword);

            // Assert
            Assert.IsFalse(result.IsSuccess);
            Assert.IsTrue(user.IsLocked, "Account should lock exactly on reaching the maximum failed attempt boundary.");
            _mockUserRepo.Verify(u => u.Update(It.Is<User>(us => us.IsLocked)), Times.Once);
        }

        // TC-AUTH-022: Allow access at the exact boundary count of failed logins (Boundary)
        [TestMethod]
        public void TC_AUTH_022_Login_ExactBoundaryOfFailedLogins_ResetsAttempts()
        {
            // Arrange
            string username = "amy_baker";
            string password = "SecurePass123!";

            var user = new User { Id = 1, Username = username, PasswordHash = "hashedpw", Salt = "salt", IsLocked = false, FailedLoginAttempts = 2 }; // 1 away from max

            _mockUserRepo.Setup(u => u.GetByUsername(username)).Returns(user);
            _mockHasher.Setup(h => h.VerifyPassword(password, user.PasswordHash, user.Salt)).Returns(true); // Password is correct this time

            // Act
            var result = _authService.Login(username, password);

            // Assert
            Assert.IsTrue(result.IsSuccess, "Login should succeed if maximum failed attempts boundary hasn't been breached.");
            Assert.IsNotNull(result.Data);

            // Verify that the login resets the attempts to 0
            _mockUserRepo.Verify(u => u.Update(It.Is<User>(us => us.FailedLoginAttempts == 0)), Times.Once, "Failed attempts must be reset to 0 upon successful login.");
        }
    }
}