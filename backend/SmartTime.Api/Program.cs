using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using SmartTime.Api.Data;
using SmartTime.Api.Services;

var builder = WebApplication.CreateBuilder(args);
var cfg = builder.Configuration;

// ----- Required deployment configuration -----
var connectionString = cfg.GetConnectionString("Default");
if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException("ConnectionStrings:Default must be configured.");
var jwt = cfg.GetSection("Jwt");
var jwtKey = jwt["Key"];
if (string.IsNullOrWhiteSpace(jwtKey) || jwtKey.Contains("CHANGE-THIS", StringComparison.OrdinalIgnoreCase)
    || Encoding.UTF8.GetByteCount(jwtKey) < 32)
    throw new InvalidOperationException("Jwt:Key must be a random secret of at least 32 bytes.");

// ----- Data layer: PostgreSQL via EF Core -----
builder.Services.AddDbContext<AppDbContext>(o => o.UseNpgsql(connectionString));

// ----- Application services -----
builder.Services.AddScoped<PasswordService>();
builder.Services.AddScoped<TokenService>();
builder.Services.AddScoped<WorkTimeService>();
builder.Services.AddScoped<NotificationService>();
builder.Services.AddSingleton<EmailService>();

// ----- Authentication (JWT) + server-side session checks -----
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
{
    o.MapInboundClaims = false;
    o.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true, ValidIssuer = jwt["Issuer"],
        ValidateAudience = true, ValidAudience = jwt["Audience"],
        ValidateIssuerSigningKey = true, IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt["Key"]!)),
        ValidateLifetime = true, ClockSkew = TimeSpan.FromMinutes(1),
        RoleClaimType = "role", NameClaimType = "email"
    };
    o.Events = new JwtBearerEvents
    {
        // Rejects tokens after logout, password change or account deactivation.
        OnTokenValidated = async ctx =>
        {
            var db = ctx.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
            var uid = ctx.Principal?.FindFirst("uid")?.Value;
            var sv = ctx.Principal?.FindFirst("sv")?.Value;
            if (!int.TryParse(uid, out var id)) { ctx.Fail("Invalid token."); return; }
            var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id);
            if (user == null || !user.IsActive || user.SessionVersion.ToString() != sv) ctx.Fail("Session has ended.");
        }
    };
});
builder.Services.AddAuthorization();

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
// FrontendUrl may include a GitHub Pages repository path for activation/reset links.
// CORS must allow the origin only (scheme + host + port), not the path.
var frontendUrl = cfg["FrontendUrl"] ?? "http://localhost:5173";
var frontendOrigin = new Uri(frontendUrl).GetLeftPart(UriPartial.Authority);
builder.Services.AddCors(o => o.AddPolicy("web", p =>
    p.WithOrigins(frontendOrigin).AllowAnyHeader().AllowAnyMethod()));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// ----- Create the database and load demo data on first run -----
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.EnsureCreatedAsync();
    if (cfg.GetValue("Seed:DemoData", true))
    {
        var pw = scope.ServiceProvider.GetRequiredService<PasswordService>();
        await SeedData.RunAsync(db, pw, cfg["Seed:DemoPassword"] ?? "Password@123");
    }
    await SeedData.EnsureInternalProjectAsync(db);
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("web");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/api/health", () => Results.Ok(new { status = "ok" }));

app.Run();
