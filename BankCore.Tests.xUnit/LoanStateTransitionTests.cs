using System;
using BankCore.Core.Services;
using BankCore.Core.Interfaces;
using BankCore.Core.Models;
using FluentAssertions;
using Moq;
using Xunit;

namespace BankCore.Tests.xUnit
{
    public class LoanStateTransitionTests
    {
        private readonly Mock<ILoanRepository> _mockLoanRepo;
        private readonly Mock<IAccountRepository> _mockAccRepo;
        private readonly Mock<IAuditService> _mockAudit;
        private readonly LoanService _loanService;

        public LoanStateTransitionTests()
        {
            _mockLoanRepo = new Mock<ILoanRepository>();
            _mockAccRepo = new Mock<IAccountRepository>();
            _mockAudit = new Mock<IAuditService>();
            _loanService = new LoanService(_mockLoanRepo.Object, _mockAccRepo.Object, _mockAudit.Object);
        }

        [Fact]
        public void ApproveLoan_NotPending_ReturnsFailure()
        {
            var loan = new Loan { LoanReference = "LN-123", Status = LoanStatus.Rejected };
            _mockLoanRepo.Setup(r => r.GetByReference("LN-123")).Returns(loan);

            var result = _loanService.ApproveLoan("LN-123", "Admin");

            result.IsSuccess.Should().BeFalse();
            result.Message.Should().Be("Only Pending loans can be approved.");
        }

        [Fact]
        public void ApproveLoan_ValidLoan_BuildsScheduleAndFundsAccount()
        {
            // Arrange
            var loan = new Loan
            {
                LoanReference = "LN-123",
                Status = LoanStatus.Pending,
                AccountId = 1,
                PrincipalAmount = 1200m,
                InterestRate = 0.10m,
                TermMonths = 12,
                MonthlyInstalment = 105.50m
            };
            var acc = new Account { Id = 1, Balance = 500m };

            _mockLoanRepo.Setup(r => r.GetByReference("LN-123")).Returns(loan);
            _mockAccRepo.Setup(r => r.GetById(1)).Returns(acc);

            // Act
            var result = _loanService.ApproveLoan("LN-123", "Admin");

            // Assert
            result.IsSuccess.Should().BeTrue();
            loan.Status.Should().Be(LoanStatus.Active);
            acc.Balance.Should().Be(1700m); // 500 + 1200

            // This proves the missing 'BuildRepaymentSchedule' logic executed
            loan.RepaymentSchedule.Should().NotBeNull();
            loan.RepaymentSchedule.Count.Should().Be(12); // Should generate 12 months
            loan.RepaymentSchedule[11].ClosingBalance.Should().Be(0m); // Last month should be 0
        }

        [Fact]
        public void GenerateRepaymentSchedule_NotApproved_ReturnsFailure()
        {
            var loan = new Loan { LoanReference = "LN-123", Status = LoanStatus.Pending };
            _mockLoanRepo.Setup(r => r.GetByReference("LN-123")).Returns(loan);

            var result = _loanService.GenerateRepaymentSchedule("LN-123");

            result.IsSuccess.Should().BeFalse();
            result.Message.Should().Be("Repayment schedule only available for approved loans.");
        }
    }
}