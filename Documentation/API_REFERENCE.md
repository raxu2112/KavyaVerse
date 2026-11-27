# KavyaVerse REST API Reference

Base URL (HTTP profile): `http://localhost:5263`  
Interactive Swagger UI (Development): `http://localhost:5263/swagger`

All JSON endpoints wrap responses in `ApiResponse<T>`:

```json
{
  "success": true,
  "message": "...",
  "data": {},
  "errors": []
}
```

Protected routes expect `Authorization: Bearer <accessToken>`. Refresh tokens use HttpOnly cookie `kavyaverse_rt` scoped to `/api/auth`.

---

## Health (`api/health`)

| Method | Route | Access | Notes |
| --- | --- | --- | --- |
| `GET` | `/api/health` | Public | Verifies SQL Server connection (`503` if degraded) and seeded categories count. |

---

## Authentication (`api/auth`)

| Method | Route | Access | Notes |
| --- | --- | --- | --- |
| `POST` | `/api/auth/register` | Public (`AuthPolicy`) | `multipart/form-data` with optional `ProfilePicture`; sets `kavyaverse_rt` cookie unless verification required. |
| `POST` | `/api/auth/login` | Public (`AuthPolicy`) | Email or username + password login; sets `kavyaverse_rt` cookie. |
| `POST` | `/api/auth/refresh` | Public (Cookie) | Rotates `kavyaverse_rt` refresh token and issues fresh JWT. |
| `POST` | `/api/auth/logout` | Public / Auth | Revokes refresh token and clears `kavyaverse_rt` cookie. |
| `GET` | `/api/auth/me` | Authenticated | Returns current user summary (`AuthUserDto`). |
| `POST` | `/api/auth/verify-email` | Public | Verifies email address token. |
| `POST` | `/api/auth/resend-verification` | Public (`AuthPolicy`) | Resends verification email if unverified. |
| `POST` | `/api/auth/forgot-password` | Public (`AuthPolicy`) | Dispatches reset link. |
| `POST` | `/api/auth/reset-password` | Public (`AuthPolicy`) | Completes password reset. |
| `POST` | `/api/auth/change-password` | Authenticated | Changes password and rotates refresh cookie. |

---

## Users & Writer Profiles (`api/users`)

| Method | Route | Access | Notes |
| --- | --- | --- | --- |
| `GET` | `/api/users/profile` | Authenticated | Current user's private profile (`UserProfileDto`). |
| `PUT` | `/api/users/profile` | Auth + Unsuspended | `multipart/form-data` updating name, bio, or avatar (`RemoveAvatar` / `ProfilePicture`). |
| `PUT` | `/api/users/settings` | Authenticated | Updates user preferences (`UserSettingsDto`). |
| `GET` | `/api/users/writers` | Public | Searchable paginated list of writers. |
| `GET` | `/api/users/{username}` | Public (opt Auth) | Public profile with follow status (`PublicWriterProfileDto`). |
| `GET` | `/api/users/{username}/poems` | Public | Paginated public writings by author (`filter` supported). |
| `POST` | `/api/users/{id}/follow` | Auth + Unsuspended | Follow writer. |
| `DELETE` | `/api/users/{id}/follow` | Authenticated | Unfollow writer. |
| `GET` | `/api/users/avatars/{fileName}` | Public | Streams writer avatar image. |

---

## Poems, Shayari & Writings (`api/poems`)

| Method | Route | Access | Notes |
| --- | --- | --- | --- |
| `GET` | `/api/poems` | Public | Filter/search public works (`search`, `categorySlug`, `contentType`, `language`, `tag`, `author`, `sortBy`, `page`, `pageSize`). |
| `GET` | `/api/poems/home` | Public | Aggregated homepage feed (`HomeFeedDto`). |
| `GET` | `/api/poems/mine` | Authenticated | Author's drafts, published, and archived pieces (`WriterPoemsQueryDto`). |
| `GET` | `/api/poems/{id}` | Public / Token / Auth | Enforces Draft, Private grant, and Unlisted `?token=` access rules. |
| `GET` | `/api/poems/slug/{slug}` | Public / Token / Auth | Same visibility rules resolved by slug. |
| `POST` | `/api/poems` | Auth + Unsuspended | Create poem/shayari/thought (draft or publish immediately). |
| `PUT` | `/api/poems/{id}` | Auth + Unsuspended | Edit own work. |
| `PATCH` | `/api/poems/{id}/visibility` | Auth + Unsuspended | Change `Public` / `Private` / `Unlisted`. |
| `POST` | `/api/poems/{id}/publish` | Auth + Unsuspended | Publish draft/archived item. |
| `POST` | `/api/poems/{id}/unpublish` | Auth + Unsuspended | Move back to drafts. |
| `POST` | `/api/poems/{id}/archive` | Auth + Unsuspended | Archive work. |
| `DELETE` | `/api/poems/{id}` | Auth + Unsuspended | Delete own work. |
| `POST` | `/api/poems/{id}/cover` | Auth + Unsuspended | `multipart/form-data` JPG/PNG cover upload (`coverImage`). |
| `GET` | `/api/poems/covers/{fileName}` | Public | Streams poem cover image. |

---

## Discovery, Dashboard & Contact

