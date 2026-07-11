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
        private AuthService _authService;

        [TestInitialize]
        public void TestInitialize()
        {
            _mockUserRepo = new Mock<IUserRepository>();
            _mockSessionRepo = new Mock<ISessionRepository>();
            _authService = new AuthService(
                _mockUserRepo.Object,
                _mockSessionRepo.Object,
                new Mock<IPasswordHasher>().Object,
                new Mock<IAuditService>().Object,
                new Mock<IValidationService>().Object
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
    }
}