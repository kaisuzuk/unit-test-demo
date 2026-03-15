using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UnitTestDemo.Api.Authentication;
using UnitTestDemo.Api.Dtos;
using UnitTestDemo.Api.Services;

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
}
