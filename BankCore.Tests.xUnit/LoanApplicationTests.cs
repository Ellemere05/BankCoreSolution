using System;
using BankCore.Core.Services;
using BankCore.Core.Interfaces;
using BankCore.Core.Models;
using Domain = BankCore.Core.Models;
using FluentAssertions;
using Moq;
using Xunit;

namespace BankCore.Tests.xUnit
{
    public class LoanApplicationTests
    {
        private readonly Mock<ILoanRepository> _mockLoanRepo;
        private readonly Mock<IAccountRepository> _mockAccRepo;
        private readonly Mock<IAuditService> _mockAudit;
        private readonly LoanService _loanService;

        public LoanApplicationTests()
        {
            _mockLoanRepo = new Mock<ILoanRepository>();
            _mockAccRepo = new Mock<IAccountRepository>();
            _mockAudit = new Mock<IAuditService>();
            _loanService = new LoanService(_mockLoanRepo.Object, _mockAccRepo.Object, _mockAudit.Object);
        }

        [Fact]
        public void ApplyForLoan_AccountNotFound_ReturnsFailure()
        {
            _mockAccRepo.Setup(r => r.GetById(99)).Returns((Account)null);
            var result = _loanService.ApplyForLoan(99, LoanType.Personal, 10000m, 12, 0.10m, 5000m, 1000m, 700);

            result.IsSuccess.Should().BeFalse();
            result.Message.Should().Be("Account not found.");
        }

        [Theory]
        [InlineData(-1000)]
        [InlineData(0)]
        public void ApplyForLoan_InvalidAmount_ReturnsFailure(decimal amount)
        {
            var acc = new Account { Id = 1, Status = AccountStatus.Active };
            _mockAccRepo.Setup(r => r.GetById(1)).Returns(acc);

            var result = _loanService.ApplyForLoan(1, LoanType.Personal, amount, 12, 0.10m, 5000m, 1000m, 700);

            result.IsSuccess.Should().BeFalse();
            result.Message.Should().Be("Loan amount must be positive.");
        }

        [Theory]
        [InlineData(2)] // Too short
        [InlineData(361)] // Too long
        public void ApplyForLoan_InvalidTerm_ReturnsFailure(int months)
        {
            var acc = new Account { Id = 1, Status = AccountStatus.Active };
            _mockAccRepo.Setup(r => r.GetById(1)).Returns(acc);

            var result = _loanService.ApplyForLoan(1, LoanType.Personal, 10000m, months, 0.10m, 5000m, 1000m, 700);

            result.IsSuccess.Should().BeFalse();
            result.Message.Should().Be("Loan term must be between 3 and 360 months.");
        }

        [Theory]
        [InlineData(0)]
        [InlineData(0.41)] // Over 40%
        public void ApplyForLoan_InvalidRate_ReturnsFailure(decimal rate)
        {
            var acc = new Account { Id = 1, Status = AccountStatus.Active };
            _mockAccRepo.Setup(r => r.GetById(1)).Returns(acc);

            var result = _loanService.ApplyForLoan(1, LoanType.Personal, 10000m, 12, rate, 5000m, 1000m, 700);

            result.IsSuccess.Should().BeFalse();
            result.Message.Should().Be("Interest rate must be between 0.01% and 40%.");
        }

        // --- Covering RejectLoan ---

        [Fact]
        public void RejectLoan_ValidPendingLoan_ReturnsSuccess()
        {
            var loan = new Loan { LoanReference = "LN-123", Status = LoanStatus.Pending };
            _mockLoanRepo.Setup(r => r.GetByReference("LN-123")).Returns(loan);

            var result = _loanService.RejectLoan("LN-123", "Poor credit", "Manager");

            result.IsSuccess.Should().BeTrue();
            loan.Status.Should().Be(LoanStatus.Rejected);
            _mockLoanRepo.Verify(r => r.Update(loan), Times.Once);
        }

