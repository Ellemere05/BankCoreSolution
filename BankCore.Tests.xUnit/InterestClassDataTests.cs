using Xunit;
using FluentAssertions;
using System.Collections;
using System.Collections.Generic;
using BankCore.Core.Services;

namespace BankCore.Tests.xUnit
{
    public class InterestClassData : IEnumerable<object[]>
    {
        public IEnumerator<object[]> GetEnumerator()
        {
            yield return new object[] { "TC-INTR-014", 1000m, 0.05m, 30, 0.14m };
            yield return new object[] { "TC-INTR-015", 2000m, 0.05m, 30, 0.28m };
        }
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    public class InterestClassDataTests : IClassFixture<InterestCalculatorFixture>
    {
        private readonly InterestCalculator _calculator;
        public InterestClassDataTests(InterestCalculatorFixture fixture) => _calculator = fixture.Calculator;

        [Theory]
        [ClassData(typeof(InterestClassData))]
        public void TC_INTR_014_015_calculateinterest_boundarytests_boundarytest(string testCaseId, decimal balance, decimal rate, int days, decimal expected)
        {
            var result = _calculator.DailyInterest(balance, rate, days);
            result.Should().BeApproximately(expected, 0.01m, "Test Case {0} failed", testCaseId);
        }
    }
}