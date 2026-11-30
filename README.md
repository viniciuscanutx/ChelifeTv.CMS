<div align="center">

# ChelifeTV CMS

**Content management system and API behind the ChelifeTV streaming platform.**

Admin panel to manage movies, series, episodes and live channels, plus the REST API and real-time hub
used by the ChelifeTV website and Android app: catalog, site accounts, friends and Watch Party rooms.

![.NET](https://img.shields.io/badge/.NET-8-512bd4?logo=dotnet&logoColor=white)
![ASP.NET Core](https://img.shields.io/badge/ASP.NET_Core-MVC_+_API-512bd4?logo=dotnet&logoColor=white)
![SignalR](https://img.shields.io/badge/SignalR-real--time-512bd4)
![MongoDB](https://img.shields.io/badge/MongoDB-Driver_2.28-47a248?logo=mongodb&logoColor=white)
![Bootstrap](https://img.shields.io/badge/Bootstrap-5-7952b3?logo=bootstrap&logoColor=white)
![Docker](https://img.shields.io/badge/Docker-ready-2496ed?logo=docker&logoColor=white)

</div>

![Admin panel: content list](Screenshot_3.png)

![Admin panel: content editor](Screenshot_2.png)

---

## Contents

- [Features](#features)
- [Tech stack](#tech-stack)
- [API overview](#api-overview)
- [Getting started](#getting-started)
- [Configuration](#configuration)
- [Deployment notes](#deployment-notes)
- [Project structure](#project-structure)
- [License](#license)

## Features

**Content management (admin panel)**
- Register, edit and organize movies, series (with episodes and seasons), live channels and franchises.
- **Batch import** from spreadsheets (`.xlsx`), processed by a background job queue.
- **TMDB integration** to autocomplete titles and import every episode of a series; cast, crew, people and title details are fetched on demand and stored in MongoDB.
- Subtitle upload (`.vtt`, `.srt` converted to `.vtt`) to S3-compatible blob storage.
- Activity log (audit) and site user, role and badge management.

**Video delivery**
- Media delivery profiles and catalog providers build **encrypted resolver links** for each title.
- "Raw" resolvers let the website and app fetch stream catalogs from the viewer's own network; the server only probes and proxies when needed (mixed content, redirects, HLS edge cases).
- Catalog provider token rotation rewrites every stored URL from the same host.

**Site accounts (website and app)**
- Separate `SiteJwt` authentication with access and refresh tokens, roles and per-page permissions.
- Profile with avatar, banner, GIPHY GIF and badges; favorites, reviews and watch progress (including season and episode for series).

**Friends and Watch Party**
- Friend requests (send, accept, decline, cancel, remove) and search by name.
- **Watch Party** over a SignalR hub: the host creates a room, invites friends in real time or by link, and controls play, pause, seek, episode and audio; guests stay in sync. Room chat, online presence and "watching together" status in the friends list.
- Rooms live in memory (single instance): they close when the host leaves or the server restarts.

**Platform**
- Content API v2 with in-memory cache, invalidated across instances through a shared version counter.
- Webhooks per event (e.g. Discord announcements) and a Telegram bot.
- Admin authentication with JWT in HttpOnly cookies, Google sign-in and password reset by e-mail.
- OpenAPI document with a Scalar UI, and a lightweight `/health` endpoint.
- Light and dark themes in the admin panel.

## Tech stack

| Layer | Technology |
| --- | --- |
| Runtime | .NET 8, ASP.NET Core (MVC + Razor views + Web API) |
| Real time | ASP.NET Core SignalR |
| Database | MongoDB (`MongoDB.Driver` 2.28) |
| Auth | JWT Bearer (admin and site schemes), Google OAuth2 |
| Storage | S3-compatible blob storage (`AWSSDK.S3`) |
| Spreadsheets | EPPlus 7 |
| API docs | Swashbuckle (OpenAPI) + Scalar |
| UI | Razor + Bootstrap |
| Packaging | Docker, WinForms + WebView2 desktop host (`XerifeTv.CMS.Desktop`) |

## API overview

Interactive documentation is served at **`/Api`** (Scalar) and the OpenAPI document at `/openapi/v1.json`.

| Area | Routes | Auth |
| --- | --- | --- |
| Content v2 | `Api/Content/v2/home`, `featured`, `movies`, `series`, `channels`, `search`, `.../{id}/details`, `.../{id}/credits`, `.../{id}/recommended`, `people/{id}` | Anonymous, cached |
| Site auth | `Api/Auth/Login`, `Refresh`, `Logout`, `Me` | Anonymous |
| Profile | `Api/Profile`, `Images`, `Badge`, `Favorites`, `Recent`, `Reviews` | `SiteJwt` |
| Reviews | `Api/Reviews/{Movies\|Series}/{id}[/Me]` | `SiteJwt` |
| Watch progress | `Api/WatchProgress[/{contentId}]` | `SiteJwt` |
| Friends | `Api/Friends`, `Search`, `Requests`, `Requests/{id}/Accept` | `SiteJwt` |
| Watch Party hub | `/hubs/watch-party` (SignalR; token in the `access_token` query string) | `SiteJwt` |

## Getting started

### Prerequisites

- [.NET SDK 8.0](https://dotnet.microsoft.com/download) or newer
- **MongoDB**, local or remote
- A [TMDB](https://www.themoviedb.org/) API key
- Optional: a Google Cloud OAuth 2.0 Client ID (admin Google sign-in), an S3-compatible bucket (subtitles and spreadsheets) and an SMTP account (password reset)

### Run

```bash
git clone https://github.com/viniciuscanutx/ChelifeTv.CMS.git
cd ChelifeTv.CMS
dotnet restore
dotnet run --project XerifeTv.CMS
```

The app starts at **http://localhost:5003** (admin panel) with the API docs at **http://localhost:5003/Api**.

## Configuration

Settings live in `appsettings.json` / `appsettings.Development.json`, or in environment variables using the
`Section__Key` convention (e.g. `MongoDBConfig__ConnectionString`). Never commit real secrets.

| Section | Keys | Purpose |
| --- | --- | --- |
| `MongoDBConfig` | `ConnectionString`, `DatabaseName` | Database |
| `Hash` | `Salt` | Admin password hashing |
| `Jwt` | `Key`, `Issuer`, `Audience`, `ExpirationTimeInMinutes`, `RefreshExpirationTimeInMinutes` | Admin panel tokens |
| `SiteJwt` | same keys as `Jwt` | Website and app tokens (also used by the Watch Party hub) |
| `SecuritySettings` | `ContentEncryptionKey` | Encrypts resolver links |
| `Cors` | `AllowedOrigins` (array) | Website origins allowed to call the account API and the hub with credentials |
| `Tmdb` | `Key` | TMDB integration |
| `BlobStorage` | `ServiceUrl`, `Bucket`, `PublicBaseUrl`, `AccessKey`, `SecretKey` | S3-compatible storage |
| `StreamCatalog` | `BaseUrl`, `ProxyBaseUrl` | Stream catalog source and cache worker |
| `EmailSettings` | `From`, `Password` | Password reset e-mails |
| `OAuth2Google` | `ClientId` | Google sign-in for the admin panel |
| `Telegram` | `BotToken`, `AllowedChatId`, `WebhookSecret` | Telegram bot |
| (root) | `baseUrl` | Public base URL |

Example (`appsettings.Development.json`, placeholder values):

```json
{
  "MongoDBConfig": {
    "ConnectionString": "mongodb://localhost:27017",
    "DatabaseName": "chelifetv"
  },
  "SiteJwt": {
    "Key": "<at-least-32-characters-secret>",
    "Issuer": "chelifetv",
    "Audience": "chelifetv-site",
    "ExpirationTimeInMinutes": "60",
    "RefreshExpirationTimeInMinutes": "43200"
  },
  "Cors": {
    "AllowedOrigins": [ "http://localhost:4300" ]
  }
}
```

## Deployment notes

- Outside `Development` the app also listens on `http://*:80`.
- **Single instance:** Watch Party rooms, chat and presence are kept in memory. Scaling out would need a SignalR backplane (e.g. Redis).
- The reverse proxy should allow **WebSocket upgrades** on `/hubs/watch-party`; otherwise SignalR falls back to Server-Sent Events or long polling.
- Deploy the API before the website whenever the contract changes.
- A `Dockerfile` and `docker-compose.yml` are included; `XerifeTv.KeepAlive` is a Cloudflare Worker that pings `/health`.

## Project structure

```text
XerifeTv.CMS/
├── Controllers/             # Admin panel (Razor views)
│   └── ContentAPI/          # REST API: content, auth, profile, reviews, progress, friends
├── Modules/                 # One folder per feature: entity, repository, service, DTOs
│   ├── Movie/ · Series/ · Channel/ · Franchise/ · Person/
│   ├── Content/             # API v2, cache, credits, details
│   ├── Media/               # Delivery profiles, resolvers, stream proxy
│   ├── SiteUser/ · SiteProfile/ · SiteReview/ · SiteWatchProgress/ · SiteBadge/ · SiteRole/
│   ├── SiteFriendship/      # Friends
│   ├── WatchParty/          # SignalR hub, rooms, presence
│   └── Common/ · Abstractions/
├── Shared/                  # DI setup, MongoDB collections, helpers
├── Views/ · wwwroot/        # Admin UI
XerifeTv.CMS.Desktop/        # Windows desktop host (outside the .sln)
XerifeTv.KeepAlive/          # Cloudflare Worker keep-alive
```

## License

This project is licensed under the [MIT License](LICENSE).