| Method | Route | Access | Notes |
| --- | --- | --- | --- |
| `GET` | `/api/categories` | Public | All active literary categories. |
| `GET` | `/api/categories/tags` | Public | Popular tags (`?limit=30`, clamped `1..100`). |
| `GET` | `/api/dashboard/writer` | Authenticated | Author stats (`WriterDashboardDto`). |
| `POST` | `/api/contact` | Public | Validates (`ContactMessageRequestValidator`) and saves inquiry (`201 Created`). |

---

## Social, Notifications & Reports

| Method | Route | Access | Notes |
| --- | --- | --- | --- |
| `POST` | `/api/poems/{id}/like` | Auth + Unsuspended | Like a readable poem. |
| `DELETE` | `/api/poems/{id}/like` | Authenticated | Remove like. |
| `POST` | `/api/poems/{id}/bookmark` | Authenticated | Save to Favorites. |
| `DELETE` | `/api/poems/{id}/bookmark` | Authenticated | Remove bookmark. |
| `GET` | `/api/poems/bookmarks` | Authenticated | Paginated bookmarked poems. |
| `GET` | `/api/poems/{id}/comments` | Public / Token / Auth | Paginated comments on accessible poem. |
| `POST` | `/api/poems/{id}/comments` | Auth + Unsuspended (`SocialPolicy`) | Add comment (`201 Created`). |
| `PUT` | `/api/poems/{id}/comments/{commentId}` | Auth + Unsuspended | Edit own comment. |
| `DELETE` | `/api/poems/{id}/comments/{commentId}` | Auth + Unsuspended | Delete own comment (or author moderation). |
| `GET` | `/api/notifications` | Authenticated | Paginated notifications. |
| `GET` | `/api/notifications/unread-count` | Authenticated | Returns `{ unreadCount }`. |
| `PATCH` | `/api/notifications/{id}/read` | Authenticated | Mark notification read. |
| `POST` | `/api/notifications/read-all` | Authenticated | Mark all notifications read. |
| `POST` | `/api/reports` | Auth + Unsuspended (`SocialPolicy`) | Report a poem, comment, or user (`201 Created`). |

---

## Private Access Requests (`api/access-requests`)

| Method | Route | Access | Notes |
| --- | --- | --- | --- |
| `POST` | `/api/access-requests` | Auth + Unsuspended | Request access to a private poem (`201 Created`). |
| `GET` | `/api/access-requests/received` | Authenticated | Incoming requests for author's private works. |
| `GET` | `/api/access-requests/sent` | Authenticated | Outgoing access requests sent by reader. |
| `PUT` | `/api/access-requests/{id}/approve` | Auth + Unsuspended | Approve request & grant read access for that poem. |
| `PUT` | `/api/access-requests/{id}/reject` | Auth + Unsuspended | Reject request cleanly. |
| `DELETE` | `/api/access-requests/{id}/revoke` | Auth + Unsuspended | Revoke previously granted private read access. |

---

## Manuscript Uploads (`api/uploads`)

| Method | Route | Access | Notes |
| --- | --- | --- | --- |
| `POST` | `/api/uploads` | Auth + Unsuspended | `multipart/form-data` (`File`, optional `PoemId`), 55 MB request cap + server content validation (`201 Created`). |
| `GET` | `/api/uploads/mine` | Authenticated | Paginated user uploads. |
| `GET` | `/api/uploads/{id}/metadata` | Public / Token / Auth | File metadata & preview capability check. |
| `GET` | `/api/uploads/{id}` / `/download` | Public / Token / Auth | Authorized attachment download. |
| `GET` | `/api/uploads/{id}/preview` | Public / Token / Auth | Returns `TextFilePreviewDto` for text or inline stream for PDF/image. |
| `PATCH` | `/api/uploads/{id}/poem` | Auth + Unsuspended | Attach/detach file to an owned poem. |
| `DELETE` | `/api/uploads/{id}` | Auth + Unsuspended | Delete uploaded file. |

---

## Admin (`api/admin`, Role = `Admin`)

| Method | Route | Notes |
| --- | --- | --- |
| `GET` | `/api/admin/dashboard` | Platform counts and moderation KPIs. |
| `GET` | `/api/admin/users` | Paginated user directory. |
| `PUT` | `/api/admin/users/{id}/status` | Activate/suspend user accounts. |
| `GET` | `/api/admin/poems` | Moderation poem listing (redacts private/unlisted bodies). |
| `PATCH` | `/api/admin/poems/{id}/feature` | Toggle `IsFeatured`. |
| `DELETE` | `/api/admin/poems/{id}` | Moderate/remove poem. |
| `GET` / `POST` / `PUT` / `DELETE` | `/api/admin/categories` & `/api/admin/categories/{id}` | Category CRUD. |
| `GET` / `POST` / `DELETE` | `/api/admin/tags` & `/api/admin/tags/{id}` | Tag management. |
| `GET` / `DELETE` | `/api/admin/comments` & `/api/admin/comments/{id}` | Comment moderation. |
| `GET` / `PUT` | `/api/admin/reports` & `/api/admin/reports/{id}/resolve` | Review & resolve user reports. |
| `GET` / `DELETE` | `/api/admin/uploads` & `/api/admin/uploads/{id}` | Upload audit & removal. |
| `GET` | `/api/admin/access-requests` | Audit log of private access requests. |
| `GET` / `PUT` | `/api/admin/settings` | Read & update site-wide `WebsiteSettingsDto`. |
