using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UnitTestDemo.Api.Authentication;
using UnitTestDemo.Api.Dtos;
using UnitTestDemo.Api.Services;
using UnitTestDemo.Api.ViewModels.Requests;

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

    [HttpPost]
    public async Task<ActionResult<ReasonResponse>> CreateOrderReason([FromBody] UpsertOrderReasonRequestViewModel request)
    {
        return Ok(await _masterDataService.CreateOrderReasonAsync(User.GetAccountId(), request));
    }

    [HttpPut("{reasonId:guid}")]
    public async Task<ActionResult<ReasonResponse>> UpdateOrderReason(Guid reasonId, [FromBody] UpsertOrderReasonRequestViewModel request)
    {
        return Ok(await _masterDataService.UpdateOrderReasonAsync(User.GetAccountId(), reasonId, request));
    }

    [HttpDelete("{reasonId:guid}")]
    public async Task<IActionResult> DeleteOrderReason(Guid reasonId)
    {
        await _masterDataService.DeleteOrderReasonAsync(User.GetAccountId(), reasonId);
        return NoContent();
    }
}
