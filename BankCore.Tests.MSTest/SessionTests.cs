using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using Moq;
using BankCore.Core.Services;
using BankCore.Core.Interfaces;
using BankCore.Core.Models;

namespace BankCore.Tests.MSTest
{
    [TestClass]
    public class SessionTests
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
            _mockAudit.Setup(a => a.Log(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<string>()));
            _mockSessionRepo.Setup(s => s.Update(It.IsAny<Session>()));
            _authService = new AuthService(_mockUserRepo.Object, _mockSessionRepo.Object, _mockHasher.Object, _mockAudit.Object, _mockValidator.Object);
        }

        [TestCleanup]
        public void TestCleanup()
        {
            _authService = null;
        }

        [TestMethod]
        public void TC_AUTH_002_logout_validtoken_returntrue()
        {
            string validToken = "abc-123-valid-token";
            var activeSession = new Session { Token = validToken, UserId = 1, Username = "amy_baker", IsActive = true, ExpiresAt = DateTime.UtcNow.AddMinutes(10) };
            _mockSessionRepo.Setup(s => s.GetByToken(validToken)).Returns(activeSession);
            var result = _authService.Logout(validToken);
            Assert.IsTrue(result.IsSuccess);
            Assert.IsFalse(activeSession.IsActive);
            _mockSessionRepo.Verify(s => s.Update(It.Is<Session>(session => session.Token == validToken && !session.IsActive)), Times.Once);
        }

        [TestMethod]
        public void TC_AUTH_012_validatesession_missingtoken_returnfailure()
        {
            string emptyToken = "";
            var result = _authService.ValidateSession(emptyToken);
            Assert.IsFalse(result.IsSuccess);
            Assert.IsFalse(string.IsNullOrEmpty(result.Message));
            _mockSessionRepo.Verify(s => s.GetByToken(It.IsAny<string>()), Times.Never);
        }

        [TestMethod]
        public void TC_AUTH_013_validatesession_expiredtoken_returnfailure()
        {
            string expiredToken = "expired-token-123";
            var expiredSession = new Session { Token = expiredToken, UserId = 1, IsActive = true, ExpiresAt = DateTime.UtcNow.AddMinutes(-5) };
            _mockSessionRepo.Setup(s => s.GetByToken(expiredToken)).Returns(expiredSession);
            var result = _authService.ValidateSession(expiredToken);
            Assert.IsFalse(result.IsSuccess);
            Assert.IsFalse(string.IsNullOrEmpty(result.Message));
        }

        [TestMethod]
        public void TC_AUTH_023_validatesession_exactly15minutespast_boundarytest()
        {
            string token = "boundary-token-123";
            var expiredSession = new Session { Token = token, UserId = 1, IsActive = true, ExpiresAt = DateTime.UtcNow.AddTicks(-1) };
            _mockSessionRepo.Setup(s => s.GetByToken(token)).Returns(expiredSession);
            var result = _authService.ValidateSession(token);
            Assert.IsFalse(result.IsSuccess);
        }

        [TestMethod]
        public void TC_AUTH_024_validatesession_justunder15minutes_returntrue()
        {
            string token = "boundary-token-456";
            var activeSession = new Session { Token = token, UserId = 1, IsActive = true, ExpiresAt = DateTime.UtcNow.AddSeconds(1) };
            _mockSessionRepo.Setup(s => s.GetByToken(token)).Returns(activeSession);
            var result = _authService.ValidateSession(token);
            Assert.IsTrue(result.IsSuccess);
        }

        [TestMethod]
        [TestCategory("Functional")]
        public void logout_sessionnotfound_returnfailure()
        {
            _mockSessionRepo.Setup(r => r.GetByToken("INVALID")).Returns((Session?)null);
            var result = _authService.Logout("INVALID");
            Assert.IsFalse(result.IsSuccess);
            Assert.AreEqual("Session not found.", result.Message);
        }

        [TestMethod]
        [TestCategory("Functional")]
        public void haspermission_sessionnotfound_returnfailure()
        {
            _mockSessionRepo.Setup(r => r.GetByToken("INVALID")).Returns((Session?)null);
            var result = _authService.HasPermission("INVALID", "ANY_OPERATION");
            Assert.IsFalse(result);
        }

        [TestMethod]
        [TestCategory("Security")]
        public void TC_AUTH_026_validatesession_whenloggedout_returnfailure()
        {
            string token = "BCT-active-token";
            var inactiveSession = new Session { Token = token, IsActive = false, ExpiresAt = DateTime.UtcNow.AddMinutes(10) };
            _mockSessionRepo.Setup(r => r.GetByToken(token)).Returns(inactiveSession);
            var result = _authService.ValidateSession(token);
            Assert.IsFalse(result.IsSuccess);
            Assert.AreEqual("Session is no longer active.", result.Message);
        }
    }
}