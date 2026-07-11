using NUnit.Framework;
using Moq;
using BankCore.Core.Services;
using BankCore.Core.Interfaces;
using Domain = BankCore.Core.Models; // Aliased to resolve ambiguous reference

namespace BankCore.Tests.NUnit
{
    [TestFixture]
    [Category("Functional")]
    public class ReversalTests
    {
        private Mock<ITransactionRepository> _mockTxnRepo;
        private Mock<IAccountRepository> _mockAccRepo;
        private TransactionService _txnService;

        [SetUp]
        public void SetUp()
        {
            _mockTxnRepo = new Mock<ITransactionRepository>();
            _mockAccRepo = new Mock<IAccountRepository>();
            _txnService = new TransactionService(
                _mockAccRepo.Object,
                _mockTxnRepo.Object,
                new Mock<IValidationService>().Object,
                new Mock<IAuditService>().Object
            );
        }

        // TC_TRAN_012: Revert transaction state via admin entry
        [Test]
        [Retry(3)] // Demonstration of retry for potentially timing-sensitive operations
        public void TC_TRAN_012_ReverseTransaction_ValidWindow_ReturnsSuccess()
        {
            // Arrange
            string txnRef = "TXN-1";
            var originalTxn = new Domain.Transaction
            {
                Id = 1,
                Type = Domain.TransactionType.Deposit,
                Amount = 100,
                AccountId = 1,
                Status = Domain.TransactionStatus.Completed,
                Timestamp = System.DateTime.UtcNow.AddHours(-1) // Within 24hr window
            };
            var acc = new Domain.Account { Id = 1, Balance = 100 };

            _mockTxnRepo.Setup(r => r.GetByReference(txnRef)).Returns(originalTxn);
            _mockAccRepo.Setup(r => r.GetById(1)).Returns(acc);

            // Act
            var result = _txnService.ReverseTransaction(txnRef, "Correction requested by admin", "Admin1");

            // Assert
            Assert.Multiple(() => {
                Assert.That(result.IsSuccess, Is.True);
                Assert.That(originalTxn.Status, Is.EqualTo(Domain.TransactionStatus.Reversed));
            });
        }
    }
}