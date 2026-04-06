using DCS.Domain.Exceptions;

namespace DCS.Domain.ValueObjects;

/// <summary>
/// Ordered hierarchy: Public(0) &lt; Internal(1) &lt; Confidential(2) &lt; Restricted(3)
/// </summary>
public sealed class ConfidentialityLevel : IEquatable<ConfidentialityLevel>, IComparable<ConfidentialityLevel>
{
    public static readonly ConfidentialityLevel Public       = new("public",       0);
    public static readonly ConfidentialityLevel Internal     = new("internal",     1);
    public static readonly ConfidentialityLevel Confidential = new("confidential", 2);
    public static readonly ConfidentialityLevel Restricted   = new("restricted",   3);

    private static readonly Dictionary<string, ConfidentialityLevel> _known = new(StringComparer.OrdinalIgnoreCase)
    {
        [Public.Value]       = Public,
        [Internal.Value]     = Internal,
        [Confidential.Value] = Confidential,
        [Restricted.Value]   = Restricted,
    };

    public string Value { get; }
    public int Rank { get; }

    private ConfidentialityLevel(string value, int rank)
    {
        Value = value;
        Rank  = rank;
    }

    public static ConfidentialityLevel From(string value)
    {
        if (_known.TryGetValue(value, out var level)) return level;
        throw new DomainException($"Unknown confidentiality level: '{value}'. Valid values: {string.Join(", ", _known.Keys)}");
    }

    /// <summary>Returns true if this level is accessible to a user whose max level is <paramref name="userMaxLevel"/>.</summary>
    public bool IsAccessibleTo(ConfidentialityLevel userMaxLevel) => Rank <= userMaxLevel.Rank;

    public bool Equals(ConfidentialityLevel? other) => other is not null && Rank == other.Rank;
    public override bool Equals(object? obj) => obj is ConfidentialityLevel c && Equals(c);
    public override int GetHashCode() => Rank;
    public override string ToString() => Value;

    public int CompareTo(ConfidentialityLevel? other) => other is null ? 1 : Rank.CompareTo(other.Rank);

    public static implicit operator string(ConfidentialityLevel c) => c.Value;
}
