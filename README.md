# Social-Media-API

An ASP.NET Core Web API to connect social media accounts, schedule posts, publish them in the background and read their analytics in one place.

Built with C#, ASP.NET Core 6, Dapper, SQL Server stored procedures and Hangfire.

> **Work in progress. Not production-ready.** Please do not expose this API to the internet yet. See [Current status](#current-status).

## Contents

- [Features](#features)
- [Current status](#current-status)
- [How it works](#how-it-works)
- [Tech stack](#tech-stack)
- [Project structure](#project-structure)
- [Getting started](#getting-started)
- [Using the API](#using-the-api)
- [Scheduling and publishing](#scheduling-and-publishing)
- [Token refresh](#token-refresh)
- [Analytics](#analytics)
- [Database](#database)

## Features

- User registration, login, profile and password update
- Connect Facebook Page, Instagram Business, LinkedIn and X (Twitter) accounts using tokens
- Upload images and create posts for several platforms at once
- Publish immediately or at a set time, using a Hangfire job
- Refresh access tokens when they are close to expiry
- Fetch post analytics and cache them in the database
- Access tokens encrypted with ASP.NET Core Data Protection

## Current status

| Area | Status |
|---|---|
| Accounts, platforms, media upload, post creation | Implemented |
| Facebook publishing | Text posts work only in limited cases; image posts fail |
| Instagram, LinkedIn and X publishing | Not working yet |
| Saving refreshed tokens | Not working yet |
| Analytics endpoints | Return empty values |
| `/api/schedules`, `/api/post-platform`, `/api/post-media`, `/api/user/logout` | Return errors |
| Video posts | Not implemented |

Other limits:

- One account per platform for each user.
- For Facebook and Instagram, the first Page returned by Meta is used.

## How it works

```mermaid
flowchart LR
    Client["Client app"] --> API["ASP.NET Core Web API"]
    API --> DB[("SQL Server")]
    API --> Files["Media folder and public URL"]
    HF["Hangfire job, every minute"] --> DB
    HF --> P["Facebook, Instagram, LinkedIn, X"]
    API -->|"analytics on request"| P
    P -->|"Instagram fetches images"| Files
```

1. A user registers, logs in and receives an `AuthCode`.
2. The user connects social accounts by sending their tokens.
3. The user uploads images and creates a post for one or more platforms.
4. A Hangfire job picks up due schedules and publishes them.
5. Analytics are fetched when requested.

## Tech stack

| Area | Choice |
|---|---|
| Framework | ASP.NET Core Web API, .NET 6 |
| Data access | Dapper 2.0 with stored procedures |
| Database | SQL Server |
| Background jobs | Hangfire 1.8 (SQL Server storage) |
| API docs | Swagger (Development only) |
| Token encryption | ASP.NET Core Data Protection |
| Images | `System.Drawing.Common` (Windows only) |

## Project structure

```text
Social-Media-API/
├── social_media/           # Web API (startup project)
│   ├── Controllers/        # Auth, Platform, Posts, Media, Analytics
│   └── Program.cs          # Services, Hangfire, CORS, Swagger
├── Services/
│   ├── Service/            # Auth, Platform, Posts, Media, Analytics
│   ├── BackgroundWorkers/  # Schedule processor, repositories, encryption
│   ├── Social/             # Publishing and media upload per platform
│   └── Token/              # Token refreshers
├── Model/                  # Request, response and platform models
├── Helper/                 # Dapper helper and database connection
└── Procedures/             # Tables, indexes and stored procedures
```

## Getting started

### Prerequisites

- Windows
- .NET 6 SDK
- SQL Server (see the note for SQL Server 2012 below)
- Developer apps on [Meta](https://developers.facebook.com/), [LinkedIn](https://developer.linkedin.com/) and [X](https://developer.x.com/)
- A public HTTPS location for uploaded images

### 1. Clone

```bash
git clone https://github.com/<your-username>/Social-Media-API.git
cd Social-Media-API
```

### 2. Set up the database

1. Run `Procedures/tables indexes.sql`. It creates the `socialmediaDB` database.
2. Fix the schedule index, which refers to a column that does not exist, and add the column that post creation needs:

   ```sql
   CREATE INDEX IX_schedule_next_run ON tbl_schedules(status, scheduled_at);
   ALTER TABLE tbl_schedules ADD timezone NVARCHAR(20) NULL;
   ```

3. Run the other scripts in `Procedures/`. On a new database, change `ALTER PROCEDURE` to `CREATE PROCEDURE` first.
4. In `sp_post_media.sql`, create the procedure as `sp_post_media`, which is the name the code calls.

**SQL Server 2012:** `CREATE OR ALTER` needs SQL Server 2016 SP1 or later. Replace it with `CREATE PROCEDURE`.

### 3. Add your platform apps

The `platform_name` values must be exactly as shown.

```sql
INSERT INTO tbl_platforms (platform_name, client_id, client_secret)
VALUES
    ('Facebook',  '<meta-app-id>',     '<meta-app-secret>'),
    ('Instagram', '<meta-app-id>',     '<meta-app-secret>'),
    ('LinkedIn',  '<linkedin-id>',     '<linkedin-secret>'),
    ('Twitter',   '<x-client-id>',     '<x-client-secret>');
```

### 4. Configure

- **Database connection:** set it in `Helper/DBHelper/DBCon.cs`. Never commit a real password.
- **Media folder and public URL:** set them in `Model/PathConstant.cs`.

### 5. Run

```bash
dotnet restore
dotnet run --project social_media
```

- Swagger: `https://localhost:7274/swagger`
- Hangfire dashboard: `https://localhost:7274/hangfire` (local requests only by default)

## Using the API

All endpoints use `POST`. Most take a `Flag` that selects the action, and most need `UserID` and `AuthCode` from login.

The HTTP status is normally `200`. Check `StatusCode` and `Message` in the body:

```json
{ "StatusCode": 200, "Message": "Success" }
```

### Endpoints

| Route | Purpose | Flags |
|---|---|---|
| `/api/user/register` | Register | |
| `/api/user/login` | Log in, returns `AuthCode` | |
| `/api/user/logout` | Log out | |
| `/api/user/update/profile` | Update profile | `U` |
| `/api/user/update/password` | Change password | `UP` |
| `/api/platform` | Manage platforms | `I`, `U`, `S`, `SI`, `R` |
| `/api/social-account` | Manage connected accounts | `I`, `U`, `S`, `SI`, `DE`, `RE`, `R` |
| `/api/media-files` | Manage images | `I`, `U`, `S`, `SI`, `R` |
| `/api/post-media` | Images linked to a post | |
| `/api/post` | Manage posts | `I`, `U`, `S`, `SI`, `R` |
| `/api/post-platform` | Post status per account | `S`, `SI`, `U`, `R` |
| `/api/schedules` | Manage schedules | `I`, `U`, `S`, `SI`, `R` |
| `/api/{platform}/analytics` | Analytics for `facebook`, `instagram`, `linkedin` or `twitter` | |

Flags: `I` insert, `U` update, `S` list, `SI` get one, `R` remove, `DE` deactivate, `RE` reactivate.

### Log in

`POST /api/user/login`

```json
{
  "Email": "user@example.com",
  "Password": "<password>",
  "ComID": "C001",
  "Source": "Web",
  "LoginSource": "App"
}
```

### Connect an account

`POST /api/social-account`

```json
{
  "Flag": "I",
  "UserID": 1,
  "AuthCode": "<auth-code>",
  "PlatformID": 3,
  "IdOrUrn": "urn:li:person:<id>",
  "AccountName": "My profile",
  "AccountType": "personal",
  "AccessToken": "<access-token>",
  "RefreshToken": "<refresh-token>",
  "AccessTokenExpiry": 5184000,
  "RefreshTokenExpiry": 31536000
}
```

Expiry values are **seconds from now**. Instagram accounts also use `IgBusinessAccountId`, and Meta accounts can send `PageAccessToken`.

### Upload images

`POST /api/media-files`

```json
{
  "Flag": "I",
  "UserID": 1,
  "AuthCode": "<auth-code>",
  "FileType": "IMAGE",
  "Images": [ { "Image": "<base64-image>" } ]
}
```

### Create a post

`POST /api/post`

```json
{
  "Flag": "I",
  "UserID": 1,
  "AuthCode": "<auth-code>",
  "PostContent": "Our new product is live!",
  "MediaType": "IMAGE",
  "ScheduleType": "ONETIME",
  "ScheduledAt": "2027-01-15 09:30:00",
  "PlatformID": [ { "Id": 1 }, { "Id": 3 } ],
  "MediaID": [ { "Id": 5 } ]
}
```

- `ScheduleType` is `IMMEDIATE` or `ONETIME`.
- `ScheduledAt` is compared with the SQL Server's **local time**.
- `PlatformID` takes platform IDs. The post goes to your connected account on each one.

### Get analytics

`POST /api/linkedin/analytics?platformPostId=12`

Despite its name, `platformPostId` is the internal `PostPlatformID`.

## Scheduling and publishing

A Hangfire recurring job (`ProcessDueSchedules`) runs every minute. Each target account has its own schedule.

```text
PENDING  ->  PROCESSING  ->  COMPLETED
                         ->  PENDING (retry on a later run)
                         ->  FAILED
```

Each run makes up to 3 attempts. A schedule is marked `FAILED` after 3 unsuccessful runs. Results are written to `tbl_joblogs`.

| Platform | Publishing calls |
|---|---|
| Facebook | `/{pageId}/photos` (unpublished), then `/{pageId}/feed` |
| Instagram | `/{igUserId}/media`, then `/{igUserId}/media_publish` (carousel for several images) |
| LinkedIn | `/v2/assets?action=registerUpload`, then `/v2/ugcPosts` |
| X | `/1.1/media/upload.json`, then `/2/tweets` |

Meta calls use Graph API `v18.0`. That version, and X's `1.1` media upload, have been retired and need upgrading. LinkedIn's `ugcPosts` and `assets` are legacy APIs.

## Token refresh

There is no separate refresh job. A token is refreshed during publishing or an analytics request if it expires within 7 days, or has no expiry date.

| Platform | Method |
|---|---|
| Facebook, Instagram | `fb_exchange_token` |
| LinkedIn | `refresh_token` (LinkedIn issues these only to approved partners) |
| X | `refresh_token` |

Tokens are encrypted before they are stored. Keep the Data Protection keys safe and persistent: if they are lost, stored tokens cannot be decrypted.

## Analytics

| Platform | Metrics the code reads |
|---|---|
| Facebook | Impressions, engaged users, reactions, clicks |
| Instagram | Impressions, reach, engagement, likes, comments, saves, shares |
| LinkedIn (company pages) | Impressions, clicks, likes, comments, shares |
| X | Likes, reposts, replies, quotes |

Some Meta metric names used here have been retired and need updating. Results are cached in `tbl_analytics`.

## Database

| Table | Holds |
|---|---|
| `tbl_user`, `tbl_authentication_log` | Users and login sessions |
| `tbl_platforms` | Platform apps and credentials |
| `tbl_social_account` | Connected accounts and encrypted tokens |
| `tbl_post`, `tbl_post_platform` | Posts and their status per account |
| `tbl_mediafiles`, `tbl_platform_media` | Images and platform upload IDs |
| `tbl_schedules`, `tbl_joblogs` | Schedules and job history |
| `tbl_analytics` | Cached metrics |
| `tbl_auditlogs` | Reserved for audit logging |
