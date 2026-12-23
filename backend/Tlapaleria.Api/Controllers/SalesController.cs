using Microsoft.AspNetCore.Mvc;
using Tlapaleria.Application.Contracts;
using Tlapaleria.Application.Services;

namespace Tlapaleria.Api.Controllers;

[ApiController]
[Route("api/sales")]
public sealed class SalesController(SaleService sales) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<SaleDto>> Create(
        CreateSaleRequest request, CancellationToken cancellationToken)
    {
        var sale = await sales.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = sale.Id }, sale);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<SaleDto>> GetById(Guid id, CancellationToken cancellationToken) =>
        Ok(await sales.GetAsync(id, cancellationToken));
}
