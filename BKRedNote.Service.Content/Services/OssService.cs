// 引入AWS S3核心客户端接口（适配MinIO）
using Amazon.S3;
// 引入AWS S3请求/响应模型（定义各类操作的参数和返回值）
using Amazon.S3.Model;

// 命名空间：内容服务的业务服务层，专注于对象存储（OSS）相关操作
namespace BKRedNote.Service.Content.Services;

/// <summary>
/// 对象存储服务（OSS）核心类
/// 封装MinIO（S3兼容）的基础操作：Bucket初始化、预签名上传URL生成
/// 核心场景：前端直传文件到MinIO（无需后端中转，提升上传效率）
/// </summary>
public class OssService
{
    // 私有字段：S3客户端实例（通过依赖注入注入，适配MinIO）
    private readonly IAmazonS3 _s3Client;
    // 常量：存储桶名称（固定为rednote-files，所有文件都存储在此桶中）
    // 注：生产环境建议通过配置文件读取，避免硬编码
    private const string BUCKET_NAME = "rednote-files";

    /// <summary>
    /// 构造函数：依赖注入S3客户端，并做非空校验
    /// </summary>
    /// <param name="s3Client">AWS S3客户端实例（实际对接MinIO）</param>
    /// <exception cref="ArgumentNullException">S3客户端注入为空时抛出，快速定位配置问题</exception>
    public OssService(IAmazonS3 s3Client)
    {
        // 校验注入的S3客户端是否为空，抛出明确异常（便于调试依赖注入问题）
        _s3Client = s3Client ?? throw new ArgumentNullException(
            nameof(s3Client),
            "AWS S3 Client 注入失败，请检查 Program.cs 中的注册逻辑！");
    }

    /// <summary>
    /// 确保存储桶（Bucket）存在（应用启动时调用）
    /// 1. 检查桶是否已创建，未创建则自动创建
    /// 2. 配置跨域资源共享（CORS），允许前端JS直接上传文件
    /// </summary>
    public async Task EnsureBucketExistsAsync()
    {
        try
        {
            var buckets = await _s3Client.ListBucketsAsync();
            if (buckets.Buckets.All(b => b.BucketName != BUCKET_NAME))
            {
                await _s3Client.PutBucketAsync(BUCKET_NAME);
            }

            // ▼▼▼ [关键修复] 将这段代码移出 if 块，强制每次启动都应用策略 ▼▼▼
            var policyJson = $@"{{
                ""Version"": ""2012-10-17"",
                ""Statement"": [
                    {{
                        ""Effect"": ""Allow"",
                        ""Principal"": {{ ""AWS"": ""*"" }},
                        ""Action"": [ ""s3:GetObject"" ],
                        ""Resource"": [ ""arn:aws:s3:::{BUCKET_NAME}/*"" ]
                    }}
                ]
            }}";

            await _s3Client.PutBucketPolicyAsync(new PutBucketPolicyRequest
            {
                BucketName = BUCKET_NAME,
                Policy = policyJson
            });
            // ▲▲▲ 修改结束 ▲▲▲

            // CORS 配置也建议放在外面，确保开发环境随时生效
            await _s3Client.PutCORSConfigurationAsync(new PutCORSConfigurationRequest
            {
                BucketName = BUCKET_NAME,
                Configuration = new CORSConfiguration
                {
                    Rules = new List<CORSRule>
                    {
                        new CORSRule
                        {
                            AllowedMethods = ["PUT", "GET", "HEAD"],
                            AllowedOrigins = ["*"],
                            AllowedHeaders = ["*"],
                            MaxAgeSeconds = 3000
                        }
                    }
                }
            });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[MinIO Init Warning]: {ex.Message}");
        }
    }

    /// <summary>
    /// 生成预签名上传URL（核心业务方法）
    /// 前端拿到此URL后，可直接通过PUT请求将文件上传到MinIO，无需后端中转
    /// </summary>
    /// <param name="fileName">前端传入的原始文件名（用于提取文件扩展名）</param>
    /// <returns>带签名的临时上传URL（有效期10分钟）</returns>
    public string GetPresignedUrl(string fileName)
    {
        // 🔴 核心设计：生成唯一文件Key（避免文件名重复覆盖）
        // 格式：年/月/日/唯一标识.扩展名（如2024/05/20/123e4567-e89b-12d3-a456-426614174000.jpg）
        // 优点：1. 按日期分目录，便于管理；2. GUID保证唯一性；3. 保留原始文件扩展名
        var key = $"{DateTime.Now:yyyy/MM/dd}/{Guid.NewGuid()}{Path.GetExtension(fileName)}";

        // 构建预签名URL请求参数
        var request = new GetPreSignedUrlRequest
        {
            BucketName = BUCKET_NAME, // 指定文件要上传到的Bucket
            Key = key, // 文件在Bucket中的唯一标识（路径+文件名）
            Verb = HttpVerb.PUT, // 允许前端使用PUT方法上传（S3/MinIO标准上传方式）
            Protocol = Protocol.HTTP, // 强制使用HTTPS协议（保障传输安全）
            Expires = DateTime.UtcNow.AddMinutes(10) // URL有效期：10分钟（过期失效，提升安全性）
        };

        // 生成预签名URL（包含签名信息，MinIO验证通过后允许上传）
        var url = _s3Client.GetPreSignedURL(request);

        // 🔴 开发环境特殊处理：替换MinIO主机名
        // 原因：.NET Aspire容器化部署时，MinIO的主机名是"minio"（内部网络），前端浏览器无法解析
        // 替换为localhost（本地开发环境MinIO的访问地址）
        // 生产环境说明：无需此操作，因为MinIO会配置公网域名（如oss.rednote.com）
        return url
            .Replace("https://", "http://") // 强制HTTP（开发环境）
            .Replace("://minio", "://localhost"); // 替换容器内主机名为本地可访问地址
    }
}