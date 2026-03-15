using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UnitTestDemo.Api.Authentication;
using UnitTestDemo.Api.Dtos;
using UnitTestDemo.Api.Services;
using UnitTestDemo.Api.ViewModels.Requests;

namespace UnitTestDemo.Api.Controllers;

[ApiController]
[Authorize(AuthenticationSchemes = BearerTokenAuthenticationDefaults.SchemeName)]
[Route("api/inventory-adjustments")]
public sealed class InventoryAdjustmentsController : ControllerBase
{
    private readonly InventoryService _inventoryService;

    public InventoryAdjustmentsController(InventoryService inventoryService)
    {
        _inventoryService = inventoryService;
    }

    [HttpGet]
    public async Task<ActionResult<List<InventoryAdjustmentResponse>>> GetAdjustments()
    {
        return Ok(await _inventoryService.GetAdjustmentsAsync(User.GetAccountId()));
    }

    [HttpPost]
    public async Task<ActionResult<InventoryAdjustmentResponse>> CreateAdjustment([FromBody] CreateInventoryAdjustmentRequestViewModel request)
    {
        return Ok(await _inventoryService.CreateAdjustmentAsync(User.GetAccountId(), User.GetUserId(), request));
    }
}
