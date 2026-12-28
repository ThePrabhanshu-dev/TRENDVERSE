# Growing TRENDVERSE and earning from it

A practical plan, written for this codebase as it exists today. The order matters: nothing
below works well until step 1 is fixed, because a site on a random `trycloudflare.com` URL
cannot be indexed, ranked or remembered.

> **Status (see [`DEPLOYMENT.md`](DEPLOYMENT.md) for the full checklist).** Most of the code
> work below is done and shipped: the daily hub (`/trending/today`), evergreen explainers
> (`/explainer`), the weekly roundup with the site's own chart (`/trending/week`), category
> intros for all 18 categories, the RSS feed (`/feed.xml`), the newsletter wired to Buttondown
> or Brevo, the sponsor strip, affiliate placements with disclosure, the supporters wall, the
> "Hire me" entry point, minified + compressed assets, and the `/api/health` endpoint. What is
> left is the part that needs accounts and money — a domain, Cloudflare, Search Console, Bing,
> AdSense, and the editorial/distribution routine.

---

## 1. The blocker: give the site one permanent address

`README.md` currently advertises the site at
`https://realistic-danny-revelation-hobbies.trycloudflare.com`. That URL changes every time
the tunnel restarts.

Why that kills traffic:

- Google can crawl it once and then hits a dead host; **Search Console will never let you
  verify** ownership of a host you do not control.
- Every restart resets the site's identity for search engines, link previews and Google
  Discover.
- Nobody can bookmark, share or cite it — the single biggest source of returning visitors is
  gone.

**Do this first (free is fine):**

1. Deploy with the existing [`render.yaml`](../render.yaml) blueprint on Render (or Railway /
   Fly.io / Azure). You get `https://<name>.onrender.com` — permanent and HTTPS.
2. Buy a cheap domain (₹300–₹900/year for `.in` / `.xyz` / `.com` on Cloudflare Registrar or
   Namecheap) and point it at the host. A real domain also makes UPI tips and sponsorship
   conversations credible.
3. Set the canonical host in `Trendverse.Web/appsettings.json`:

   ```json
   "Seo": { "SiteUrl": "https://your-domain.in" }
   ```

   This pins canonical tags, Open Graph URLs, JSON-LD and `sitemap.xml` to one host instead of
   following whatever host the request arrived on. Leaving it empty on production splits
   ranking signals across `onrender.com` and your custom domain.
4. Free Render instances sleep after inactivity. Either accept the cold start, or put a free
   uptime pinger on `/api/health` (UptimeRobot) — a 30-second first load loses most visitors.
   **Done:** a GitHub Actions pinger is included at
   [`.github/workflows/keep-alive.yml`](../.github/workflows/keep-alive.yml). Set the `SITE_URL`
   repository secret and it pings `/api/health` every 10 minutes, which keeps the instance warm
   and doubles as an uptime monitor.

---

## 2. Get indexed (week 1, ~1 hour of work)

1. **Google Search Console** → add the domain property → DNS verification → submit
   `https://your-domain.in/sitemap.xml`. The sitemap already covers the home page, all 18
   categories, up to 150 topic pages, and `/support`.
2. **Bing Webmaster Tools** → same sitemap. Bing also feeds DuckDuckGo and ChatGPT-style
   search, which is a growing slice of referral traffic.
3. Check **Page indexing → Pages**: fix anything reported as *Crawled – currently not indexed*
   (usually thin topic pages, see step 3).
4. Validate structured data with the Rich Results Test on `/`, a `/category/*` page and a
   `/topic/*` page. The app emits `WebSite`, `Organization`, `ItemList`, `BreadcrumbList` and
   `NewsArticle` — those are what earn rich results.
5. The site already sets `noindex, follow` on filtered/search URLs. Keep it that way; that
   protection is what stops thin duplicate pages from diluting the crawl budget.

**Verify the basics once on production:** `https://your-domain.in/robots.txt` must advertise
the new sitemap, and `og:image` must resolve to a real 1200×630 PNG (it currently points at
`/img/og-cover.png`, which exists).

