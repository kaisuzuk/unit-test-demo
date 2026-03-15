using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UnitTestDemo.Api.Authentication;
using UnitTestDemo.Api.Dtos;
using UnitTestDemo.Api.Services;
using UnitTestDemo.Api.ViewModels.Requests;

namespace UnitTestDemo.Api.Controllers;

[ApiController]
[Authorize(AuthenticationSchemes = BearerTokenAuthenticationDefaults.SchemeName)]
[Route("api/suppliers")]
public sealed class SuppliersController : ControllerBase
{
    private readonly MasterDataService _masterDataService;

    public SuppliersController(MasterDataService masterDataService)
    {
        _masterDataService = masterDataService;
    }

    [HttpGet]
    public async Task<ActionResult<List<SupplierResponse>>> GetSuppliers()
    {
        return Ok(await _masterDataService.GetSuppliersAsync(User.GetAccountId()));
    }

    [HttpPost]
    public async Task<ActionResult<SupplierResponse>> CreateSupplier([FromBody] UpsertSupplierRequestViewModel request)
    {
        return Ok(await _masterDataService.CreateSupplierAsync(User.GetAccountId(), request));
    }

    [HttpPut("{supplierId:guid}")]
    public async Task<ActionResult<SupplierResponse>> UpdateSupplier(Guid supplierId, [FromBody] UpsertSupplierRequestViewModel request)
    {
        return Ok(await _masterDataService.UpdateSupplierAsync(User.GetAccountId(), supplierId, request));
    }

    [HttpDelete("{supplierId:guid}")]
    public async Task<IActionResult> DeleteSupplier(Guid supplierId)
    {
        await _masterDataService.DeleteSupplierAsync(User.GetAccountId(), supplierId);
        return NoContent();
    }
}
