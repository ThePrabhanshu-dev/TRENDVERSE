<div align="center">

# 🌌 TRENDVERSE

**Discover What's Trending Around You.**

*Explore the topics, ideas and stories shaping the world.*

[![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![ASP.NET Core MVC](https://img.shields.io/badge/ASP.NET%20Core%20MVC-5C2D91?logo=dotnet&logoColor=white)](https://learn.microsoft.com/aspnet/core/mvc)
[![Bootstrap 5](https://img.shields.io/badge/Bootstrap-5-7952B3?logo=bootstrap&logoColor=white)](https://getbootstrap.com/)
[![License: MIT](https://img.shields.io/badge/License-MIT-00C853.svg)](LICENSE)
[![Deploy to Render](https://render.com/images/deploy-to-render-button.svg)](https://render.com/deploy?repo=https://github.com/ThePrabhanshu-dev/TRENDVERSE)
[![LinkedIn](https://img.shields.io/badge/LinkedIn-Prabhanshu%20Shukla-0A66C2?logo=linkedin&logoColor=white)](https://www.linkedin.com/in/prabhanshu-shukla/)

A premium, futuristic **3D trending-topics discovery** web application built with ASP.NET Core MVC + Web API on **.NET 10**, Bootstrap 5 and dependency-free JavaScript. TRENDVERSE aggregates **real, live trending topics** from free public sources (Google Trends RSS and 29+ publisher RSS/Atom feeds), classifies them into 18 curated categories, and presents them through a glossy glassmorphism / 3D-transform interface with a full REST API.

</div>

---

## 📑 Table of Contents

- [Live demo](#-live-demo)
- [Screenshots](#-screenshots)
- [Features](#-features)
- [Tech stack](#-tech-stack)
- [Quick start](#-quick-start)
- [Configuration](#-configuration)
- [Project structure](#-project-structure)
- [API reference](#-api-reference)
- [SEO](#-seo)
- [Data sources & data honesty](#-data-sources--data-honesty)
- [Security & performance](#-security--performance)
- [Testing](#-testing)
- [Deployment](#-deployment)
- [Front-end assets](#-front-end-assets)
- [Growth & monetization](#-growth--monetization)
- [Contact](#-contact)
- [License & credits](#-license--credits)

---

## 🌐 Live demo

The site does not have a public address right now. The old `trycloudflare.com` quick-tunnel link is
closed and must not be shared: Brave and Chrome show a red **Dangerous site** page for that shared
domain, and the address stops working when the tunnel stops.

For a permanent HTTPS address that opens without the warning, deploy your own copy with the
[Render Blueprint](#one-click-free-deploy-render-blueprint) (free plan, one click):

[![Deploy to Render](https://render.com/images/deploy-to-render-button.svg)](https://render.com/deploy?repo=https://github.com/ThePrabhanshu-dev/TRENDVERSE)

After the deploy, paste the new `https://<name>.onrender.com` address into this section and into
`Seo:SiteUrl`, then commit and push. The browser warning is tied to the old tunnel domain, not to
the TRENDVERSE code, so it cannot be removed on a `trycloudflare.com` link.

---

## 📸 Screenshots

| Homepage | Trending Explorer |
|---|---|
| ![Homepage](docs/screenshots/home.png) | ![Trending](docs/screenshots/trending.png) |

| Category | Topic Details |
|---|---|
| ![Category](docs/screenshots/category.png) | ![Details](docs/screenshots/details.png) |

| Search | Mobile |
|---|---|
| ![Search](docs/screenshots/search.png) | ![Mobile](docs/screenshots/mobile.png) |

---

## ✨ Features

### Discovery
- **Hero experience** — animated gradient headline, live 3D floating cubes, glowing orb backdrop.
- **Trending Now** — live feed cards refreshed in the background every 4 minutes.
- **Top 10 Trending Topics** — ordered by the *real* ranking signal published by the source (no invented scores).
- **Most Popular Today** — only topics that carry a genuine popularity signal (Google Trends rank + approximate search volume).
- **Latest Trending Stories** — most recently published articles across all sources.
- **18 Trending Categories** — Artificial Intelligence, Technology, India News, World News, Business & Finance, Entertainment, Bollywood, Hollywood, Sports, Cricket, Gaming, Education, Science, Health & Lifestyle, Automobile, Startups, Government & Jobs and Social Media — each with its own icon, gradient and hover animation.
- **Topic details pages** — description, source, publication time, related stories, related topics, "read original" link, share actions, anonymous reactions and a velocity panel.
- **Trending Movers** (`/movers`) — the site's own original layer: which stories are climbing fastest, which just appeared, and how many publishers carry each one, measured from TRENDVERSE's own snapshots rather than republished from any source.
- **Daily poll** (`/poll`) — one question a day built from the live headlines, with share percentages and a roll-over at IST midnight.
- **Embeddable widget** (`/widget`) — a two-line iframe embed of live trending topics; every backlink is `rel="nofollow"` and the embed is `noindex`.
- **Live ticker, saved topics drawer and command palette** — no-login personalisation kept in `localStorage`, searchable from anywhere with `/` or `Ctrl`+`K`.

### Search & filtering
- Instant client-side filtering on the homepage (no round trip) **and** a server-side search page.
- Keyword search across title, description, source and category (AND semantics over terms).
- Category filter chips (homepage) and a full filter sidebar (search page).
- Sort by **latest** or **popularity** — popularity ordering only reorders items that actually have a popularity signal.
- Clear-search button, search spinner and a designed no-results empty state.

### Pages
- **Home** — hero, trending now, top 10, most popular, latest stories and the full category grid.
- **Trending explorer** — every live topic, filterable and sortable.
- **Category pages** — one per category plus an all-categories index.
- **Search** — server-side keyword + category search.
- **Topic details** — full story card, related topics and share actions.
- **About** — what TRENDVERSE is, how it works and the data-honesty rules.
- **Privacy Policy** — plain-language explanation of what the site does and does not collect.
- **Contact Us** — direct phone, e-mail, WhatsApp and GitHub details for the creator, backed by
  `Person` structured data for search engines.
- **Support** — a UPI tip page with the payment address, a copy button, a `upi://pay` deep link and
  a scannable QR code, plus UPI cards on the home page and in the Contact sidebar.
- **Trending Today** — `/trending/today`, a dated hub ("Trending in India Today — 1 December 2026")
  targeting the highest-intent query in this niche, with a stable URL, a dated `<time>` heading,
  the published rank/search-volume badges and a plain-English explanation of how the list is built.
- **RSS feed** — `/feed.xml` publishes the current top 40 topics so readers, aggregators and news
  bots can subscribe.
- **Google News sitemap** — `/news-sitemap.xml` lists the last two days of stories with the
  publication name and date Google News requires.
- **llms.txt** — `/llms.txt` is a short machine-readable map of the canonical pages and data endpoints.
- **IndexNow** — new and updated URLs are pinged to Bing/Yandex when `IndexNow:Key` is configured.
  Nothing is ever sent from `localhost`.
- **Installable PWA** — `manifest.webmanifest`, a network-first service worker, an offline fallback
  page and maskable icons, so the site can be installed to a phone home screen and read offline.
- **AI Chat assistant** — a floating "Ask AI" widget on every page (plus an **AI Chat** link in the
  navigation and footer). It answers questions about live trending topics, the 18 categories,
  keyword matches, how topics are ranked, and site details such as the API, newsletter, support
  and contact. It runs fully locally by default from the live snapshot, categories, explainers and
  configuration — **no external AI service, no API key and no cost** — and it never invents
  numbers. An **optional AI model** answers general questions when the owner sets `Chat__ApiKey`
  (any OpenAI-compatible API); with no key the local assistant answers alone. Backend endpoint:
  `POST /api/chat`.

### UI / UX
- Premium dark theme by default with a full **light mode** toggle (persisted in `localStorage`).
- Glassmorphism cards, 3D hover lifts, pointer-tracking shine, scroll-reveal animations, animated ambient background.
- Animated navigation bar with scroll state, mobile off-canvas menu.
- **Recently viewed topics** (localStorage), **share** via Web Share API with clipboard fallback, **back-to-top** button, toast notifications, loading skeletons, custom 404 page.
- SEO-friendly titles/descriptions/canonical tags, Open Graph tags, accessible focus states and `prefers-reduced-motion` support.
- Fully responsive from 320 px phones to large desktops.

### Backend
- Clean MVC + Web API architecture with DI, async I/O and structured logging.
- `IMemoryCache` snapshot (5 min TTL) + background `BackgroundService` that warms and refreshes the snapshot every 4 minutes.
- Graceful degradation: a failing source is logged and skipped; if every source fails the app falls back to clearly-labelled **sample data**.
- **Live visitor counter** — anonymous stats (visitors today, visitors yesterday, online now, total visitors, page views today) shown as a pulsing "online" pill in the header and a stats panel in the footer, refreshed every 30 s from `GET /api/stats`. Visitors are identified by a truncated SHA-256 hash of IP + user agent, so no raw address or personal data is ever stored and no cookie is needed. Requests whose user agent matches a known crawler/bot signature (`BotUserAgent.IsBot`) are ignored, so automated traffic does not inflate the counts. The snapshot is written to `App_Data/visitor-stats.json` (configurable via `VisitorCounter:DataFile`), so today's numbers and the lifetime total survive a restart instead of resetting to zero.
- **Daily history** — each finished UTC day is archived before the counters roll over, keeping the last 30 days of (page views, unique visitors) in the same snapshot file. This is what makes "how many visitors did the site get yesterday?" answerable: `GET /api/stats` returns `visitorsYesterday` / `pageViewsYesterday` plus the full `dailyHistory` array. Day boundaries are UTC (00:00 UTC = 05:30 IST).
- **Privacy-friendly analytics (optional)** — a cookieless Umami-compatible tracker, off until `Analytics:ScriptUrl` and `Analytics:WebsiteId` are set in `appsettings.json`. It gives unique visitors, page views, referrers and per-page reporting, honours Do Not Track, and the CSP only widens to its host once it is configured.
- **Zero database, zero EF Core, zero paid APIs.**

---

## 🧱 Tech Stack

| Layer | Technology |
|---|---|
| Framework | .NET 10 (`net10.0`), C# 14 |
| Web | ASP.NET Core MVC + ASP.NET Core Web API (minimal APIs **and** an attribute-routed `/api/v1` controller) |
| View engine | Razor (`.cshtml`) |
| Front-end | HTML5, CSS3 (custom properties, 3D transforms, keyframe animations), vanilla JavaScript |
| UI kit | Bootstrap 5.3 + Bootstrap Icons 1.11 (self-hosted, no CDN required at runtime) |
| Data | Google Trends RSS, 29+ publisher RSS/Atom feeds, optional GDELT DOC 2.0 API |
| Storage | In-memory cache + local JSON fallback file (no database) |
| Hosting | Kestrel / IIS / any .NET 10 capable host |

---

## 🚀 Quick start

### Prerequisites

- **.NET 10 SDK** (or a newer SDK that can target `net10.0`)
- Visual Studio 2022 (17.12+) with the **ASP.NET and web development** workload — *or* the .NET CLI
- A modern browser (Edge / Chrome / Firefox / Safari)

### Run from the CLI

```bash
git clone https://github.com/ThePrabhanshu-dev/TRENDVERSE.git
cd TRENDVERSE
dotnet restore
dotnet build
dotnet run --project Trendverse.Web --urls http://localhost:5210
```

Open <http://localhost:5210>.

### Run in Visual Studio 2022

1. Clone the repository and open `TRENDVERSE.sln`.
2. Right-click **Trendverse.Web** → **Set as Startup Project**.
3. Press **Ctrl+F5** (or the ▶ green button) to run without debugging.

To pin a fixed port, edit `Trendverse.Web/Properties/launchSettings.json` or pass `--urls`
as shown above.

### Publish a self-contained build

```bash
dotnet publish Trendverse.Web -c Release -o ./publish
./publish/Trendverse.Web
```

---

## ⚙️ Configuration

All settings live in `Trendverse.Web/appsettings.json`.

### Contact details (Contact Us page)

The `/contact` page is fully configuration driven — edit the `Contact` section, no code change needed:

```json
"Contact": {
  "OwnerName": "Prabhanshu Shukla",
  "Role": "Full-Stack Developer & DevOps Engineer",
  "Email": "prabhanshukla333@gmail.com",
  "Phone": "+91 6394831599",
  "WhatsApp": "916394831599",
  "Location": "India",
  "Availability": "Open to freelance projects, collaborations and full-time roles.",
  "GitHubProfileUrl": "https://github.com/ThePrabhanshu-dev",
  "GitHubRepoUrl": "https://github.com/ThePrabhanshu-dev/TRENDVERSE",
  "LinkedInUrl": "https://www.linkedin.com/in/prabhanshu-shukla/",
  "UpiId": "prabhanshu1432@naviaxis",
  "UpiPayeeName": "Prabhanshu Shukla"
}
```

The configured `LinkedInUrl` is shown as a card on `/contact`, a profile link on `/about` and
`/hire`, a link in the footer, and in the owner's `Person` structured data (next to GitHub).
Empty values are simply hidden from the page (for example, clear `LinkedInUrl` to hide the LinkedIn
links). The same applies to `UpiId`: the `/support` page, the home page support section and the
Contact sidebar card only render when a UPI address is configured.

### AI chat model (optional)

The chat assistant needs no key. To let it also answer general questions outside the site, point it
at any OpenAI-compatible chat-completions API through the `Chat` section:

```json
"Chat": {
  "ApiKey": "",
  "BaseUrl": "https://api.openai.com/v1",
  "Model": "gpt-4o-mini",
  "TimeoutSeconds": 20,
  "RateLimitPerMinute": 10,
  "RateLimitMaxClients": 10000
}
```

Set the key with an environment variable so it never goes into a file or a commit:

```bash
# Linux / macOS
export Chat__ApiKey="sk-..."
# Optional: another OpenAI-compatible provider, for example Groq, OpenRouter or BytePlus ModelArk
export Chat__BaseUrl="https://api.groq.com/openai/v1"
export Chat__Model="llama-3.3-70b-versatile"
dotnet run --project Trendverse.Web --urls http://localhost:5210
```

```powershell
# Windows PowerShell
$env:Chat__ApiKey = "sk-..."
dotnet run --project Trendverse.Web --urls http://localhost:5210
```

On Render or Docker, add the same `Chat__ApiKey` (and optionally `Chat__BaseUrl`, `Chat__Model`) as
an environment variable in the host dashboard.

How it behaves:

- Local rules answer first. Trending topics, categories, keyword matches, ranking, API, contact,
  support, newsletter and privacy questions never call the model.
- Only a question the local rules cannot answer goes to the model, with a short system prompt that
  includes the current top topics. Live numbers still come only from the site data.
- The call runs on the server with a timeout (`TimeoutSeconds`, 5-60). The key is never sent to the
  browser.
- If the provider fails, times out or returns an empty reply, the visitor gets the normal local
  fallback text.
- **Per-IP rate limit:** one visitor address can send at most `RateLimitPerMinute` (default `10`,
  clamped to 1-240) requests to `POST /api/chat` per minute. Extra requests get `429 Too Many
  Requests` with a JSON message and `Retry-After: 60`, and never reach the AI model. Set it with
  `Chat__RateLimitPerMinute` (for example `20`) or `Chat:RateLimitPerMinute` in `appsettings.json`.
- **Real visitor address behind Cloudflare:** the limit key comes from Cloudflare's
  `CF-Connecting-IP` header when it is present, so each visitor behind Cloudflare gets their own
  limit instead of sharing the edge address. Without that header the app uses the proxy-aware
  connection address. IPv6 visitors are grouped by their `/64` network.
- **Bounded memory:** the limiter keeps at most `RateLimitMaxClients` (default `10000`, clamped
  to 100-1000000) visitor entries in memory at once. When the cap is reached, expired windows are
  removed first, then the oldest entries. Set the cap with `Chat__RateLimitMaxClients`.
- The limit is kept in memory per running instance and applies with or without a key.
- With no `Chat__ApiKey`, no AI request is made. The default stays free and key-free.

### Support payments (UPI)

`/support` turns `Contact:UpiId` into a payment entry point: the address is shown with a
copy-to-clipboard button, a `upi://pay?pa=…&pn=…&cu=INR` deep link opens any UPI app, and a QR
code sits beside it. The QR image is generated from the same configuration, so it can never
drift from the configured address:

```bash
python tools/generate-upi-qr.py   # rewrites Trendverse.Web/wwwroot/img/upi-qr.png
```

Tips are voluntary one-off transfers straight to the owner's UPI account — no card details, no
recurring charge, and nothing on the site is gated behind them.

### Ads (Google AdSense)

Ad support is built in but **switched off by default**. Nothing is rendered, no third-party script
is loaded and the Content-Security-Policy is not widened until you fill in the publisher id:

```json
"Ads": {
  "ClientId": "ca-pub-XXXXXXXXXXXXXXXX",
  "HomeSlot": "1234567890",
  "TopicSlot": "0987654321"
}
```

When `ClientId` is set, the app:

- loads the AdSense script in `<head>`,
- renders one responsive unit below the home page Top 10 and one at the top of the topic sidebar
  (`_AdSlot.cshtml`),
- adds the AdSense hosts to `script-src`, `img-src`, `connect-src` and `frame-src` in the CSP,
- serves `/ads.txt` with `google.com, pub-…, DIRECT, f08c47fec0942fa0`.

> AdSense pays out to a **bank account** (NEFT/EFT), not to UPI. UPI is only used by the voluntary
tips page. Approval also requires a live site on a stable domain — a temporary tunnel URL will not
be approved.

### SEO host

```json
"Seo": {
  "SiteUrl": ""
}
```

Leave it empty on localhost and preview deployments — canonical, Open Graph, JSON-LD and sitemap
URLs then follow the incoming host and `X-Forwarded-*` headers. Pin it to your production host
(e.g. `"https://trendverse.onrender.com"`) once the site is deployed.

---

## 📂 Project structure

```
TRENDVERSE/
├─ TRENDVERSE.sln
├─ .gitignore
├─ LICENSE
├─ README.md
├─ Dockerfile
├─ render.yaml
├─ .github/workflows/ci.yml   # restore, build and test on every push
├─ docs/
│  ├─ screenshots/            # README imagery
│  └─ GROWTH_AND_MONETIZATION.md
├─ tools/                     # local helper scripts (branding images, UPI QR)
├─ Trendverse.Tests/          # xUnit test suite
└─ Trendverse.Web/
   ├─ Program.cs              # DI, security headers, CSP, minimal API endpoints
   ├─ appsettings.json        # Seo + Ads + Analytics + Contact configuration
   ├─ Controllers/
   │  ├─ HomeController.cs
   │  ├─ TrendingController.cs
   │  ├─ CategoryController.cs
   │  ├─ SearchController.cs
   │  ├─ ContactController.cs      # /contact - the Contact Us page
   │  ├─ SupportController.cs      # /support - UPI tips page
   │  └─ Api/TrendverseApiController.cs
   ├─ Filters/
   │  ├─ SeoActionFilter.cs      # per-page <title>/description/canonical/OG
   │  ├─ SeoRedirectMiddleware.cs # 301 legacy URLs → clean URLs
   │  └─ VisitorCounterMiddleware.cs # records page views (skips api/static)
   ├─ Models/                  # one type per file
   │  ├─ CategoryInfo.cs
   │  ├─ TrendingTopic.cs
   │  ├─ NewsArticle.cs
   │  ├─ TrendingSnapshot.cs
   │  ├─ SearchResult.cs
   │  └─ ViewModels/           # Home/Search/TopicDetails/Category/Today/Error view models
   ├─ Services/
   │  ├─ Core/
   │  │  ├─ ITrendingService.cs
   │  │  ├─ TrendingService.cs    # aggregation, dedupe, cache, search, related topics
   │  │  ├─ CategoryCountProvider.cs
   │  │  ├─ NewsService.cs
   │  │  ├─ SampleDataProvider.cs # offline fallback (clearly marked as sample)
   │  │  ├─ TrendingRefreshService.cs # background auto-refresh
   │  │  ├─ ImageUrlPolicy.cs     # blocks non-HTTPS / malformed thumbnails (CSP safe)
   │  │  ├─ CategoryCatalog.cs    # 18 categories + keyword classifier
   │  │  ├─ ContactOptions.cs     # contact details bound from configuration
   │  │  ├─ VisitorCounter.cs     # in-memory visitors / page views / online-now stats
   │  │  ├─ VisitorIdentity.cs    # anonymous SHA-256 visitor id (no raw IP stored)
   │  │  ├─ VisitorStatsStore.cs  # persists visitor stats across restarts
   │  │  ├─ BotUserAgent.cs       # crawler/bot user-agent signatures (excluded from counts)
   │  │  ├─ AdOptions.cs          # AdSense client id + ad slot ids
   │  │  └─ AnalyticsOptions.cs   # analytics script url + website id
   │  ├─ Feeds/
   │  │  ├─ RssFeedService.cs     # dependency-free RSS / RDF / Atom parser
   │  │  ├─ GoogleTrendsService.cs# ht:approx_traffic + rank parsing
   │  │  ├─ GdeltService.cs       # optional source (GDELT DOC 2.0), fails gracefully
   │  │  └─ FeedSources.cs        # 29 verified live feeds
   │  └─ Seo/                    # SEO metadata, sitemap, structured data
   │     ├─ ISeoService.cs
   │     ├─ SeoService.cs
   │     ├─ SeoUrlBuilder.cs     # canonical path mapping + slug helper
   │     ├─ SeoMetadata.cs
   │     ├─ SitemapBuilder.cs
   │     └─ StructuredDataBuilder.cs
   ├─ Data/sample-topics.json  # offline fallback entries
   ├─ Views/
   │  ├─ Home/ Index, About, Privacy
   │  ├─ Trending/ Index, Today, Details
   │  ├─ Category/ Index, All
   │  ├─ Search/ Index
   │  ├─ Contact/ Index          # the Contact Us page
   │  ├─ Support/ Index          # /support - UPI tips, QR and what support pays for
   │  └─ Shared/ _Layout, _TopicCard, _SupportCard, _AdSlot, Error
   └─ wwwroot/
      ├─ favicon.ico
      ├─ css/site.css          # complete design system (dark + light)
      ├─ js/site.js            # theme, nav, search, filters, reveal, share, toast
      ├─ img/                  # logo, touch icon, OG cover, UPI QR
      └─ lib/                  # local Bootstrap assets (no build step required)
```

---

## 🔌 API Reference

All endpoints return JSON. The `/api/*` minimal endpoints and the `/api/v1/*` controller mirror
the same behaviour — pick whichever fits your client.

| Method | Endpoint | Description |
|---|---|---|
| `POST` | `/api/chat` | Built-in AI chat assistant. Body: `{ "message": "What's trending now?" }`. Returns `{ reply, topics[], suggestions[], isLive, generatedAt }`. Site answers come from the live snapshot; general questions use the optional AI model when `Chat:ApiKey` is set. Limited to `Chat:RateLimitPerMinute` requests per minute per visitor address (default 10; key from Cloudflare `CF-Connecting-IP` when present, otherwise the proxy-aware connection address); over the limit it returns `429` with `Retry-After: 60`. |
| `GET` | `/api/health` | Liveness probe. |
| `GET` | `/api/trending` | Full snapshot envelope: `{ generatedAt, isLive, count, liveSources[], failedSources[], topics[] }`. |
| `GET` | `/api/trending/top?count=10` | Top trending topics, ordered by the real source rank when available. |
| `GET` | `/api/trending/category/{category}` | Topics for a category slug (e.g. `cricket`, `artificial-intelligence`). |
| `GET` | `/api/trending/search?query=&category=&sort=` | Search. `sort` = `latest` (default) or `popularity`. |
| `GET` | `/api/categories` | The 18 categories with live topic counts. |
| `GET` | `/api/news/latest?count=20` | Most recent articles across all sources. |
| `GET` | `/api/stats` | Visitor stats: `{ visitorsToday, pageViewsToday, visitorsOnline, totalVisitors, visitorsYesterday, pageViewsYesterday, dailyHistory, generatedAt }`. `dailyHistory` holds the archived (page views, unique visitors) of the last 30 UTC days. |
| `GET` | `/api/movers` | The velocity layer: `{ generatedAt, isLive, snapshotCount, rising[], newcomers[], crossSource[] }`. |
| `GET` | `/api/poll` | Today's poll with options and share percentages, or `null` when there is no live data. |
| `POST` | `/api/poll/vote` | Records one vote (`optionId`). Antiforgery token required. |
| `GET` | `/api/reactions/{topicId}` | Reaction tallies; every reaction key is always present. |
| `POST` | `/api/reactions` | Adds one reaction (`topicId`, `kind`). Antiforgery token required. |
| `GET` | `/api/engagement/token` | Antiforgery token for the anonymous engagement POSTs. |
| `GET` | `/news-sitemap.xml` | Google News sitemap (last two days). |
| `GET` | `/llms.txt` | Machine-readable map of canonical pages and data endpoints. |
| `GET` | `/data/trends.csv` | The current snapshot as CSV for spreadsheets and notebooks. |
| `GET` | `/api/v1/...` | Same set, attribute-routed controller version. |

**Example**

```bash
curl "http://localhost:5210/api/trending/top?count=5"
```

```json
[
  {
    "id": "gt-b38e67717ff1bc20",
    "title": "suvarna keralam lottery results",
    "description": "...",
    "source": "Onmanorama",
    "category": "Government and Jobs",
    "publishedAt": "2026-11-27T12:41:00+00:00",
    "isLive": true,
    "hasPopularitySignal": true,
    "rank": 1,
    "traffic": "2000+",
    "origin": "GoogleTrends"
  }
]
```

### Topic model

| Field | Meaning |
|---|---|
| `isLive` | `true` when the item came from a live source, `false` for offline sample entries. |
| `hasPopularitySignal` | `true` only when the publisher supplied a rank / search-volume signal. |
| `rank` | Position published by the source (currently Google Trends). `null` when unknown. |
| `traffic` | Approximate search volume exactly as published by the source (e.g. `2000+`). |
| `origin` | `Google Trends`, `RSS`, `GDELT` or `Sample`. |

---

## 🔎 SEO

Search-engine optimisation is built into the app, not bolted on:

- **Clean, pretty URLs** for every page — `/`, `/trending`, `/categories`,
  `/category/{slug}`, `/topic/{id}`, `/search?query=`, `/about`, `/contact`, `/support`, `/privacy`.
  Legacy routes (`/Category?slug=…`, `/Trending/Details/{id}`) **301** to the
  canonical URL via `SeoRedirectMiddleware`, with tracking parameters stripped.
- **Per-page metadata** injected by the global `SeoActionFilter`:
  unique `<title>` (≤ 65 chars, brand never duplicated), `<meta description>`
  (≤ 158 chars), `<link rel="canonical">`, `<meta name="robots">` and a
  `googlebot` directive.
- **Index control** — `index, follow` on content pages; `noindex, follow` on
  4xx pages and on pages with meaningful query strings (search results and
  filtered listings), so thin/duplicate URLs never dilute the index.
- **Open Graph & Twitter cards** on every page, with a branded
  `1200×630` `og-cover.png`, image dimensions and alt text.
- **JSON-LD structured data** (schema.org): `WebSite` + `SearchAction`,
  `Organization`, `CollectionPage`, `ItemList`, `BreadcrumbList`, `NewsArticle`
  and `Person` (the site owner, on `/contact`).
- **`/robots.txt`** — allows crawling, explicitly allows `/search`, disallows
  `/api/`, sets `Crawl-delay` and advertises the sitemap.
- **`/sitemap.xml`** — auto-generated XML sitemap covering the core pages, all 18 category pages
  and up to 150 topic pages, with an honest `lastmod` taken from the freshest story so crawlers
  recrawl the live listings.
- **`/feed.xml`** — RSS 2.0 feed of the top 40 topics, advertised through a
  `<link rel="alternate" type="application/rss+xml">` tag on every page.
- **Per-page share images** — topic pages use the story's own HTTPS thumbnail for
  `og:image`/`twitter:image` (falling back to the branded cover), which is what makes cards and
  Google Discover entries clickable.
- **Proxy-aware absolute URLs** — canonical, OG, JSON-LD and sitemap URLs honour
  `X-Forwarded-Proto` / `X-Forwarded-Host`, so they are correct behind a CDN or
  reverse proxy. Set `Seo:SiteUrl` in `appsettings.json` to pin the production host.
- **Branded 404** — custom error page that keeps the originally requested URL as
  its canonical, so soft-404s are avoided.
- **Accessible, indexable content** — semantic headings, descriptive `alt` text
  on thumbnails, and a single `<h1>` per page.

---

## 📡 Data Sources & Data Honesty

TRENDVERSE only uses **free and publicly accessible** sources:

- **Google Trends** – `https://trends.google.com/trending/rss?geo=IN` (real rank + approximate traffic).
- **29 publisher RSS/Atom feeds** – BBC, The Guardian, TechCrunch, The Verge, Ars Technica, NASA,
  The Hindu, NDTV, ESPNcricinfo, The Indian Express, Business Standard, Hindustan Times, Mint,
  Polygon, IGN, Wired, Scientific American, Healthline, AutoCar, etc.
- **GDELT DOC 2.0 API** – optional; queried with the current Google Trends terms to surface
  related global wire stories. The public endpoint is aggressively rate-limited, so a failed
  request is logged, the source is reported as unavailable in `failedSources`, and the page
  continues with the remaining live sources. GDELT publishes no popularity figures, so items
  from this source never show a rank or search-volume badge.

> **No fabricated numbers.** TRENDVERSE never invents search volumes, rankings, percentages or
> popularity scores. A trend badge is rendered **only** when the upstream source published that
> value, and every card is clearly tagged `LIVE` (from a live source) or `SAMPLE` (offline
> fallback). The "Last updated" timestamp always reflects the real snapshot build time.

If the network is unavailable, the site transparently falls back to `Data/sample-topics.json`,
whose entries are labelled `SAMPLE` and link to internal category pages.

---

## 🛡️ Security & Performance

- Strict **Content-Security-Policy** (`default-src 'self'`, `img-src 'self' data: https:`,
  `script-src 'self' 'unsafe-inline'`, …) plus
  `X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy` and `Permissions-Policy`.
- All front-end libraries (Bootstrap, Bootstrap Icons) are **self-hosted** under `wwwroot/lib`,
  so the app has no runtime CDN dependency and works fully offline.
- Razor auto-encodes all output; user input is validated and length-limited (search ≤ 120 chars).
- **No secrets, API keys or connection strings** are required or stored in the repository.
- **No database and no personal data** — contact details are published by the owner on the
  Contact Us page; visitors are never tracked with cookies, and the visitor counter keeps only an
  anonymous truncated hash (never an IP address or user agent).
- Payment details never touch the app: the UPI address is static configuration and the payment
  happens inside the visitor's own banking app, so no card, bank or UPI credential is collected.
- `IMemoryCache` + a shared background refresh means each source is fetched at most once per cycle.
- `async`/`await` throughout, parallel source fetching with `Task.WhenAll`.
- `loading="lazy"` on images, `defer` on scripts, CSS custom properties instead of a CSS framework
  for the custom design system.
- Response caching enabled, static files served with long-lived cache headers.
- **Brotli + gzip response compression** for HTML, CSS, JS and JSON.
- The two custom assets (`site.css`, `site.js`) are **minified** in production and served with
  cache-busting hashes (`asp-append-version`).
- API responses send `Cache-Control: public, max-age=60` so a CDN can absorb bursts; the stats
  and health endpoints are `no-store`.

---

## 🧪 Testing & Verification

```bash
dotnet build            # 0 warnings, 0 errors
dotnet test             # 275 tests covering feeds, SEO, controllers, middleware and services
dotnet run --project Trendverse.Web
```

Verified behaviour includes: all MVC pages returning `200` (and `404` for unknown topics/categories),
all eight API endpoints returning valid JSON, live vs. sample badges rendering correctly, category
filtering, keyword search, both sort orders, the empty-state path, the Contact Us page and the
background refresh cycle.

---

## ☁️ Deployment

TRENDVERSE is a standard ASP.NET Core app with **no database**, so it deploys to any
host that runs .NET 10. The app honours the `PORT` environment variable used by
Render, Railway, Fly.io, Azure App Service and Heroku.

### One-click free deploy (Render Blueprint)

Render has no native .NET runtime, so [`render.yaml`](render.yaml) deploys the repo's
[`Dockerfile`](Dockerfile) on the free plan. The app reads Render's `PORT` environment variable and
serves on `0.0.0.0`.

1. Sign in at [render.com](https://render.com) with GitHub.
2. **New → Blueprint** → select `ThePrabhanshu-dev/TRENDVERSE` → **Apply**.
3. Render asks for the value of `Chat__ApiKey`. Paste your AI provider key, or leave it empty to
   keep the local, key-free chat bot. You can change it later under **Environment**.
4. Wait for the build to finish, then open the service URL.

You get a permanent HTTPS URL like `https://trendverse.onrender.com`. It is not on the shared
tunnel domain, so Brave and Chrome open it without the red "Dangerous site" warning. Free instances
sleep after ~15 minutes without traffic; the [uptime pinger](#uptime-pinger-keeps-free-instances-awake)
keeps it awake.

The service name in [`render.yaml`](render.yaml) is `trendverse-prabhanshu`, so the URL will be
`https://trendverse-prabhanshu.onrender.com` unless that name is taken. After the first deploy, put
the new URL into the *Live demo* section above and the `/contact` mention at the bottom, commit and
push. The live site link should not stay on a `trycloudflare.com` address once Render is running.

To add the key later: Render → your service → **Environment** → add `Chat__ApiKey` (and optionally
`Chat__BaseUrl`, `Chat__Model`, `Chat__RateLimitPerMinute`) → save. Render redeploys automatically.

### Docker

```bash
docker build -t trendverse .
docker run -p 8080:8080 trendverse
```

The [Dockerfile](Dockerfile) is a multi-stage build that publishes the app and runs it
as a non-root user with a `/api/health` health check.

Runtime state (newsletter subscribers, visitor stats, supporters) is written to
`App_Data/`. It is **excluded from the publish output and from the Docker build
context**, so subscriber e-mail addresses never end up inside an image. The app
recreates the folder at runtime — see
[§8.1 of the deployment checklist](docs/DEPLOYMENT.md) for how to persist it on a
disk or a volume.

### Quick public tunnel (Cloudflare)

```bash
cloudflared tunnel --url http://localhost:5210
```

This prints a temporary `https://<random>.trycloudflare.com` URL — handy for sharing the
site instantly while keeping it on your own machine.

> Brave and Chrome can show a red "Dangerous site" warning for `trycloudflare.com` addresses
> because the shared tunnel domain is on their phishing safety lists. That warning is not caused by
> the TRENDVERSE code. Use the Render Blueprint or a named Cloudflare tunnel on your own domain for
> a link that opens without a warning.

If `cloudflared` is not installed globally, drop the Windows binary in `tools/` (it is
git-ignored) and run `tools\cloudflared.exe tunnel --url http://localhost:5210` instead.

#### Keep the README site link in sync

The README on GitHub always carries the current public site URL. After (re)starting the tunnel run:

```bash
npm run site:link              # picks the newest URL out of tunnel.log
npm run site:link -- https://<new-subdomain>.trycloudflare.com
git add README.md && git commit -m "docs: update the live site link" && git push
```

`npm run site:link` rewrites every `trycloudflare.com` link in [README.md](README.md) — the live-demo
badge, the *Live demo* section and the `/contact` link — so the published README always points at the
running site.

### Any other .NET host

```bash
dotnet publish Trendverse.Web -c Release -o ./publish
./publish/Trendverse.Web     # set PORT=8080 in the host dashboard
```

### GitHub Actions CI

[`.github/workflows/ci.yml`](.github/workflows/ci.yml) restores, builds and runs the
full test suite on every push and pull request to `main`. A second job verifies that the
committed minified assets match their sources, and a third builds the Docker image and
fails if runtime data or development-only config ends up inside it.

### Uptime pinger (keeps free instances awake)

[`.github/workflows/keep-alive.yml`](.github/workflows/keep-alive.yml) pings
`https://your-domain.in/api/health` every 10 minutes, so a free Render instance never sleeps
and the first visitor does not eat a 30-second cold start. It also works as an uptime monitor —
the job turns red if the endpoint stops answering.

Setup: GitHub → **Settings → Secrets and variables → Actions → New repository secret** →
`SITE_URL` = your live URL.

---

## 🎨 Front-end assets

The custom design system lives in `Trendverse.Web/wwwroot/css/site.css` and
`Trendverse.Web/wwwroot/js/site.js`. Production serves the minified builds; development serves
the readable sources so edits show up immediately.

```bash
npm install                 # once - installs the minifiers
npm run build:assets        # regenerate site.min.css / site.min.js
npm run check:assets        # verify the committed minified files are in sync (CI runs this)
```

CI fails the build if you edit a source file without regenerating the minified version.

---

## 📈 Growth & monetization

[`docs/GROWTH_AND_MONETIZATION.md`](docs/GROWTH_AND_MONETIZATION.md) is the playbook for getting
traffic and earning from it: a permanent domain and Search Console setup, the content that
actually ranks for a trends site, distribution channels, and the realistic income ladder from UPI
tips to AdSense and affiliates.

[`docs/DEPLOYMENT.md`](docs/DEPLOYMENT.md) is the step-by-step launch checklist — domain,
Cloudflare, Search Console, Bing, sitemap, uptime pinger, newsletter provider, AdSense, affiliates
and the 30-day routine.

---

## 📬 Contact

Questions, ideas, bug reports or collaboration requests are all welcome.

| | |
|---|---|
| **Name** | Prabhanshu Shukla |
| **Role** | Full-Stack Developer & DevOps Engineer |
| **E-mail** | [prabhanshukla333@gmail.com](mailto:prabhanshukla333@gmail.com) |
| **Phone** | [+91 6394831599](tel:+916394831599) |
| **WhatsApp** | [+91 6394831599](https://wa.me/916394831599) |
| **Location** | India (IST, UTC+5:30) |
| **GitHub** | [@ThePrabhanshu-dev](https://github.com/ThePrabhanshu-dev) |
| **LinkedIn** | [Prabhanshu Shukla](https://www.linkedin.com/in/prabhanshu-shukla/) |
| **Repository** | [ThePrabhanshu-dev/TRENDVERSE](https://github.com/ThePrabhanshu-dev/TRENDVERSE) |

The same details are published on the site at **`/contact`**.

---

## 📄 License & Credits

Released under the [MIT License](LICENSE).

- [ASP.NET Core](https://learn.microsoft.com/aspnet/core) · [.NET 10](https://dotnet.microsoft.com/)
- [Bootstrap 5](https://getbootstrap.com/) & [Bootstrap Icons](https://icons.getbootstrap.com/)
- [Google Trends](https://trends.google.com/) and the publishers whose public RSS feeds power TRENDVERSE.

> *TRENDVERSE is an independent demo project. It is not affiliated with, endorsed by, or sponsored
> by Google or any of the news publishers whose feeds are aggregated. Article headlines, descriptions
> and links remain the property of their respective owners.*
