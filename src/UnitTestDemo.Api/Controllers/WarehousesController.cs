using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UnitTestDemo.Api.Authentication;
using UnitTestDemo.Api.Dtos;
using UnitTestDemo.Api.Services;
using UnitTestDemo.Api.ViewModels.Requests;

namespace UnitTestDemo.Api.Controllers;

[ApiController]
[Authorize(AuthenticationSchemes = BearerTokenAuthenticationDefaults.SchemeName)]
[Route("api/warehouses")]
public sealed class WarehousesController : ControllerBase
{
    private readonly MasterDataService _masterDataService;

    public WarehousesController(MasterDataService masterDataService)
    {
        _masterDataService = masterDataService;
    }

    [HttpGet]
    public async Task<ActionResult<List<WarehouseResponse>>> GetWarehouses()
    {
        return Ok(await _masterDataService.GetWarehousesAsync(User.GetAccountId()));
    }

    [HttpPost]
    public async Task<ActionResult<WarehouseResponse>> CreateWarehouse([FromBody] UpsertWarehouseRequestViewModel request)
    {
        return Ok(await _masterDataService.CreateWarehouseAsync(User.GetAccountId(), request));
    }

    [HttpPut("{warehouseId:guid}")]
    public async Task<ActionResult<WarehouseResponse>> UpdateWarehouse(Guid warehouseId, [FromBody] UpsertWarehouseRequestViewModel request)
    {
        return Ok(await _masterDataService.UpdateWarehouseAsync(User.GetAccountId(), warehouseId, request));
    }

    [HttpDelete("{warehouseId:guid}")]
    public async Task<IActionResult> DeleteWarehouse(Guid warehouseId)
    {
        await _masterDataService.DeleteWarehouseAsync(User.GetAccountId(), warehouseId);
        return NoContent();
    }
}
