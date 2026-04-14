// ============================================================
// DESAFIO 1.5 — Pure Functions
// ============================================================
// Este serviço mistura cálculos com efeitos colaterais.
// Sua missão: separe a lógica pura da lógica impura.
//
// Regras:
// - Extraia os CÁLCULOS para funções/métodos estáticos puros
// - DateTime.UtcNow deve ser abstraído (receber como parâmetro ou via IClock)
// - Nenhuma função de cálculo pode modificar objetos recebidos
// - O serviço orquestrador fica com o I/O
//
// Crie o(s) arquivo(s) ChallengeSolved.cs com sua solução.

namespace PureFunctions.Challenge;

public class InvoiceService
{
    private readonly IInvoiceRepository _repository;
    private readonly ILogger _logger;
    private static int _invoiceCounter = 1000;

    public InvoiceService(IInvoiceRepository repository, ILogger logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<Invoice> GenerateInvoiceAsync(Order order, Customer customer)
    {
        // Calcula subtotal (modifica os itens do pedido!)
        foreach (var item in order.Items)
        {
            item.Subtotal = item.UnitPrice * item.Quantity;
        }
        var subtotal = order.Items.Sum(i => i.Subtotal);

        // Calcula imposto baseado no estado do cliente
        decimal taxRate;
        if (customer.State == "SP")
            taxRate = 0.18m;
        else if (customer.State == "RJ")
            taxRate = 0.20m;
        else if (customer.State == "MG")
            taxRate = 0.17m;
        else
            taxRate = 0.15m;

        var taxAmount = subtotal * taxRate;

        // Calcula desconto por fidelidade
        decimal loyaltyDiscount = 0;
        var yearsSinceJoin = (DateTime.UtcNow - customer.JoinDate).Days / 365;
        if (yearsSinceJoin >= 5)
            loyaltyDiscount = subtotal * 0.10m;
        else if (yearsSinceJoin >= 2)
            loyaltyDiscount = subtotal * 0.05m;

        var total = subtotal + taxAmount - loyaltyDiscount;

        // Determina prazo de vencimento
        DateTime dueDate;
        if (customer.PaymentTerms == "Net30")
            dueDate = DateTime.UtcNow.AddDays(30);
        else if (customer.PaymentTerms == "Net15")
            dueDate = DateTime.UtcNow.AddDays(15);
        else
            dueDate = DateTime.UtcNow.AddDays(7);

        // Gera número da fatura (estado global!)
        _invoiceCounter++;
        var invoiceNumber = $"INV-{DateTime.UtcNow:yyyyMM}-{_invoiceCounter}";

        // Monta e salva
        var invoice = new Invoice
        {
            Number = invoiceNumber,
            CustomerId = customer.Id,
            OrderId = order.Id,
            Subtotal = subtotal,
            TaxRate = taxRate,
            TaxAmount = taxAmount,
            LoyaltyDiscount = loyaltyDiscount,
            Total = total,
            DueDate = dueDate,
            CreatedAt = DateTime.UtcNow
        };

        _logger.LogInformation("Fatura {Number} gerada: {Total}", invoiceNumber, total);
        await _repository.SaveAsync(invoice);

        return invoice;
    }
}
