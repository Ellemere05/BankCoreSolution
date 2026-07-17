using NUnit.Framework;
using Moq;
using System;
using BankCore.Core.Interfaces;
using BankCore.Core.Models;

namespace BankCore.Tests.NUnit
{
    [TestFixture]
    public class TransactionEngineTests
    {
        [Test]
        public void processtransaction_ondatabasefailure_returnfailure()
        {
            var mockTxRepo = new Mock<ITransactionRepository>();
            var mockAudit = new Mock<IAuditService>();
            var transaction = new Transaction();
            mockTxRepo.Setup(r => r.Add(It.IsAny<Transaction>()))
                      .Throws(new Exception("DB Failed"));
            Assert.Throws<Exception>(() => mockTxRepo.Object.Add(transaction));
            mockAudit.Verify(a => a.Log(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<string>()), Times.Once);
        }
    }
}