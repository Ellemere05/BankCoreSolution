using Moq;
using Xunit;
using FluentAssertions;
using BankCore.Core.Interfaces;
using BankCore.Core.Models;
using BankCore.Core.Services;

namespace BankCore.Tests.xUnit
{
    [Collection("BankTestCollection")]
    public class LoanStateTransitionTests
    {
        private readonly Mock<ILoanRepository> _loanRepoMock;
        private readonly Mock<IAccountRepository> _accountRepoMock;
        private readonly Mock<IAuditService> _auditMock;
        private readonly LoanService _loanService;

        public LoanStateTransitionTests()
        {
            _loanRepoMock = new Mock<ILoanRepository>();
            _accountRepoMock = new Mock<IAccountRepository>();
            _auditMock = new Mock<IAuditService>();
            _loanService = new LoanService(_loanRepoMock.Object, _accountRepoMock.Object, _auditMock.Object);
        }

        // TC-LOAN-007: Transition loan state to fully paid off when the balance is 0
        [Fact]
        public void TC_LOAN_007_Transition_To_Settled_When_Balance_Zero()
        {
            // Arrange
            var loanRef = "LN-STATE-001";
            var loan = new Loan
            {
                LoanReference = loanRef,
                OutstandingBalance = 100m,
                Status = LoanStatus.Active
            };
            _loanRepoMock.Setup(repo => repo.GetByReference(loanRef)).Returns(loan);

            // Act: Repay the full amount
            var result = _loanService.ProcessRepayment(loanRef, 100m, "SYSTEM");

            // Assert
            result.IsSuccess.Should().BeTrue();
            loan.Status.Should().Be(LoanStatus.Settled);
            loan.OutstandingBalance.Should().Be(0m);
        }
    }
}