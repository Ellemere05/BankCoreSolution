using System;
using BankCore.Core.Services;
using BankCore.Core.Interfaces;
using BankCore.Core.Models;
using FluentAssertions;
using Moq;
using Xunit;

namespace BankCore.Tests.xUnit
{
    public class EarlySettlementTests
    {
        private readonly Mock<ILoanRepository> _mockLoanRepo;
        private readonly Mock<IAccountRepository> _mockAccRepo;
        private readonly Mock<IAuditService> _mockAudit;
        private readonly LoanService _loanService;

        public EarlySettlementTests()
        {
            _mockLoanRepo = new Mock<ILoanRepository>();
            _mockAccRepo = new Mock<IAccountRepository>();
            _mockAudit = new Mock<IAuditService>();
            _loanService = new LoanService(_mockLoanRepo.Object, _mockAccRepo.Object, _mockAudit.Object);
        }

        [Fact]
        public void CalculateSettlementAmount_NotActiveOrArrears_ReturnsFailure()
        {
            var loan = new Loan { LoanReference = "LN-123", Status = LoanStatus.Settled };
            _mockLoanRepo.Setup(r => r.GetByReference("LN-123")).Returns(loan);

            var result = _loanService.CalculateSettlementAmount("LN-123");

            result.IsSuccess.Should().BeFalse();
            result.Message.Should().Be("Settlement only available for Active or Arrears loans.");
        }

        [Fact]
        public void SettleLoan_ValidLoan_UpdatesStatusToSettled()
        {
            var loan = new Loan
            {
                LoanReference = "LN-123",
                Status = LoanStatus.Active,
                PrincipalAmount = 10000m,
                OutstandingBalance = 5000m
            };

            // Expected fee (BUG-012): 10000 * 0.015 = 150m. Total = 5150m
            _mockLoanRepo.Setup(r => r.GetByReference("LN-123")).Returns(loan);

            var result = _loanService.SettleLoan("LN-123", "User1");

            result.IsSuccess.Should().BeTrue();
            result.Message.Should().Contain("Total paid: R5150");
            loan.Status.Should().Be(LoanStatus.Settled);
            loan.OutstandingBalance.Should().Be(0);
        }

        [Fact]
        public void ProcessRepayment_InvalidState_ReturnsFailure()
        {
            var loan = new Loan { LoanReference = "LN-123", Status = LoanStatus.Settled };
            _mockLoanRepo.Setup(r => r.GetByReference("LN-123")).Returns(loan);

            var result = _loanService.ProcessRepayment("LN-123", 500m, "Teller");

            result.IsSuccess.Should().BeFalse();
            result.Message.Should().Be("Repayments can only be processed on Active or Arrears loans.");
        }

        [Theory]
        [InlineData(-100)]
        [InlineData(0)]
        public void ProcessRepayment_InvalidAmount_ReturnsFailure(decimal amount)
        {
            var loan = new Loan { LoanReference = "LN-123", Status = LoanStatus.Active };
            _mockLoanRepo.Setup(r => r.GetByReference("LN-123")).Returns(loan);

            var result = _loanService.ProcessRepayment("LN-123", amount, "Teller");

            result.IsSuccess.Should().BeFalse();
            result.Message.Should().Be("Repayment amount must be positive.");
        }

        [Fact]
        public void ProcessRepayment_ClearsArrearsIfAmountSufficient()
        {
            var loan = new Loan
            {
                LoanReference = "LN-123",
                Status = LoanStatus.Arrears,
                OutstandingBalance = 1000m,
                ArrearsAmount = 500m,
                MissedPayments = 2
            };
            _mockLoanRepo.Setup(r => r.GetByReference("LN-123")).Returns(loan);

            // Paying 600m should clear the 500m arrears and set state back to Active
            var result = _loanService.ProcessRepayment("LN-123", 600m, "Teller");

            result.IsSuccess.Should().BeTrue();
            loan.Status.Should().Be(LoanStatus.Active);
            loan.ArrearsAmount.Should().Be(0);
            loan.MissedPayments.Should().Be(0);
        }
    }
}