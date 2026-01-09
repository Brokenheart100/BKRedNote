using Amazon.S3;
using Amazon.S3.Model;
using BKRedNote.Shared.Models; // 如果用了 Result<T>
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.StaticFiles;

namespace BKRedNote.Service.Content.Controllers;

[ApiController]
[Route("api/file")]
public class FileController : ControllerBase
{
    private readonly IAmazonS3 _s3Client;
    // 建议从配置读取 Bucket Name，这里演示暂时写死或常量
    private const string BUCKET_NAME = "rednote-files";
    private readonly FileExtensionContentTypeProvider _contentTypeProvider;

    public FileController(IAmazonS3 s3Client)
    {
        _s3Client = s3Client;
        _contentTypeProvider = new FileExtensionContentTypeProvider();
    }

    /// <summary>
    /// 代理下载/预览图片
    /// 路由支持包含斜杠的路径，例如: api/file/image/2026/01/01/xxx.jpg
    /// </summary>
    [HttpGet("image/{*key}")]
    [AllowAnonymous] // 图片通常允许公开访问，如果是私有图需去掉此行并鉴权
    [ResponseCache(Duration = 86400, Location = ResponseCacheLocation.Client)] // [企业级] 客户端缓存1天
    public async Task<IActionResult> GetImage(string key)
    {
        if (string.IsNullOrEmpty(key)) return BadRequest("File key is required");

        try
        {
            var request = new GetObjectRequest
            {
                BucketName = BUCKET_NAME,
                Key = key
            };

            // 1. 获取 S3 对象 (此时只获取了元数据，流还没开始读)
            var response = await _s3Client.GetObjectAsync(request);

            // 2. 确定 Content-Type
            if (!_contentTypeProvider.TryGetContentType(key, out var contentType))
            {
                contentType = "application/octet-stream";
            }

            // 3. [关键] 返回文件流 (FileStreamResult)
            // ASP.NET Core 会自动处理流的复制，不会占用大量服务器内存
            return File(response.ResponseStream, contentType, enableRangeProcessing: true);
        }
        catch (AmazonS3Exception ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return NotFound("Image not found");
        }
        catch (Exception ex)
        {
            // 记录日志...
            return StatusCode(500, "Error retrieving file");
        }
    }
}