using Microsoft.AspNetCore.Mvc;
using Tlapaleria.Application.Contracts;
using Tlapaleria.Application.Services;

namespace Tlapaleria.Api.Controllers;

[ApiController]
[Route("api/inventory")]
public sealed class InventoryController(InventoryService inventory) : ControllerBase
{
    [HttpGet("movements")]
    public Task<PagedResult<StockMovementDto>> Movements(
        [FromQuery] Guid? productId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        CancellationToken cancellationToken = default) =>
        inventory.ListAsync(productId, page, pageSize, cancellationToken);

    [HttpPost("adjustments")]
    public async Task<ActionResult<StockMovementDto>> Adjust(
        AdjustStockRequest request, CancellationToken cancellationToken) =>
        Ok(await inventory.AdjustAsync(request, cancellationToken));

    [HttpPost("receipts")]
    public async Task<ActionResult<StockMovementDto>> ReceivePurchase(
        ReceivePurchaseRequest request, CancellationToken cancellationToken) =>
        Ok(await inventory.ReceivePurchaseAsync(request, cancellationToken));
}
