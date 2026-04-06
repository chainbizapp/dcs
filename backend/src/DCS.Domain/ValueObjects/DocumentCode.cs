using DCS.Domain.Exceptions;

namespace DCS.Domain.ValueObjects;

public sealed class DocumentCode : IEquatable<DocumentCode>
{
    public string Value { get; }

    public DocumentCode(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException("Document code cannot be empty.");

        if (value.Length > 100)
            throw new DomainException("Document code must not exceed 100 characters.");

        // Allow alphanumeric + hyphens + underscores
        if (!System.Text.RegularExpressions.Regex.IsMatch(value, @"^[A-Za-z0-9\-_]+$"))
            throw new DomainException("Document code may only contain letters, digits, hyphens, and underscores.");

        Value = value;
    }

    public bool Equals(DocumentCode? other) => other is not null && Value == other.Value;
    public override bool Equals(object? obj) => obj is DocumentCode dc && Equals(dc);
    public override int GetHashCode() => Value.GetHashCode(StringComparison.OrdinalIgnoreCase);
    public override string ToString() => Value;

    public static implicit operator string(DocumentCode code) => code.Value;
}
