using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UnitTestDemo.Api.Authentication;
using UnitTestDemo.Api.Dtos;
using UnitTestDemo.Api.Services;
using UnitTestDemo.Api.ViewModels.Requests;

namespace UnitTestDemo.Api.Controllers;

[ApiController]
[Authorize(AuthenticationSchemes = BearerTokenAuthenticationDefaults.SchemeName)]
[Route("api/inventory-adjustment-reasons")]
public sealed class InventoryAdjustmentReasonsController : ControllerBase
{
    private readonly MasterDataService _masterDataService;

    public InventoryAdjustmentReasonsController(MasterDataService masterDataService)
    {
        _masterDataService = masterDataService;
    }

    [HttpGet]
    public async Task<ActionResult<List<ReasonResponse>>> GetInventoryAdjustmentReasons()
    {
        return Ok(await _masterDataService.GetInventoryAdjustmentReasonsAsync(User.GetAccountId()));
    }

    [HttpPost]
    public async Task<ActionResult<ReasonResponse>> CreateInventoryAdjustmentReason([FromBody] UpsertInventoryAdjustmentReasonRequestViewModel request)
    {
        return Ok(await _masterDataService.CreateInventoryAdjustmentReasonAsync(User.GetAccountId(), request));
    }

    [HttpPut("{reasonId:guid}")]
    public async Task<ActionResult<ReasonResponse>> UpdateInventoryAdjustmentReason(Guid reasonId, [FromBody] UpsertInventoryAdjustmentReasonRequestViewModel request)
    {
        return Ok(await _masterDataService.UpdateInventoryAdjustmentReasonAsync(User.GetAccountId(), reasonId, request));
    }

    [HttpDelete("{reasonId:guid}")]
    public async Task<IActionResult> DeleteInventoryAdjustmentReason(Guid reasonId)
    {
        await _masterDataService.DeleteInventoryAdjustmentReasonAsync(User.GetAccountId(), reasonId);
        return NoContent();
    }
}
