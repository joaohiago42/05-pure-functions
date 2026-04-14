// ============================================================
// EXEMPLO BOM: Funções puras — mesmo input, mesmo output, sem efeitos
// ============================================================
// O mesmo PriceCalculator reescrito.
// Cada método é uma calculadora: entra dado, sai resultado.

namespace PureFunctions.Pure;

public static class PriceCalculator
{
    // Pura: recebe a data como parâmetro ao invés de usar DateTime.UtcNow.
    // Testável: basta passar uma sexta-feira para testar o desconto de 20%.
    public static decimal CalculateDiscount(decimal price, DateTime referenceDate)
    {
        if (referenceDate.DayOfWeek == DayOfWeek.Friday)
            return price * 0.20m;

        if (referenceDate.Month == 12)
            return price * 0.15m;

        return price * 0.05m;
    }

    // Pura: retorna o preço novo SEM modificar o original.
    // O chamador decide o que fazer com o resultado.
    public static decimal ApplyDiscount(decimal originalPrice, decimal discountRate)
    {
        return originalPrice * (1 - discountRate);
    }

    // Pura: sem estado estático, sem efeitos colaterais.
    public static decimal CalculateTotal(IReadOnlyList<decimal> prices)
    {
        var total = 0m;

        foreach (var price in prices)
        {
            total += price;
        }

        return total;
    }

    // Pura: recebe os dois valores explicitamente.
    // Não depende de chamada anterior.
    public static decimal GetPriceDifference(decimal newPrice, decimal previousPrice)
    {
        return newPrice - previousPrice;
    }
}

// Como testar (trivial):
//
// [Test]
// public void CalculateDiscount_OnFriday_Returns20Percent()
// {
//     var friday = new DateTime(2026, 4, 17); // Uma sexta-feira
//     var discount = PriceCalculator.CalculateDiscount(100m, friday);
//     Assert.Equal(20m, discount);
// }
//
// [Test]
// public void ApplyDiscount_10Percent_ReturnsCorrectValue()
// {
//     var result = PriceCalculator.ApplyDiscount(100m, 0.10m);
//     Assert.Equal(90m, result);
// }
//
// Sem mocks. Sem setup. Sem dependência entre testes.
// Cada teste é independente e roda em milissegundos.
