using LlmGateway.Domain.Exceptions;
using LlmGateway.Domain.ValueObjects;

namespace LlmGateway.Domain.UnitTests.ValueObjects;

public class MoneyTests
{
    [Fact]
    public void Equal_amounts_and_currency_are_equal() =>
        Assert.Equal(new Money(1.5m, "usd"), new Money(1.5m, "USD"));

    [Fact]
    public void Negative_amount_is_rejected() =>
        Assert.Throws<DomainException>(() => new Money(-1m));

    [Fact]
    public void Adding_different_currencies_is_rejected() =>
        Assert.Throws<DomainException>(() => new Money(1m, "USD") + new Money(1m, "EUR"));

    [Fact]
    public void Add_sums_amounts() =>
        Assert.Equal(new Money(3m), new Money(1m) + new Money(2m));
}
