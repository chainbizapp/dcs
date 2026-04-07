using DCS.Application.Interfaces;
using Microsoft.Extensions.Logging;

namespace DCS.Infrastructure.Services;

/// <summary>
/// Converts documents to PDF using the Gotenberg microservice (https://gotenberg.dev).
/// Gotenberg wraps LibreOffice headless and exposes a REST API.
/// Docker image: gotenberg/gotenberg:8
/// </summary>
public class GotenbergConversionService : IDocumentConversionService
{
    private readonly HttpClient _http;
    private readonly ILogger<GotenbergConversionService> _logger;

    public GotenbergConversionService(HttpClient http, ILogger<GotenbergConversionService> logger)
    {
        _http   = http;
        _logger = logger;
    }

    public async Task<Stream> ConvertToPdfAsync(Stream sourceStream, string sourceFileName, CancellationToken ct = default)
    {
        // Gotenberg v8 LibreOffice endpoint
        const string endpoint = "/forms/libreoffice/convert";

        // Copy stream into a byte array so we can build the multipart content
        // (the source stream may not be seekable after being read from storage)
        using var buffer = new MemoryStream();
        await sourceStream.CopyToAsync(buffer, ct);
        buffer.Position = 0;

        using var form = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(buffer.ToArray());
        fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(
            MimeTypeFor(sourceFileName));
        form.Add(fileContent, "files", sourceFileName);

        _logger.LogInformation("Converting {FileName} to PDF via Gotenberg", sourceFileName);

        var response = await _http.PostAsync(endpoint, form, ct);

        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            throw new InvalidOperationException(
                $"Gotenberg conversion failed ({(int)response.StatusCode}): {body}");
        }

        // Return PDF as a seekable MemoryStream
        var result = new MemoryStream();
        await response.Content.CopyToAsync(result, ct);
        result.Position = 0;
        return result;
    }

    private static string MimeTypeFor(string fileName) =>
        Path.GetExtension(fileName).ToLowerInvariant() switch
        {
            ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            ".doc"  => "application/msword",
            ".odt"  => "application/vnd.oasis.opendocument.text",
            ".rtf"  => "application/rtf",
            _       => "application/octet-stream",
        };
}
