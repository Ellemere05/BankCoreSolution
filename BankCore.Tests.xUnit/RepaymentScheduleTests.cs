using BankCore.Core.Interfaces;
using BankCore.Core.Models;
using BankCore.Core.Services;
using FluentAssertions;
using Moq;
using System.Linq;
using Xunit;

namespace BankCore.Tests.xUnit
{
    public class RepaymentScheduleTests
    {
        private readonly Mock<ILoanRepository> _loanRepoMock;
        private readonly Mock<IAccountRepository> _accountRepoMock;
        private readonly Mock<IAuditService> _auditMock;
        private readonly LoanService _loanService;

        public RepaymentScheduleTests()
        {
            _loanRepoMock = new Mock<ILoanRepository>();
            _accountRepoMock = new Mock<IAccountRepository>();
            _auditMock = new Mock<IAuditService>();
            _loanService = new LoanService(_loanRepoMock.Object, _accountRepoMock.Object, _auditMock.Object);
        }

        [Fact]
        public void TC_LOAN_003_calculate_schedule_for_12_month_term_returntrue()
        {
            var loanRef = "LN-20260710-123456";
            var loan = new Loan
            {
                LoanReference = loanRef,
                PrincipalAmount = 12000m,
                InterestRate = 0.12m,
                TermMonths = 12,
                MonthlyInstalment = 1065.71m,
                DisbursementDate = System.DateTime.UtcNow,
                Status = LoanStatus.Active
            };

            _loanRepoMock.Setup(repo => repo.GetByReference(loanRef)).Returns(loan);

            var result = _loanService.GenerateRepaymentSchedule(loanRef);

            result.IsSuccess.Should().BeTrue();
            result.Data.Should().HaveCount(12);
            result.Data.First().InstallmentNumber.Should().Be(1);
            result.Data.Last().ClosingBalance.Should().Be(0);
        }

        [Fact]
        public void TC_LOAN_005_process_monthly_repayment_success_returntrue()
        {
            var loanRef = "LN-20260710-123456";
            var loan = new Loan
            {
                LoanReference = loanRef,
                OutstandingBalance = 1000m,
                Status = LoanStatus.Active
            };

            _loanRepoMock.Setup(repo => repo.GetByReference(loanRef)).Returns(loan);

            var result = _loanService.ProcessRepayment(loanRef, 500m, "SYSTEM");

            result.IsSuccess.Should().BeTrue();
            loan.OutstandingBalance.Should().Be(500m);
            _loanRepoMock.Verify(repo => repo.Update(It.Is<Loan>(l => l.OutstandingBalance == 500m)), Times.Once);
        }
    }
}