using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;
using TailorManager.Api;
using TailorManager.Api.Auth;
using TailorManager.Core;
using TailorManager.Core.Repository;
using TailorManager.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// The controllers, with the errors from Core as status codes, and the enums as text (api.md).
builder.Services.AddControllers(o => o.Filters.Add<DomainExceptionFilter>())
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi(options => options.AddDocumentTransformer<BearerSecuritySchemeTransformer>());

// The database, and the repositories and services that use it.
builder.Services.AddDbContext<TailorManagerDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));
builder.Services.AddScoped<ICustomerRepository, EfCustomerRepository>();
builder.Services.AddScoped<CustomerService>();
builder.Services.AddScoped<IOrderRepository, EfOrderRepository>();
builder.Services.AddScoped<OrderService>();
builder.Services.AddScoped<IProductRepository, EfProductRepository>();
builder.Services.AddScoped<ProductService>();
builder.Services.AddScoped<INotificationRepository, EfNotificationRepository>();
builder.Services.AddScoped<NotificationService>();

// SMS and email: Twilio and Mailgun, or the senders that only log when they are not set up (milestone 2).
builder.Services.AddMessaging();

// The clock OrderService writes the time in the history with (§4, Dependencies).
builder.Services.AddSingleton(TimeProvider.System);

// Users and login.
builder.Services.AddScoped<IUserRepository, EfUserRepository>();
builder.Services.AddSingleton<PasswordHasher>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<EmployeeService>();

// GET /health asks the database for SELECT 1, and answers 503 when it does not answer.
builder.Services.AddHealthChecks()
    .AddDbContextCheck<TailorManagerDbContext>(
        customTestQuery: async (db, cancellationToken) =>
        {
            await db.Database.ExecuteSqlRawAsync("SELECT 1", cancellationToken);
            return true;
        });

// Every request with a token is checked against the same Jwt settings AuthService signs with.
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audience"],
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!)),
            ValidateLifetime = true
        };

        // A token is valid for an hour, so the user is looked up on every request: a deactivated employee is out at once.
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = context =>
            {
                var users = context.HttpContext.RequestServices.GetRequiredService<IUserRepository>();
                var user = context.Principal?.Identity?.Name is { } name ? users.GetByUsername(name) : null;
                if (user is null || user.IsDeactivated)
                {
                    context.Fail("The account is deactivated.");
                }
                return Task.CompletedTask;
            }
        };
    });
builder.Services.AddAuthorization();

// At most Auth:LoginPermitLimit tries on /auth/login per minute from one address (5 in appsettings.json), so nobody can
// guess passwords fast. The next try in the same minute gets 429. The limit is read for each request, so the tests can set it.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy(LoginLimit.Policy, context =>
    {
        var permitLimit = context.RequestServices.GetRequiredService<IConfiguration>().GetValue("Auth:LoginPermitLimit", 5);
        return RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = permitLimit, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 });
    });
});

// The website runs in the browser (Blazor WebAssembly), on another address than the API, so the browser asks
// the API first if the website may call it (CORS). Cors:Origins in appsettings.json lists the website's addresses.
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
    policy.WithOrigins(builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? [])
        .AllowAnyHeader()
        .AllowAnyMethod()));

var app = builder.Build();

// In Docker Compose the API migrates the database when it starts (Database__MigrateOnStartup).
if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<TailorManagerDbContext>().Database.Migrate();
}

// Example employees, customers and orders for a demo (Demo__SeedData in Docker Compose). Only in an empty database.
if (app.Configuration.GetValue<bool>("Demo:SeedData"))
{
    using var scope = app.Services.CreateScope();
    DemoData.Seed(scope.ServiceProvider, app.Configuration["Invoice:AccountNumber"]);
}

// The API document and Scalar, with the Authorize button, only in Development.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options => options.AddPreferredSecuritySchemes("Bearer"));
}

app.UseHttpsRedirection();

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();