---

## 3. Make pages worth ranking

Right now most of the indexable surface is auto-generated: 18 category pages and topic pages
built from RSS headlines. Google rarely ranks those for competitive queries, because the same
headline exists on the publisher's site with more authority.

What actually ranks for a trending site:

- **A daily hub page** — `Trending in India Today` with a dated H1, the top 10, and a short
  human-written summary of *why* each thing is trending. Freshness is the one advantage you
  have over publishers. Consider a route like `/trending/today` with a `dateModified` stamp
  and the date in the title.
- **Evergreen explainers** — "What is UPI and how do UPI payments work", "How Google Trends
  ranks searches", "Best AI tools trending this month". These keep earning traffic on days
  when nothing is trending.
- **Original numbers** — you already have honest ranking signals in `TrendingTopic.Rank` and
  `Traffic`. A weekly "most-searched topics this week" post with your own chart is data nobody
  else publishes, and it earns backlinks.
- **Category intros** — 100–150 words of real copy at the top of each `/category/{slug}` page
  (what the category covers, how topics are picked, how often it updates). Thin listing pages
  with no prose are the default cause of "Crawled – currently not indexed".

Keep the honesty rules from the README: never invent a search volume or a rank. It is a real
differentiator and it is what makes the numbers citable.

---

## 4. Distribution: how people actually find a trends site

Search is slow (3–6 months). These channels move in days:

| Channel | What to post | Why it works |
|---|---|---|
| **WhatsApp Channels / Telegram** | 3–5 "top trends right now" cards every morning | Indian trends traffic is overwhelmingly mobile + messaging |
| **Instagram Reels / YouTube Shorts** | 20-second screen recording of the Top 10 with a hook | "What India searched today" is a repeatable daily format |
| **X / Twitter** | One striking trend + a link to the topic page | Screenshot-friendly, fast to post |
| **Reddit / Quora** | Answer the exact question ("what's trending in India today") with a link | Only where it genuinely answers; spam gets you banned |
| **Google Discover** | Large images, clear dates, descriptive titles | Discover drives huge mobile news traffic; your cards already have images and timestamps |
| **Newsletter** | Weekly briefing | Owned audience — the only channel no algorithm can take away |

**Google Discover / Google News readiness:** Discover favours a clear publisher identity. Add
an About page with a named author (exists at `/about` and `/contact`), keep dates visible, and
make sure each article card has a large image. Google News Publisher Center needs original
reporting, so treat Discover as the realistic goal, not News.

**One honest warning:** do not buy traffic or use click farms. AdSense and Google Search both
detect it, and it is the fastest way to lose the account you are trying to monetise.

---

## 5. Turn visitors into money — in the right order

### 5a. UPI tips (live now)

`/support` shows the UPI ID, a copy button, a `upi://pay` deep link and a QR code. It is also
surfaced as a card on the home page and in the Contact sidebar.

Tips only convert once people get value repeatedly. Expect roughly **1 in 1,000–1 in 500
visitors** to tip, at ₹50–₹200. At 10,000 monthly visitors that is ₹1,000–₹4,000 a month.

To make tips convert better (all cheap):

- Ask at the moment of value: after a visitor has viewed several topics, not on the first page.
  **Done:** topic pages carry a tip prompt that `site.js` reveals only after three topics have
  been opened (counted in `localStorage`), so the ask lands after value instead of on page one.
- A monthly "supporter wall" (names only, opt-in) gives a reason to give more than ₹50.
- Keep the amount flexible — a fixed ₹99 button converts worse than an open amount.
- Keep the QR up to date: if you change `Contact:UpiId`, rerun
  `python tools/generate-upi-qr.py` (it reads the config).

**Compliance:** tips are voluntary gifts. Say so (the page does), never gate content behind
them, and keep your own records — UPI receipts are taxable income above the basic exemption
limit in India.

### 5b. Display ads (AdSense) — needs ~real traffic

