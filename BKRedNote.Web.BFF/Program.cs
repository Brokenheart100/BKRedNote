using BKRedNote.Shared.Converters;
using BKRedNote.Web.BFF.Apis;
using Refit;
using ServiceDefaults;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();


var refitSettings = new RefitSettings
{
    ContentSerializer = new SystemTextJsonContentSerializer(new JsonSerializerOptions
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase, // 保持驼峰
        PropertyNameCaseInsensitive = true,                // 忽略大小写
        Converters = { new StringLongConverter() }         // [关键] 添加这个转换器！
    })
};

// 1. 注册 Content API
// 2. [修改] 注册 Content API (传入 refitSettings)
builder.Services
    .AddRefitClient<IContentApi>(refitSettings) // <--- 传入设置
    .ConfigureHttpClient(c =>
    {
        c.BaseAddress = new Uri("http://content-svc");
        c.DefaultRequestVersion = System.Net.HttpVersion.Version11;
        c.DefaultVersionPolicy = HttpVersionPolicy.RequestVersionOrLower;
    });

// 3. [修改] 注册 Social API (同样传入 refitSettings)
builder.Services
    .AddRefitClient<ISocialApi>(refitSettings) // <--- 传入设置
    .ConfigureHttpClient(c =>
    {
        c.BaseAddress = new Uri("http://social-svc");
        c.DefaultRequestVersion = System.Net.HttpVersion.Version11;
        c.DefaultVersionPolicy = HttpVersionPolicy.RequestVersionOrLower;
    });


builder.Services.AddRefitClient<ISearchApi>(refitSettings) // <--- [关键] 传入配置
    .ConfigureHttpClient(c =>
    {
        c.BaseAddress = new Uri("http://search-svc");
        c.DefaultRequestVersion = System.Net.HttpVersion.Version11;
        c.DefaultVersionPolicy = HttpVersionPolicy.RequestVersionOrLower;
    });

builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

app.MapDefaultEndpoints();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

//app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