        [Fact]
        public void RejectLoan_LoanNotFound_ReturnsFailure()
        {
            _mockLoanRepo.Setup(r => r.GetByReference("LN-123")).Returns((Loan)null);
            var result = _loanService.RejectLoan("LN-123", "Poor credit", "Manager");

            result.IsSuccess.Should().BeFalse();
            result.Message.Should().Be("Loan not found.");
        }

        [Fact]
        public void RejectLoan_NotPending_ReturnsFailure()
        {
            var loan = new Loan { LoanReference = "LN-123", Status = LoanStatus.Active };
            _mockLoanRepo.Setup(r => r.GetByReference("LN-123")).Returns(loan);

            var result = _loanService.RejectLoan("LN-123", "Poor credit", "Manager");

            result.IsSuccess.Should().BeFalse();
            result.Message.Should().Be("Only Pending loans can be rejected.");
        }

        // --- Covering GetLoan ---

        [Fact]
        public void GetLoan_ValidReference_ReturnsLoan()
        {
            var loan = new Loan { LoanReference = "LN-123" };
            _mockLoanRepo.Setup(r => r.GetByReference("LN-123")).Returns(loan);

            var result = _loanService.GetLoan("LN-123");

            result.IsSuccess.Should().BeTrue();
            result.Data.Should().Be(loan);
        }

        [Fact]
        public void GetLoan_InvalidReference_ReturnsFailure()
        {
            _mockLoanRepo.Setup(r => r.GetByReference("LN-123")).Returns((Loan)null);
            var result = _loanService.GetLoan("LN-123");

            result.IsSuccess.Should().BeFalse();
            result.Message.Should().Be("Loan not found.");
        }

        [Fact] // xUnit uses [Fact] instead of [Test]
        public void TC_LOAN_029_ApplyForLoan_DTI_Exceeds40Percent_ReturnsFailure()
        {
            // Arrange
            decimal monthlyIncome = 45000m;
            decimal existingDebt = 18001m; // Just over 40% (40% of 45k is 18k)

            // Act
            var result = _loanService.ApplyForLoan(
                1, LoanType.Personal, 10000m, 12, 0.12m,
                monthlyIncome, existingDebt, 700);

            // Assert
            // xUnit uses Assert.False for failure verification
            Assert.False(result.IsSuccess, "Loan should be rejected as DTI exceeds 40%.");

            // xUnit uses Assert.Contains to check error messages
            Assert.Contains("DTI", result.Message);
        }

        [Fact]
        public void TC_LOAN_030_ProcessRepayment_Overpayment_CapsBalanceAtZero()
        {
            // Arrange: Loan balance is 1000, user pays 1500
            var loan = new Domain.Loan
            {
                Id = 1,
                LoanReference = "LOAN-001",
                OutstandingBalance = 1000m
            };
            _mockLoanRepo.Setup(r => r.GetById(1)).Returns(loan);

            // Act
            var result = _loanService.ProcessRepayment("LOAN-001", 1500m, "Teller1");

            // Assert
            Assert.True(result.IsSuccess);
            Assert.Equal(0m, loan.OutstandingBalance); // Balance must be 0, not -500
        }

        [Fact]
        public void TC_LOAN_031_RepaymentSchedule_UsesOutstandingBalance_NotPrincipal()
        {
            // Arrange: Principal is 10k, but current balance is 5k
            var loan = new Domain.Loan
            {
                Id = 1,
                LoanReference = "LOAN-001",
                PrincipalAmount = 10000m,
                OutstandingBalance = 5000m,
                InterestRate = 0.12m, // 12% annual
                Status = LoanStatus.Active
            };
            _mockLoanRepo.Setup(r => r.GetByReference("LOAN-001")).Returns(loan);

            // Act
            var result = _loanService.GenerateRepaymentSchedule("LOAN-001");

            // Assert
            // Interest for one month on 5k at 12% should be ~50, not ~100
            var firstInstallment = result.Data.First();
            Assert.True(firstInstallment.InterestPortion <= 50.01m,
                $"Interest portion {firstInstallment.InterestPortion} is too high; calculation is likely using Principal.");
        }
    }
}