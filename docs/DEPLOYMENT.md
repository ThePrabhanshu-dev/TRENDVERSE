# Deployment & launch checklist

Everything in [`GROWTH_AND_MONETIZATION.md`](GROWTH_AND_MONETIZATION.md) that has to happen
outside the code, in the order that unblocks the next step. Tick the boxes as you go.

The site is an ASP.NET Core MVC + Web API app (`.NET 10`), deployed as a single container.
`render.yaml` is a ready-made Render blueprint.

---

## 1. Permanent address (do this first)

| # | Step | Where | Done |
|---|------|-------|------|
| 1.1 | Deploy the repo to Render (blueprint builds the [`Dockerfile`](../Dockerfile) on the free plan; set `Chat__ApiKey` only if you want the AI model) | render.com → New → Blueprint | ☐ |
| 1.2 | Confirm the service is healthy: `https://<name>.onrender.com/api/health` returns `200` | browser / curl | ☐ |
| 1.3 | Buy a domain (₹300–₹900/yr for `.in` / `.xyz` / `.com`) | Cloudflare Registrar / Namecheap | ☐ |
| 1.4 | Add the domain to Cloudflare (free plan: CDN, HTTPS, DNS) | dash.cloudflare.com | ☐ |
| 1.5 | Point the domain at the host (`A`/`CNAME` to the Render host) | Cloudflare → DNS | ☐ |
| 1.6 | Pin the canonical host so canonical tags, OG URLs, JSON-LD and `sitemap.xml` all use one origin | `Trendverse.Web/appsettings.json` → `Seo:SiteUrl` | ☐ |
| 1.7 | Set the same value in production environment variables | Render → Environment | ☐ |

```json
"Seo": {
  "SiteUrl": "https://your-domain.in"
}
```

> `Seo:SiteUrl` is intentionally **empty** in the committed `appsettings.json` so local and
> preview deployments follow the request host. Set it explicitly in production — leaving it
> empty there splits ranking signals across `onrender.com` and your domain.

> The environment variable that overrides it is `Seo__SiteUrl`.

### 1.8 Keep the free instance awake

Free Render instances sleep after ~15 minutes of inactivity, and a cold start costs
~30 seconds. Two options — use either or both:

- **GitHub Actions pinger (built in).** [`.github/workflows/keep-alive.yml`](../.github/workflows/keep-alive.yml)
  runs every 10 minutes and pings `/api/health`. It also acts as the uptime monitor: the job
  turns red if the endpoint stops answering.
  Setup: GitHub → **Settings → Secrets and variables → Actions → New repository secret** →
  `SITE_URL` = `https://your-domain.in`.
- **UptimeRobot (free, 5-minute interval).** Add a monitor for `https://your-domain.in/api/health`,
  set the alert contact to email. Same effect, plus email alerts.

---

## 2. Get indexed (week 1, ~1 hour)

| # | Step | Where | Done |
|---|------|-------|------|
| 2.1 | Google Search Console → add **domain** property → DNS TXT verification | search.google.com/search-console | ☐ |
| 2.2 | Submit `https://your-domain.in/sitemap.xml` | Search Console → Sitemaps | ☐ |
| 2.3 | Bing Webmaster Tools → same sitemap (Bing feeds DuckDuckGo and ChatGPT-style search) | bing.com/webmasters | ☐ |
| 2.4 | Check **Page indexing → Pages**; fix anything reported *Crawled – currently not indexed* | Search Console | ☐ |
| 2.5 | Validate structured data on `/`, a `/category/*` and a `/topic/*` page | search.google.com/test/rich-results | ☐ |
| 2.6 | Confirm `https://your-domain.in/robots.txt` advertises the sitemap | browser | ☐ |
| 2.7 | Confirm `og:image` resolves to a real 1200×630 PNG (`/img/og-cover.png`) | browser / curl | ☐ |

The app emits `WebSite`, `Organization`, `ItemList`, `BreadcrumbList` and `NewsArticle`
JSON-LD, and sets `noindex, follow` on filtered/search URLs — keep that protection, it stops
thin duplicate pages from diluting the crawl budget.

---

## 3. Content depth (week 2)