**Money does not arrive by UPI here.** AdSense pays out by **bank transfer** (NEFT/EFT to an
Indian bank account) once you pass the ₹8,000 payment threshold, and only after Google has
verified your payee details. UPI is not a supported AdSense payout method — the UPI route on this
site is the `/support` tip page, which is separate from ads and pays instantly.

Google AdSense typically wants a site that has been live for a while with genuine content and
traffic before approving it. You already satisfy the parts most people get wrong: an About
page, a Privacy Policy, a Contact page and a working site.

**The ad plumbing is already built** — set `Ads:ClientId`, `Ads:HomeSlot` and `Ads:TopicSlot` in
`appsettings.json` and the units appear, the CSP widens and `/ads.txt` starts serving. There is no
separate on/off switch: ads are on while `Ads:ClientId` is filled and off when it is empty. Until
then nothing renders.

When you apply:

1. `/ads.txt` is served automatically from `Ads:ClientId`; confirm it loads on the live domain.
2. AdSense's script needs CSP allowances. The current `Content-Security-Policy` in
   `Program.cs` only allows `'self'`; it must also allow:
   - `script-src` → `https://pagead2.googlesyndication.com https://*.googlesyndication.com https://adservice.google.com https://*.google.com`
   - `img-src` → the same ad hosts
   - `frame-src` → `https://googleads.g.doubleclick.net https://tpc.googlesyndication.com`
   - `connect-src` → the ad hosts
   Add them only when an ad unit is actually configured, otherwise you widen the CSP for
   nothing.
3. Place at most 2–3 units: one below the home hero, one in article/topic pages, one in the
   sidebar. Never above the fold on mobile — it hurts Core Web Vitals and rankings.

Realistic numbers: Indian display RPM is roughly **₹20–₹80 per 1,000 page views** for
news/trends content. 50,000 monthly page views ≈ ₹1,000–₹4,000. Ads alone will not replace the
effort; treat them as one leg.

### 5c. Affiliate links — the best fit for this site's traffic

Trending topics are buying intent in disguise: cricket, smartphones, cars, AI tools.

`appsettings.json` ships three affiliate slots, all off (`Affiliate:Enabled` is `false`) and with
an empty `Url` until you have your own approved links. A card shows only when
`Affiliate:Enabled` is `true` **and** that slot's `Url` is filled:

- **Amazon** on the Artificial Intelligence, Technology and Gaming category pages — join
  Amazon Associates India and paste your approved tracking link into the `Url` of the Amazon
  slot in `Affiliate:Slots`.
- **Flipkart** on the Technology and Gaming category pages — join Flipkart Affiliate and paste
  your approved tracking link into the `Url` of the Flipkart slot in `Affiliate:Slots`.
- **Hostinger** on the `/api` and `/about` pages — join the Hostinger affiliate programme and
  paste your approved tracking link into the `Url` of the Hostinger slot in `Affiliate:Slots`;
  developers browse those pages.

Never enable a slot with a plain homepage link or a link you are not approved for. Keep
affiliate disclosure visible. Undisclosed affiliate links violate Indian consumer protection
rules and AdSense policy.

Affiliate conversion is far better than display ads per visitor, but only when the link is
contextually right. Auto-generated links on every card will not convert.

### 5d. Sponsorship and services

With even a modest, loyal audience:

- **Category sponsorship** — "Cricket section presented by X" for a fixed monthly fee. Your
  category pages are the natural inventory; add a small `Sponsor` config slot if you sell one.
- **Freelance funnel** — the Contact page already advertises full-stack and DevOps work.
  A "Hire me" link in the header converts better than a hidden `/contact`.
- **Paid API tier** — `/api/trending/*` is public and free. If other developers start using it,
  a ₹499/month key with higher limits and a webhook is a natural product. Only build it once
  someone asks.

---

## 6. Retention: the cheapest traffic you will ever get

- **Make the newsletter real.** Today the form is a demo and says so. Wire it to a provider
  (Buttondown, Beehiiv free tier, or Brevo), store the address, and send one email a week.
  Even 200 subscribers is worth more than 2,000 random visitors.
