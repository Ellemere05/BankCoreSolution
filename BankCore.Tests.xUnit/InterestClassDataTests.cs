using Xunit;
using FluentAssertions;
using System.Collections;
using System.Collections.Generic;
using BankCore.Core.Services;

namespace BankCore.Tests.xUnit
{
    // 4. [Theory] with [ClassData] for test class-level data source
    public class InterestClassData : IEnumerable<object[]>
    {
        public IEnumerator<object[]> GetEnumerator()
        {
            yield return new object[] { 1000m, 0.05m, 30, 0.14m };
            yield return new object[] { 2000m, 0.05m, 30, 0.28m };
        }
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    public class InterestClassDataTests : IClassFixture<InterestCalculatorFixture>
    {
        private readonly InterestCalculator _calculator;
        public InterestClassDataTests(InterestCalculatorFixture fixture) => _calculator = fixture.Calculator;

        [Theory]
        [ClassData(typeof(InterestClassData))]
        // Inside InterestBoundaryTests class:
        public void CalculateInterest_BoundaryTests(string testCaseId, decimal balance, decimal rate, int days, decimal expected)
        {
            // Fix: Call DailyInterest instead of Calculate
            var result = _calculator.DailyInterest(balance, rate, days);

            result.Should().BeApproximately(expected, 0.01m, "Test Case {0} failed", testCaseId);
        }
    }
}