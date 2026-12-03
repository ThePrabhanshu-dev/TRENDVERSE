# Copilot instructions for TRENDVERSE

## Always keep the live site link in the README

The public site URL changes whenever the Cloudflare quick tunnel restarts. The README published on
GitHub must always carry the **current** live URL.

After starting or restarting the tunnel:

```bash
npm run site:link                                   # reads the newest URL from tunnel.log
npm run site:link -- https://<sub>.trycloudflare.com # or pass the URL explicitly
git add README.md && git commit -m "docs: update the live site link" && git push
```

Rules:

- Never leave a stale `trycloudflare.com` URL in [README.md](../README.md). Update the live-demo
  badge, the *Live demo* section and the `/contact` link together.
- Commit and push the README change so the link on GitHub stays current.
- If the site is served from a permanent host (Render, a named Cloudflare tunnel, a custom domain),
  use that permanent URL instead of a temporary tunnel URL.

## Project conventions

- .NET 10 ASP.NET Core MVC + Web API, Bootstrap 5, dependency-free JavaScript.
- Conventional Commit messages (`feat:`, `fix:`, `docs:`, `chore:`, `test:`).
- Keep changes surgical; run `dotnet test` for behaviour changes and `npm run check:assets` after
  touching front-end assets.
