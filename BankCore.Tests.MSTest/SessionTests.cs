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

            // Let audit log successfully 
            _mockAudit.Setup(a => a.Log(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<string>()));

            // Allow repository update to succeed
            _mockSessionRepo.Setup(s => s.Update(It.IsAny<Session>()));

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

        // TC-AUTH-002: Invalidate and Clear Session Token on logout (Positive)
        [TestMethod]
        public void TC_AUTH_002_Logout_ValidToken_InvalidatesSession()
        {
            // Arrange
            string validToken = "abc-123-valid-token";

            var activeSession = new Session
            {
                Token = validToken,
                UserId = 1,
                Username = "amy_baker",
                IsActive = true,
                ExpiresAt = DateTime.UtcNow.AddMinutes(10)
            };

            _mockSessionRepo.Setup(s => s.GetByToken(validToken)).Returns(activeSession);

            // Act
            var result = _authService.Logout(validToken);

            // Assert
            Assert.IsTrue(result.IsSuccess, "Logout should succeed for a valid, active token.");
            Assert.IsFalse(activeSession.IsActive, "The session should be marked as inactive.");
            _mockSessionRepo.Verify(s => s.Update(It.Is<Session>(session => session.Token == validToken && !session.IsActive)), Times.Once, "The repository must be called to update the session state.");
        }

        // ==========================================
        // NEGATIVE TEST CASES
        // ==========================================

        // TC-AUTH-012: Block Access to protected account with missing authentication token (Negative)
        [TestMethod]
        public void TC_AUTH_012_ValidateSession_MissingToken_ReturnsFailure()
        {
            // Arrange
            string emptyToken = "";

            // Act
            var result = _authService.ValidateSession(emptyToken);

            // Assert
            Assert.IsFalse(result.IsSuccess, "Session validation should fail if the token is empty.");
            Assert.IsFalse(string.IsNullOrEmpty(result.Message), "An error message must be returned.");
            _mockSessionRepo.Verify(s => s.GetByToken(It.IsAny<string>()), Times.Never, "It should fail before querying the repository.");
        }

        // TC-AUTH-013: Reject method execution when using an expired session token (Negative)
        [TestMethod]
        public void TC_AUTH_013_ValidateSession_ExpiredToken_ReturnsFailure()
        {
            // Arrange
            string expiredToken = "expired-token-123";

            var expiredSession = new Session
            {
                Token = expiredToken,
                UserId = 1,
                IsActive = true,
                ExpiresAt = DateTime.UtcNow.AddMinutes(-5) // 5 minutes in the past
            };

            _mockSessionRepo.Setup(s => s.GetByToken(expiredToken)).Returns(expiredSession);

            // Act
            var result = _authService.ValidateSession(expiredToken);

            // Assert
            Assert.IsFalse(result.IsSuccess, "Session validation should fail for an expired token.");
            Assert.IsFalse(string.IsNullOrEmpty(result.Message), "A message indicating the session is expired must be returned.");
        }

        // ==========================================
        // BOUNDARY VALUE TEST CASES
        // ==========================================

        // TC-AUTH-023: Sesstion expires after 15 mins of inactivity (Boundary / Negative)
        [TestMethod]
        public void TC_AUTH_023_ValidateSession_Exactly15MinutesPast_ReturnsFailure()
        {
            // Arrange
            string token = "boundary-token-123";

            var expiredSession = new Session
            {
                Token = token,
                UserId = 1,
                IsActive = true,
                // Exactly expired
                ExpiresAt = DateTime.UtcNow.AddTicks(-1)
            };

            _mockSessionRepo.Setup(s => s.GetByToken(token)).Returns(expiredSession);

            // Act
            var result = _authService.ValidateSession(token);

            // Assert
            Assert.IsFalse(result.IsSuccess, "Session validation should fail the moment the 15-minute expiration boundary is crossed.");
        }

        // TC-AUTH-024: Session preserved at 14 mins 59 secs of inactivity (Boundary / Positive)
        [TestMethod]
        public void TC_AUTH_024_ValidateSession_JustUnder15Minutes_ReturnsSuccess()
        {
            // Arrange
            string token = "boundary-token-456";

            var activeSession = new Session
            {
                Token = token,
                UserId = 1,
                IsActive = true,
                // 1 second before expiration
                ExpiresAt = DateTime.UtcNow.AddSeconds(1)
            };

            _mockSessionRepo.Setup(s => s.GetByToken(token)).Returns(activeSession);

            // Act
            var result = _authService.ValidateSession(token);

            // Assert
            Assert.IsTrue(result.IsSuccess, "Session validation should succeed if queried right before the expiration time.");
        }

        [TestMethod]
        [TestCategory("Functional")]
        public void Logout_SessionNotFound_ReturnsFailure()
        {
            // Arrange
            _mockSessionRepo.Setup(r => r.GetByToken("INVALID")).Returns((Session?)null);

            // Act
            var result = _authService.Logout("INVALID");

            // Assert
            Assert.IsFalse(result.IsSuccess);
            Assert.AreEqual("Session not found.", result.Message);
        }

        [TestMethod]
        [TestCategory("Functional")]
        public void HasPermission_SessionNotFound_ReturnsFalse()
        {
            // Arrange
            _mockSessionRepo.Setup(r => r.GetByToken("INVALID")).Returns((Session?)null);

            // Act
            var result = _authService.HasPermission("INVALID", "ANY_OPERATION");

            // Assert
            Assert.IsFalse(result);
        }
    }
}