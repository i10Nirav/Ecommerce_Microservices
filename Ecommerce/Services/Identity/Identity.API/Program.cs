using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using Shared.Contracts;

var builder = WebApplication.CreateBuilder(args);

var jwtKey = builder.Configuration["Jwt:Key"] ?? "super-secret-demo-key-change-me-1234567890";
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "Identity.API";

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "Identity API", Version = "v1" });
});

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy => policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
});

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();
app.UseCors();

// Demo in-memory user store (do NOT use plaintext passwords in production)
var demoUsers = new Dictionary<string, string>
{
    ["demo@shop.com"] = "Password123!",
    ["admin@shop.com"] = "Admin123!"
};

app.MapPost("/api/auth/login", (LoginRequestDto request) =>
{
    if (!demoUsers.TryGetValue(request.Email, out var password) || password != request.Password)
        return Results.Unauthorized();

    var expires = DateTime.UtcNow.AddHours(2);

    var claims = new[]
    {
        new Claim(JwtRegisteredClaimNames.Sub, request.Email),
        new Claim(JwtRegisteredClaimNames.Email, request.Email)
    };

    var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
    var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

    var token = new JwtSecurityToken(
        issuer: jwtIssuer,
        audience: jwtIssuer,
        claims: claims,
        expires: expires,
        signingCredentials: creds);

    var tokenString = new JwtSecurityTokenHandler().WriteToken(token);

    return Results.Ok(new TokenResponseDto(tokenString, expires));
});

app.MapGet("/health", () => Results.Ok(new { status = "Healthy", service = "Identity.API" }));

app.Run();
