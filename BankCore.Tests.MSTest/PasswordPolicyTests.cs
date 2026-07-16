using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using Moq;
using BankCore.Core.Services;
using BankCore.Core.Interfaces;
using BankCore.Core.Models;

namespace BankCore.Tests.MSTest
{
    [TestClass]
    public class PasswordPolicyTests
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

            // Setup default validations
            _mockValidator.Setup(v => v.IsValidUsername(It.IsAny<string>())).Returns(true);
            _mockValidator.Setup(v => v.IsValidPassword(It.IsAny<string>())).Returns(true);

            // Setup repository and audit success
            _mockUserRepo.Setup(u => u.Add(It.IsAny<User>()));
            _mockUserRepo.Setup(u => u.Update(It.IsAny<User>()));
            _mockSessionRepo.Setup(s => s.InvalidateAllForUser(It.IsAny<int>()));
            _mockAudit.Setup(a => a.Log(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<string>()));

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

        // TC-AUTH-006: Verify password is correctly hashed (Positive)
        [TestMethod]
        public void TC_AUTH_006_RegisterUser_PlaintextPassword_IsHashedBeforeStorage()
        {
            // Arrange
            string username = "new_user";
            string plaintextPassword = "SecurePass123!";
            string mockHash = "hashed_SecurePass123!";
            string mockSalt = "random_salt";

            _mockHasher.Setup(h => h.HashPassword(plaintextPassword)).Returns((mockHash, mockSalt));
            _mockUserRepo.Setup(u => u.UsernameExists(username)).Returns(false);

            // Act
            var result = _authService.RegisterUser(username, plaintextPassword, UserRole.Teller, "admin");

            // Assert
            Assert.IsTrue(result.IsSuccess, "User registration should succeed.");

            // Verify that the Hasher was called
            _mockHasher.Verify(h => h.HashPassword(plaintextPassword), Times.Once, "The password hasher must be invoked.");

            // Verify the user repository received the hashed password, NOT the plaintext password
            _mockUserRepo.Verify(u => u.Add(It.Is<User>(user =>
                user.PasswordHash == mockHash &&
                user.PasswordHash != plaintextPassword &&
                user.Salt == mockSalt)), Times.Once, "The plaintext password should not be saved.");
        }

        // TC-AUTH-008: Authenticate user having special characters in their password (Positive)
        [TestMethod]
        public void TC_AUTH_008_Login_ComplexPasswordWithSpecialCharacters_ReturnsSuccess()
        {
            // Arrange
            string username = "amy_baker";
            string complexPassword = "C0mpl3x!@#$%^&*()_+-=[]{}|;':,./<>?";

            var user = new User { Id = 1, Username = username, PasswordHash = "hashedpw", Salt = "salt", IsLocked = false, FailedLoginAttempts = 0 };

            _mockUserRepo.Setup(u => u.GetByUsername(username)).Returns(user);
            _mockHasher.Setup(h => h.VerifyPassword(complexPassword, user.PasswordHash, user.Salt)).Returns(true);

            // Act
            var result = _authService.Login(username, complexPassword);

            // Assert
            Assert.IsTrue(result.IsSuccess, "Login should succeed when using a valid complex password.");
            Assert.IsNotNull(result.Data, "A new session token should be returned.");
        }

        // TC-AUTH-009: Verify user account re-locks after resetting password (Positive)
        [TestMethod]
        public void TC_AUTH_009_ChangePassword_InvalidatesOldSessions_ReturnsSuccess()
        {
            // Arrange
            string token = "active-session-token";
            string currentPassword = "OldPassword123!";
            string newPassword = "NewPassword456!";
            int userId = 1;

            var activeSession = new Session { Token = token, UserId = userId, Username = "amy_baker", IsActive = true, ExpiresAt = DateTime.UtcNow.AddMinutes(15) };
            var user = new User { Id = userId, Username = "amy_baker", PasswordHash = "oldhash", Salt = "oldsalt" };

            _mockSessionRepo.Setup(s => s.GetByToken(token)).Returns(activeSession);
            _mockUserRepo.Setup(u => u.GetById(userId)).Returns(user);

            _mockHasher.Setup(h => h.VerifyPassword(currentPassword, user.PasswordHash, user.Salt)).Returns(true);
            _mockHasher.Setup(h => h.HashPassword(newPassword)).Returns(("newhash", "newsalt"));
            _mockValidator.Setup(v => v.IsValidPassword(newPassword)).Returns(true);

            // Act
            var result = _authService.ChangePassword(token, currentPassword, newPassword);

            // Assert
            Assert.IsTrue(result.IsSuccess, "The password change should succeed.");

            // Verify all existing sessions are invalidated to lock out old tokens
            // This will now pass once you add _sessionRepo.InvalidateAllForUser(user.Id) to your service
            _mockSessionRepo.Verify(s => s.InvalidateAllForUser(userId), Times.Once, "The old session token must be invalidated to protect the account.");

            // Verify user was updated with the new hash
            _mockUserRepo.Verify(u => u.Update(It.Is<User>(usr => usr.PasswordHash == "newhash" && usr.Salt == "newsalt")), Times.Once);
        }

        // ==========================================
        // NEGATIVE TEST CASES
        // ==========================================

