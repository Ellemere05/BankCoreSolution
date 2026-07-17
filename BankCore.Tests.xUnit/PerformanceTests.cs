using System.Diagnostics;
using Xunit;
using Moq;
using BankCore.Core.Services;
using BankCore.Core.Interfaces;
using BankCore.Core.Models;

namespace BankCore.Tests.xUnit
{
    public class PerformanceTests
    {
        private readonly TransactionService _txnService;
        private readonly Mock<IAccountRepository> _mockAccountRepo;
        private readonly Mock<ITransactionRepository> _mockTxnRepo;

        public PerformanceTests()
        {
            _mockAccountRepo = new Mock<IAccountRepository>();
            _mockTxnRepo = new Mock<ITransactionRepository>();
            _txnService = new TransactionService(
                _mockAccountRepo.Object,
                _mockTxnRepo.Object,
                new Mock<IValidationService>().Object,
                new Mock<IAuditService>().Object
            );
        }

        [Fact]
        public void TC_PERF_001_deposit_bulk_performance_test()
        {
            _mockAccountRepo.Setup(r => r.GetById(1)).Returns(new Account { Id = 1, Status = AccountStatus.Active });

            var sw = Stopwatch.StartNew();

            for (int i = 0; i < 1000; i++)
            {
                _txnService.Deposit(1, 10m, "Perf Test", "System");
            }

            sw.Stop();

            Assert.True(sw.ElapsedMilliseconds < 1000, $"Performance test failed: {sw.ElapsedMilliseconds}ms for 1k Deposits");
        }

        [Fact]
        public void TC_PERF_002_transfer_bulk_performance_test()
        {
            _mockAccountRepo.Setup(r => r.GetById(1)).Returns(new Account { Id = 1, Balance = 100000, Status = AccountStatus.Active });
            _mockAccountRepo.Setup(r => r.GetById(2)).Returns(new Account { Id = 2, Balance = 0, Status = AccountStatus.Active });

            var sw = Stopwatch.StartNew();

            for (int i = 0; i < 500; i++)
            {
                _txnService.Transfer(1, 2, 10m, "Perf Test", "System");
            }

            sw.Stop();

            Assert.True(sw.ElapsedMilliseconds < 1000, $"Performance test failed: {sw.ElapsedMilliseconds}ms for 500 Transfers");
        }
    }
}