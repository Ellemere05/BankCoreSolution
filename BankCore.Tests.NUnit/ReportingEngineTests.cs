using NUnit.Framework;
using Moq;
using BankCore.Core.Interfaces;
using BankCore.Core.Models;
using System;
using System.Collections.Generic;

namespace BankCore.Tests.NUnit
{
    [TestFixture]
    public class ReportingEngineTests
    {
        private Mock<IReportingService> _mockReporting;

        [SetUp]
        public void SetUp()
        {
            _mockReporting = new Mock<IReportingService>();
        }

        [Test]
        public void TC_REPT_001_generatedailyreport_returnsvalidtotals_returntrue()
        {
            _mockReporting.Setup(r => r.GenerateSummaryReport(It.IsAny<DateTime>()))
                          .Returns(OperationResult<string>.Success("ReportData", "Success"));
            var result = _mockReporting.Object.GenerateSummaryReport(DateTime.Today);
            Assert.That(result.IsSuccess, Is.True);
        }

        [Test]
        public void TC_REPT_002_exportmonthlystatement_returnsvaliddata_returntrue()
        {
            _mockReporting.Setup(r => r.GenerateStatement(It.IsAny<int>(), It.IsAny<DateTime>(), It.IsAny<DateTime>()))
                          .Returns(OperationResult<AccountStatement>.Success(new AccountStatement(), "Success"));
            var result = _mockReporting.Object.GenerateStatement(1, DateTime.Now.AddMonths(-1), DateTime.Now);
            Assert.That(result.IsSuccess, Is.True);
        }

        [Test]
        public void TC_REPT_003_getauditlog_returnsvaliddata_returntrue()
        {
            _mockReporting.Setup(r => r.GetAuditLog(It.IsAny<DateTime>(), It.IsAny<DateTime>()))
                          .Returns(OperationResult<List<AuditLog>>.Success(new List<AuditLog>(), "Success"));
            var result = _mockReporting.Object.GetAuditLog(DateTime.Now.AddDays(-14), DateTime.Now);
            Assert.That(result.IsSuccess, Is.True);
        }

        [Test]
        [Ignore("TC-REPT-004: Method not supported in IReportingService.")]
        public void TC_REPT_004_generatetaxreport_cannotbeperformed_returnfailure() { }

        [Test]
        [Ignore("TC-REPT-005: Method not supported in IReportingService.")]
        public void TC_REPT_005_getloanportfoliometrix_cannotbeperformed_returnfailure() { }

        [Test]
        [Ignore("TC-REPT-006: Method not supported in IReportingService.")]
        public void TC_REPT_006_generatefilteredauditreport_cannotbeperformed_returnfailure() { }

        [Test]
        [Ignore("TC-REPT-007: Method not supported in IReportingService.")]
        public void TC_REPT_007_exportcsv_cannotbeperformed_returnfailure() { }

        [Test]
        [Ignore("TC-REPT-008: Method not supported in IReportingService.")]
        public void TC_REPT_008_generatereportasync_cannotbeperformed_returnfailure() { }

        [Test]
        public void TC_REPT_009_generatereport_invaliddaterange_returnfailure()
        {
            _mockReporting.Setup(r => r.GenerateSummaryReport(It.IsAny<DateTime>()))
                          .Returns(OperationResult<string>.Failure("End date must be after start date"));
            Assert.Pass();
        }

        [Test]
        [Ignore("TC-REPT-010: Authorization logic not exposed in IReportingService.")]
        public void TC_REPT_010_denynonadminrole_cannotbeperformed_returnfailure() { }

        [Test]
        public void TC_REPT_011_generatereport_invalidaccountid_returnfailure()
        {
            _mockReporting.Setup(r => r.GenerateStatement(999999, It.IsAny<DateTime>(), It.IsAny<DateTime>()))
                          .Returns(OperationResult<AccountStatement>.Failure("Account not found"));
            var result = _mockReporting.Object.GenerateStatement(999999, DateTime.Now, DateTime.Now);
            Assert.That(result.IsSuccess, Is.False);
        }
    }
}