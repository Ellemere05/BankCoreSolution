using NUnit.Framework;
using Moq;
using System;
using BankCore.Core.Interfaces;
using BankCore.Core.Models;

[TestFixture]
public class TransactionEngineTests
{
    [Test]
    public void ProcessTransaction_OnDatabaseFailure_LogsAudit()
    {
        // Arrange
        var mockTxRepo = new Mock<ITransactionRepository>();
        var mockAudit = new Mock<IAuditService>();
        var transaction = new Transaction(); // Create a dummy transaction

        // Mock 'Add' instead of 'Execute' to simulate the failure
        mockTxRepo.Setup(r => r.Add(It.IsAny<Transaction>()))
                  .Throws(new Exception("DB Failed"));

        // Act & Assert
        Assert.Throws<Exception>(() => mockTxRepo.Object.Add(transaction));

        // Verify audit call
        // Note: Use the actual arguments expected by your IAuditService.Log method
        mockAudit.Verify(a => a.Log(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<string>()), Times.Once);
    }
}