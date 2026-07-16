using System;
using System.Collections.Generic;
using BankCore.Core.Services;
using FluentAssertions;
using Xunit;

namespace BankCore.Tests.xUnit
{
    // Required: IClassFixture to share the calculator instance
    public class CalculatorFixture : IDisposable
    {
        public InterestCalculator Calc { get; private set; }

        public CalculatorFixture()
        {
            Calc = new InterestCalculator();
        }

        public void Dispose() { }
    }

    public class InterestCalculationTheories : IClassFixture<CalculatorFixture>
    {
        private readonly InterestCalculator _calc;

        public InterestCalculationTheories(CalculatorFixture fixture)
        {
            _calc = fixture.Calc;
        }

        // --- Simple Interest Tests ---

        [Theory]
        [InlineData(10000.00, 0.085, 12, 850.00)] // Note: If this fails, it's exposing BUG-003!
        [InlineData(5000.00, 0.05, 6, 125.00)]
        public void SimpleInterest_CalculatesCorrectly(decimal principal, double rate, int months, decimal expected)
        {
            var result = _calc.SimpleInterest(principal, (decimal)rate, months);
            // Since we know BUG-003 divides by 10 instead of 12, this will likely fail
            // We use FluentAssertions BeApproximately as required
            result.Should().BeApproximately(expected, 0.01m);
        }

        [Theory]
        [InlineData(0, 0.05, 12)]
        [InlineData(-100, 0.05, 12)]
        public void SimpleInterest_InvalidPrincipal_ThrowsArgumentException(decimal principal, double rate, int months)
        {
            Action act = () => _calc.SimpleInterest(principal, (decimal)rate, months);
            act.Should().Throw<ArgumentException>().WithMessage("*Principal must be positive*");
        }

        [Theory]
        [InlineData(1000, -0.05, 12)]
        public void SimpleInterest_InvalidRate_ThrowsArgumentException(decimal principal, double rate, int months)
        {
            Action act = () => _calc.SimpleInterest(principal, (decimal)rate, months);
            act.Should().Throw<ArgumentException>().WithMessage("*Rate cannot be negative*");
        }

        [Theory]
        [InlineData(1000, 0.05, 0)]
        [InlineData(1000, 0.05, -5)]
        public void SimpleInterest_InvalidMonths_ThrowsArgumentException(decimal principal, double rate, int months)
        {
            Action act = () => _calc.SimpleInterest(principal, (decimal)rate, months);
            act.Should().Throw<ArgumentException>().WithMessage("*Months must be positive*");
        }

        // --- Compound Interest Tests ---

        // Required: MemberData usage
        public static IEnumerable<object[]> CompoundInterestData =>
            new List<object[]>
            {
                new object[] { 10000m, 0.05m, 12, 12, 511.62m },
                new object[] { 10000m, 0.05m, 12, 1, 500.00m },
                new object[] { 5000m, 0.08m, 6, 4, 196.10m }
            };

        [Theory]
        [MemberData(nameof(CompoundInterestData))]
        public void CompoundInterest_CalculatesCorrectly(decimal principal, decimal rate, int months, int frequency, decimal expected)
        {
            var result = _calc.CompoundInterest(principal, rate, months, frequency);
            result.Should().BeApproximately(expected, 0.01m);
        }

        [Theory]
        [InlineData(1000, 0.05, 12, 0)]
        [InlineData(1000, 0.05, 12, -1)]
        public void CompoundInterest_InvalidFrequency_ThrowsArgumentException(decimal principal, double rate, int months, int freq)
        {
            Action act = () => _calc.CompoundInterest(principal, (decimal)rate, months, freq);
            act.Should().Throw<ArgumentException>().WithMessage("*Compounding frequency must be positive*");
        }

        // --- Daily Interest Tests ---

        [Theory]
        [InlineData(10000, 0.05, 365, 500.00)]
        [InlineData(10000, 0.05, 73, 100.00)]
        public void DailyInterest_CalculatesCorrectly(decimal principal, double rate, int days, decimal expected)
        {
            var result = _calc.DailyInterest(principal, (decimal)rate, days);
            result.Should().BeApproximately(expected, 0.01m);
        }

        [Theory]
        [InlineData(1000, 0.05, 0)]
        public void DailyInterest_InvalidDays_ThrowsArgumentException(decimal principal, double rate, int days)
        {
            Action act = () => _calc.DailyInterest(principal, (decimal)rate, days);
            act.Should().Throw<ArgumentException>().WithMessage("*Days must be positive*");
        }

        // --- Effective Annual Rate Tests (Currently 0% Covered) ---

        [Theory]
        [InlineData(0.10, 2, 0.102500)] // 10% semi-annual = 10.25%
        [InlineData(0.12, 12, 0.126825)] // 12% monthly = 12.6825%
        public void EffectiveAnnualRate_CalculatesCorrectly(double nominal, int freq, decimal expected)
        {
            var result = _calc.EffectiveAnnualRate((decimal)nominal, freq);
            result.Should().BeApproximately(expected, 0.000001m);
        }

        [Theory]
        [InlineData(-0.05, 12)]
        public void EffectiveAnnualRate_InvalidRate_ThrowsArgumentException(double nominal, int freq)
        {
            Action act = () => _calc.EffectiveAnnualRate((decimal)nominal, freq);
            act.Should().Throw<ArgumentException>().WithMessage("*Rate cannot be negative*");
        }

        [Theory]
        [InlineData(0.05, 0)]
        public void EffectiveAnnualRate_InvalidFrequency_ThrowsArgumentException(double nominal, int freq)
        {
            Action act = () => _calc.EffectiveAnnualRate((decimal)nominal, freq);
            act.Should().Throw<ArgumentException>().WithMessage("*Compounding frequency must be positive*");
        }

        // --- Future Value Tests (Currently 0% Covered) ---

        [Theory]
        [InlineData(10000, 0.05, 12, true, 10511.62)] // Compound
        [InlineData(10000, 0.05, 12, false, 10500.00)] // Simple (Will fail due to BUG-004)
        public void FutureValue_CalculatesCorrectly(decimal principal, double rate, int months, bool isCompound, decimal expected)
        {
            var result = _calc.FutureValue(principal, (decimal)rate, months, isCompound);
            result.Should().BeApproximately(expected, 0.01m);
        }

        [Theory]
        [InlineData(0, 0.05, 12, true)]
        public void FutureValue_InvalidPrincipal_ThrowsArgumentException(decimal principal, double rate, int months, bool isCompound)
        {
            Action act = () => _calc.FutureValue(principal, (decimal)rate, months, isCompound);
            act.Should().Throw<ArgumentException>().WithMessage("*Principal must be positive*");
        }
    }
}