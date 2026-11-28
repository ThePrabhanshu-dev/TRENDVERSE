/* ==========================================================================
   TRENDVERSE — client side interactions
   ========================================================================== */
(function () {
  'use strict';

  const STORAGE_THEME = 'trendverse.theme';
  const STORAGE_RECENT = 'trendverse.recent';
  const MAX_RECENT = 8;

  const $ = (sel, ctx) => (ctx || document).querySelector(sel);
  const $$ = (sel, ctx) => Array.from((ctx || document).querySelectorAll(sel));

  /* ---------------- Theme ---------------- */
  function applyTheme(theme) {
    document.documentElement.setAttribute('data-theme', theme);
    try { localStorage.setItem(STORAGE_THEME, theme); } catch (e) { /* storage disabled */ }

    $$('[data-theme-toggle]').forEach(function (btn) {
      const icon = $('i', btn);
      if (icon) icon.className = theme === 'dark' ? 'bi bi-sun-fill' : 'bi bi-moon-stars-fill';
      btn.setAttribute('aria-label', theme === 'dark' ? 'Switch to light mode' : 'Switch to dark mode');
      btn.setAttribute('title', theme === 'dark' ? 'Light mode' : 'Dark mode');
    });
  }

  function initTheme() {
    let stored = null;
    try { stored = localStorage.getItem(STORAGE_THEME); } catch (e) { /* ignore */ }

    const prefersLight = window.matchMedia && window.matchMedia('(prefers-color-scheme: light)').matches;
    applyTheme(stored || (prefersLight ? 'light' : 'dark'));

    $$('[data-theme-toggle]').forEach(function (btn) {
      btn.addEventListener('click', function () {
        const current = document.documentElement.getAttribute('data-theme');
        applyTheme(current === 'dark' ? 'light' : 'dark');
      });
    });
  }

  /* ---------------- Header + mobile nav ---------------- */
  function initHeader() {
    const header = $('.tv-header');
    const burger = $('[data-burger]');
    const links = $('.tv-nav__links');

    if (header) {
      const onScroll = function () {
        header.classList.toggle('is-stuck', window.scrollY > 12);
      };
      window.addEventListener('scroll', onScroll, { passive: true });
      onScroll();
    }

    if (burger && links) {
      burger.addEventListener('click', function () {
        const open = links.classList.toggle('is-open');
        burger.setAttribute('aria-expanded', open ? 'true' : 'false');
        const icon = $('i', burger);
        if (icon) icon.className = open ? 'bi bi-x-lg' : 'bi bi-list';
      });

      $$('.tv-nav__link', links).forEach(function (a) {
        a.addEventListener('click', function () {
          links.classList.remove('is-open');
          burger.setAttribute('aria-expanded', 'false');
          const icon = $('i', burger);
          if (icon) icon.className = 'bi bi-list';
        });
      });
    }

    var path = window.location.pathname.toLowerCase();
    $$('.tv-nav__link').forEach(function (a) {
      // A link can declare extra path prefixes it should stay active for,
      // e.g. the "Categories" entry also owns /category/{slug} pages.
      const prefixes = (a.getAttribute('data-nav-prefixes') || '')
        .split(',')
        .map(function (p) { return p.trim().toLowerCase(); })
        .filter(Boolean);
      const candidates = [(a.getAttribute('href') || '').toLowerCase()].concat(prefixes);

      for (let i = 0; i < candidates.length; i++) {
        const href = candidates[i];
        if (!href || href === '/') continue;
        if (path === href || path.indexOf(href + '/') === 0 || path.indexOf(href) === 0) {
          a.classList.add('is-active');
          break;
        }
      }
    });
  }

  /* ---------------- Search ---------------- */
  function initSearch() {
    const form = $('[data-search-form]');
    if (!form) return;

    const input = $('input[type="search"], input[name="query"]', form);
    const clearBtn = $('[data-search-clear]', form);
    const wrapper = $('.tv-search', form);

    const sync = function () {
      if (wrapper) wrapper.classList.toggle('has-value', !!input && input.value.length > 0);
    };

    if (input) {
      input.addEventListener('input', sync);
      sync();

      // Instant filtering for the home page result grid (client side, same dataset).
      input.addEventListener('input', function () {
        const term = input.value.trim().toLowerCase();
        const grid = $('[data-live-grid]');
        if (!grid) return;

        const cards = $$('[data-search-item]', grid);
        let visible = 0;

        cards.forEach(function (card) {
          const haystack = (card.getAttribute('data-search-text') || card.textContent || '').toLowerCase();
          const match = !term || haystack.indexOf(term) !== -1;
          card.style.display = match ? '' : 'none';
          if (match) visible++;
        });

        const empty = $('[data-search-empty]');
        if (empty) empty.style.display = visible === 0 ? '' : 'none';

        const counter = $('[data-search-count]');
        if (counter) counter.textContent = String(visible);
      });
    }

    if (clearBtn) {
      clearBtn.addEventListener('click', function () {
        if (input) { input.value = ''; input.focus(); sync(); input.dispatchEvent(new Event('input')); }
      });
    }
  }

  /* ---------------- Category filter chips (homepage) ---------------- */
  function initCategoryFilter() {
    const filterBar = $('[data-category-filter]');
    if (!filterBar) return;

    $$('[data-filter-chip]', filterBar).forEach(function (chip) {
      chip.addEventListener('click', function () {
        const slug = chip.getAttribute('data-filter-chip');
        $$('[data-filter-chip]', filterBar).forEach(function (c) { c.classList.remove('is-active'); });
        chip.classList.add('is-active');

        const cards = $$('[data-category-card]');
        cards.forEach(function (card) {
          const match = slug === 'all' || card.getAttribute('data-category-card') === slug;
          card.style.display = match ? '' : 'none';
        });
      });
    });
  }

  /* ---------------- Scroll reveal ---------------- */
  function initReveal() {
    const items = $$('.tv-reveal');
    if (!items.length) return;

    if (!('IntersectionObserver' in window)) {
      items.forEach(function (el) { el.classList.add('is-visible'); });
      return;
    }

    const observer = new IntersectionObserver(function (entries) {
      entries.forEach(function (entry) {
        if (entry.isIntersecting) {
          entry.target.classList.add('is-visible');
          observer.unobserve(entry.target);
        }
      });
    }, { threshold: 0.12, rootMargin: '0px 0px -40px 0px' });

    items.forEach(function (el, i) {
      el.style.transitionDelay = Math.min(i % 6, 5) * 60 + 'ms';
      observer.observe(el);
    });
  }

  /* ---------------- Pointer shine on 3D cards ---------------- */
  function initShine() {
    if (window.matchMedia && window.matchMedia('(hover: none)').matches) return;

    $$('.tv-glass--hover').forEach(function (card) {
      card.addEventListener('mousemove', function (e) {
        const rect = card.getBoundingClientRect();
        card.style.setProperty('--mx', (e.clientX - rect.left) + 'px');
        card.style.setProperty('--my', (e.clientY - rect.top) + 'px');
      });
    });
  }

  /* ---------------- Fallback for blocked / broken thumbnails ----------------
     The CSP only allows https images, so some publisher thumbnails are blocked.
     Instead of leaving a broken icon we swap in a branded gradient placeholder. */
  function initImageFallback() {
    const mark = function (img) {
      if (!img || img.dataset.tvFallback === '1') return;
      img.dataset.tvFallback = '1';
      img.classList.add('tv-thumb--fallback');
      img.removeAttribute('src');
      img.setAttribute('alt', '');
    };

    document.addEventListener('error', function (e) {
      const el = e.target;
      if (el && el.tagName === 'IMG') mark(el);
    }, true);

    const scan = function () {
      $$('img.tv-card__thumb').forEach(function (img) {
        if (img.complete && img.naturalWidth === 0) mark(img);
      });
    };

    scan();
    window.addEventListener('load', scan);
    // Lazily loaded images may fail long after the initial render.
    setTimeout(scan, 1500);
    setTimeout(scan, 5000);
  }

  // Registered as early as possible so that thumbnails blocked by the CSP
  // (which can fail while the document is still parsing) are caught.
  initImageFallback();

  /* ---------------- Back to top ---------------- */
  function initBackToTop() {
    const btn = $('[data-back-to-top]');
    if (!btn) return;

    window.addEventListener('scroll', function () {
      btn.classList.toggle('is-visible', window.scrollY > 480);
    }, { passive: true });

    btn.addEventListener('click', function () {
      window.scrollTo({ top: 0, behavior: 'smooth' });
    });
  }

  /* ---------------- Toast ---------------- */
  let toastTimer = null;
  function showToast(message) {
    const toast = $('[data-toast]');
    if (!toast) return;
    toast.textContent = message;
    toast.classList.add('is-visible');
    if (toastTimer) clearTimeout(toastTimer);
    toastTimer = setTimeout(function () { toast.classList.remove('is-visible'); }, 2600);
  }

  /* ---------------- Recently viewed (localStorage) ---------------- */
  function readRecent() {
    try {
      const raw = localStorage.getItem(STORAGE_RECENT);
      const parsed = raw ? JSON.parse(raw) : [];
      return Array.isArray(parsed) ? parsed : [];
    } catch (e) { return []; }
  }

  function writeRecent(list) {
    try { localStorage.setItem(STORAGE_RECENT, JSON.stringify(list.slice(0, MAX_RECENT))); } catch (e) { /* ignore */ }
  }

  function escapeHtml(str) {
    return String(str).replace(/[&<>"']/g, function (c) {
      return { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c];
    });
  }

  function initRecent() {
    const current = $('[data-topic-id]');
    if (current) {
      const id = current.getAttribute('data-topic-id');
      const title = current.getAttribute('data-topic-title') || '';
      const url = current.getAttribute('data-topic-url') || '';
      const source = current.getAttribute('data-topic-source') || '';

      if (id) {
        const list = readRecent().filter(function (t) { return t.id !== id; });
        list.unshift({ id: id, title: title, url: url, source: source, at: Date.now() });
        writeRecent(list);
      }
    }

    const rail = $('[data-recent-rail]');
    if (rail) {
      const items = readRecent();
      if (!items.length) {
        rail.innerHTML = '<p class="tv-faint small mb-0">No topics viewed yet — explore the trending feed and they will appear here.</p>';
        return;
      }

      rail.innerHTML = items.map(function (t) {
        const safeTitle = escapeHtml(t.title || 'Untitled topic');
        const safeSource = escapeHtml(t.source || '');
        const href = escapeHtml(t.url || '#');
        return '<a class="tv-chip" href="' + href + '" title="' + safeTitle + '">' +
               safeTitle + (safeSource ? ' <span class="tv-faint">· ' + safeSource + '</span>' : '') +
               '</a>';
      }).join('');
    }
  }

  /* ---------------- Share ---------------- */
  function initShare() {
    const buttons = $$('[data-share]');
    if (!buttons.length) return;

    buttons.forEach(function (btn) {
      btn.addEventListener('click', async function () {
        const title = btn.getAttribute('data-share-title') || document.title;
        const url = btn.getAttribute('data-share-url') || window.location.href;

        try {
          if (navigator.share) {
            await navigator.share({ title: title, url: url });
            showToast('Shared successfully');
            return;
          }
          await navigator.clipboard.writeText(url);
          showToast('Link copied to clipboard');
        } catch (e) {
          showToast('Copy this link: ' + url);
        }
      });
    });
  }

  /* ---------------- Newsletter (frontend only) ---------------- */
  function initNewsletter() {
    const form = $('[data-newsletter-form]');
    if (!form) return;

    form.addEventListener('submit', function (e) {
      e.preventDefault();
      const input = $('input[type="email"]', form);
      if (!input) return;

      if (!input.checkValidity()) {
        showToast('Please enter a valid email address');
        input.focus();
        return;
      }

      showToast('Thanks! This demo form does not send emails yet.');
      form.reset();
    });
  }

  /* ---------------- Live clock ---------------- */
  function initClock() {
    const el = $('[data-live-clock]');
    if (!el) return;

    const tick = function () {
      const d = new Date();
      el.textContent = d.toLocaleTimeString([], { hour: '2-digit', minute: '2-digit', second: '2-digit' });
    };

    tick();
    setInterval(tick, 1000);
  }

  /* ---------------- Auto refresh countdown ---------------- */
  function initAutoRefresh() {
    const stamp = $('[data-auto-refresh]');
    if (!stamp) return;

    let seconds = 300;
    const tick = function () {
      seconds -= 1;
      if (seconds <= 0) { window.location.reload(); return; }
      const m = Math.floor(seconds / 60);
      const s = seconds % 60;
      stamp.textContent = m + 'm ' + (s < 10 ? '0' + s : s) + 's';
    };

    tick();
    setInterval(tick, 1000);
  }

  /* ---------------- Visitor counter ---------------- */
  function initVisitorStats() {
    var online = $('[data-visitors-online]');
    var today = $('[data-visitors-today]');
    var total = $('[data-visitors-total]');
    var views = $('[data-visitor-views]');

    if (!online && !today && !total && !views) return;

    var set = function (el, value) {
      if (el && typeof value === 'number') el.textContent = String(value);
    };

    var refresh = function () {
      fetch('/api/stats', { headers: { 'Accept': 'application/json' } })
        .then(function (r) { return r.ok ? r.json() : null; })
        .then(function (data) {
          if (!data) return;
          set(online, data.visitorsOnline);
          set(today, data.visitorsToday);
          set(total, data.totalVisitors);
          set(views, data.pageViewsToday);
        })
        .catch(function () { /* the counter is decorative - never break the page */ });
    };

    // Keep the numbers fresh without reloading the page.
    setInterval(refresh, 30000);
  }

  document.addEventListener('DOMContentLoaded', function () {
    initTheme();
    initHeader();
    initSearch();
    initCategoryFilter();
    initReveal();
    initShine();
    initBackToTop();
    initRecent();
    initShare();
    initNewsletter();
    initClock();
    initAutoRefresh();
    initVisitorStats();
  });
})();
