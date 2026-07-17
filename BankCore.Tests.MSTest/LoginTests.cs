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
            _mockValidator.Setup(v => v.IsValidUsername(It.IsAny<string>())).Returns(true);
            _mockValidator.Setup(v => v.IsValidPassword(It.IsAny<string>())).Returns(true);
            _mockAudit.Setup(a => a.Log(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<string>()));
            _mockSessionRepo.Setup(s => s.Add(It.IsAny<Session>()));
            _mockUserRepo.Setup(u => u.Update(It.IsAny<User>()));
            _authService = new AuthService(_mockUserRepo.Object, _mockSessionRepo.Object, _mockHasher.Object, _mockAudit.Object, _mockValidator.Object);
        }

        [TestCleanup]
        public void TestCleanup()
        {
            _authService = null;
        }

        [TestMethod]
        public void TC_AUTH_001_login_validcredentials_returntrue()
        {
            string username = "amy_baker";
            string password = "SecurePass123!";
            var user = new User { Id = 1, Username = username, PasswordHash = "hashedpw", Salt = "salt", IsLocked = false, FailedLoginAttempts = 0 };
            _mockUserRepo.Setup(u => u.GetByUsername(username)).Returns(user);
            _mockHasher.Setup(h => h.VerifyPassword(password, user.PasswordHash, user.Salt)).Returns(true);
            var result = _authService.Login(username, password);
            Assert.IsTrue(result.IsSuccess);
            Assert.IsNotNull(result.Data);
            Assert.IsFalse(string.IsNullOrEmpty(result.Data.Token));
            _mockUserRepo.Verify(u => u.Update(It.Is<User>(us => us.FailedLoginAttempts == 0 && us.LastLoginDate.HasValue)), Times.Once);
        }

        [TestMethod]
        public void TC_AUTH_010_login_incorrectpassword_returnfailure()
        {
            string username = "amy_baker";
            string incorrectPassword = "WrongPass123!";
            var user = new User { Id = 1, Username = username, PasswordHash = "hashedpw", Salt = "salt", IsLocked = false, FailedLoginAttempts = 0 };
            _mockUserRepo.Setup(u => u.GetByUsername(username)).Returns(user);
            _mockHasher.Setup(h => h.VerifyPassword(incorrectPassword, user.PasswordHash, user.Salt)).Returns(false);
            var result = _authService.Login(username, incorrectPassword);
            Assert.IsFalse(result.IsSuccess);
            Assert.IsFalse(string.IsNullOrEmpty(result.Message));
            _mockUserRepo.Verify(u => u.Update(It.Is<User>(us => us.FailedLoginAttempts == 1)), Times.Once);
            _mockSessionRepo.Verify(s => s.Add(It.IsAny<Session>()), Times.Never);
        }

        [TestMethod]
        public void TC_AUTH_011_login_nonexistentuser_returnfailure()
        {
            string username = "non_user";
            string password = "NoPass123!";
            _mockUserRepo.Setup(u => u.GetByUsername(username)).Returns((User?)null);
            var result = _authService.Login(username, password);
            Assert.IsFalse(result.IsSuccess);
            Assert.IsFalse(string.IsNullOrEmpty(result.Message));
            _mockSessionRepo.Verify(s => s.Add(It.IsAny<Session>()), Times.Never);
        }

        [TestMethod]
        public void TC_AUTH_015_login_thirdfailedattempt_returnfailure()
        {
            string username = "amy_baker";
            string incorrectPassword = "WrongPass123!";
            var user = new User { Id = 1, Username = username, PasswordHash = "hashedpw", Salt = "salt", IsLocked = false, FailedLoginAttempts = 2 };
            _mockUserRepo.Setup(u => u.GetByUsername(username)).Returns(user);
            _mockHasher.Setup(h => h.VerifyPassword(incorrectPassword, user.PasswordHash, user.Salt)).Returns(false);
            var result = _authService.Login(username, incorrectPassword);
            Assert.IsFalse(result.IsSuccess);
            Assert.IsTrue(user.IsLocked);
            Assert.IsNotNull(user.LockoutExpiry);
            _mockUserRepo.Verify(u => u.Update(It.Is<User>(us => us.IsLocked == true)), Times.Once);
        }

        [TestMethod]
        public void TC_AUTH_016_login_lockedaccount_returnfailure()
        {
            string username = "locked_user";
            string password = "ValidPassword123!";
            var lockedUser = new User { Id = 2, Username = username, PasswordHash = "hashedpw", Salt = "salt", IsLocked = true, LockoutExpiry = DateTime.UtcNow.AddMinutes(15) };
            _mockUserRepo.Setup(u => u.GetByUsername(username)).Returns(lockedUser);
            var result = _authService.Login(username, password);
            Assert.IsFalse(result.IsSuccess);
            Assert.IsFalse(string.IsNullOrEmpty(result.Message));
            _mockSessionRepo.Verify(s => s.Add(It.IsAny<Session>()), Times.Never);
        }

        [TestMethod]
        public void TC_AUTH_019_login_emptypassword_returnfailure()
        {
            string username = "amy_baker";
            string emptyPassword = "";
            _mockValidator.Setup(v => v.IsValidPassword(emptyPassword)).Returns(false);
            var result = _authService.Login(username, emptyPassword);
            Assert.IsFalse(result.IsSuccess);
            Assert.IsFalse(string.IsNullOrEmpty(result.Message));
            _mockUserRepo.Verify(u => u.GetByUsername(It.IsAny<string>()), Times.Never);
        }

        [TestMethod]
        public void TC_AUTH_021_login_exactlymaxfailedattempts_returnfailure()
        {
            string username = "amy_baker";
            string incorrectPassword = "WrongPass123!";
            var user = new User { Id = 1, Username = username, PasswordHash = "hashedpw", Salt = "salt", IsLocked = false, FailedLoginAttempts = 2 };
            _mockUserRepo.Setup(u => u.GetByUsername(username)).Returns(user);
            _mockHasher.Setup(h => h.VerifyPassword(incorrectPassword, user.PasswordHash, user.Salt)).Returns(false);
            var result = _authService.Login(username, incorrectPassword);
            Assert.IsFalse(result.IsSuccess);
            Assert.IsTrue(user.IsLocked);
            _mockUserRepo.Verify(u => u.Update(It.Is<User>(us => us.IsLocked)), Times.Once);
        }

        [TestMethod]
        public void TC_AUTH_022_login_exactboundaryoffailedlogins_returntrue()
        {
            string username = "amy_baker";
            string password = "SecurePass123!";
            var user = new User { Id = 1, Username = username, PasswordHash = "hashedpw", Salt = "salt", IsLocked = false, FailedLoginAttempts = 2 };
            _mockUserRepo.Setup(u => u.GetByUsername(username)).Returns(user);
            _mockHasher.Setup(h => h.VerifyPassword(password, user.PasswordHash, user.Salt)).Returns(true);
            var result = _authService.Login(username, password);
            Assert.IsTrue(result.IsSuccess);
            Assert.IsNotNull(result.Data);
            _mockUserRepo.Verify(u => u.Update(It.Is<User>(us => us.FailedLoginAttempts == 0)), Times.Once);
        }

        [TestMethod]
        public void TC_AUTH_025_login_whenlockoutexpired_returntrue()
        {
            string username = "testuser";
            string password = "CorrectPassword123!";
            var user = new User { Username = username, IsLocked = true, LockoutExpiry = DateTime.UtcNow.AddMinutes(-60), PasswordHash = "hashed", Salt = "salt" };
            _mockUserRepo.Setup(r => r.GetByUsername(username)).Returns(user);
            _mockHasher.Setup(h => h.VerifyPassword(password, user.PasswordHash, user.Salt)).Returns(true);
            var result = _authService.Login(username, password);
            Assert.IsTrue(result.IsSuccess);
            _mockUserRepo.Verify(r => r.Update(It.Is<User>(u => u.IsLocked == false)), Times.Exactly(2));
        }
    }
}