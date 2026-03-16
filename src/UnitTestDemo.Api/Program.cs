using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.OpenApi.Models;
using Npgsql;
using UnitTestDemo.Api;
using UnitTestDemo.Api.Authentication;
using UnitTestDemo.Api.Data;
using UnitTestDemo.Api.Repositories;
using UnitTestDemo.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "UnitTestDemo API",
        Version = "v1",
        Description = "Retail Inventory & Purchase Order Management API"
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "BearerToken",
        In = ParameterLocation.Header,
        Description = "Bearer {accessToken} の形式で入力する。"
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});
builder.Services.AddProblemDetails();
builder.Services.AddDataProtection();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured.");

builder.Services.AddSingleton(new NpgsqlDataSourceBuilder(connectionString).Build());

builder.Services.AddAuthentication(BearerTokenAuthenticationDefaults.SchemeName)
    .AddScheme<BearerTokenAuthenticationOptions, BearerTokenAuthenticationHandler>(
        BearerTokenAuthenticationDefaults.SchemeName,
        _ => { });

builder.Services.AddAuthorization();

builder.Services.AddScoped<IAccessTokenProtector, AccessTokenProtector>();
builder.Services.AddScoped<UserRepository>();
builder.Services.AddScoped<IUserRepository>(sp => sp.GetRequiredService<UserRepository>());
builder.Services.AddScoped<OtpRequestRepository>();
builder.Services.AddScoped<ProductRepository>();
builder.Services.AddScoped<IProductRepository>(sp => sp.GetRequiredService<ProductRepository>());
builder.Services.AddScoped<SupplierRepository>();
builder.Services.AddScoped<ISupplierRepository>(sp => sp.GetRequiredService<SupplierRepository>());
builder.Services.AddScoped<WarehouseRepository>();
builder.Services.AddScoped<IWarehouseRepository>(sp => sp.GetRequiredService<WarehouseRepository>());
builder.Services.AddScoped<ReasonRepository>();
builder.Services.AddScoped<IReasonRepository>(sp => sp.GetRequiredService<ReasonRepository>());
builder.Services.AddScoped<OrderRepository>();
builder.Services.AddScoped<IOrderRepository>(sp => sp.GetRequiredService<OrderRepository>());
builder.Services.AddScoped<InventoryAdjustmentRepository>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<MasterDataService>();
builder.Services.AddScoped<OrderPlacementPolicy>();
builder.Services.AddScoped<OrderPricingCalculator>();
builder.Services.AddScoped<OrderService>();
builder.Services.AddScoped<InventoryService>();
builder.Services.AddScoped<DatabaseInitializer>();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        var error = context.Features.Get<IExceptionHandlerFeature>()?.Error;
        var apiException = error as ApiException;

        context.Response.StatusCode = apiException?.StatusCode ?? StatusCodes.Status500InternalServerError;
        context.Response.ContentType = "application/json";

        var payload = new
        {
            error = apiException?.Message ?? "An unexpected error occurred."
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(payload));
    });
});

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

await using (var scope = app.Services.CreateAsyncScope())
{
    var databaseInitializer = scope.ServiceProvider.GetRequiredService<DatabaseInitializer>();
    await databaseInitializer.InitializeAsync();
}

app.Run();
