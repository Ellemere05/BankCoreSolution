using Moq;
using Xunit;
using FluentAssertions;
using BankCore.Core.Interfaces;
using BankCore.Core.Models;
using BankCore.Core.Services;
using System;

namespace BankCore.Tests.xUnit
{
    public class LoanApplicationTests
    {
        private readonly Mock<ILoanRepository> _loanRepoMock;
        private readonly Mock<IAccountRepository> _accountRepoMock;
        private readonly Mock<IAuditService> _auditMock;
        private readonly Mock<INotificationService> _notifMock; // Added Mock
        private readonly LoanService _loanService;

        public LoanApplicationTests()
        {
            _loanRepoMock = new Mock<ILoanRepository>();
            _accountRepoMock = new Mock<IAccountRepository>();
            _auditMock = new Mock<IAuditService>();
            _notifMock = new Mock<INotificationService>();

            // Note: Ensure your LoanService constructor accepts INotificationService
            _loanService = new LoanService(_loanRepoMock.Object, _accountRepoMock.Object, _auditMock.Object);
        }

        // TC-LOAN-001: Successfully process personal loan application
        [Fact]
        public void TC_LOAN_001_Process_Personal_Loan_Application_Success()
        {
            var accountId = 1;
            _accountRepoMock.Setup(repo => repo.GetById(accountId))
                .Returns(new Account { Id = accountId, Status = AccountStatus.Active });

            var result = _loanService.ApplyForLoan(accountId, LoanType.Personal, 50000m, 24, 0.10m, 10000m, 2000m, 700);

            result.IsSuccess.Should().BeTrue();
            // Verify mock called correct number of times with correct arguments
            _loanRepoMock.Verify(repo => repo.Add(It.Is<Loan>(l => l.PrincipalAmount == 50000m)), Times.Once);
        }

        // Requirement: Demonstrate notification mocking
        [Fact]
        public void ApproveLoan_SendsNotification_OnApproval()
        {
            // Arrange
            var loanRef = "LN-REF-123";
            _loanRepoMock.Setup(repo => repo.GetByReference(loanRef))
                .Returns(new Loan { LoanReference = loanRef, Status = LoanStatus.Pending });

            // Act
            _loanService.ApproveLoan(loanRef, "ADMIN");

            // Assert: Verify mock called correct number of times
            _notifMock.Verify(n => n.Notify(It.IsAny<string>(), It.IsAny<string>()), Times.Once);
        }

        // Requirement: Simulate failure/exception
        [Fact]
        public void ApplyForLoan_RepositoryThrowsException_HandlesGracefully()
        {
            // Arrange: Setup mock to throw exception
            _accountRepoMock.Setup(repo => repo.GetById(It.IsAny<int>()))
                .Throws(new Exception("Database Unavailable"));

            // Act & Assert
            Action act = () => _loanService.ApplyForLoan(1, LoanType.Personal, 1000, 12, 0.1m, 10000, 0, 700);
            act.Should().Throw<Exception>().WithMessage("Database Unavailable");
        }
    }
}