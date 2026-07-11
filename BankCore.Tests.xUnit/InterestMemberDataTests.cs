using BankCore.Core.Models;
using BankCore.Core.Services;
using FluentAssertions;
using System.Collections.Generic;
using System.Security.Principal;
using Xunit;

namespace BankCore.Tests.xUnit
{
    public class InterestMemberDataTests : IClassFixture<InterestCalculatorFixture>
    {
        private readonly InterestCalculator _calculator;
        public InterestMemberDataTests(InterestCalculatorFixture fixture) => _calculator = fixture.Calculator;

        // 3. [Theory] with [MemberData] for complex object test scenario
        public static IEnumerable<object[]> GetComplexAccountData()
        {
            yield return new object[] { new Account { Balance = 1000, Type = AccountType.Savings }, 0.05m, 30, 0.14m };
            yield return new object[] { new Account { Balance = 5000, Type = AccountType.FixedDeposit }, 0.06m, 30, 0.82m };
        }

        [Theory]
        [MemberData(nameof(GetComplexAccountData))]
        public void CalculateInterest_MemberData(Account account, decimal rate, int days, decimal expected)
        {
            var result = _calculator.DailyInterest(account.Balance, rate, days);
            result.Should().BeApproximately(expected, 0.01m);
        }
    }
}