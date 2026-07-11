using Xunit;
using FluentAssertions;
using System.Collections.Generic;
using BankCore.Core.Models;
using BankCore.Core.Services;
using System;

namespace BankCore.Tests.xUnit
{
    // 7. Custom IEqualityComparer for financial precision (2 decimal places)
    public class FinancialPrecisionComparer : IEqualityComparer<decimal>
    {
        public bool Equals(decimal x, decimal y) => Math.Round(x, 2) == Math.Round(y, 2);
        public int GetHashCode(decimal obj) => Math.Round(obj, 2).GetHashCode();
    }

    public class InterestBoundaryTests : IClassFixture<InterestCalculatorFixture>
    {
        private readonly InterestCalculator _calculator;

        public InterestBoundaryTests(InterestCalculatorFixture fixture)
        {
            _calculator = fixture.Calculator;
        }

        // Updated Theory covering TC-INTR-018 to TC-INTR-027
        // 2. [Theory] with [InlineData] covering boundaries with Test Case IDs
        [Theory]
        [InlineData("TC-INTR-018", 0.01, 0.05, 30, 0.00)]
        [InlineData("TC-INTR-019", -10.00, 0.05, 30, 0.00)]
        [InlineData("TC-INTR-020", 999999.99, 0.05, 30, 4109.59)]
        [InlineData("TC-INTR-021", 1000000.01, 0.05, 30, 0.00)]
        [InlineData("TC-INTR-022", 50000.00, 0.05, 30, 205.48)]
        [InlineData("TC-INTR-023", 50000.02, 0.05, 30, 205.48)]
        [InlineData("TC-INTR-024", 1000, 0.05, 1, 0.00)]
        [InlineData("TC-INTR-025", 1000, 0.05, 365, 50.00)]
        [InlineData("TC-INTR-026", 100.555, 0.05, 30, 0.41)]
        [InlineData("TC-INTR-027", 100.554, 0.05, 30, 0.41)]
        public void CalculateInterest_BoundaryTests(string testCaseId, decimal balance, decimal rate, int days, decimal expected)
        {
            // 8. FluentAssertions integration with clear Test Case ID reporting
            var result = _calculator.DailyInterest(balance, rate, days);

            result.Should().BeApproximately(expected, 0.01m, "Test Case {0} failed", testCaseId);
        }
    }
}