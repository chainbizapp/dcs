namespace DCS.Api.Authorization;

/// <summary>Named authorization policy constants used across all controllers.</summary>
public static class Policies
{
    public const string CanCreateDocument   = "CanCreateDocument";
    public const string CanEditDocument     = "CanEditDocument";
    public const string CanDeleteDocument   = "CanDeleteDocument";
    public const string CanUploadVersion    = "CanUploadVersion";
    public const string CanSubmitForReview  = "CanSubmitForReview";
    public const string CanReview           = "CanReview";
    public const string CanApprove          = "CanApprove";
    public const string CanMarkEffective    = "CanMarkEffective";
    public const string CanMarkObsolete     = "CanMarkObsolete";
    public const string CanViewAuditLog     = "CanViewAuditLog";
    public const string CanExportAuditLog   = "CanExportAuditLog";
    public const string CanManageAdmin      = "CanManageAdmin";
    public const string CanManageUsers      = "CanManageUsers";
}
