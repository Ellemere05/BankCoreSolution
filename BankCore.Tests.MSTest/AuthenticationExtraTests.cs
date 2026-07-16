using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using BankCore.Core.Services;
using BankCore.Core.Interfaces;
using BankCore.Core.Models;

namespace BankCore.Tests.MSTest
{
    [TestClass]
    [TestCategory("Regression")]
    public class AuthenticationExtraTests
    {
        private Mock<IUserRepository> _mockUserRepo;
        private Mock<ISessionRepository> _mockSessionRepo;
        private Mock<IValidationService> _mockValidator; // <-- Added this
        private AuthService _authService;

        [TestInitialize]
        public void TestInitialize()
        {
            _mockUserRepo = new Mock<IUserRepository>();
            _mockSessionRepo = new Mock<ISessionRepository>();
            _mockValidator = new Mock<IValidationService>(); // <-- Initialized this

            _authService = new AuthService(
                _mockUserRepo.Object,
                _mockSessionRepo.Object,
                new Mock<IPasswordHasher>().Object,
                new Mock<IAuditService>().Object,
                _mockValidator.Object // <-- Passed the mock object here
            );
        }

        [TestMethod] // TC-AUTH-003
        public void TC_AUTH_003_VerifySessionTokenAfterLogin()
        {
            var user = new User { Username = "amy", PasswordHash = "h", Salt = "s" };
            _mockUserRepo.Setup(u => u.GetByUsername("amy")).Returns(user);
            // Mock PasswordHasher to return true...
            var result = _authService.Login("amy", "ValidPass1!");
            Assert.IsFalse(string.IsNullOrEmpty(result.Data?.Token));
        }

        [TestMethod] // TC-AUTH-017
        public void TC_AUTH_017_RejectSqlInjection_ReturnsFailure()
        {
            var result = _authService.Login("amy", "password' OR '1'='1; --");
            Assert.IsFalse(result.IsSuccess);
        }

        [TestMethod] // TC-AUTH-018
        public void TC_AUTH_018_TamperedToken_ReturnsFailure()
        {
            _mockSessionRepo.Setup(s => s.GetByToken("bad-token")).Returns((Session)null);
            var result = _authService.ValidateSession("bad-token");
            Assert.IsFalse(result.IsSuccess);
        }

        [TestMethod]
        [TestCategory("Functional")]
        public void LockUser_UserNotFound_ReturnsFailure()
        {
            _mockUserRepo.Setup(r => r.GetByUsername("unknown")).Returns((User?)null);
            var result = _authService.LockUser("unknown", "Admin");

            Assert.IsFalse(result.IsSuccess);
            Assert.AreEqual("User not found.", result.Message);
        }

        [TestMethod]
        [TestCategory("Functional")]
        public void LockUser_ValidUser_UpdatesLockoutState()
        {
            var user = new User { Username = "jdoe" };
            _mockUserRepo.Setup(r => r.GetByUsername("jdoe")).Returns(user);

            var result = _authService.LockUser("jdoe", "Admin");

            Assert.IsTrue(result.IsSuccess);
            Assert.IsTrue(user.IsLocked);
            Assert.IsNotNull(user.LockoutExpiry);
            _mockUserRepo.Verify(r => r.Update(user), Times.Once);
            _mockSessionRepo.Verify(r => r.InvalidateAllForUser(user.Id), Times.Once);
        }

        [TestMethod]
        [TestCategory("Functional")]
        public void UnlockUser_UserNotFound_ReturnsFailure()
        {
            _mockUserRepo.Setup(r => r.GetByUsername("unknown")).Returns((User?)null);
            var result = _authService.UnlockUser("unknown", "Admin");

            Assert.IsFalse(result.IsSuccess);
            Assert.AreEqual("User not found.", result.Message);
        }

        [TestMethod]
        [TestCategory("Functional")]
        public void UnlockUser_ValidUser_ClearsLockoutState()
        {
            var user = new User
            {
                Username = "jdoe",
                IsLocked = true,
                FailedLoginAttempts = 3,
                LockoutExpiry = System.DateTime.UtcNow
            };
            _mockUserRepo.Setup(r => r.GetByUsername("jdoe")).Returns(user);

            var result = _authService.UnlockUser("jdoe", "Admin");

            Assert.IsTrue(result.IsSuccess);
            Assert.IsFalse(user.IsLocked);
            Assert.AreEqual(0, user.FailedLoginAttempts);
            Assert.IsNull(user.LockoutExpiry);
            _mockUserRepo.Verify(r => r.Update(user), Times.Once);
        }

        [TestMethod]
        [TestCategory("Functional")]
        public void RegisterUser_InvalidUsername_ReturnsFailure()
        {
            _mockValidator.Setup(v => v.IsValidUsername(It.IsAny<string>())).Returns(false);
            var result = _authService.RegisterUser("bad", "Password123!", UserRole.Teller, "Admin");

            Assert.IsFalse(result.IsSuccess);
            Assert.AreEqual("Invalid username format.", result.Message);
        }

        [TestMethod]
        [TestCategory("Functional")]
        public void RegisterUser_InvalidPassword_ReturnsFailure()
        {
            _mockValidator.Setup(v => v.IsValidUsername(It.IsAny<string>())).Returns(true);
            _mockValidator.Setup(v => v.IsValidPassword(It.IsAny<string>())).Returns(false);

            var result = _authService.RegisterUser("gooduser", "weak", UserRole.Teller, "Admin");

            Assert.IsFalse(result.IsSuccess);
            Assert.AreEqual("Password does not meet requirements.", result.Message);
        }

        [TestMethod]
        [TestCategory("Functional")]
        public void RegisterUser_UsernameExists_ReturnsFailure()
        {
            _mockValidator.Setup(v => v.IsValidUsername(It.IsAny<string>())).Returns(true);
            _mockValidator.Setup(v => v.IsValidPassword(It.IsAny<string>())).Returns(true);
            _mockUserRepo.Setup(r => r.UsernameExists("existing")).Returns(true);

            var result = _authService.RegisterUser("existing", "Password123!", UserRole.Teller, "Admin");

            Assert.IsFalse(result.IsSuccess);
            Assert.AreEqual("Username already exists.", result.Message);
        }
    }
}