using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UnitTestDemo.Api.Authentication;
using UnitTestDemo.Api.Dtos;
using UnitTestDemo.Api.Services;
using UnitTestDemo.Api.ViewModels.Requests;

namespace UnitTestDemo.Api.Controllers;

[ApiController]
[Authorize(AuthenticationSchemes = BearerTokenAuthenticationDefaults.SchemeName)]
[Route("api/products")]
public sealed class ProductsController : ControllerBase
{
    private readonly MasterDataService _masterDataService;

    public ProductsController(MasterDataService masterDataService)
    {
        _masterDataService = masterDataService;
    }

    [HttpGet]
    public async Task<ActionResult<List<ProductResponse>>> GetProducts()
    {
        return Ok(await _masterDataService.GetProductsAsync(User.GetAccountId()));
    }

    [HttpPost]
    public async Task<ActionResult<ProductResponse>> CreateProduct([FromBody] UpsertProductRequestViewModel request)
    {
        var product = await _masterDataService.CreateProductAsync(User.GetAccountId(), request);
        return Ok(product);
    }

    [HttpPut("{productId:guid}")]
    public async Task<ActionResult<ProductResponse>> UpdateProduct(Guid productId, [FromBody] UpsertProductRequestViewModel request)
    {
        return Ok(await _masterDataService.UpdateProductAsync(User.GetAccountId(), productId, request));
    }

    [HttpDelete("{productId:guid}")]
    public async Task<IActionResult> DeleteProduct(Guid productId)
    {
        await _masterDataService.DeleteProductAsync(User.GetAccountId(), productId);
        return NoContent();
    }
}
