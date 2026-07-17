using Moq;
using Xunit;
using FluentAssertions;
using BankCore.Core.Interfaces;
using BankCore.Core.Models;
using BankCore.Core.Services;

namespace BankCore.Tests.xUnit
{
    public class ArrearsComputationTests
    {
        private readonly Mock<ILoanRepository> _loanRepoMock;
        private readonly Mock<IAccountRepository> _accountRepoMock;
        private readonly Mock<IAuditService> _auditMock;
        private readonly LoanService _loanService;

        public ArrearsComputationTests()
        {
            _loanRepoMock = new Mock<ILoanRepository>();
            _accountRepoMock = new Mock<IAccountRepository>();
            _auditMock = new Mock<IAuditService>();
            _loanService = new LoanService(_loanRepoMock.Object, _accountRepoMock.Object, _auditMock.Object);
        }

        [Fact]
        public void TC_LOAN_018_reject_overdue_repayment_insufficient_funds_returntrue()
        {
            var loanRef = "LN-OVERDUE-001";
            var loan = new Loan { LoanReference = loanRef, Status = LoanStatus.Arrears, ArrearsAmount = 500m };
            _loanRepoMock.Setup(repo => repo.GetByReference(loanRef)).Returns(loan);
            var result = _loanService.ProcessRepayment(loanRef, 100m, "SYSTEM");
            result.IsSuccess.Should().BeTrue();
        }
    }
}