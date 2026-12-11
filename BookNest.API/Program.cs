using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Threading.RateLimiting;
using BookNest.Api;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;
var signingKey = config["Jwt:Key"];
if (string.IsNullOrEmpty(signingKey) && builder.Environment.IsDevelopment())
    signingKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
if (signingKey is null || Encoding.UTF8.GetByteCount(signingKey) < 32)
    throw new InvalidOperationException("Configure Jwt:Key with at least 32 bytes.");
var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey));
builder.Services.AddSingleton(key);
builder.Services.AddDbContext<Database>(options => options.UseSqlServer(config.GetConnectionString("BookNest")));
builder.Services.AddIdentityCore<User>(options =>
{
    options.Password.RequiredLength = 10;
    options.Lockout.MaxFailedAccessAttempts = 5;
}).AddRoles<IdentityRole>().AddEntityFrameworkStores<Database>().AddSignInManager();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.MapInboundClaims = false;
    options.TokenValidationParameters = new()
    {
        ValidateIssuer = true, ValidIssuer = "BookNest.API",
        ValidateAudience = true, ValidAudience = "BookNest",
        ValidateLifetime = true, ValidateIssuerSigningKey = true, IssuerSigningKey = key,
        NameClaimType = "name", RoleClaimType = "role", ClockSkew = TimeSpan.FromSeconds(15)
    };
    options.Events = new()
    {
        OnTokenValidated = async context =>
        {
            var users = context.HttpContext.RequestServices.GetRequiredService<UserManager<User>>();
            var id = context.Principal?.FindFirstValue("sub");
            var user = id is null ? null : await users.FindByIdAsync(id);
            if (user is null || !user.IsActive || user.SecurityStamp != context.Principal?.FindFirstValue("stamp"))
                context.Fail("Session is no longer valid.");
        }
    };
});
builder.Services.AddAuthorization();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = 429;
    options.AddPolicy("login", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 20, Window = TimeSpan.FromMinutes(1) }));
});
builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiErrors>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new() { Title = "BookNest API", Version = "v1" });
    options.AddSecurityDefinition("Bearer", new() { Type = SecuritySchemeType.Http, Scheme = "bearer", BearerFormat = "JWT" });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        [new() { Reference = new() { Type = ReferenceType.SecurityScheme, Id = "Bearer" } }] = Array.Empty<string>()
    });
});
builder.Services.AddSingleton<LibraryClock>();
builder.Services.AddSingleton<IFineService, FineService>();
builder.Services.AddSingleton<IEmailService, SmtpEmailService>();
builder.Services.AddScoped<Circulation>();
builder.Services.AddScoped<LibraryQueries>();
builder.Services.AddScoped<Members>();
builder.Services.AddScoped<Catalogue>();
builder.Services.AddScoped<ReportService>();
builder.Services.AddScoped<Recommendations>();
builder.Services.AddScoped<RazorpayPayments>();
builder.Services.AddHttpClient("Groq", client => client.Timeout = TimeSpan.FromSeconds(12));
builder.Services.AddHttpClient("Razorpay", client => client.Timeout = TimeSpan.FromSeconds(15));
if (config.GetValue<bool>("RabbitMq:Enabled")) builder.Services.AddHostedService<OutboxPublisher>();
var app = builder.Build();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else app.UseHsts();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseHttpsRedirection();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/health/live", () => Results.Ok(new { status = "live" }));
app.MapGet("/health/ready", async (Database db, CancellationToken ct) =>
    await db.Database.CanConnectAsync(ct) ? Results.Ok(new { status = "ready" }) : Results.StatusCode(503));
if (args.Contains("--init-db") || (app.Environment.IsDevelopment() && config.GetValue<bool>("Database:AutoInitialize")))
{
    await using var scope = app.Services.CreateAsyncScope();
    await Seed.Initialize(scope.ServiceProvider, app.Environment.IsDevelopment() && config.GetValue<bool>("Database:DemoData"));
    if (args.Contains("--init-db")) return;
}
await app.RunAsync();

public partial class Program { }
