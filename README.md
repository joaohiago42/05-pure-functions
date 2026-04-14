# 1.5 Pure Functions (Funções Puras)

> **Fase 1 — Escrevendo Código Limpo** | Roadmap: Software Design & Architecture

## O Conceito

Uma função pura segue duas regras:

1. **Mesmo input → mesmo output** — não depende de estado externo (banco, relógio, variável global)
2. **Sem efeitos colaterais** — não modifica nada fora dela (não altera parâmetros, não grava no banco, não envia email)

**Analogia:** Uma calculadora. `2 + 3 = 5`. Sempre. Ela não manda email quando você soma, não apaga o número que você digitou, não retorna `6` se for sexta-feira. **Funções puras são calculadoras — previsíveis e sem surpresas.**

## Pura vs Impura

```csharp
// IMPURA: depende do relógio do sistema
public decimal CalculateDiscount(Product product)
{
    if (DateTime.UtcNow.DayOfWeek == DayOfWeek.Friday)  // Mesmo input, resultado diferente!
        return product.Price * 0.20m;
    return product.Price * 0.05m;
}

// PURA: recebe tudo que precisa como parâmetro
public static decimal CalculateDiscount(decimal price, DateTime referenceDate)
{
    if (referenceDate.DayOfWeek == DayOfWeek.Friday)
        return price * 0.20m;
    return price * 0.05m;
}
```

## Os 4 Vilões da Impureza

### 1. `DateTime.Now` / `DateTime.UtcNow`

```csharp
// Impuro — resultado muda a cada segundo
order.ProcessedAt = DateTime.UtcNow;

// Puro — recebe o tempo como parâmetro
public OrderStatus DetermineStatus(decimal total) { ... }
// O serviço (impuro) lê o relógio e passa para a função (pura)
```

**Solução:** Abstraia o relógio com `IClock`:

```csharp
public interface IClock
{
    DateTime UtcNow { get; }
}

// Produção: usa o relógio real
public class SystemClock : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;
}

// Testes: controla o tempo
var fakeClock = new FakeClock(new DateTime(2026, 12, 25));
```

### 2. Modificar o input

```csharp
// Impuro — modifica o produto original
public decimal ApplyDiscount(Product product, decimal rate)
{
    product.Price *= (1 - rate);  // Efeito colateral!
    return product.Price;
}

// Puro — retorna valor novo, input intacto
public static decimal ApplyDiscount(decimal originalPrice, decimal rate)
{
    return originalPrice * (1 - rate);
}
```

### 3. Estado estático/global

```csharp
// Impuro — depende e modifica estado global
private static decimal _lastTotal;

public decimal CalculateTotal(List<Product> products)
{
    _lastTotal = products.Sum(p => p.Price); // Efeito colateral
    return _lastTotal;
}

// Puro — sem estado compartilhado
public static decimal CalculateTotal(IReadOnlyList<decimal> prices)
{
    return prices.Sum();
}
```

### 4. I/O escondido em "cálculos"

```csharp
// Impuro — logging dentro de cálculo
public decimal CalculateShipping(decimal total)
{
    _logger.LogInformation("Calculando frete..."); // I/O!
    return total >= 200 ? 0 : 12.50m;
}

// Puro — cálculo puro, logging fica no chamador
public static decimal CalculateShipping(decimal total)
{
    return total >= 200 ? 0 : 12.50m;
}
```

## O Padrão: Separar Puro de Impuro

Não dá para ter um sistema 100% puro — você **precisa** de banco, email, relógio. A estratégia é:

```text
┌──────────────────────────────────┐
│  Camada Pura (cálculos, regras)  │  ← Funções estáticas, sem dependências
│  OrderCalculations               │  ← Testável com Assert simples
│  DiscountCalculator              │
│  ShippingCalculator              │
└──────────────┬───────────────────┘
               │ chama
┌──────────────▼───────────────────┐
│  Camada Impura (orquestração)    │  ← Serviços com I/O, DI
│  OrderService                    │  ← Testável com mocks
│  OrderProcessor                  │
└──────────────────────────────────┘
```

A camada impura **orquestra**: lê do banco, chama funções puras, salva o resultado.

## Estrutura do Projeto

```text
05-pure-functions/
  Impure/
    PriceCalculator.cs    # DateTime.UtcNow, estado estático, mutação de input
    OrderProcessor.cs     # Modifica parâmetros, mistura cálculo com I/O
  Pure/
    PriceCalculator.cs    # Funções estáticas, sem efeitos colaterais
    OrderCalculations.cs  # Lógica pura + serviço impuro separado + IClock
  README.md
```

## Exemplos Reais do Código de Trabalho (Aiko)

### Bom: Função pura de cálculo

`TaskTypeFareService.cs`:

```csharp
public double CalculateDailyRatePriceByAssignment(
    DateTime startDate, DateTime endDate, double taskTypeFareValue)
{
    var days = (endDate - startDate).Days + 1;
    return days * taskTypeFareValue;
}
```

Recebe inputs, retorna output. Sem surpresas. Testável com uma linha.

### Bom: Validação pura

`EquipmentPreventiveMaintenanceExtensions.cs`:

```csharp
public static bool DifferenceIsBiggerThanHourmeter(
    this EquipmentPreventiveMaintenance epm,
    double hourmeterDifference)
    => hourmeterDifference >= epm.PreventiveMaintenance.MaintenanceHourmeterValue;
```

### Ruim: DateTime.Now hardcoded em lógica de negócio

`Provider.cs`:

```csharp
await RaiseDomainEvent(new ProviderCreatedEvent(
    DateTime.Now,  // Impossível testar com data específica
    command.CamundaId, ...));
```

### Ruim: Mutação de parâmetro

`EquipmentPreventiveMaintenanceExtensions.cs`:

```csharp
nextPreventiveMaintenanceOrder.Status = PreventiveMaintenanceOrderStatus.Pending;
return nextPreventiveMaintenanceOrder; // Retorna o mesmo objeto mutado
```

O chamador não espera que o item da lista original tenha sido modificado.

### Ruim: DateTime.UtcNow + mutação de entidade

`HardwareExceptionService.cs`:

```csharp
existing.Date = DateTime.UtcNow; // Muta o objeto E depende do relógio
```

## Regra de Ouro

> **Separe o que CALCULA do que CAUSA EFEITO.**
>
> Cálculos → funções puras (estáticas, sem dependências)
> Efeitos → serviços orquestradores (DI, I/O, banco)
>
> Quanto mais lógica estiver em funções puras, mais fácil é testar e confiar no sistema.

## Checklist

- [ ] Funções de cálculo dependem apenas dos seus parâmetros?
- [ ] `DateTime.UtcNow` está abstraído atrás de `IClock`?
- [ ] Métodos que recebem objetos não os modificam?
- [ ] Não existem variáveis estáticas sendo lidas/escritas em cálculos?
- [ ] I/O (log, banco, API) está separado da lógica de negócio?
- [ ] Testes conseguem rodar sem mocks para funções de cálculo?

## Referência

- Clean Code (Robert C. Martin) — Cap. 3: Functions (sem efeitos colaterais)
- Functional Programming principles aplicados a C#
- [Roadmap.sh — Clean Code](https://roadmap.sh/software-design-architecture)
