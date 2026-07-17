using System;
using BankCore.Core.Services;
using BankCore.Core.Interfaces;
using BankCore.Core.Models;
using Domain = BankCore.Core.Models;
using FluentAssertions;
using Moq;
using Xunit;
using System.Linq;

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
        public void TC_LOAN_020_applyforloan_accountnotfound_returnfailure()
        {
            _mockAccRepo.Setup(r => r.GetById(99)).Returns((Account)null);
            var result = _loanService.ApplyForLoan(99, LoanType.Personal, 10000m, 12, 0.10m, 5000m, 1000m, 700);
            result.IsSuccess.Should().BeFalse();
            result.Message.Should().Be("Account not found.");
        }

        [Theory]
        [InlineData(-1000)]
        [InlineData(0)]
        public void TC_LOAN_021_applyforloan_invalidamount_returnfailure(decimal amount)
        {
            var acc = new Account { Id = 1, Status = AccountStatus.Active };
            _mockAccRepo.Setup(r => r.GetById(1)).Returns(acc);
            var result = _loanService.ApplyForLoan(1, LoanType.Personal, amount, 12, 0.10m, 5000m, 1000m, 700);
            result.IsSuccess.Should().BeFalse();
            result.Message.Should().Be("Loan amount must be positive.");
        }

        [Theory]
        [InlineData(2)]
        [InlineData(361)]
        public void TC_LOAN_022_applyforloan_invalidterm_returnfailure(int months)
        {
            var acc = new Account { Id = 1, Status = AccountStatus.Active };
            _mockAccRepo.Setup(r => r.GetById(1)).Returns(acc);
            var result = _loanService.ApplyForLoan(1, LoanType.Personal, 10000m, months, 0.10m, 5000m, 1000m, 700);
            result.IsSuccess.Should().BeFalse();
            result.Message.Should().Be("Loan term must be between 3 and 360 months.");
        }

        [Theory]
        [InlineData(0)]
        [InlineData(0.41)]
        public void TC_LOAN_023_applyforloan_invalidrate_returnfailure(decimal rate)
        {
            var acc = new Account { Id = 1, Status = AccountStatus.Active };
            _mockAccRepo.Setup(r => r.GetById(1)).Returns(acc);
            var result = _loanService.ApplyForLoan(1, LoanType.Personal, 10000m, 12, rate, 5000m, 1000m, 700);
            result.IsSuccess.Should().BeFalse();
            result.Message.Should().Be("Interest rate must be between 0.01% and 40%.");
        }

        [Fact]
        public void TC_LOAN_024_rejectloan_validpendingloan_returntrue()
        {
            var loan = new Loan { LoanReference = "LN-123", Status = LoanStatus.Pending };
            _mockLoanRepo.Setup(r => r.GetByReference("LN-123")).Returns(loan);
            var result = _loanService.RejectLoan("LN-123", "Poor credit", "Manager");
            result.IsSuccess.Should().BeTrue();
            loan.Status.Should().Be(LoanStatus.Rejected);
            _mockLoanRepo.Verify(r => r.Update(loan), Times.Once);
        }

        [Fact]
        public void TC_LOAN_025_rejectloan_loannotfound_returnfailure()
        {
            _mockLoanRepo.Setup(r => r.GetByReference("LN-123")).Returns((Loan)null);
            var result = _loanService.RejectLoan("LN-123", "Poor credit", "Manager");
            result.IsSuccess.Should().BeFalse();
            result.Message.Should().Be("Loan not found.");
        }

        [Fact]
        public void TC_LOAN_026_rejectloan_notpending_returnfailure()
        {
            var loan = new Loan { LoanReference = "LN-123", Status = LoanStatus.Active };
            _mockLoanRepo.Setup(r => r.GetByReference("LN-123")).Returns(loan);
            var result = _loanService.RejectLoan("LN-123", "Poor credit", "Manager");
            result.IsSuccess.Should().BeFalse();
            result.Message.Should().Be("Only Pending loans can be rejected.");
        }

        [Fact]
        public void TC_LOAN_027_getloan_validreference_returntrue()
        {
            var loan = new Loan { LoanReference = "LN-123" };
            _mockLoanRepo.Setup(r => r.GetByReference("LN-123")).Returns(loan);
            var result = _loanService.GetLoan("LN-123");
            result.IsSuccess.Should().BeTrue();
            result.Data.Should().Be(loan);
        }

        [Fact]
        public void TC_LOAN_028_getloan_invalidreference_returnfailure()
        {
            _mockLoanRepo.Setup(r => r.GetByReference("LN-123")).Returns((Loan)null);
            var result = _loanService.GetLoan("LN-123");
            result.IsSuccess.Should().BeFalse();
            result.Message.Should().Be("Loan not found.");
        }

        [Fact]
        public void TC_LOAN_029_applyforloan_dti_exceeds40percent_returnfailure()
        {
            decimal monthlyIncome = 45000m;
            decimal existingDebt = 18001m;
            var result = _loanService.ApplyForLoan(1, LoanType.Personal, 10000m, 12, 0.12m, monthlyIncome, existingDebt, 700);
            Assert.False(result.IsSuccess);
            Assert.Contains("DTI", result.Message);
        }

        [Fact]
        public void TC_LOAN_030_processrepayment_overpayment_capsbalanceatzero_returntrue()
        {
            var loan = new Domain.Loan { Id = 1, LoanReference = "LOAN-001", OutstandingBalance = 1000m };
            _mockLoanRepo.Setup(r => r.GetById(1)).Returns(loan);
            var result = _loanService.ProcessRepayment("LOAN-001", 1500m, "Teller1");
            Assert.True(result.IsSuccess);
            Assert.Equal(0m, loan.OutstandingBalance);
        }

        [Fact]
        public void TC_LOAN_031_repaymentschedule_usesoutstandingbalance_notprincipal_returntrue()
        {
            var loan = new Domain.Loan { Id = 1, LoanReference = "LOAN-001", PrincipalAmount = 10000m, OutstandingBalance = 5000m, InterestRate = 0.12m, Status = LoanStatus.Active };
            _mockLoanRepo.Setup(r => r.GetByReference("LOAN-001")).Returns(loan);
            var result = _loanService.GenerateRepaymentSchedule("LOAN-001");
            var firstInstallment = result.Data.First();
            Assert.True(firstInstallment.InterestPortion <= 50.01m);
        }
    }
}