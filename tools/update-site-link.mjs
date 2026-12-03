#!/usr/bin/env node
/**
 * Keeps the live site URL in README.md in sync with the running public tunnel.
 *
 * Usage:
 *   node tools/update-site-link.mjs [https://<subdomain>.trycloudflare.com]
 *   node tools/update-site-link.mjs --from-log tunnel.log
 *
 * With no argument the script reads the newest trycloudflare.com URL from tunnel.log.
 */
import { readFileSync, writeFileSync } from "node:fs";
import { resolve } from "node:path";

const repoRoot = resolve(import.meta.dirname, "..");
const readmePath = resolve(repoRoot, "README.md");

const args = process.argv.slice(2);
let logArg = "tunnel.log";
const positional = [];
for (let i = 0; i < args.length; i += 1) {
  if (args[i] === "--from-log") {
    const next = args[i + 1];
    if (next && !next.startsWith("--")) {
      logArg = next;
      i += 1;
    }
  } else if (!args[i].startsWith("--")) {
    positional.push(args[i]);
  }
}
let siteUrl = positional[0];

if (!siteUrl) {
  const logPath = resolve(repoRoot, logArg);
  let log = "";
  try {
    // PowerShell's Out-File/Tee-Object can write UTF-16, so strip NUL padding before matching.
    log = readFileSync(logPath, "utf8").replace(/\u0000/g, "");
  } catch {
    console.error(`Could not read ${logPath}. Pass the URL explicitly or start the tunnel first.`);
    process.exit(1);
  }
  const matches = log.match(/https:\/\/[a-z0-9-]+\.trycloudflare\.com/g);
  siteUrl = matches ? matches[matches.length - 1] : undefined;
}

if (!siteUrl || !/^https:\/\/[a-z0-9.-]+$/.test(siteUrl)) {
  console.error("Usage: node tools/update-site-link.mjs [https://<subdomain>.trycloudflare.com] [--from-log tunnel.log]");
  process.exit(1);
}

const siteUrlWithoutTrailingSlash = siteUrl.replace(/\/$/, "");
const readme = readFileSync(readmePath, "utf8");
const currentUrls = [...new Set(readme.match(/https:\/\/[a-z0-9-]*\.trycloudflare\.com/g) || [])];

if (currentUrls.length === 1 && currentUrls[0] === siteUrlWithoutTrailingSlash) {
  console.log(`README.md already links to ${siteUrlWithoutTrailingSlash}`);
  process.exit(0);
}

const updated = readme.replace(
  /https:\/\/[a-z0-9-]*\.trycloudflare\.com/g,
  siteUrlWithoutTrailingSlash,
);
writeFileSync(readmePath, updated, "utf8");
console.log(`README.md site links updated: ${currentUrls.join(", ") || "(none)"} -> ${siteUrlWithoutTrailingSlash}`);