        // TC-AUTH-020: Verify output erases plaintext passwords in the logs (Negative)
        [TestMethod]
        public void TC_AUTH_020_Login_AuditLog_DoesNotContainPlaintextPassword()
        {
            // Arrange
            string username = "amy_baker";
            string plaintextPassword = "SecretPassword!123";

            var user = new User { Id = 1, Username = username, PasswordHash = "hashedpw", Salt = "salt", IsLocked = false, FailedLoginAttempts = 0 };

            _mockUserRepo.Setup(u => u.GetByUsername(username)).Returns(user);
            _mockHasher.Setup(h => h.VerifyPassword(plaintextPassword, user.PasswordHash, user.Salt)).Returns(true);

            // Act
            _authService.Login(username, plaintextPassword);

            // Assert
            // Verify that the Audit log was called, but ensure the plaintext password string was NEVER passed as an argument in the description or reference.
            _mockAudit.Verify(a => a.Log(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.Is<string>(desc => !desc.Contains(plaintextPassword)),
                It.Is<string>(refStr => refStr == null || !refStr.Contains(plaintextPassword)),
                It.IsAny<bool>(),
                It.IsAny<string>()
            ), Times.AtLeastOnce, "The plaintext password must not appear anywhere in the audit logs.");
        }

        [TestMethod]
        [TestCategory("Functional")]
        public void ChangePassword_InvalidSession_ReturnsFailure()
        {
            // The session validation will fail if token is empty
            var result = _authService.ChangePassword("", "oldPass", "newPass");

            Assert.IsFalse(result.IsSuccess);
            Assert.AreEqual("Token is required.", result.Message);
        }

        [TestMethod]
        [TestCategory("Functional")]
        public void ChangePassword_IncorrectCurrentPassword_ReturnsFailure()
        {
            var session = new Session { Token = "token", UserId = 1, ExpiresAt = System.DateTime.UtcNow.AddMinutes(10) };
            var user = new User { Id = 1, PasswordHash = "hash", Salt = "salt" };

            _mockSessionRepo.Setup(r => r.GetByToken("token")).Returns(session);
            _mockUserRepo.Setup(r => r.GetById(1)).Returns(user);
            _mockHasher.Setup(h => h.VerifyPassword("wrong", "hash", "salt")).Returns(false);

            var result = _authService.ChangePassword("token", "wrong", "newPass");

            Assert.IsFalse(result.IsSuccess);
            Assert.AreEqual("Current password is incorrect.", result.Message);
        }

        [TestMethod]
        [TestCategory("Functional")]
        public void ChangePassword_NewPasswordFailsComplexity_ReturnsFailure()
        {
            var session = new Session { Token = "token", UserId = 1, ExpiresAt = System.DateTime.UtcNow.AddMinutes(10) };
            var user = new User { Id = 1, PasswordHash = "hash", Salt = "salt" };

            _mockSessionRepo.Setup(r => r.GetByToken("token")).Returns(session);
            _mockUserRepo.Setup(r => r.GetById(1)).Returns(user);
            _mockHasher.Setup(h => h.VerifyPassword("correct", "hash", "salt")).Returns(true);
            _mockValidator.Setup(v => v.IsValidPassword("weak")).Returns(false);

            var result = _authService.ChangePassword("token", "correct", "weak");

            Assert.IsFalse(result.IsSuccess);
            Assert.AreEqual("New password does not meet complexity requirements.", result.Message);
        }

        [TestMethod]
        [TestCategory("Functional")]
        public void ChangePassword_SameAsRecentHistory_ReturnsFailure()
        {
            var session = new Session { Token = "token", UserId = 1, ExpiresAt = System.DateTime.UtcNow.AddMinutes(10) };
            var user = new User
            {
                Id = 1,
                PasswordHash = "hash",
                Salt = "salt",
                PasswordHistory = new System.Collections.Generic.List<string> { "oldHash1", "oldHash2" }
            };

            _mockSessionRepo.Setup(r => r.GetByToken("token")).Returns(session);
            _mockUserRepo.Setup(r => r.GetById(1)).Returns(user);
            _mockHasher.Setup(h => h.VerifyPassword("correct", "hash", "salt")).Returns(true);
            _mockValidator.Setup(v => v.IsValidPassword("newPass")).Returns(true);

            // Simulate the hasher producing a hash that already exists in history
            _mockHasher.Setup(h => h.HashPassword("newPass")).Returns(("oldHash2", "newSalt"));

            var result = _authService.ChangePassword("token", "correct", "newPass");

            Assert.IsFalse(result.IsSuccess);
            Assert.AreEqual("New password cannot be the same as a recent password.", result.Message);
        }

        [TestMethod]
        [TestCategory("Functional")]
        public void ChangePassword_HistoryExceedsLimit_RemovesOldestHash()
        {
            var session = new Session { Token = "token", UserId = 1, ExpiresAt = System.DateTime.UtcNow.AddMinutes(10) };

            // Fill the history right up to the limit (5)
            var user = new User
            {
                Id = 1,
                PasswordHash = "currentHash",
                Salt = "salt",
                PasswordHistory = new System.Collections.Generic.List<string> { "h1", "h2", "h3", "h4", "h5" }
            };

            _mockSessionRepo.Setup(r => r.GetByToken("token")).Returns(session);
            _mockUserRepo.Setup(r => r.GetById(1)).Returns(user);
            _mockHasher.Setup(h => h.VerifyPassword("correct", "currentHash", "salt")).Returns(true);
            _mockValidator.Setup(v => v.IsValidPassword("newPass")).Returns(true);
            _mockHasher.Setup(h => h.HashPassword("newPass")).Returns(("newUniqueHash", "newSalt"));

            var result = _authService.ChangePassword("token", "correct", "newPass");

            Assert.IsTrue(result.IsSuccess);

            // The history should still contain exactly 5 items because the oldest was removed
            Assert.AreEqual(5, user.PasswordHistory.Count);
            // The oldest ("h1") should have been removed
            Assert.IsFalse(user.PasswordHistory.Contains("h1"));
        }
    }
}