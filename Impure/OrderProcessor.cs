// ============================================================
// EXEMPLO RUIM: Método que muta o input e mistura I/O com lógica
// ============================================================
// Inspirado no HardwareExceptionService.cs e
// EquipmentPreventiveMaintenanceExtensions.cs do trabalho.

namespace PureFunctions.Impure;

public class OrderProcessor
{
    private readonly IOrderRepository _repository;

    public OrderProcessor(IOrderRepository repository)
    {
        _repository = repository;
    }

    // Impura: modifica o parâmetro e faz I/O (salva no banco)
    // "Processar" parece computação, mas na verdade altera estado.
    public void ProcessOrder(Order order)
    {
        // Mutação do parâmetro
        order.Status = OrderStatus.Processing;
        order.ProcessedAt = DateTime.UtcNow;

        if (order.Items.Sum(i => i.Total) > 1000)
        {
            order.RequiresApproval = true;
            order.ApprovalDeadline = DateTime.UtcNow.AddDays(3);
        }

        // I/O escondido dentro de um método chamado "Process"
        _repository.SaveAsync(order);
    }

    // Impura: modifica itens da lista recebida
    // Quem chamou não espera que os itens originais mudem.
    public List<OrderItem> ApplyPromotions(List<OrderItem> items)
    {
        foreach (var item in items)
        {
            if (item.Quantity >= 5)
                item.UnitPrice *= 0.90m;  // Altera o item original!

            if (item.Category == "Clearance")
                item.UnitPrice *= 0.50m;  // Altera de novo!
        }

        return items; // Retorna a mesma lista — dá falsa impressão de "não alterar"
    }
}

// O retorno de ApplyPromotions é enganoso:
//   var discounted = processor.ApplyPromotions(originalItems);
//
// O dev acha que originalItems está intacto e discounted é uma versão nova.
// Na verdade, os dois apontam para os mesmos objetos — ambos foram modificados.
