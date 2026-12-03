#!/usr/bin/env node
// Verifies that the committed minified assets match the current CSS/JS sources.
// CI runs this so a source edit can never land without regenerating site.min.*.
import { readFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { createRequire } from 'node:module';

const require = createRequire(import.meta.url);
const CleanCSS = require('clean-css');
const { minify } = require('terser');

const root = resolve(process.cwd());
const cssSource = join(root, 'Trendverse.Web/wwwroot/css/site.css');
const jsSource = join(root, 'Trendverse.Web/wwwroot/js/site.js');
const cssMin = join(root, 'Trendverse.Web/wwwroot/css/site.min.css');
const jsMin = join(root, 'Trendverse.Web/wwwroot/js/site.min.js');

function buildCss() {
  const output = new CleanCSS({ level: 1 }).minify(readFileSync(cssSource, 'utf8'));
  if (output.errors.length) {
    throw new Error(output.errors.join('; '));
  }
  return Buffer.from(output.styles, 'utf8');
}

async function buildJs() {
  const result = await minify(readFileSync(jsSource, 'utf8'), {
    compress: true,
    mangle: true,
  });
  if (typeof result.code !== 'string') {
    throw new Error('terser did not return code');
  }
  return Buffer.from(result.code, 'utf8');
}

let stale = 0;
for (const target of [
  { name: 'site.min.css', committed: cssMin, build: buildCss },
  { name: 'site.min.js', committed: jsMin, build: buildJs },
]) {
  let expected = null;
  try {
    expected = await target.build();
  } catch (err) {
    console.error(`✖ ${target.name}: minifier failed - ${err.message}`);
    stale += 1;
    continue;
  }

  let actual = null;
  try {
    actual = readFileSync(target.committed);
  } catch {
    /* missing */
  }

  if (!actual) {
    console.error(`✖ ${target.name}: missing. Run "npm run build:assets".`);
    stale += 1;
  } else if (!actual.equals(expected)) {
    console.error(`✖ ${target.name}: out of date. Run "npm run build:assets".`);
    stale += 1;
  } else {
    console.log(`✔ ${target.name} is up to date`);
  }
}

if (stale > 0) {
  console.error('\nMinified assets are stale - run "npm install && npm run build:assets".');
  process.exit(1);
}

console.log('\nAll minified assets are in sync.');