using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UnitTestDemo.Api.Authentication;
using UnitTestDemo.Api.Dtos;
using UnitTestDemo.Api.Services;

namespace UnitTestDemo.Api.Controllers;

[ApiController]
[Authorize(AuthenticationSchemes = BearerTokenAuthenticationDefaults.SchemeName)]
[Route("api/order-reasons")]
public sealed class OrderReasonsController : ControllerBase
{
    private readonly MasterDataService _masterDataService;

    public OrderReasonsController(MasterDataService masterDataService)
    {
        _masterDataService = masterDataService;
    }

    [HttpGet]
    public async Task<ActionResult<List<ReasonResponse>>> GetOrderReasons()
    {
        return Ok(await _masterDataService.GetOrderReasonsAsync(User.GetAccountId()));
    }
}
