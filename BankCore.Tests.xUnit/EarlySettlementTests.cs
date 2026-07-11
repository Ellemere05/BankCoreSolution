using Moq;
using Xunit;
using FluentAssertions;
using BankCore.Core.Interfaces;
using BankCore.Core.Models;
using BankCore.Core.Services;

namespace BankCore.Tests.xUnit
{
    public class EarlySettlementTests
    {
        private readonly Mock<ILoanRepository> _loanRepoMock;
        private readonly Mock<IAccountRepository> _accountRepoMock;
        private readonly Mock<IAuditService> _auditMock;
        private readonly LoanService _loanService;

        public EarlySettlementTests()
        {
            _loanRepoMock = new Mock<ILoanRepository>();
            _accountRepoMock = new Mock<IAccountRepository>();
            _auditMock = new Mock<IAuditService>();
            _loanService = new LoanService(_loanRepoMock.Object, _accountRepoMock.Object, _auditMock.Object);
        }

        // TC-LOAN-006: Process an early principal settlement
        [Fact]
        public void TC_LOAN_006_Calculate_Early_Settlement_Correct_Fee()
        {
            // Arrange
            var loanRef = "LN-SETTLE-001";
            var loan = new Loan
            {
                LoanReference = loanRef,
                PrincipalAmount = 100000m,       // Initial Principal
                OutstandingBalance = 50000m,     // Current Balance
                Status = LoanStatus.Active
            };
            _loanRepoMock.Setup(repo => repo.GetByReference(loanRef)).Returns(loan);

            // Act
            var result = _loanService.CalculateSettlementAmount(loanRef);

            // Assert
            // Current code (BUG-012) calculates 1.5% of 100,000 (1500)
            // Correct logic should calculate 1.5% of 50,000 (750)
            // Total expected: 50,000 + 750 = 50,750
            result.Data.Should().Be(50750m);
        }
    }
}