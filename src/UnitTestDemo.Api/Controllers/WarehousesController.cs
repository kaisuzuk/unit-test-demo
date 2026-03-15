using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UnitTestDemo.Api.Authentication;
using UnitTestDemo.Api.Dtos;
using UnitTestDemo.Api.Services;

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
}
