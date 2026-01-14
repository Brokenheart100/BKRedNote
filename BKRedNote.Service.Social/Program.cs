using System.Text;
using BKRedNote.Service.Social.Data;
using BKRedNote.Service.Social.Services;
using BKRedNote.Service.Social.Workers;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using ServiceDefaults;
using Wolverine;
using Wolverine.Http;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.AddNpgsqlDbContext<SocialDbContext>("social-db");
builder.AddRedisClient("redis");


builder.Services.AddSingleton<InteractionRepository>();
builder.Services.AddHostedService<InteractionSyncWorker>();

var jwtKey = builder.Configuration["Jwt:Key"] ?? throw new Exception("Jwt Key Missing");
var jwtIssuer = builder.Configuration["Jwt:Issuer"];

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ValidateIssuer = false,
            ValidIssuer = jwtIssuer,
            ValidateAudience = false,
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization();

builder.Services.AddWolverineHttp();
builder.Host.UseWolverine();

builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

app.MapDefaultEndpoints();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<SocialDbContext>().Database.EnsureCreatedAsync();
}


app.UseAuthentication();
app.UseAuthorization();

app.MapWolverineEndpoints();

app.MapControllers();

app.Run();
