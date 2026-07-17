using BankCore.Core.Services;

namespace BankCore.Tests.xUnit
{
    public class InterestCalculatorFixture
    {
        public InterestCalculator Calculator { get; }
        public InterestCalculatorFixture()
        {
            Calculator = new InterestCalculator();
        }
    }
}