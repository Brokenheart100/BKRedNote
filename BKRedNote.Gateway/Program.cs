using BKRedNote.Gateway.Middleware;
using IdGen;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using ServiceDefaults;
using System.Text;
using System.Threading.RateLimiting;
using BKRedNote.Shared.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();


builder.Services.AddSingleton<IIdGenerator<long>>(_ => new IdGenerator(0));

// 2. ע�� YARP
builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"))
    .AddServiceDiscoveryDestinationResolver()
    .ConfigureHttpClient((context, handler) =>
    {
        handler.SslOptions.RemoteCertificateValidationCallback = (sender, cert, chain, sslPolicyErrors) => true;
    });

var jwtKey = builder.Configuration["Jwt:Key"] ?? throw new InvalidOperationException("Jwt:Key is missing in Gateway");
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Authority = builder.Configuration["IdentityUrl"]; 
        options.RequireHttpsMetadata = false; 
        options.TokenValidationParameters = new Microsoft.IdentityModel.Tokens.TokenValidationParameters
        {
            ValidateAudience = false, // ����ʾ
            ValidateIssuer = false,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ClockSkew = TimeSpan.Zero
        };
    });

// �����Ȩ����
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("Authenticated", policy => policy.RequireAuthenticatedUser());
});

// 4. �������� (Fixed Window ʾ��)
builder.Services.AddRateLimiter(options =>
{
    options.AddFixedWindowLimiter("FixedWindowPolicy", opt =>
    {
        opt.PermitLimit = 100; // ÿ�������� 100 ������
        opt.Window = TimeSpan.FromSeconds(10); // ���ڴ�С 10��
        opt.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        opt.QueueLimit = 5;
    });
});

// 5. ���� CORS (����ǰ�˿���)
builder.Services.AddCors(options =>
{
    // 使用 DefaultPolicy，这样下面 UseCors() 不需要传名字
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()   // 允许 http://localhost:任意端口
            .AllowAnyHeader()   // 允许 Authorization 头
            .AllowAnyMethod();  // 允许 POST, GET, OPTIONS 等
        // 注意：使用了 AllowAnyOrigin 就不能用 AllowCredentials，否则浏览器会报错
        // 我们的 Token 是放在 Header 里的，不需要 Credentials (Cookie) 也能工作
    });
});


builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

app.MapDefaultEndpoints();


if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}


// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

//app.UseHttpsRedirection();

// 2. 跨域
app.UseCors();

// 3. 鉴权 (Authentication) -> 这里的 User 对象会被填充
app.UseAuthentication();

// 4. 自定义中间件：提取 User 并注入 Header (Must be after UseAuthentication)
app.UseMiddleware<UserContextMiddleware>();

// 5. 授权 (Authorization) -> 检查 Policy
app.UseAuthorization();

// 6. 限流
app.UseRateLimiter();

// 7. YARP 反向代理中间件
app.MapReverseProxy();


app.MapControllers();

app.Run();
