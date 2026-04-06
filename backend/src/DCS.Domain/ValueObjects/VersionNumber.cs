using DCS.Domain.Exceptions;

namespace DCS.Domain.ValueObjects;

public sealed class VersionNumber : IEquatable<VersionNumber>, IComparable<VersionNumber>
{
    public int Major { get; }
    public int Minor { get; }

    public VersionNumber(int major, int minor)
    {
        if (major < 1) throw new DomainException("Version major must be at least 1.");
        if (minor < 0) throw new DomainException("Version minor must be non-negative.");

        Major = major;
        Minor = minor;
    }

    public static VersionNumber Initial => new(1, 0);

    public VersionNumber IncrementMinor() => new(Major, Minor + 1);
    public VersionNumber IncrementMajor() => new(Major + 1, 0);

    public bool Equals(VersionNumber? other) =>
        other is not null && Major == other.Major && Minor == other.Minor;

    public override bool Equals(object? obj) => obj is VersionNumber v && Equals(v);
    public override int GetHashCode() => HashCode.Combine(Major, Minor);
    public override string ToString() => $"{Major}.{Minor}";

    public int CompareTo(VersionNumber? other)
    {
        if (other is null) return 1;
        var majorCmp = Major.CompareTo(other.Major);
        return majorCmp != 0 ? majorCmp : Minor.CompareTo(other.Minor);
    }

    public static bool operator >(VersionNumber a, VersionNumber b) => a.CompareTo(b) > 0;
    public static bool operator <(VersionNumber a, VersionNumber b) => a.CompareTo(b) < 0;
    public static bool operator >=(VersionNumber a, VersionNumber b) => a.CompareTo(b) >= 0;
    public static bool operator <=(VersionNumber a, VersionNumber b) => a.CompareTo(b) <= 0;
}
