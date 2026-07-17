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
            _mockValidator.Setup(v => v.IsValidUsername(It.IsAny<string>())).Returns(true);
            _mockValidator.Setup(v => v.IsValidPassword(It.IsAny<string>())).Returns(true);
            _mockUserRepo.Setup(u => u.Add(It.IsAny<User>()));
            _mockUserRepo.Setup(u => u.Update(It.IsAny<User>()));
            _mockSessionRepo.Setup(s => s.InvalidateAllForUser(It.IsAny<int>()));
            _mockAudit.Setup(a => a.Log(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<string>()));
            _authService = new AuthService(_mockUserRepo.Object, _mockSessionRepo.Object, _mockHasher.Object, _mockAudit.Object, _mockValidator.Object);
        }

        [TestCleanup]
        public void TestCleanup()
        {
            _authService = null;
        }

        [TestMethod]
        public void TC_AUTH_006_registeruser_plaintextpassword_returntrue()
        {
            string username = "new_user";
            string plaintextPassword = "SecurePass123!";
            string mockHash = "hashed_SecurePass123!";
            string mockSalt = "random_salt";
            _mockHasher.Setup(h => h.HashPassword(plaintextPassword)).Returns((mockHash, mockSalt));
            _mockUserRepo.Setup(u => u.UsernameExists(username)).Returns(false);
            var result = _authService.RegisterUser(username, plaintextPassword, UserRole.Teller, "admin");
            Assert.IsTrue(result.IsSuccess);
            _mockHasher.Verify(h => h.HashPassword(plaintextPassword), Times.Once);
            _mockUserRepo.Verify(u => u.Add(It.Is<User>(user => user.PasswordHash == mockHash && user.PasswordHash != plaintextPassword && user.Salt == mockSalt)), Times.Once);
        }

        [TestMethod]
        public void TC_AUTH_008_login_complexpassword_returntrue()
        {
            string username = "amy_baker";
            string complexPassword = "C0mpl3x!@#$%^&*()_+-=[]{}|;':,./<>?";
            var user = new User { Id = 1, Username = username, PasswordHash = "hashedpw", Salt = "salt", IsLocked = false, FailedLoginAttempts = 0 };
            _mockUserRepo.Setup(u => u.GetByUsername(username)).Returns(user);
            _mockHasher.Setup(h => h.VerifyPassword(complexPassword, user.PasswordHash, user.Salt)).Returns(true);
            var result = _authService.Login(username, complexPassword);
            Assert.IsTrue(result.IsSuccess);
            Assert.IsNotNull(result.Data);
        }

        [TestMethod]
        public void TC_AUTH_009_changepassword_invalidatesoldsessions_returntrue()
        {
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
            var result = _authService.ChangePassword(token, currentPassword, newPassword);
            Assert.IsTrue(result.IsSuccess);
            _mockSessionRepo.Verify(s => s.InvalidateAllForUser(userId), Times.Once);
            _mockUserRepo.Verify(u => u.Update(It.Is<User>(usr => usr.PasswordHash == "newhash" && usr.Salt == "newsalt")), Times.Once);
        }

        [TestMethod]
        public void TC_AUTH_020_login_auditlog_returnfailure()
        {
            string username = "amy_baker";
            string plaintextPassword = "SecretPassword!123";
            var user = new User { Id = 1, Username = username, PasswordHash = "hashedpw", Salt = "salt", IsLocked = false, FailedLoginAttempts = 0 };
            _mockUserRepo.Setup(u => u.GetByUsername(username)).Returns(user);
            _mockHasher.Setup(h => h.VerifyPassword(plaintextPassword, user.PasswordHash, user.Salt)).Returns(true);
            _authService.Login(username, plaintextPassword);
            _mockAudit.Verify(a => a.Log(It.IsAny<string>(), It.IsAny<string>(), It.Is<string>(desc => !desc.Contains(plaintextPassword)), It.Is<string>(refStr => refStr == null || !refStr.Contains(plaintextPassword)), It.IsAny<bool>(), It.IsAny<string>()), Times.AtLeastOnce);
        }

        [TestMethod]
        public void changepassword_invalidsession_returnfailure()
        {
            var result = _authService.ChangePassword("", "oldPass", "newPass");
            Assert.IsFalse(result.IsSuccess);
            Assert.AreEqual("Token is required.", result.Message);
        }

        [TestMethod]
        public void changepassword_incorrectcurrentpassword_returnfailure()
        {
            var session = new Session { Token = "token", UserId = 1, ExpiresAt = DateTime.UtcNow.AddMinutes(10) };
            var user = new User { Id = 1, PasswordHash = "hash", Salt = "salt" };
            _mockSessionRepo.Setup(r => r.GetByToken("token")).Returns(session);
            _mockUserRepo.Setup(r => r.GetById(1)).Returns(user);
            _mockHasher.Setup(h => h.VerifyPassword("wrong", "hash", "salt")).Returns(false);
            var result = _authService.ChangePassword("token", "wrong", "newPass");
            Assert.IsFalse(result.IsSuccess);
            Assert.AreEqual("Current password is incorrect.", result.Message);
        }

        [TestMethod]
        public void changepassword_newpasswordfailscomplexity_returnfailure()
        {
            var session = new Session { Token = "token", UserId = 1, ExpiresAt = DateTime.UtcNow.AddMinutes(10) };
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
        public void changepassword_sameasrecenthistory_returnfailure()
        {
            var session = new Session { Token = "token", UserId = 1, ExpiresAt = DateTime.UtcNow.AddMinutes(10) };
            var user = new User { Id = 1, PasswordHash = "hash", Salt = "salt", PasswordHistory = new System.Collections.Generic.List<string> { "oldHash1", "oldHash2" } };
            _mockSessionRepo.Setup(r => r.GetByToken("token")).Returns(session);
            _mockUserRepo.Setup(r => r.GetById(1)).Returns(user);
            _mockHasher.Setup(h => h.VerifyPassword("correct", "hash", "salt")).Returns(true);
            _mockValidator.Setup(v => v.IsValidPassword("newPass")).Returns(true);
            _mockHasher.Setup(h => h.HashPassword("newPass")).Returns(("oldHash2", "newSalt"));
            var result = _authService.ChangePassword("token", "correct", "newPass");
            Assert.IsFalse(result.IsSuccess);
            Assert.AreEqual("New password cannot be the same as a recent password.", result.Message);
        }

        [TestMethod]
        public void changepassword_historyexceedslimit_returntrue()
        {
            var session = new Session { Token = "token", UserId = 1, ExpiresAt = DateTime.UtcNow.AddMinutes(10) };
            var user = new User { Id = 1, PasswordHash = "currentHash", Salt = "salt", PasswordHistory = new System.Collections.Generic.List<string> { "h1", "h2", "h3", "h4", "h5" } };
            _mockSessionRepo.Setup(r => r.GetByToken("token")).Returns(session);
            _mockUserRepo.Setup(r => r.GetById(1)).Returns(user);
            _mockHasher.Setup(h => h.VerifyPassword("correct", "currentHash", "salt")).Returns(true);
            _mockValidator.Setup(v => v.IsValidPassword("newPass")).Returns(true);
            _mockHasher.Setup(h => h.HashPassword("newPass")).Returns(("newUniqueHash", "newSalt"));
            var result = _authService.ChangePassword("token", "correct", "newPass");
            Assert.IsTrue(result.IsSuccess);
            Assert.AreEqual(5, user.PasswordHistory.Count);
            Assert.IsFalse(user.PasswordHistory.Contains("h1"));
        }
    }
}