| # | Step | Where | Done |
|---|------|-------|------|
| 3.1 | Category intros are live for all 18 categories (100–150 words each) | `Trendverse.Web/Services/Content/CategoryContent.cs` | ☑ |
| 3.2 | Daily hub is live with a dated H1, top 10, "last updated" stamp | `/trending/today` | ☑ |
| 3.3 | Evergreen explainers are live (UPI, Google Trends, AI tools, …) | `/explainer` | ☑ |
| 3.4 | Weekly roundup with the site's own chart is live | `/trending/week` | ☑ |
| 3.5 | Keep the daily cadence — write the "why is this trending" summary daily | editorial | ☐ |

---

## 4. Distribution (week 3)

| # | Step | Where | Done |
|---|------|-------|------|
| 4.1 | Post the Top 10 daily to a WhatsApp Channel | manual | ☐ |
| 4.2 | Post one trend + link to X/Twitter | manual | ☐ |
| 4.3 | Record one 20-second short-form video of the Top 10 | manual | ☐ |
| 4.4 | Newsletter provider is configured and the weekly briefing is sent | see below | ☐ |
| 4.5 | RSS feed is live and submitted to aggregators | `/feed.xml` | ☑ |

### Newsletter setup

`NewsletterService` forwards to a real provider when configured and always stores the address
locally, so nothing is lost if the provider is down.

| Provider | Setting | Notes |
|---|---|---|
| Buttondown | `Newsletter:Provider` = `buttondown`, `Newsletter:ApiKey`, `Newsletter:ListId` | simplest, free tier up to 100 subscribers |
| Brevo | `Newsletter:Provider` = `brevo`, `Newsletter:ApiKey`, `Newsletter:ListId` | free tier 300 emails/day |

Environment variable form: `Newsletter__Provider`, `Newsletter__ApiKey`, `Newsletter__ListId`.
The form is at `/newsletter`.

---

## 5. Monetise (week 4)

### 5.1 UPI tips (live now)

- [ ] Test the flow end to end with ₹1 from a real UPI app (`/support`).
- [ ] Confirm the QR still matches `Contact:UpiId` — after changing the UPI id rerun
      `python tools/generate-upi-qr.py`.
- [ ] Sign up for the Tip/Supporters wall so supporters can opt in with their name
      (`/supporters`).

### 5.2 Display ads (AdSense)

The plumbing is already built and stays **off** until a publisher id is configured. There is no
separate on/off switch: ads are on while `Ads:ClientId` is filled and off when it is empty.

| Setting | Purpose |
|---|---|
| `Ads:ClientId` | AdSense publisher id (`ca-pub-…`). Turns ads on, serves `/ads.txt` **and** widens the CSP for the ad hosts. Clear it to switch ads off. |
| `Ads:HomeSlot` | Slot id for the home page unit |
| `Ads:TopicSlot` | Slot id for the topic/article unit |

- [ ] Apply to AdSense once the site has real traffic (AdSense wants a live site with genuine content).
- [ ] After approval, set the three settings above and redeploy.
- [ ] Confirm `https://your-domain.in/ads.txt` loads with your publisher id.
- [ ] Confirm the ad hosts are reachable under the CSP (only widened when `Ads:ClientId` is set).

Keep at most 2–3 units, and never above the fold on mobile — it hurts Core Web Vitals.

### 5.3 Affiliate links

`appsettings.json` has three affiliate slots. All are off: `Affiliate:Enabled` is `false` and
each slot has an empty `Url` until you add your own approved link. A card renders only when
`Affiliate:Enabled` is `true` **and** that slot's `Url` is filled, so leave both alone until your
account is approved. Never paste a plain homepage link or a link you are not approved for.

| Slot | Where it shows | What to do |
|---|---|---|
| Amazon | Artificial Intelligence, Technology and Gaming category pages | Join Amazon Associates India, then paste your approved tracking link into the `Url` of the Amazon slot in `Affiliate:Slots` |
| Flipkart | Technology and Gaming category pages | Join Flipkart Affiliate, then paste your approved tracking link into the `Url` of the Flipkart slot in `Affiliate:Slots` |
| Hostinger | `/api` and `/about` pages | Join the Hostinger affiliate programme, then paste your approved tracking link into the `Url` of the Hostinger slot in `Affiliate:Slots` |

