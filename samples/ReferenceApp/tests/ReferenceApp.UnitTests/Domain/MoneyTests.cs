using ReferenceApp.Domain.Common;
using ReferenceApp.Domain.Orders;

namespace ReferenceApp.UnitTests.Domain;

public sealed class MoneyTests
{
    // <snippet:test-theory>
    [Theory]
    [InlineData(-0.01, "EUR")]
    [InlineData(10, "")]
    [InlineData(10, "EURO")]
    public void Constructor_InvalidInput_ThrowsDomainException(decimal amount, string currency)
    {
        Should.Throw<DomainException>(() => new Money(amount, currency));
    }
    // </snippet:test-theory>

    [Fact]
    public void Add_DifferentCurrency_ThrowsDomainException()
    {
        var eur = new Money(1m, "EUR");
        var usd = new Money(1m, "USD");

        Should.Throw<DomainException>(() => eur.Add(usd));
    }

    [Fact]
    public void Constructor_LowercaseCurrency_NormalizesToUppercase()
    {
        new Money(1m, "eur").Currency.ShouldBe("EUR");
    }

    [Fact]
    public void Equality_SameAmountAndCurrency_IsEqual()
    {
        new Money(10m, "EUR").ShouldBe(new Money(10.00m, "EUR"));
    }
}
