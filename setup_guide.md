# Local Development Setup Guide

This guide contains the finalized steps to get the **Document Control System (DCS)** running locally with Microsoft Entra ID (Azure AD) and PostgreSQL.

---

## Prerequisites

| Tool | version | Install |
|------|-------------|---------|
| .NET SDK | 8.x | https://dotnet.microsoft.com/download |
| Node.js | 20+ | https://nodejs.org |
| Docker | Desktop/Colima | Required for PostgreSQL container |

---

## Step 1 — Microsoft Entra ID (Azure AD)

The system uses **JWT-based authentication**. You need to configure your App Registration in the [Azure Portal](https://portal.azure.com):

### 1. App Registration
- **Name**: `DCS-Local-Dev`
- **Supported account types**: `Accounts in this organizational directory only` (Single tenant).
- **Register**.

### 2. Authentication (Platform Settings)
- **Add a platform** → **Single-page application (SPA)**.
- **Redirect URI**: `http://localhost:3000`.
- **Implicit grant and hybrid flows**: Ensure **Access tokens** and **ID tokens** are both checked.
- **Configure/Save**.

### 3. Expose an API (Scope definition)
- **Application ID URI**: Click **Set** (usually `api://<YOUR_CLIENT_ID>`).
- **Add a scope**: 
  - **Scope name**: `access_as_user`
  - **Who can consent**: `Admins and users`
  - **Display name**: `Access DCS API as user`
- **Add scope**.

### 4. API Permissions (Link Scope)
- **Add a permission** → **My APIs** → Select your app.
- **Delegated permissions** → Check `access_as_user`.
- **Add permissions**.
- **Grant admin consent** for your organization (Required to avoid login popups).

---

## Step 2 — Backend Configuration

Edit `backend/src/DCS.Api/appsettings.Development.json`:

```json
{
  "AzureAd": {
    "Instance": "https://login.microsoftonline.com/",
    "TenantId": "<YOUR_TENANT_ID>",
    "ClientId": "<YOUR_CLIENT_ID>",
    "Audience": "api://<YOUR_CLIENT_ID>"
  },
  "ConnectionStrings": {
    "Default": "Host=localhost;Port=5432;Database=dcs_dev;Username=dcs_user;Password=changeme"
  }
}
```

---

## Step 3 — Frontend Configuration

Edit `frontend/.env.local`:

```dotenv
NEXT_PUBLIC_API_URL=http://localhost:5000
NEXT_PUBLIC_ENTRA_CLIENT_ID=<YOUR_CLIENT_ID>
NEXT_PUBLIC_ENTRA_TENANT_ID=<YOUR_TENANT_ID>
NEXT_PUBLIC_ENTRA_REDIRECT_URI=http://localhost:3000
NEXT_PUBLIC_ENTRA_API_SCOPE=api://<YOUR_CLIENT_ID>/access_as_user
```

---

## Step 4 — Database Roles & Permissions

Upon your first login, the backend will auto-provision your user record in the database. However, you will have **no permissions (403 Forbidden)** until a role is assigned.

### Assigning Admin Role (One-time)

After logging in for the first time, run this command to give yourself full access:

```bash
docker exec -it my-postgres psql -U postgres -d dcs_dev -c "
INSERT INTO user_roles (user_id, role_id, assigned_by, assigned_at)
SELECT u.id, r.id, '00000000-0000-0000-0000-000000000000', NOW()
FROM users u, roles r
WHERE r.name = 'System Administrator'
  AND u.display_name = 'BizApp-Chain'
ON CONFLICT DO NOTHING;
"
```

---

## Step 5 — Category Setup

Before you can create documents, at least one **Category** must exist in the database. You can create a "General" category with this command:

```bash
docker exec -it my-postgres psql -U postgres -d dcs_dev -c "
INSERT INTO document_categories (id, name, description, created_at, created_by)
SELECT gen_random_uuid(), 'General', 'General purpose documents', NOW(), u.id
FROM users u WHERE u.display_name = 'BizApp-Chain'
LIMIT 1
ON CONFLICT DO NOTHING;
"
```

---

## Step 6 — Running the Environment

Use the provided script to start both the backend and frontend simultaneously:

```bash
chmod +x start_dev.sh
./start_dev.sh
```

---

## Troubleshooting "Gotchas"

| Issue | Resolution |
|---|---|
| **403 Forbidden** | Your user exists in the DB but has no roles. See Step 4. |
| **401 Unauthorized** | The token is likely invalid or missing dots (`Bearer undefined`). Check `msal-config.ts`. |
| **500 Internal Error** | Check backend logs. If it's a `foreign key violation` on `owner_id`, verify the `CurrentUserService.cs` mapping logic. |
| **CORS Errors** | Ensure `UseCors` is called **before** `UseAuthentication` in `Program.cs`. |