- [ ] Apply to Amazon Associates India, Flipkart Affiliate and the Hostinger affiliate programme.
- [ ] Paste each approved link into its slot `Url`, set `Affiliate:Enabled` to `true`, and redeploy.
- [ ] Placement is contextual only (the categories and pages in the table) — never on every card.
- [ ] The disclosure partial (`_AffiliateBlock.cshtml`) is already rendered next to every affiliate link.

### 5.4 Sponsorship & services

- [ ] A sponsor slot is available per category via the `Sponsor` config section and
      `_SponsorStrip.cshtml` — fill it in when you sell one.
- [ ] The "Hire me" link is in the header and points at `/hire` — keep it visible.
- [ ] Only build the paid API tier once a developer actually asks for it.

---

## 6. Speed & trust (ongoing)

- [ ] Run PageSpeed Insights on the live domain; the CSS/JS are minified and served compressed.
- [ ] Cloudflare is in front of the domain (HTTPS + caching + basic bot protection).
- [x] `/about` names the person behind the site and links the GitHub repo — done.
- [x] The daily hub shows a visible "last updated" date — done.
- [ ] Run `npm run build:assets` after any change to `site.css` / `site.js`.
      CI fails the build if the committed `site.min.*` files are out of date
      (`npm run check:assets`).

---

## 7. 30-day checklist

**Week 1 — foundation**
- [ ] Deploy to a permanent host; buy/point a domain; set `Seo:SiteUrl`.
- [ ] Verify Search Console + Bing; submit `sitemap.xml`.
- [ ] Confirm `/support` funds reach the right UPI account (test with ₹1).
- [ ] Add the domain to Cloudflare (free CDN + HTTPS).

**Week 2 — content depth**
- [x] Write 100–150 word intros for the most valuable categories.
- [x] Ship `/trending/today` with a dated H1 and a short human summary.
- [x] Publish evergreen explainers.

**Week 3 — distribution**
- [ ] Post the Top 10 daily to WhatsApp Channel + X + one short-form video.
- [ ] Set up the real newsletter and move the existing form onto it.
- [x] Add `/feed.xml`.

**Week 4 — measure and monetise**
- [ ] Review Search Console queries; rewrite titles for pages with impressions but no clicks.
- [ ] Apply to AdSense (only if traffic is real) or set up 3–4 affiliate placements.
- [x] Add a "Hire me" entry point for freelance work.

---

## 8. Rollback / troubleshooting

| Symptom | Fix |
|---|---|
| Site 404s after a bad deploy | Render → *Previous deploy* → **Rollback** |
| Cold starts on every visit | Enable the pinger (§1.8) |
| Canonical/sitemap point at the wrong host | `Seo:SiteUrl` is set or missing — set it to the final origin |
| Ads do not render | `Ads:ClientId` empty, or the account is not approved |
| CSP blocks ads | CSP is only widened when `Ads:ClientId` is set — set it, then hard-reload |
| Newsletter submissions are stored but no mail arrives | Provider key / list id missing or wrong |
| Subscribers or supporters disappear after a redeploy | `App_Data/` is not persisted — see §8.1 |

### 8.1 Persist `App_Data/` (read this before going live)

The app stores its runtime state as JSON files under `App_Data/`:

| File | Holds |
|------|-------|
| `newsletter-subscribers.json` | e-mail addresses of newsletter subscribers |
| `supporters.json` | names/messages of opted-in supporters |
| `visitor-stats.json` | daily visitor counters |
| `trend-history.json` | cached trend snapshots |

`App_Data/` is **excluded from the publish output** (and from the Docker build context) so
subscriber e-mail addresses never end up inside a container image or a deployment bundle.

That also means it starts empty on every deploy, and on a free Render instance the disk is
ephemeral — a restart wipes the subscribers and the supporters wall. If you care about either:

- **Render (recommended):** give the service a **disk** (Render → the service → *Disks* →
  mount path `/var/data`), then point the app at it with the environment variables
  `Newsletter__DataFile=/var/data/newsletter-subscribers.json`,
  `Supporters__DataFile=/var/data/supporters.json` and
  `VisitorCounter__DataFile=/var/data/visitor-stats.json`.
- **Docker:** mount a named volume at `/app/App_Data`, or set the same environment variables
  to a path on that volume.

Until then, treat newsletter subscribers as a provider-side list (Buttondown/Brevo keep their
own copy) rather than something the site stores permanently.
