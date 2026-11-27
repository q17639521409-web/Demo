using System.Net.Http.Headers;
using System.Text;
using HttpClientDemo.Models;
using Microsoft.AspNetCore.Mvc;

namespace HttpClientDemo.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ForwardController(IHttpClientFactory httpClientFactory, ILogger<ForwardController> logger) : ControllerBase
{
    /// <summary>
    /// 向指定 URL 发送 HTTP 请求（GET/POST/PUT/DELETE...）
    /// </summary>
    [HttpPost("send")]
    public async Task<ActionResult<ForwardResponse>> Send([FromBody] ForwardRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Url) ||
            !Uri.TryCreate(request.Url, UriKind.Absolute, out var targetUri) ||
            (targetUri.Scheme != Uri.UriSchemeHttp && targetUri.Scheme != Uri.UriSchemeHttps))
        {
            return BadRequest("Url 无效，必须是 http:// 或 https:// 开头的绝对地址");
        }

        var client = httpClientFactory.CreateClient();

        using var httpRequest = new HttpRequestMessage(
            new HttpMethod(request.Method.ToUpperInvariant()), targetUri);

        // Content-Type 优先取 headers 里的，其次取 contentType 字段，默认 application/json
        string? contentType = request.ContentType;
        if (request.Headers != null)
        {
            foreach (var (key, value) in request.Headers)
            {
                // Content-Type 属于内容头，不能放到请求头，单独处理
                if (key.Equals("Content-Type", StringComparison.OrdinalIgnoreCase))
                {
                    contentType = value;
                    continue;
                }
                httpRequest.Headers.TryAddWithoutValidation(key, value);
            }
        }

        if (!string.IsNullOrEmpty(request.Body) &&
            httpRequest.Method != HttpMethod.Get &&
            httpRequest.Method != HttpMethod.Head)
        {
            var content = new StringContent(request.Body, Encoding.UTF8);
            // 用 Parse 设置完整的 Content-Type，避免 StringContent 重复追加 charset
            content.Headers.ContentType = MediaTypeHeaderValue.Parse(
                string.IsNullOrWhiteSpace(contentType) ? "application/json" : contentType);
            httpRequest.Content = content;
        }

        try
        {
            logger.LogInformation("转发请求: {Method} {Url}", httpRequest.Method, request.Url);

            using var response = await client.SendAsync(httpRequest);

            var result = new ForwardResponse
            {
                StatusCode = (int)response.StatusCode,
                Content = await response.Content.ReadAsStringAsync()
            };

            foreach (var (key, values) in response.Headers)
            {
                result.ResponseHeaders[key] = string.Join(", ", values);
            }
            foreach (var (key, values) in response.Content.Headers)
            {
                result.ResponseHeaders[key] = string.Join(", ", values);
            }

            return Ok(result);
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "请求目标 URL 失败: {Url}", request.Url);
            return StatusCode(502, $"请求目标 URL 失败: {ex.Message}");
        }
        catch (TaskCanceledException)
        {
            return StatusCode(504, "请求目标 URL 超时");
        }
    }

    /// <summary>
    /// 快捷方式：GET 请求指定 URL
    /// </summary>
    [HttpGet("get")]
    public async Task<ActionResult<ForwardResponse>> Get([FromQuery] string url)
    {
        return await Send(new ForwardRequest { Url = url, Method = "GET" });
    }
}
