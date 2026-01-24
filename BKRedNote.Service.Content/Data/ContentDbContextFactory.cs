using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;
using BKRedNote.Service.Content.Data; // 您的 DbContext 命名空间

namespace BKRedNote.Service.Content.Data
{
    public class ContentDbContextFactory : IDesignTimeDbContextFactory<ContentDbContext>
    {
        public ContentDbContext CreateDbContext(string[] args)
        {
            // 手动加载配置（与 Program.cs 类似，但独立）
            var basePath = Directory.GetCurrentDirectory();
            var configuration = new ConfigurationBuilder()
                .SetBasePath(basePath)
                .AddJsonFile("appsettings.json", optional: true)
                .AddJsonFile("appsettings.Development.json", optional: true)
                .AddEnvironmentVariables()
                .Build();

            var optionsBuilder = new DbContextOptionsBuilder<ContentDbContext>();

            // 连接字符串名称必须与 Program.cs 中的一致："content-db"
            var connectionString = configuration.GetConnectionString("content-db");
            if (string.IsNullOrEmpty(connectionString))
            {
                // 如果本地没有配置，fallback 到一个开发用连接字符串（匹配 Aspire 的 postgres）
                // Aspire 默认 postgres 容器地址：Host=localhost;Port=5432;Username=postgres;Password=your_password（查看 Aspire dashboard）
                connectionString = "Host=localhost;Port=5432;Database=content-db;Username=postgres;Password=your_aspire_postgres_password";
            }

            optionsBuilder.UseNpgsql(connectionString, npgsqlOptions =>
            {
                // 可选：指定迁移程序集（如果 migrations 在别的项目）
                // npgsqlOptions.MigrationsAssembly("BKRedNote.Service.Content");
            });

            // 开发环境开启详细日志（便于调试）
            optionsBuilder.EnableSensitiveDataLogging();
            optionsBuilder.EnableDetailedErrors();

            return new ContentDbContext(optionsBuilder.Options);
        }
    }
}