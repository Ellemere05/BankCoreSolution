using Xunit;
using FluentAssertions;
using System.Collections.Generic;
using BankCore.Core.Models;
using BankCore.Core.Services;
using System;

namespace BankCore.Tests.xUnit
{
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

        [Theory]
        [InlineData("TC-INTR-018", 0.01, 0.05, 30, 0.00)]
        [InlineData("TC-INTR-019", 0, 0.05, 30, 0.00)]
        [InlineData("TC-INTR-020", 999999.99, 0.05, 30, 4109.59)]
        [InlineData("TC-INTR-021", 1000000.01, 0.05, 30, 0.00)]
        [InlineData("TC-INTR-022", 50000.00, 0.05, 30, 205.48)]
        [InlineData("TC-INTR-023", 50000.02, 0.05, 30, 205.48)]
        [InlineData("TC-INTR-024", 1000, 0.05, 1, 0.00)]
        [InlineData("TC-INTR-025", 1000, 0.05, 365, 50.00)]
        [InlineData("TC-INTR-026", 100.555, 0.05, 30, 0.41)]
        [InlineData("TC-INTR-027", 100.554, 0.05, 30, 0.41)]
        public void CalculateInterest_boundarytest(string testCaseId, decimal balance, decimal rate, int days, decimal expected)
        {
            var result = _calculator.DailyInterest(balance, rate, days);
            result.Should().BeApproximately(expected, 0.01m, "Test Case {0} failed", testCaseId);
        }
    }
}