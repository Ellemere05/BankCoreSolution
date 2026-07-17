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
            _authService = new AuthService(_mockUserRepo.Object, _mockSessionRepo.Object, _mockHasher.Object, _mockAudit.Object, _mockValidator.Object);
        }

        [TestCleanup]
        public void TestCleanup()
        {
            _authService = null;
        }

        [TestMethod]
        public void TC_AUTH_004_haspermission_adminuser_adminoperation_returntrue()
        {
            string adminToken = "admin-session-token-123";
            string adminOperation = "AdminConfig";
            var adminSession = new Session { Token = adminToken, UserId = 1, Username = "admin_user", Role = UserRole.Admin, IsActive = true, ExpiresAt = DateTime.UtcNow.AddMinutes(15) };
            _mockSessionRepo.Setup(s => s.GetByToken(adminToken)).Returns(adminSession);
            var result = _authService.HasPermission(adminToken, adminOperation);
            Assert.IsTrue(result);
        }

        [TestMethod]
        public void TC_AUTH_005_haspermission_telleruser_telleroperation_returntrue()
        {
            string tellerToken = "teller-session-token-456";
            string tellerOperation = "ProcessDeposit";
            var tellerSession = new Session { Token = tellerToken, UserId = 2, Username = "teller_user", Role = UserRole.Teller, IsActive = true, ExpiresAt = DateTime.UtcNow.AddMinutes(15) };
            _mockSessionRepo.Setup(s => s.GetByToken(tellerToken)).Returns(tellerSession);
            var result = _authService.HasPermission(tellerToken, tellerOperation);
            Assert.IsTrue(result);
        }

        [TestMethod]
        public void TC_AUTH_014_haspermission_telleruser_adminoperation_returnfailure()
        {
            string tellerToken = "teller-session-token-456";
            string restrictedAdminOperation = "AdminConfig";
            var tellerSession = new Session { Token = tellerToken, UserId = 2, Username = "teller_user", Role = UserRole.Teller, IsActive = true, ExpiresAt = DateTime.UtcNow.AddMinutes(15) };
            _mockSessionRepo.Setup(s => s.GetByToken(tellerToken)).Returns(tellerSession);
            var result = _authService.HasPermission(tellerToken, restrictedAdminOperation);
            Assert.IsFalse(result);
        }
    }
}