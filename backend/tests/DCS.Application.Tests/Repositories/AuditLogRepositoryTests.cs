using DCS.Domain.Interfaces.Repositories;
using FluentAssertions;

namespace DCS.Application.Tests.Repositories;

/// <summary>
/// Verifies that IAuditLogRepository exposes only Add and Query operations —
/// no Update or Delete — enforcing immutability of the audit trail.
/// </summary>
public class AuditLogRepositoryTests
{
    [Fact]
    public void IAuditLogRepository_HasAddAsync()
    {
        var methods = typeof(IAuditLogRepository).GetMethods();
        methods.Should().Contain(m => m.Name == "AddAsync",
            because: "audit log entries must be writable");
    }

    [Fact]
    public void IAuditLogRepository_HasQueryAsync()
    {
        var methods = typeof(IAuditLogRepository).GetMethods();
        methods.Should().Contain(m => m.Name == "QueryAsync",
            because: "audit log must be queryable for compliance reporting");
    }

    [Fact]
    public void IAuditLogRepository_HasQueryForExportAsync()
    {
        var methods = typeof(IAuditLogRepository).GetMethods();
        methods.Should().Contain(m => m.Name == "QueryForExportAsync",
            because: "audit log export must be supported");
    }

    [Fact]
    public void IAuditLogRepository_DoesNotExposeUpdateMethod()
    {
        var methods = typeof(IAuditLogRepository).GetMethods();
        methods.Should().NotContain(
            m => m.Name.Contains("Update", StringComparison.OrdinalIgnoreCase),
            because: "audit log entries must be immutable — no updates allowed");
    }

    [Fact]
    public void IAuditLogRepository_DoesNotExposeDeleteMethod()
    {
        var methods = typeof(IAuditLogRepository).GetMethods();
        methods.Should().NotContain(
            m => m.Name.Contains("Delete", StringComparison.OrdinalIgnoreCase),
            because: "audit log entries must be immutable — no deletions allowed");
    }

    [Fact]
    public void IAuditLogRepository_DoesNotExposeRemoveMethod()
    {
        var methods = typeof(IAuditLogRepository).GetMethods();
        methods.Should().NotContain(
            m => m.Name.Contains("Remove", StringComparison.OrdinalIgnoreCase),
            because: "audit log entries must be immutable — no removal allowed");
    }

    [Fact]
    public void AuditLogEntry_HasNoPublicMutatingMethods()
    {
        var auditType = typeof(DCS.Domain.Entities.AuditLogEntry);

        // All public setters should be absent (private set or init)
        var properties = auditType.GetProperties();
        foreach (var prop in properties)
        {
            var setter = prop.GetSetMethod(nonPublic: false);
            setter.Should().BeNull(
                because: $"AuditLogEntry.{prop.Name} must not have a public setter (immutable entity)");
        }
    }
}
