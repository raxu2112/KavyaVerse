# KavyaVerse — Architecture, Database Schema & UI Guide

## 1. Backend Clean Architecture (`Backend/KavyaVerse.sln`)

| Project | Responsibility |
| --- | --- |
| `KavyaVerse.Core` | Domain entities, role constants (`Admin`, `User`), enums, and custom exceptions (`AppException`). No infrastructure dependencies. |
| `KavyaVerse.Application` | Service interfaces (`IAuthService`, `IPoemService`, `IUserProfileService`, `ISocialService`, `IAccessRequestService`, `IFileUploadService`, `IAdminService`), DTOs, FluentValidation validators, and `ApiResponse<T>` / `PagedResult<T>`. |
| `KavyaVerse.Infrastructure` | `KavyaVerseDbContext` (ASP.NET Identity + EF Core SQL Server), migrations (`20261125065906_InitialCreate`), `DbInitializer`, JWT/refresh token security services, file validation & local disk storage. |
| `KavyaVerse.API` | ASP.NET Core Web API controllers, `ExceptionHandlingMiddleware`, `RequireUnsuspendedUserFilter`, Swagger/OpenAPI (`Bearer` security scheme), rate limiting, and security headers. |
| `KavyaVerse.Tests` | xUnit domain unit tests + end-to-end `WebApplicationFactory<Program>` integration tests against isolated LocalDB instances. |

---

## 2. Database Schema Overview (`KavyaVerseDbContext`)

Configured for SQL Server (`DefaultConnection` in `appsettings.json`, defaulting to `Server=(localdb)\MSSQLLocalDB;Database=KavyaVerseDb`).

### Entities (`KavyaVerse.Core/Entities`)

- **Identity & Auth**: `ApplicationUser`, `ApplicationRole`, `RefreshToken`, `UserSetting`
- **Literary Content & Taxonomy**: `Poem`, `Category`, `Tag`, `PoemTag`
- **Private Access Workflow**: `PoemAccessRequest`, `PoemAccessGrant`
- **Social & Engagement**: `Like`, `Bookmark`, `Comment`, `Follower`, `Notification`
- **Moderation, Uploads & Platform**: `UploadedFile`, `Report`, `ContactMessage`, `ActivityLog`, `WebsiteSetting`

### Domain Enums (`KavyaVerse.Core/Enums`)

- **`ContentType`**: `Kavita = 1`, `Shayari = 2`, `Thoughts = 3`, `Quotes = 4`, `ShortStories = 5`, `Articles = 6`
- **`PublicationStatus`**: `Draft = 1`, `Published = 2`, `Archived = 3`
- **`PoemVisibility`**: `Public = 1`, `Private = 2`, `Unlisted = 3`
- **`AccessRequestStatus`**: `Pending = 1`, `Approved = 2`, `Rejected = 3`, `Revoked = 4`
- **`NotificationType`**: `AccessRequestReceived = 1`, `AccessRequestApproved = 2`, `AccessRequestRejected = 3`, `AccessRevoked = 4`, `PoemLiked = 5`, `PoemCommented = 6`, `NewFollower = 7`, `ContentModerated = 8`, `SystemAnnouncement = 9`
- **`ReportTargetType`**: `Poem = 1`, `Comment = 2`, `User = 3`
- **`ReportStatus`**: `Pending = 1`, `UnderReview = 2`, `Resolved = 3`, `Dismissed = 4`
- **`UploadedFileKind`**: `Document = 1`, `CoverImage = 2`, `Avatar = 3`

---

## 3. Security, Privacy & Moderation Rules

1. **JWT + Refresh Token Cookie Rotation**:
   - Short-lived JWT access tokens (`JwtSettings`, default 30 min) are validated strictly using `Issuer`, `Audience`, `IssuerSigningKey`, and lifetime checks (`Program.cs`).
   - Refresh tokens are stored in `HttpOnly`, `SameSite=Lax` cookie `kavyaverse_rt` (`Path=/api/auth`) and rotated on refresh; logout revokes the token and clears the cookie.
