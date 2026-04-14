// ============================================================
// EXEMPLO RUIM: Funções impuras disfarçadas de cálculos
// ============================================================
// Problemas:
// 1. Depende de DateTime.UtcNow (resultado muda a cada segundo)
// 2. Modifica o objeto recebido como parâmetro (efeito colateral)
// 3. Depende de estado estático compartilhado
// 4. Mistura cálculo com I/O (logging)

namespace PureFunctions.Impure;

public class PriceCalculator
{
    private static decimal _lastCalculatedPrice; // Estado estático compartilhado
    private readonly ILogger<PriceCalculator> _logger;

    public PriceCalculator(ILogger<PriceCalculator> logger)
    {
        _logger = logger;
    }

    // Impura: depende de DateTime.UtcNow
    // Chamada às 23:59 retorna um valor, às 00:01 retorna outro.
    // Impossível testar sem manipular o relógio do sistema.
    public decimal CalculateDiscount(Product product)
    {
        var now = DateTime.UtcNow;

        if (now.DayOfWeek == DayOfWeek.Friday)
            return product.Price * 0.20m; // 20% às sextas

        if (now.Month == 12)
            return product.Price * 0.15m; // 15% em dezembro

        return product.Price * 0.05m;
    }

    // Impura: modifica o objeto recebido como parâmetro
    // Quem chama "ApplyDiscount" não espera que o product original seja alterado.
    public decimal ApplyDiscount(Product product, decimal discountRate)
    {
        product.Price *= (1 - discountRate);  // EFEITO COLATERAL: altera o input!
        product.LastModified = DateTime.UtcNow; // Outro efeito colateral

        _logger.LogInformation("Desconto aplicado: {Rate}", discountRate); // I/O

        return product.Price;
    }

    // Impura: depende e modifica estado estático
    // Em ambiente multi-thread, _lastCalculatedPrice pode ser lido/escrito
    // por threads diferentes ao mesmo tempo.
    public decimal CalculateTotal(List<Product> products)
    {
        var total = 0m;

        foreach (var product in products)
        {
            total += product.Price;
        }

        _lastCalculatedPrice = total; // Modifica estado global
        return total;
    }

    // Impura: "parece" pura mas depende de estado estático
    public decimal GetPriceDifference(decimal newPrice)
    {
        return newPrice - _lastCalculatedPrice; // Depende de chamada anterior!
    }
}

// Por que é difícil testar:
//
// [Test] CalculateDiscount_ShouldReturn20Percent_OnFriday
// -> Como forçar "sexta-feira" no teste? DateTime.UtcNow não é controlável.
//
// [Test] ApplyDiscount_ShouldReturnDiscountedPrice
// -> O product.Price foi modificado! O teste seguinte que usar o mesmo product quebra.
//
// [Test] GetPriceDifference_ShouldReturnDifference
// -> Precisa chamar CalculateTotal antes. Testes ficam acoplados e com ordem obrigatória.
