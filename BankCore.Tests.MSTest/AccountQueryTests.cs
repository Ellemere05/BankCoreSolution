using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Collections.Generic;
using Moq;
using BankCore.Core.Services;
using BankCore.Core.Interfaces;
using BankCore.Core.Models;

namespace BankCore.Tests.MSTest
{
    [TestClass]
    public class AccountQueryTests
    {
        private Mock<IAccountRepository> _mockAccountRepo;
        private Mock<IValidationService> _mockValidator;
        private Mock<IAuditService> _mockAudit;
        private AccountService _accountService;

        [TestInitialize]
        public void TestInitialize()
        {
            _mockAccountRepo = new Mock<IAccountRepository>();
            _mockValidator = new Mock<IValidationService>();
            _mockAudit = new Mock<IAuditService>();
            _accountService = new AccountService(_mockAccountRepo.Object, _mockValidator.Object, _mockAudit.Object);
        }

        [TestCleanup]
        public void TestCleanup()
        {
            _accountService = null;
        }

        [TestMethod]
        public void TC_ACCT_008_getaccount_validid_returntrue()
        {
            int targetAccountId = 1;
            var existingAccount = new Account { Id = targetAccountId, OwnerName = "Amy-Lee Baker", Status = AccountStatus.Active };
            _mockAccountRepo.Setup(r => r.GetById(targetAccountId)).Returns(existingAccount);
            var result = _accountService.GetAccount(targetAccountId);
            Assert.IsTrue(result.IsSuccess);
            Assert.IsNotNull(result.Data);
            Assert.AreEqual(targetAccountId, result.Data.Id);
            _mockAccountRepo.Verify(r => r.GetById(targetAccountId), Times.Once);
        }

        [TestMethod]
        public void TC_ACCT_009_getaccountbynumber_validaccountnumber_returntrue()
        {
            string targetAccountNumber = "BC1000000002";
            var existingAccount = new Account { Id = 2, AccountNumber = targetAccountNumber, OwnerName = "Daniel Bornman", Status = AccountStatus.Active };
            _mockAccountRepo.Setup(r => r.GetByAccountNumber(targetAccountNumber)).Returns(existingAccount);
            var result = _accountService.GetAccountByNumber(targetAccountNumber);
            Assert.IsTrue(result.IsSuccess);
            Assert.IsNotNull(result.Data);
            Assert.AreEqual(targetAccountNumber, result.Data.AccountNumber);
            _mockAccountRepo.Verify(r => r.GetByAccountNumber(targetAccountNumber), Times.Once);
        }

        [TestMethod]
        public void TC_ACCT_010_getaccountsbyowner_valididnumber_returntrue()
        {
            string targetIdNumber = "0504140422081";
            var mockAccountList = new List<Account>
            {
                new Account { Id = 1, OwnerIdNumber = targetIdNumber, AccountNumber = "BC1000000001", Type = AccountType.Savings },
                new Account { Id = 3, OwnerIdNumber = targetIdNumber, AccountNumber = "BC1000000003", Type = AccountType.Current }
            };
            _mockAccountRepo.Setup(r => r.GetByOwnerIdNumber(targetIdNumber)).Returns(mockAccountList);
            var result = _accountService.GetAccountsByOwner(targetIdNumber);
            Assert.IsTrue(result.IsSuccess);
            Assert.IsNotNull(result.Data);
            Assert.AreEqual(2, result.Data.Count);
            Assert.IsTrue(result.Data.TrueForAll(a => a.OwnerIdNumber == targetIdNumber));
            _mockAccountRepo.Verify(r => r.GetByOwnerIdNumber(targetIdNumber), Times.Once);
        }

        [TestMethod]
        [TestCategory("Functional")]
        public void getaccountbynumber_validnumber_returntrue()
        {
            string validAccNum = "BC1000000001";
            var mockAccount = new Account { AccountNumber = validAccNum, OwnerName = "John Doe" };
            _mockValidator.Setup(v => v.IsValidAccountNumber(validAccNum)).Returns(true);
            _mockAccountRepo.Setup(r => r.GetByAccountNumber(validAccNum)).Returns(mockAccount);
            var result = _accountService.GetAccountByNumber(validAccNum);
            Assert.IsTrue(result.IsSuccess);
            Assert.IsNotNull(result.Data);
            Assert.AreEqual(validAccNum, result.Data.AccountNumber);
        }

        [TestMethod]
        [TestCategory("Functional")]
        public void getaccountbynumber_accountnotfound_returnfailure()
        {
            string validAccNum = "BC9999999999";
            _mockValidator.Setup(v => v.IsValidAccountNumber(validAccNum)).Returns(true);
            _mockAccountRepo.Setup(r => r.GetByAccountNumber(validAccNum)).Returns((Account?)null);
            var result = _accountService.GetAccountByNumber(validAccNum);
            Assert.IsFalse(result.IsSuccess);
            Assert.AreEqual("Account not found.", result.Message);
        }

        [TestMethod]
        [TestCategory("Functional")]
        public void getaccountsbyowner_validid_returntrue()
        {
            string validId = "9001015009087";
            var mockList = new List<Account> { new Account { OwnerIdNumber = validId } };
            _mockValidator.Setup(v => v.IsValidSouthAfricanIdNumber(validId)).Returns(true);
            _mockAccountRepo.Setup(r => r.GetByOwnerIdNumber(validId)).Returns(mockList);
            var result = _accountService.GetAccountsByOwner(validId);
            Assert.IsTrue(result.IsSuccess);
            Assert.AreEqual(1, result.Data.Count);
        }

        [TestMethod]
        [TestCategory("Functional")]
        public void getaccount_nonexistentid_returnfailure()
        {
            int accId = 99;
            _mockAccountRepo.Setup(r => r.GetById(accId)).Returns((Account?)null);
            var result = _accountService.GetAccount(accId);
            Assert.IsFalse(result.IsSuccess);
            Assert.AreEqual("Account not found.", result.Message);
        }
    }
}