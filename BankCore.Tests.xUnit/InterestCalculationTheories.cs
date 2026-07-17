using System;
using BankCore.Core.Services;
using FluentAssertions;
using Xunit;

namespace BankCore.Tests.xUnit
{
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

        [Theory]
        [InlineData(10000.00, 0.085, 12, 850.00)]
        [InlineData(5000.00, 0.05, 6, 125.00)]
        public void TC_INTR_001_simpleinterest_calculatescorrectly_returntrue(decimal principal, double rate, int months, decimal expected)
        {
            var result = _calc.SimpleInterest(principal, (decimal)rate, months);
            result.Should().BeApproximately(expected, 0.01m);
        }

        [Theory]
        [InlineData(0, 0.05, 12)]
        [InlineData(-100, 0.05, 12)]
        public void TC_INTR_002_simpleinterest_invalidprincipal_returnfailure(decimal principal, double rate, int months)
        {
            Action act = () => _calc.SimpleInterest(principal, (decimal)rate, months);
            act.Should().Throw<ArgumentException>().WithMessage("*Principal must be positive*");
        }

        [Theory]
        [InlineData(1000, -0.05, 12)]
        public void TC_INTR_003_simpleinterest_invalidrate_returnfailure(decimal principal, double rate, int months)
        {
            Action act = () => _calc.SimpleInterest(principal, (decimal)rate, months);
            act.Should().Throw<ArgumentException>().WithMessage("*Rate cannot be negative*");
        }

        [Theory]
        [InlineData(1000, 0.05, 0)]
        [InlineData(1000, 0.05, -5)]
        public void TC_INTR_004_simpleinterest_invalidmonths_returnfailure(decimal principal, double rate, int months)
        {
            Action act = () => _calc.SimpleInterest(principal, (decimal)rate, months);
            act.Should().Throw<ArgumentException>().WithMessage("*Months must be positive*");
        }

        public static IEnumerable<object[]> CompoundInterestData =>
            new List<object[]>
            {
                new object[] { 10000m, 0.05m, 12, 12, 511.62m },
                new object[] { 10000m, 0.05m, 12, 1, 500.00m },
                new object[] { 5000m, 0.08m, 6, 4, 196.10m }
            };

        [Theory]
        [MemberData(nameof(CompoundInterestData))]
        public void TC_INTR_005_compoundinterest_calculatescorrectly_returntrue(decimal principal, decimal rate, int months, int frequency, decimal expected)
        {
            var result = _calc.CompoundInterest(principal, rate, months, frequency);
            result.Should().BeApproximately(expected, 0.01m);
        }

        [Theory]
        [InlineData(1000, 0.05, 12, 0)]
        [InlineData(1000, 0.05, 12, -1)]
        public void TC_INTR_006_compoundinterest_invalidfrequency_returnfailure(decimal principal, double rate, int months, int freq)
        {
            Action act = () => _calc.CompoundInterest(principal, (decimal)rate, months, freq);
            act.Should().Throw<ArgumentException>().WithMessage("*Compounding frequency must be positive*");
        }

        [Theory]
        [InlineData(10000, 0.05, 365, 500.00)]
        [InlineData(10000, 0.05, 73, 100.00)]
        public void TC_INTR_007_dailyinterest_calculatescorrectly_returntrue(decimal principal, double rate, int days, decimal expected)
        {
            var result = _calc.DailyInterest(principal, (decimal)rate, days);
            result.Should().BeApproximately(expected, 0.01m);
        }

        [Theory]
        [InlineData(1000, 0.05, 0)]
        public void TC_INTR_008_dailyinterest_invaliddays_returnfailure(decimal principal, double rate, int days)
        {
            Action act = () => _calc.DailyInterest(principal, (decimal)rate, days);
            act.Should().Throw<ArgumentException>().WithMessage("*Days must be positive*");
        }

        [Theory]
        [InlineData(0.10, 2, 0.102500)]
        [InlineData(0.12, 12, 0.126825)]
        public void TC_INTR_009_effectiveannualrate_calculatescorrectly_returntrue(double nominal, int freq, decimal expected)
        {
            var result = _calc.EffectiveAnnualRate((decimal)nominal, freq);
            result.Should().BeApproximately(expected, 0.000001m);
        }

        [Theory]
        [InlineData(-0.05, 12)]
        public void TC_INTR_010_effectiveannualrate_invalidrate_returnfailure(double nominal, int freq)
        {
            Action act = () => _calc.EffectiveAnnualRate((decimal)nominal, freq);
            act.Should().Throw<ArgumentException>().WithMessage("*Rate cannot be negative*");
        }

        [Theory]
        [InlineData(0.05, 0)]
        public void TC_INTR_011_effectiveannualrate_invalidfrequency_returnfailure(double nominal, int freq)
        {
            Action act = () => _calc.EffectiveAnnualRate((decimal)nominal, freq);
            act.Should().Throw<ArgumentException>().WithMessage("*Compounding frequency must be positive*");
        }

        [Theory]
        [InlineData(10000, 0.05, 12, true, 10511.62)]
        [InlineData(10000, 0.05, 12, false, 10500.00)]
        public void TC_INTR_012_futurevalue_calculatescorrectly_returntrue(decimal principal, double rate, int months, bool isCompound, decimal expected)
        {
            var result = _calc.FutureValue(principal, (decimal)rate, months, isCompound);
            result.Should().BeApproximately(expected, 0.01m);
        }

        [Theory]
        [InlineData(0, 0.05, 12, true)]
        public void TC_INTR_013_futurevalue_invalidprincipal_returnfailure(decimal principal, double rate, int months, bool isCompound)
        {
            Action act = () => _calc.FutureValue(principal, (decimal)rate, months, isCompound);
            act.Should().Throw<ArgumentException>().WithMessage("*Principal must be positive*");
        }
    }
}