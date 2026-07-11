using Xunit;

namespace BankCore.Tests.xUnit
{
    [CollectionDefinition("BankTestCollection")]
    public class BankTestCollection : ICollectionFixture<InterestCalculatorFixture>
    {
        // This class must remain empty.
    }
}