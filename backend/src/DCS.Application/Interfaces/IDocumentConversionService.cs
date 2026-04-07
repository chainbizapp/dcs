namespace DCS.Application.Interfaces;

/// <summary>
/// Converts an uploaded source document (e.g. .docx) into an immutable review copy (PDF).
/// Implementations are provided by the Infrastructure layer (e.g. Gotenberg).
/// </summary>
public interface IDocumentConversionService
{
    /// <summary>
    /// Converts the supplied stream to PDF and returns the PDF as a new stream.
    /// The caller is responsible for disposing both streams.
    /// </summary>
    Task<Stream> ConvertToPdfAsync(Stream sourceStream, string sourceFileName, CancellationToken ct = default);
}
