using BankCore.Core.Services;

namespace BankCore.Tests.xUnit
{
    /// <summary>
    /// IClassFixture to share a single calculator instance across all 
    /// interest-related test classes in this collection.
    /// </summary>
    public class InterestCalculatorFixture
    {
        public InterestCalculator Calculator { get; }

        public InterestCalculatorFixture()
        {
            // Initialize the calculator instance
            Calculator = new InterestCalculator();
        }
    }
}