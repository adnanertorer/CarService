using Adoroid.CarService.API.Endpoints;
using Adoroid.CarService.API.Extensions;
using Adoroid.CarService.Application;
using Adoroid.CarService.API.VehicleCatalog;
using Adoroid.CarService.Application.Features.Users.Consumers;
using Adoroid.CarService.Infrastructure;
using Adoroid.CarService.Infrastructure.Auth;
using Adoroid.CarService.Infrastructure.Auth.MobileUser;
using Adoroid.CarService.Infrastructure.Logging;
using Adoroid.CarService.Infrastructure.RabbitMqSettings;
using Adoroid.CarService.Persistence;
using Poseidon.Core.Application.Exceptions.Middlewares;
using MassTransit;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Serilog;


var builder = WebApplication.CreateBuilder(args);

// CreateBuilder already loads appsettings.json, appsettings.{Environment}.json, user secrets (Development)
// and environment variables, in that order. Adding the JSON files again here would put them after
// user secrets and environment variables and override them.

builder.WebHost.UseUrls("http://0.0.0.0:7290");

builder.Services.AddCarServicePersistence(builder.Configuration);
builder.Services.AddCarServiceApplication(builder.Configuration);
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<VeriApiVehicleCatalog>();
builder.Services.AddHttpClient(VeriApiVehicleCatalog.HttpClientName, client =>
{
    client.BaseAddress = new Uri("https://api.veriapi.pro/");
    client.Timeout = TimeSpan.FromSeconds(5);
})
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false })
    .RedactLoggedHeaders(["X-API-Key"]);
builder.Services.AddSingleton<EmshCloudPartsCatalog>();
builder.Services.AddHttpClient(EmshCloudPartsCatalog.HttpClientName, client =>
{
    client.BaseAddress = EmshCloudPartsCatalog.BaseAddress;
    client.Timeout = TimeSpan.FromSeconds(5);
})
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false })
    .RedactLoggedHeaders(["X-API-Key"]);

builder.Services.Configure<RabbitMqConfig>(builder.Configuration.GetSection("RabbitMqConfig"));
builder.Services.AddSingleton(sp => sp.GetRequiredService<IOptions<RabbitMqConfig>>().Value);

builder.Services.AddCarServiceInsfrastructure(builder.Configuration);

builder.Services.AddMassTransit(x =>
{
    var rabbitMqConfig = builder.Configuration.GetSection("RabbitMq").Get<RabbitMqConfig>();

    x.AddConsumer<MailSenderConsumer>();
    x.SetKebabCaseEndpointNameFormatter();

    x.UsingRabbitMq((context, cfg) =>
    {
        cfg.Host(rabbitMqConfig!.Host ?? "rabbitmq", rabbitMqConfig.VirtualHost ?? "/", h =>
        {
            h.Username(rabbitMqConfig.UserName);
            h.Password(rabbitMqConfig.Password);
        });

        cfg.ReceiveEndpoint("send-mail-queue", e =>
        {
            e.ConfigureConsumer<MailSenderConsumer>(context);
        });
    });
});

#region token_options
builder.Services.Configure<TokenOptions>(
    builder.Configuration.GetSection(nameof(TokenOptions)));

builder.Services.Configure<MobileTokenOptions>(
    builder.Configuration.GetSection(nameof(MobileTokenOptions)));

var tokenOptions = builder.Configuration.GetSection(nameof(TokenOptions)).Get<TokenOptions>() 
    ?? throw new InvalidOperationException("TokenOptions configuration section is missing or malformed.");

var mobileTokenOptions = builder.Configuration.GetSection(nameof(MobileTokenOptions)).Get<MobileTokenOptions>() 
    ?? throw new InvalidOperationException("MobileTokenOptions configuration section is missing or malformed.");

builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, options =>
    {
        options.Events.OnTokenValidated = ValidateTenantClaim;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateAudience = true,
            ValidateIssuer = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = tokenOptions.Issuer,
            ValidAudience = tokenOptions.Audience,
            IssuerSigningKey = SignHandler.GetSecurityKey(tokenOptions.SecurityKey),
            ClockSkew = TimeSpan.Zero
        };
    })
    .AddJwtBearer("MobileUser", options =>
    {
        options.Events.OnTokenValidated = ValidateTenantClaim;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateAudience = true,
            ValidateIssuer = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = mobileTokenOptions.Issuer,
            ValidAudience = mobileTokenOptions.Audience,
            IssuerSigningKey = SignHandler.GetSecurityKey(mobileTokenOptions.SecurityKey),
            ClockSkew = TimeSpan.Zero
        };
    });


#endregion

#region redis_options
/*builder.Services.Configure<RedisConfig>(builder.Configuration.GetSection(nameof(RedisConfig)));
var redisConfig = builder.Configuration.GetSection(nameof(RedisConfig)).Get<RedisConfig>() 
    ?? throw new InvalidOperationException("Redis configuration section is missing or malformed.");
builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = $"{redisConfig.Host}:{redisConfig.Port},password={redisConfig.Password}";
});*/
#endregion


builder.Services.AddHttpContextAccessor();


builder.Services.AddCors(options =>
{
    options.AddPolicy("CorsPolicy", policy =>
    {
        policy
            .WithOrigins(
                "http://localhost:3000",
                "http://localhost:5173",
                "https://localhost:3000",
                "https://localhost:5173",
                "http://localhost:8081"
            )
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});


builder.Services.AddSwaggerGen(setup =>
{
    const string securitySchemeId = JwtBearerDefaults.AuthenticationScheme;
    setup.AddSecurityDefinition(securitySchemeId, new OpenApiSecurityScheme
    {
        BearerFormat = "JWT",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        Description = "Enter the JWT access token."
    });

    setup.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference(securitySchemeId, document)] = []
    });
});

builder.Services.AddAuthorization();

builder.Services.AddCarServiceForwardedHeaders(builder.Configuration);
builder.Services.AddCarServiceRateLimiting(builder.Configuration);

builder.Services.AddLoggingAndMonitoring(builder);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApi();

var app = builder.Build();

app.UseForwardedHeaders();

app.UseSerilogRequestLogging();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<CarServiceDbContext>();
    db.Database.Migrate();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.MapOpenApi();
}

app.CompanyEndpoints();
app.UserEndpoints();
app.CustomerEndpoint();
app.EmployeeEndpoint();
app.MainServiceEndpoint();
app.MapStockEndpoints();
app.MapCashAccountEndpoints();
app.SubServiceEndpoint();
app.SupplierEndpoint();
app.VehicleEndpoint();
app.MapPartsCatalogEndpoints();
app.MasterServiceEndpoint();
app.CompanyServiceEndpoints();
app.AccountTransactionEndpoint();
app.MobileUserEndpoints();
app.GeographicEndpoints();
app.UserToCompanyEndpoints();
app.MapBookingEndpoints();
app.ReportEndpoints();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.MapOpenApi();
}

app.UseCors("CorsPolicy");

app.UseMiddleware<RequestTrackingMiddleware>();
app.UseMiddleware<ExceptionMiddleware>();

app.UseHttpsRedirection();

app.UseAuthentication();
// After authentication so the global limit can be counted per signed-in user.
app.UseRateLimiter();
app.UseAuthorization();

app.Run();

static Task ValidateTenantClaim(TokenValidatedContext context)
{
    var identity = context.Principal?.Identities.FirstOrDefault(candidate => candidate.IsAuthenticated);
    if (identity is null || CurrentUser.ReadTenantId(identity) == Guid.Empty)
        context.Fail("The access token is missing a tenant ID.");

    return Task.CompletedTask;
}
