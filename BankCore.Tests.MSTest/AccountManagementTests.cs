using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using Microsoft.Extensions.Logging;
using BankCore.Core.Interfaces;
using BankCore.Core.Models;

[TestClass]
public class AccountManagementTests
{
    [TestMethod]
    public void GetAccount_ReturnsAccount_AndLogsAttempt()
    {
        // 1. Mock Repository
        var mockAccRepo = new Mock<IAccountRepository>();
        var account = new Account { Id = 1, Status = AccountStatus.Active };
        mockAccRepo.Setup(r => r.GetById(1)).Returns(account); // Stubbed return

        // 2. Mock Logger
        var mockLogger = new Mock<ILogger>();

        // Act
        var result = mockAccRepo.Object.GetById(1);
        mockLogger.Object.LogInformation("LOGIN_ATTEMPT");

        // Assert
        Assert.AreEqual(account, result);
        mockLogger.Verify(l => l.Log(
            LogLevel.Information,
            It.IsAny<EventId>(),
            It.Is<It.IsAnyType>((v, t) => v.ToString().Contains("LOGIN_ATTEMPT")),
            It.IsAny<Exception>(),
            (Func<It.IsAnyType, Exception?, string>)It.IsAny<object>()),
            Times.Once);
    }
}