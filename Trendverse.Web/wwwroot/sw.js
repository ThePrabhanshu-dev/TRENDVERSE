/* TRENDVERSE service worker.
 *
 * Deliberately conservative: HTML is network-first so the trending data is never stale,
 * static assets are cache-first because they carry a version query string, and everything
 * else falls back to an honest offline page instead of a broken layout. Nothing is ever
 * served from the cache when the network answered - a stale trend is worse than none.
 */
'use strict';

var VERSION = 'trendverse-v1';
var STATIC_CACHE = VERSION + '-static';
var PAGE_CACHE = VERSION + '-pages';

var OFFLINE_URL = '/offline.html';

var STATIC_ASSETS = [
  OFFLINE_URL,
  '/manifest.webmanifest',
  '/img/icon-192.png',
  '/img/icon-512.png',
  '/css/site.min.css',
  '/js/site.min.js',
  '/lib/bootstrap/dist/css/bootstrap.min.css',
  '/lib/bootstrap-icons/font/bootstrap-icons.min.css'
];

self.addEventListener('install', function (event) {
  event.waitUntil(
    caches.open(STATIC_CACHE).then(function (cache) {
      // addAll rejects the whole batch if one asset is missing, so each is added on its
      // own and a missing file never blocks the install.
      return Promise.all(STATIC_ASSETS.map(function (asset) {
        return cache.add(new Request(asset, { cache: 'reload' })).catch(function () { return null; });
      }));
    }).then(function () { return self.skipWaiting(); })
  );
});

self.addEventListener('activate', function (event) {
  event.waitUntil(
    caches.keys().then(function (keys) {
      return Promise.all(keys
        .filter(function (key) { return key !== STATIC_CACHE && key !== PAGE_CACHE; })
        .map(function (key) { return caches.delete(key); }));
    }).then(function () { return self.clients.claim(); })
  );
});

function isStaticAsset(url) {
  return /\.(css|js|woff2?|png|jpe?g|gif|svg|webp|avif|ico)$/i.test(url.pathname);
}

self.addEventListener('fetch', function (event) {
  var request = event.request;

  if (request.method !== 'GET') return;

  var url = new URL(request.url);

  // Only this origin is ever handled; third-party requests go straight to the network.
  if (url.origin !== self.location.origin) return;

  // Never cache the API, the feeds or the auth-sensitive endpoints - they are the live data.
  if (url.pathname.indexOf('/api/') === 0 ||
      url.pathname === '/feed.xml' ||
      url.pathname === '/sitemap.xml' ||
      url.pathname === '/news-sitemap.xml') {
    return;
  }

  if (request.mode === 'navigate') {
    event.respondWith(
      fetch(request).then(function (response) {
        if (response && response.ok) {
          var copy = response.clone();
          caches.open(PAGE_CACHE).then(function (cache) { cache.put(request, copy); });
        }
        return response;
      }).catch(function () {
        return caches.match(request).then(function (cached) {
          return cached || caches.match(OFFLINE_URL) || new Response('Offline', {
            status: 503,
            headers: { 'Content-Type': 'text/plain; charset=utf-8' }
          });
        });
      })
    );
    return;
  }

  if (isStaticAsset(url)) {
    event.respondWith(
      caches.match(request).then(function (cached) {
        if (cached) return cached;
        return fetch(request).then(function (response) {
          if (response && response.ok && response.type === 'basic') {
            var copy = response.clone();
            caches.open(STATIC_CACHE).then(function (cache) { cache.put(request, copy); });
          }
          return response;
        });
      })
    );
  }
});