2. **Private & Unlisted Content Isolation**:
   - Drafts are visible only to their author.
   - `Private` poems are inaccessible to anonymous users, other users without a `PoemAccessGrant`, and even Admins reading `/api/poems/{id}` (Admin moderation endpoints redact private/unlisted content bodies as `[Private/Unlisted content protected]`).
   - `Unlisted` poems require a valid unlisted token query parameter for non-authors.
3. **Suspension Enforcement & Rate Limiting**:
   - `RequireUnsuspendedUserFilter` blocks content creation, updates, likes, comments, reports, access decisions, and uploads for suspended users.
   - Fixed-window rate limiters: `AuthPolicy` (20 req/min/IP) on auth endpoints and `SocialPolicy` (25 req/min/user) on comments/reports.
4. **Hardened Responses & Uploads**:
   - Global `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, and `Referrer-Policy: strict-origin-when-cross-origin` headers.
   - Uploads verify content/extensions (including rejecting spoofed executables) and serve private attachments only through authorized endpoints (`/api/uploads/{id}/download` and `/preview`).

---

## 4. Seeded Starter Data (`DbInitializer.cs`)

On startup in Development (with `migrateDatabase: true`), `DbInitializer.SeedAsync` ensures:

- **Roles**: `Admin`, `User`
- **8 Categories**: `Love & Ishq`, `Life & Philosophy`, `Nature & Seasons`, `Motivation & Hope`, `Friendship & Bonds`, `Spiritual & Devotion`, `Society & Culture`, `Solitude & Healing`
- **Default `WebsiteSetting`**: `SiteName = "KavyaVerse"`, `AllowRegistrations = true`, `RequireEmailVerification = false`, `MaxUploadSizeMb = 10`
- **Curated Multilingual Seed Works**: 8 Hindi & Gujarati starter pieces across `Kavita`, `Shayari`, and `Thoughts` authored by the seeded Admin account if multilingual works or Shayaris (`< 3`) are absent.

---

## 5. Frontend Architecture (`Frontend/kavya-verse-ui/src`)

Built with React 19, Vite 6, React Router 7 (lazy-loaded route chunks), Axios (with token interceptor & refresh queue), and Tailwind CSS v4.

### Contexts & Navigation Shells

- `AuthContext.jsx`, `ThemeContext.jsx` (`Light` / `Dark` / `System`), `NotificationContext.jsx`
- `MainLayout.jsx` (shared top navbar, antique scroll backdrop texture, footer)
- `DashboardLayout.jsx` (`/dashboard/*` collapsible sticky sidebar)
- `AdminLayout.jsx` (`/admin/*` moderation & publishing sticky sidebar)

### Route Map (`src/routes/AppRoutes.jsx`)

- **Public**: `/`, `/explore`, `/poems`, `/shayari`, `/thoughts`, `/categories`, `/authors`, `/writers/:username`, `/poems/:idOrSlug`, `/about`, `/contact`, `/privacy-policy`, `/terms`, `/verify-email`
- **Guest Only**: `/login`, `/register`, `/forgot-password`, `/reset-password`
- **Writer Dashboard (`ProtectedRoute`)**: `/dashboard`, `/dashboard/poems`, `/dashboard/write`, `/dashboard/poems/:id/edit`, `/dashboard/uploads`, `/dashboard/access-requests`, `/dashboard/favorites`, `/dashboard/notifications`, `/dashboard/profile`, `/dashboard/settings`
- **Admin Sabha (`AdminRoute`)**: `/admin`, `/admin/users`, `/admin/writers`, `/admin/poems`, `/admin/write`, `/admin/poems/:id/edit`, `/admin/categories`, `/admin/tags`, `/admin/comments`, `/admin/reports`, `/admin/uploads`, `/admin/access-requests`, `/admin/notifications`, `/admin/settings`, `/admin/profile`

### Notable Custom Components

- `HandmadeScrollSheet.jsx` & `ShayariSheetCard.jsx`: Unrolled wooden-dowel cotton parchment scrolls with torn SVG deckled borders and woven crimson heart emblem used on Home Shayari showcase, `/shayari`, Shayari cards, saved favorites, and `PoemDetailsPage`.
- `WriterPenInput.jsx`: Real-time Morpankh (peacock feather) quill cursor follower inside auth form fields.
- `FilePreviewModal.jsx`: Authorized in-app viewer for PDFs, images, and text documents.
