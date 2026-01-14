using BKRedNote.Service.Identity.Data;
using BKRedNote.Service.Identity.Services;
using BKRedNote.Service.Identity.Validators;
using FluentValidation;
using System.Text;
using BKRedNote.Shared.Extensions;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);

// 1. 基础配置
builder.AddServiceDefaults();
builder.Services.AddSnowflakeId(generatorId: 0); // 使用扩展方法即可，不需要再 AddSingleton IdGenerator

// 2. 数据库与缓存
builder.AddNpgsqlDbContext<IdentityDbContext>("identity-db");
builder.AddRedisDistributedCache("redis");

// 3. 注册业务服务
builder.Services.AddScoped<AuthService>();
builder.Services.AddValidatorsFromAssemblyContaining<RegisterRequestValidator>();

// 4. 配置 JWT 参数
// [建议] 统一从变量读取，确保配置一致
var jwtKey = builder.Configuration["Jwt:Key"]
             ?? throw new InvalidOperationException("Jwt:Key is missing");
var jwtIssuer = builder.Configuration["Jwt:Issuer"]
                ?? throw new InvalidOperationException("Jwt:Issuer is missing");
var jwtAudience = builder.Configuration["Jwt:Audience"]
                  ?? throw new InvalidOperationException("Jwt:Audience is missing");

// 5. [关键修改] 配置身份验证
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            // [修复] 使用正确的变量名
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),

            ValidateIssuer = false,
            ValidIssuer = jwtIssuer,

            ValidateAudience = false,
            ValidAudience = jwtAudience,

            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero // 消除 5 分钟默认偏移，方便调试过期
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

app.MapDefaultEndpoints();

// 6. 测试接口
app.MapGet("/api/health-check", () =>
{
    return Results.Ok(new { IsSuccess = true, Message = "Identity Service is Alive!", Code = 200 });
});

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
    await db.Database.EnsureCreatedAsync();
}

// 7. [关键修改] 中间件顺序
// app.UseHttpsRedirection(); 


app.UseAuthentication(); // [修复] 必须在 Authorization 之前调用！
app.UseAuthorization();

app.MapControllers();

app.Run();