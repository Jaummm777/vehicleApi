using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using VehicleApi.DTOs;
using VehicleApi.Models;
using VehicleApi.Services;

var builder = WebApplication.CreateBuilder(args);

// Pegando chave JWT
var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("Jwt:Key não configurada no appsettings.json.");

var key = Encoding.ASCII.GetBytes(jwtKey);

// Autenticação JWT
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(key)
        };
    });

// Autorização
builder.Services.AddAuthorization();

// Swagger + Bearer Auth
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Vehicle API", Version = "v1" });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Digite: Bearer {seu_token}"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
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

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

app.UseAuthentication();
app.UseAuthorization();

// Banco em memória
var vehicles = new List<Vehicle>();

// LOGIN (gera token)
app.MapPost("/login", (LoginRequest req) =>
{
    if (req.Username == "admin" && req.Password == "123")
    {
        var token = TokenService.GenerateToken(req.Username, jwtKey);
        return Results.Ok(new { token });
    }

    return Results.Unauthorized();
});

// GET livre
app.MapGet("/vehicles", () => Results.Ok(vehicles));

// POST protegida (Administrador)
app.MapPost("/vehicles", (Vehicle v) =>
{
    v.Id = vehicles.Count + 1;
    vehicles.Add(v);
    return Results.Created($"/vehicles/{v.Id}", v);
}).RequireAuthorization(policy => policy.RequireRole("Admin"));

// DELETE protegida (Administrador)
app.MapDelete("/vehicles/{id}", (int id) =>
{
    var v = vehicles.FirstOrDefault(x => x.Id == id);
    if (v is null) return Results.NotFound();
    vehicles.Remove(v);
    return Results.Ok();
}).RequireAuthorization(policy => policy.RequireRole("Admin"));

app.Run();
