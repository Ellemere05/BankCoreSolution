using Xunit;
using FluentAssertions;
using BankCore.Core.Models;
using BankCore.Core.Services;

namespace BankCore.Tests.xUnit
{
    public class InterestCalculationTheories : IClassFixture<InterestCalculatorFixture>
    {
        private readonly InterestCalculator _calculator;

        public InterestCalculationTheories(InterestCalculatorFixture fixture)
        {
            _calculator = fixture.Calculator;
        }

        // [Theory] with [InlineData] - Covering account types and compounding periods
        // AccTypes: 0=Savings, 1=Fixed, 2=Notice, 3=Current
        // Periods: 1=Daily, 2=Monthly, 3=Annual
        [Theory]
        // Savings (Type 0)
        [InlineData("TC-INTR-001", 0, 1000, 0.05, 1, 0.14)]
        [InlineData("TC-INTR-002", 0, 1000, 0.05, 2, 4.17)]
        [InlineData("TC-INTR-003", 0, 1000, 0.05, 3, 50.00)]
        [InlineData("TC-INTR-004", 0, 5000, 0.06, 1, 0.82)]
        [InlineData("TC-INTR-005", 0, 5000, 0.06, 2, 25.31)]
        [InlineData("TC-INTR-006", 0, 5000, 0.06, 3, 300.00)]
        [InlineData("TC-INTR-007", 0, 10000, 0.04, 1, 1.10)]
        [InlineData("TC-INTR-008", 0, 10000, 0.04, 2, 33.55)]
        [InlineData("TC-INTR-009", 0, 10000, 0.04, 3, 400.00)]
        [InlineData("TC-INTR-010", 0, 25000, 0.03, 1, 2.05)]
        // Fixed Deposit (Type 1)
        [InlineData("TC-INTR-011", 1, 1000, 0.05, 1, 0.14)]
        [InlineData("TC-INTR-012", 1, 1000, 0.05, 2, 4.17)]
        [InlineData("TC-INTR-013", 1, 1000, 0.05, 3, 50.00)]
        [InlineData("TC-INTR-014", 1, 5000, 0.06, 1, 0.82)]
        [InlineData("TC-INTR-015", 1, 5000, 0.06, 2, 25.31)]
        [InlineData("TC-INTR-016", 1, 5000, 0.06, 3, 300.00)]
        [InlineData("TC-INTR-017", 1, 10000, 0.04, 1, 1.10)]
        [InlineData("TC-INTR-018", 1, 10000, 0.04, 2, 33.55)]
        [InlineData("TC-INTR-019", 1, 10000, 0.04, 3, 400.00)]
        [InlineData("TC-INTR-020", 1, 25000, 0.03, 1, 2.05)]
        // Notice (Type 2)
        [InlineData("TC-INTR-021", 2, 1000, 0.05, 1, 0.14)]
        [InlineData("TC-INTR-022", 2, 1000, 0.05, 2, 4.17)]
        [InlineData("TC-INTR-023", 2, 1000, 0.05, 3, 50.00)]
        [InlineData("TC-INTR-024", 2, 5000, 0.06, 1, 0.82)]
        [InlineData("TC-INTR-025", 2, 5000, 0.06, 2, 25.31)]
        [InlineData("TC-INTR-026", 2, 5000, 0.06, 3, 300.00)]
        [InlineData("TC-INTR-027", 2, 10000, 0.04, 1, 1.10)]
        [InlineData("TC-INTR-028", 2, 10000, 0.04, 2, 33.55)]
        [InlineData("TC-INTR-029", 2, 10000, 0.04, 3, 400.00)]
        [InlineData("TC-INTR-030", 2, 25000, 0.03, 1, 2.05)]
        public void InterestCalculation_Theories(string id, int accountType, decimal balance, decimal rate, int period, decimal expected)
        {
            decimal result = 0;

            // Map your 'period' to the specific method in InterestCalculator.cs
            switch (period)
            {
                case 1: // Daily
                    result = _calculator.DailyInterest(balance, rate, 1); // Adjust days as needed
                    break;
                case 2: // Monthly (Compound)
                    result = _calculator.CompoundInterest(balance, rate, 1, 12);
                    break;
                case 3: // Annual (Simple)
                    result = _calculator.SimpleInterest(balance, rate, 12);
                    break;
                default:
                    throw new ArgumentException("Invalid period");
            }

            result.Should().BeApproximately(expected, 0.01m, "Test Case {0} failed", id);
        }
    }
}