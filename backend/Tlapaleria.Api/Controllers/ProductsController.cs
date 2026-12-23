using Microsoft.AspNetCore.Mvc;
using Tlapaleria.Application.Contracts;
using Tlapaleria.Application.Services;

namespace Tlapaleria.Api.Controllers;

[ApiController]
[Route("api/products")]
public sealed class ProductsController(ProductService products) : ControllerBase
{
    [HttpGet]
    public Task<PagedResult<ProductDto>> Search(
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        [FromQuery] string sortBy = "name",
        [FromQuery] bool descending = false,
        CancellationToken cancellationToken = default) =>
        products.SearchAsync(search, page, pageSize, sortBy, descending, cancellationToken);

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ProductDto>> GetById(Guid id, CancellationToken cancellationToken) =>
        Ok(await products.GetAsync(id, cancellationToken));

    [HttpPost]
    public async Task<ActionResult<ProductDto>> Create(
        CreateProductRequest request, CancellationToken cancellationToken)
    {
        var product = await products.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = product.Id }, product);
    }
}
