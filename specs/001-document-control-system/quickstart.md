# Quickstart: Document Control System

**Prerequisites**: Docker Desktop, .NET 8 SDK, Node 20+, an Azure App Registration (Entra ID)

---

## 1. Clone & Configure

```bash
git clone <repo-url>
cd document-control-system
cp backend/.env.example backend/.env
cp frontend/.env.local.example frontend/.env.local
```

**Required environment variables** (`backend/.env`):

```env
# Database
POSTGRES_CONNECTION_STRING=Host=localhost;Port=5432;Database=dcs;Username=dcs;Password=changeme

# Microsoft Entra ID
AZURE_AD_TENANT_ID=common
AZURE_AD_CLIENT_ID=<your-app-registration-client-id>
AZURE_AD_AUDIENCE=api://<your-client-id>

# Storage: choose one
STORAGE_ACTIVE_PROVIDER=s3

# S3 (if using S3)
AWS_ACCESS_KEY_ID=<key>
AWS_SECRET_ACCESS_KEY=<secret>
AWS_REGION=ap-southeast-1
AWS_S3_BUCKET=dcs-documents

# SharePoint (if using SharePoint)
SHAREPOINT_SITE_URL=https://contoso.sharepoint.com/sites/documents
SHAREPOINT_LIBRARY_NAME=Documents
SHAREPOINT_CLIENT_ID=<app-client-id>
SHAREPOINT_CLIENT_SECRET=<app-client-secret>
SHAREPOINT_TENANT_ID=<tenant-id>
```

**Required environment variables** (`frontend/.env.local`):

```env
NEXT_PUBLIC_API_URL=http://localhost:8080
NEXT_PUBLIC_ENTRA_CLIENT_ID=<your-app-registration-client-id>
NEXT_PUBLIC_ENTRA_TENANT_ID=common
NEXT_PUBLIC_ENTRA_REDIRECT_URI=http://localhost:3000
```

---

## 2. Azure App Registration Setup

1. Go to **Azure Portal → Entra ID → App Registrations → New Registration**.
2. Name: `Document Control System (Dev)`
3. Supported account types: **Accounts in any organizational directory and personal Microsoft accounts**
4. Redirect URI: `http://localhost:3000` (SPA)
5. After creation:
   - **Expose an API**: Set Application ID URI to `api://<client-id>`
   - Add scope: `access_as_user`
   - **API Permissions** → Add `User.Read` (delegated)
   - **Authentication**: Enable `Access tokens` and `ID tokens` under Implicit grant

---

## 3. Start the Database

```bash
docker run --name dcs-postgres \
  -e POSTGRES_DB=dcs \
  -e POSTGRES_USER=dcs \
  -e POSTGRES_PASSWORD=changeme \
  -p 5432:5432 \
  -d postgres:16
```

---

## 4. Run Database Migrations

```bash
cd backend/src/DCS.Api
dotnet ef database update --project ../DCS.Infrastructure
```

This applies all EF Core migrations and seeds the system roles and default settings.

---

## 5. Start the Backend API

```bash
cd backend/src/DCS.Api
dotnet run
# API available at http://localhost:8080
# Swagger UI at http://localhost:8080/swagger
```

---

## 6. Start the Frontend

```bash
cd frontend
npm install
npm run dev
# Application available at http://localhost:3000
```

---

## 7. Validate the Setup

Run through this checklist:

- [ ] `GET http://localhost:8080/health/ready` returns `200 OK` (healthy) or `503` (DB not ready)
- [ ] Navigate to `http://localhost:3000` — you are redirected to Microsoft login
- [ ] Sign in with a Microsoft account (org or personal)
- [ ] After login, you land on the Dashboard page (empty state)
- [ ] You have no roles — confirm that attempting to create a document returns a 403
- [ ] Log in as a second account (or via the API directly) to assign yourself the `SystemAdministrator` role:

  ```bash
  # Find your user ID
  GET /api/v1/admin/users?q=<your-email>

  # Assign SystemAdministrator role (requires an existing admin — on first deploy,
  # update the database directly once, then use the API from that point):
  INSERT INTO user_roles (user_id, role_id, assigned_by, assigned_at)
  SELECT '<your-user-id>', id, '<your-user-id>', now()
  FROM roles WHERE name = 'SystemAdministrator';
  ```

- [ ] Refresh — you now have admin access
- [ ] Create a department: `POST /api/v1/admin/departments`
- [ ] Create a category: `POST /api/v1/admin/categories`
- [ ] Create a document: `POST /api/v1/documents`
- [ ] Upload a file: `POST /api/v1/documents/{id}/versions`
- [ ] Submit for review: `POST /api/v1/documents/{id}/submit`
- [ ] Assign yourself the `Approver` role and approve the document
- [ ] Mark Effective: `POST /api/v1/documents/{id}/mark-effective`
- [ ] Confirm audit trail: `GET /api/v1/audit?documentId={id}` shows all 6 actions

---

## 8. Running Tests

```bash
# Unit tests (no infrastructure required)
cd backend
dotnet test tests/DCS.Domain.Tests
dotnet test tests/DCS.Application.Tests

# Integration tests (requires Docker for Testcontainers)
dotnet test tests/DCS.Integration.Tests

# Frontend tests
cd frontend
npm test
```

---

## Docker Compose (full stack)

```bash
# Start all services
docker compose up -d

# Apply migrations
docker compose exec api dotnet ef database update

# Stop
docker compose down
```

`docker-compose.yml` is located at the repository root.
