namespace HttpClientDemo.Models;

/// <summary>
/// 转发请求参数
/// </summary>
public class ForwardRequest
{
    /// <summary>
    /// 目标 URL
    /// </summary>
    public string Url { get; set; } = string.Empty;

    /// <summary>
    /// HTTP 方法（GET/POST/PUT/DELETE 等），默认 GET
    /// </summary>
    public string Method { get; set; } = "GET";

    /// <summary>
    /// 请求头
    /// </summary>
    public Dictionary<string, string>? Headers { get; set; }

    /// <summary>
    /// 请求体（原始字符串，如 JSON）
    /// </summary>
    public string? Body { get; set; }

    /// <summary>
    /// 请求体的 Content-Type，默认 application/json；SOAP 用 text/xml; charset=utf-8
    /// </summary>
    public string? ContentType { get; set; }
}

/// <summary>
/// 转发响应结果
/// </summary>
public class ForwardResponse
{
    public int StatusCode { get; set; }
    public Dictionary<string, string> ResponseHeaders { get; set; } = new();
    public string? Content { get; set; }
}
