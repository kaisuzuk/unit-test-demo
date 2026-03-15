using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UnitTestDemo.Api.Authentication;
using UnitTestDemo.Api.Dtos;
using UnitTestDemo.Api.Services;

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
}
