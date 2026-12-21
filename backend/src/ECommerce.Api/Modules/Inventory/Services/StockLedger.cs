using ECommerce.Api.Data;
using ECommerce.Api.Modules.Catalog.Contracts;
using ECommerce.Api.Modules.Inventory.Contracts;
using ECommerce.Api.Shared.Exceptions;

namespace ECommerce.Api.Modules.Inventory;

public sealed class StockLedger(AppDbContext context, IProductCatalog catalog) : IStockLedger
{
    public async Task DeductAsync(
        IReadOnlyCollection<StockDeductLine> lines,
        string transactionType,
        string note,
        int? actorUserId,
        CancellationToken cancellationToken = default)
    {
        // Merge duplicate products so the stock check sees the whole requested quantity.
        var merged = lines
            .GroupBy(l => l.ProductId)
            .Select(g => new StockDeductLine(g.Key, g.Sum(l => l.Quantity)));

        foreach (var line in merged)
        {
            if (line.Quantity <= 0)
            {
                throw new DomainValidationException();
            }

            var change = await catalog.AdjustStockAsync(line.ProductId, -line.Quantity, cancellationToken);
            if (change is null || change.NewStock < 0)
            {
                throw new DomainValidationException();
            }

            context.InventoryTransactions.Add(new InventoryTransaction
            {
                ProductID = line.ProductId,
                TransactionType = transactionType,
                Quantity = line.Quantity,
                PreviousStock = change.PreviousStock,
                NewStock = change.NewStock,
                Note = note,
                CreatedBy = actorUserId,
                CreatedAt = DateTime.UtcNow
            });
        }
    }

    public async Task RestoreAsync(
        IReadOnlyCollection<StockRestoreLine> lines,
        string transactionType,
        string note,
        int? actorUserId,
        CancellationToken cancellationToken = default)
    {
        foreach (var line in lines)
        {
            var change = await catalog.AdjustStockAsync(line.ProductId, line.Quantity, cancellationToken);
            if (change is null)
            {
                continue;
            }

            context.InventoryTransactions.Add(new InventoryTransaction
            {
                ProductID = line.ProductId,
                TransactionType = transactionType,
                Quantity = line.Quantity,
                PreviousStock = change.PreviousStock,
                NewStock = change.NewStock,
                Note = note,
                CreatedBy = actorUserId,
                CreatedAt = DateTime.UtcNow
            });
        }
    }
}
