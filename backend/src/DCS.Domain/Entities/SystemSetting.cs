namespace DCS.Domain.Entities;

public class SystemSetting
{
    public string Key { get; private set; } = default!;
    public string Value { get; private set; } = default!;
    public string? Description { get; private set; }
    public Guid? UpdatedBy { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private SystemSetting() { }

    public static SystemSetting Create(string key, string value, string? description = null)
    {
        return new SystemSetting
        {
            Key         = key,
            Value       = value,
            Description = description,
            UpdatedAt   = DateTimeOffset.UtcNow,
        };
    }

    public void Update(string value, Guid updatedBy)
    {
        Value     = value;
        UpdatedBy = updatedBy;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