- **Add an RSS feed** (`/feed.xml`) of the top topics. Aggregators and RSS readers bring
  repeat visitors and cost ~20 lines of code.
- **Web push** (OneSignal free tier) for "top trends today" — only after the newsletter
  exists, and ask politely.
- **Keep the auto-refresh and localStorage "recently viewed"** — they already make the site
  feel alive.

---

## 7. Make the site faster and more trustworthy

- **Measure first.** Run PageSpeed Insights on the real domain. `site.css` and `site.js` are
  custom and unminified; enabling response compression and minifying those two files is the
  cheapest win.
  **Done:** Brotli + gzip response compression is enabled in `Program.cs`, and the two custom
  assets are minified (`site.min.css` / `site.min.js`). Production serves the minified files;
  development serves the readable sources. Regenerate with `npm run build:assets`, and CI fails
  if the committed minified files are stale (`npm run check:assets`).
- **Server-side cache headers** are already set for static files. Consider `Cache-Control` on
  the API responses so a CDN can absorb bursts.
  **Done:** the API sets `Cache-Control: public, max-age=60` (with `no-store` for stats and
  health), so a CDN can absorb bursts.
- **A CDN in front** (Cloudflare free plan) gives you HTTPS, caching, and basic bot/DDoS
  protection for free — and it is the standard place to put a domain.
- **E-E-A-T signals**: name the person behind the site on `/about` (currently only `/contact`
  does), link the GitHub repo, and add a visible "last updated" date on the daily hub.
  **Done:** `/about` names the person behind the site and links the repository; `/trending/today`
  shows a visible "Last updated" stamp.
- **Accessibility and mobile**: already solid (skip link, focus states, `prefers-reduced-motion`,
  responsive to 320 px). Keep it — Core Web Vitals and mobile usability both feed ranking.

---

## 8. A realistic 30-day checklist

**Week 1 — foundation**
- [ ] Deploy to a permanent host; buy/point a domain; set `Seo:SiteUrl`.
- [ ] Verify Search Console + Bing; submit `sitemap.xml`.
- [ ] Confirm `/support` funds reach the right UPI account (test with ₹1).
- [ ] Add the domain to Cloudflare (free CDN + HTTPS).

**Week 2 — content depth**
- [x] Write 100–150 word intros for the 10 most valuable categories.
- [x] Ship `/trending/today` with a dated H1 and a short human summary.
- [x] Publish one evergreen explainer.

**Week 3 — distribution**
- [ ] Post the Top 10 daily to WhatsApp Channel + X + one short-form video.
- [ ] Set up the real newsletter and move the existing form onto it.
- [x] Add `/feed.xml`.

**Week 4 — measure and monetise**
- [ ] Review Search Console queries; rewrite titles for pages with impressions but no clicks.
- [ ] Apply to AdSense (only if traffic is real) or set up 3–4 affiliate placements.
- [x] Add a "Hire me" entry point for freelance work.

---

## 9. What not to do

- Do not fake search volumes, ranks or "X people are viewing" counters. The README's honesty
  rules are the site's main differentiator, and fabricated stats get penalised and unshared.
- Do not put ads or a tip jar on top of the content on mobile; bounce rate will eat the gain.
- Do not mass-submit the same link to dozens of subreddits or WhatsApp groups. One ban costs
  more than the traffic was worth.
- Do not buy followers, traffic or reviews for the AdSense application.

---

## 10. Expected timeline

| Month | Realistic outcome |
|---|---|
| 1 | Indexed; a few hundred monthly visitors from shares; first tips (₹0–₹500) |
| 3 | 3,000–10,000 monthly visitors if you post daily; tips ₹500–₹2,000; AdSense approved or close |
| 6 | 20,000–50,000 monthly visitors with a consistent daily format; ads + tips + affiliates ₹3,000–₹10,000/month |
| 12 | Depends entirely on content depth and daily publishing discipline, not on the code |

The code is not the bottleneck any more. A permanent domain, a daily publishing habit and one
real newsletter are.
