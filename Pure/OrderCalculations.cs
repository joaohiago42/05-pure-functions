// ============================================================
// EXEMPLO BOM: Lógica de negócio pura, separada de I/O
// ============================================================
// O mesmo OrderProcessor reescrito.
// Lógica pura em métodos estáticos, I/O separado no serviço.

namespace PureFunctions.Pure;

// Funções puras: cálculos e decisões sem efeitos colaterais
public static class OrderCalculations
{
    // Pura: retorna um NOVO objeto ao invés de modificar o existente
    public static OrderStatus DetermineStatus(decimal orderTotal)
    {
        return orderTotal > 1000
            ? OrderStatus.PendingApproval
            : OrderStatus.Processing;
    }

    // Pura: calcula deadline sem depender de DateTime.UtcNow
    public static DateTime CalculateApprovalDeadline(DateTime processedAt, int businessDays)
    {
        return processedAt.AddDays(businessDays);
    }

    // Pura: retorna NOVOS itens com preços atualizados (não modifica os originais)
    public static List<OrderItemDto> ApplyPromotions(IReadOnlyList<OrderItem> items)
    {
        return items.Select(item => new OrderItemDto
        {
            ProductId = item.ProductId,
            ProductName = item.ProductName,
            Quantity = item.Quantity,
            UnitPrice = CalculatePromotionalPrice(item),
            Category = item.Category
        }).ToList();
    }

    // Pura: calcula preço promocional sem modificar nada
    public static decimal CalculatePromotionalPrice(OrderItem item)
    {
        var price = item.UnitPrice;

        if (item.Quantity >= 5)
            price *= 0.90m;

        if (item.Category == "Clearance")
            price *= 0.50m;

        return price;
    }
}

// Serviço orquestrador: AQUI fica o I/O e a mutação de estado
public class OrderProcessor
{
    private readonly IOrderRepository _repository;
    private readonly IClock _clock; // Abstração do relógio — testável!

    public OrderProcessor(IOrderRepository repository, IClock clock)
    {
        _repository = repository;
        _clock = clock;
    }

    public async Task ProcessOrderAsync(Order order)
    {
        var now = _clock.UtcNow;
        var total = order.Items.Sum(i => i.Total);

        // Usa funções puras para decisões
        order.Status = OrderCalculations.DetermineStatus(total);
        order.ProcessedAt = now;

        if (order.Status == OrderStatus.PendingApproval)
        {
            order.ApprovalDeadline = OrderCalculations.CalculateApprovalDeadline(now, 3);
        }

        // I/O claramente separado
        await _repository.SaveAsync(order);
    }
}

// Padrão: IClock para abstrair o relógio
public interface IClock
{
    DateTime UtcNow { get; }
}

public class SystemClock : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;
}

// Nos testes:
// var fakeClock = new FakeClock(new DateTime(2026, 12, 25));
// var processor = new OrderProcessor(mockRepo, fakeClock);
//
// Agora você controla o tempo nos testes!

// Resumo da separação:
//
// OrderCalculations (puro)     | OrderProcessor (impuro)
// -----------------------------|---------------------------
// Calcula status               | Salva no banco
// Calcula deadline             | Lê o relógio (via IClock)
// Calcula preço promocional    | Orquestra o fluxo
// Sem dependências             | Injeta dependências
// Testável com Assert simples  | Testável com mocks
