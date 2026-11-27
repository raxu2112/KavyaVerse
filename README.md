# KavyaVerse

🌐 **Live App:** [https://kavyaverse-alpha.vercel.app/](https://kavyaverse-alpha.vercel.app/)

**KavyaVerse** (*Rajdarbar Literary Sabha*) is a full-stack bilingual/multilingual literature, poetry, Shayari, and personal thoughts publishing platform built with **ASP.NET Core 9**, **Entity Framework Core**, **SQL Server**, and **React 19 + Vite 6 + Tailwind CSS v4**.

---

## Highlights & Capabilities

- **Literary Formats & Multilingual Curation**: Supports **English**, **Hindi**, and **Gujarati** works across six `ContentType` formats (`Kavita`, `Shayari`, `Thoughts`, `Quotes`, `ShortStories`, `Articles`), with starter Hindi & Gujarati works seeded on initial startup when an admin account is present.
- **Royal Darbar UI & Tactile Reading**:
  - **Handmade Wooden-Dowel Scroll Sheet (`HandmadeScrollSheet.jsx`)**: Authentic deckled cotton-rag parchment scrolls with turned wood dowels, optional woven crimson heart motif, and light/dark timber backdrop used for `/shayari`, explore Shayari cards, homepage Shayari showcase, and the full Shayari/Poem reader (`Scroll Page` / `Classic Broadsheet` toggle).
  - **Morpankh Ink Quill Input (`WriterPenInput.jsx`)**: Real-time peacock-feather quill animation aligned directly inside username/email/password inputs on the login and registration screens.
  - **Light & Dark Themes**: Warm sandstone parchment light mode and deep sheesham/gold dark mode (`Light`, `Dark`, and `System` theme synchronization).
- **Visibility, Private Access Workflow & Unlisted Sharing**:
  - `Public`, `Private`, and `Unlisted` (tokenized link) poem publishing and full lifecycle management (`Draft`, `Published`, `Archived`).
  - Access request approval, rejection, per-poem `PoemAccessGrant` isolation, and revocation for private works.
- **Social Engagement & Moderation**:
  - Likes, bookmarks (`FavoritesPage`), threaded comments, writer follow/unfollow, in-app notifications, content/user reporting, and private-content redaction in Admin listings.
- **Secure Manuscript Uploads & Previews**:
  - Supports authorized document attachments and cover/avatar images backed by extension, MIME, and file-signature validation under `Storage/Uploads`, with in-app preview (`FilePreviewModal.jsx`) and authorized downloads.

---

## Repository Structure

```text
KavyaVerse/
├── Backend/
│   ├── KavyaVerse.sln
│   ├── KavyaVerse.Core/            # Entities, Enums, Role constants, Domain exceptions
│   ├── KavyaVerse.Application/     # Service interfaces, DTOs, FluentValidation validators, ApiResponse<T>
│   ├── KavyaVerse.Infrastructure/  # EF Core DbContext, migrations, Identity/JWT, storage, seeding
│   ├── KavyaVerse.API/             # Controllers, Middleware, Filters, Swagger, Rate limiting, Program.cs
│   └── KavyaVerse.Tests/           # xUnit + WebApplicationFactory integration & domain tests
├── Frontend/
│   └── kavya-verse-ui/             # React 19 + Vite 6 + Tailwind CSS v4 SPA
├── Documentation/
│   ├── API_REFERENCE.md            # REST endpoints & payloads grouped by controller
│   └── ARCHITECTURE_AND_DATABASE.md# Architecture layers, schema entities, privacy rules & UI routes
└── Storage/
    ├── Uploads/                    # Local storage for avatars, covers, and uploaded manuscripts
    └── dev-emails.log              # Development email/verification output log
```

---

## Prerequisites

- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0) (`net9.0`)
- SQL Server LocalDB (`(localdb)\MSSQLLocalDB`) or a compatible SQL Server instance
- Node.js & npm (for `Frontend/kavya-verse-ui`)

---

## Configuration & Local Setup

### 1. Backend Secrets (`KavyaVerse.API`)

`Program.cs` requires `JwtSettings:SecretKey` to be at least **32 characters**. Configure user secrets (do **not** commit real secrets to `appsettings.json`):

```powershell
cd Backend\KavyaVerse.API
dotnet user-secrets set "JwtSettings:SecretKey" "YOUR_STRONG_SECRET_KEY_MINIMUM_32_CHARS_LONG"
```

Optional initial Admin account & starter multilingual seed configuration:

```powershell
dotnet user-secrets set "SeedAdmin:Enabled" "true"
dotnet user-secrets set "SeedAdmin:Email" "admin@kavyaverse.local"
dotnet user-secrets set "SeedAdmin:Username" "admin"
dotnet user-secrets set "SeedAdmin:FullName" "KavyaVerse Administrator"
dotnet user-secrets set "SeedAdmin:Password" "YourStrongAdminPass!123"
```

In `Development`, `Program.cs` calls `DbInitializer.SeedAsync(...)` with `migrateDatabase: true`, automatically applying `KavyaVerseDbContext` migrations and seeding roles (`Admin`, `User`), 8 categories, default `WebsiteSetting`, optional configured admin, and starter Hindi & Gujarati poems/shayaris.

### 2. Run the Backend API

```powershell
cd Backend\KavyaVerse.API
dotnet run --launch-profile http
```

- Base URL (`http` profile): `http://localhost:5263` (`https` profile also listens on `https://localhost:7249`)
- Swagger UI (Development): `http://localhost:5263/swagger`
- Health Check: `GET http://localhost:5263/api/health`

### 3. Run the Frontend UI

Ensure `.env` / environment configuration uses the Vite dev proxy (`.env.example` sets `VITE_API_BASE_URL=/api`, and `vite.config.js` proxies `/api` to `http://localhost:5263`).

```powershell
cd Frontend\kavya-verse-ui
npm install
npm run dev
```

- Frontend Dev URL: `http://localhost:5173`

---

## Running Verification & Builds

### Backend Automated Tests (`xUnit` + `WebApplicationFactory`)

Integration tests use isolated `KavyaVerseTest_{Guid}` LocalDB databases and isolated temporary upload directories, cleaning them up on disposal:

```powershell
dotnet test Backend\KavyaVerse.sln --verbosity normal
```

### Frontend Production Build

```powershell
cd Frontend\kavya-verse-ui
npm run build
```

---

## Further Documentation

- [Architecture & Database Guide](./Documentation/ARCHITECTURE_AND_DATABASE.md)
- [REST API Reference](./Documentation/API_REFERENCE.md)
- [Frontend UI Notes](./Frontend/kavya-verse-ui/README.md)
