namespace Siesa.Business.Application.Modules.Inventory.Contracts;

/// <summary>
/// Public contract of the Inventory module. Other modules change stock only through it (RN-02).
/// </summary>
public interface IInventoryService
{
    /// <summary>Creates the stock balance of a new product with zero stock and zero average cost.</summary>
    Task InitializeStockAsync(long productId, CancellationToken cancellationToken = default);
}
