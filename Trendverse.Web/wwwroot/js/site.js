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
      const closeDrawer = function () {
        links.classList.remove('is-open');
        burger.setAttribute('aria-expanded', 'false');
        const icon = $('i', burger);
        if (icon) icon.className = 'bi bi-list';
      };

      burger.addEventListener('click', function () {
        const open = links.classList.toggle('is-open');
        burger.setAttribute('aria-expanded', open ? 'true' : 'false');
        const icon = $('i', burger);
        if (icon) icon.className = open ? 'bi bi-x-lg' : 'bi bi-list';
      });

      // Any real navigation (top-level link or dropdown item) closes the drawer.
      $$('a[href]', links).forEach(function (a) {
        a.addEventListener('click', closeDrawer);
      });
    }

    // Dropdown groups: click to open, click outside or Escape to close.
    const groups = $$('[data-nav-group]');
    const closeGroups = function (except) {
      groups.forEach(function (g) {
        if (g === except) return;
        g.classList.remove('is-open');
        const t = $('[data-nav-toggle]', g);
        if (t) t.setAttribute('aria-expanded', 'false');
      });
    };

    groups.forEach(function (group) {
      const toggle = $('[data-nav-toggle]', group);
      if (!toggle) return;

      toggle.addEventListener('click', function (e) {
        e.preventDefault();
        e.stopPropagation();
        const open = !group.classList.contains('is-open');
        closeGroups(group);
        group.classList.toggle('is-open', open);
        toggle.setAttribute('aria-expanded', open ? 'true' : 'false');
      });
    });

    document.addEventListener('click', function () { closeGroups(null); });
    document.addEventListener('keydown', function (e) {
      if (e.key === 'Escape') closeGroups(null);
    });

    var path = window.location.pathname.toLowerCase();
    const navCandidates = function (a) {
      const prefixes = (a.getAttribute('data-nav-prefixes') || '')
        .split(',')
        .map(function (p) { return p.trim().toLowerCase(); })
        .filter(Boolean);
      return [(a.getAttribute('href') || '').toLowerCase()].concat(prefixes);
    };
    const isActive = function (a) {
      const candidates = navCandidates(a);
      for (let i = 0; i < candidates.length; i++) {
        const href = candidates[i];
        if (!href || href === '/') continue;
        // Exact match, or the candidate is a path segment of the current path.
        // The loose `path.indexOf(href) === 0` form is deliberately avoided so
        // that e.g. /trending/week does not also light up /trending/week-archive.
        if (path === href || path.indexOf(href + '/') === 0) return true;
      }
      return false;
    };

    $$('.tv-nav__link, .tv-nav__item').forEach(function (a) {
      if (isActive(a)) a.classList.add('is-active');
    });

    // A dropdown toggle stays highlighted while one of its items is the current page.
    $$('[data-nav-group]').forEach(function (group) {
      const items = $$('.tv-nav__item', group);
      if (items.some(function (i) { return i.classList.contains('is-active'); })) {
        const toggle = $('[data-nav-toggle]', group);
        if (toggle) toggle.classList.add('is-active');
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

  /* ---------------- Copy-to-clipboard (UPI ID) ---------------- */
  function initCopyButtons() {
    const buttons = $$('[data-copy-value]');
    if (!buttons.length) return;

    buttons.forEach(function (btn) {
      btn.addEventListener('click', async function () {
        const value = btn.getAttribute('data-copy-value') || '';
        if (!value) return;

        const label = $('[data-copy-label]', btn);
        const original = label ? label.textContent : '';

        const confirmCopy = function () {
          if (label) {
            label.textContent = 'Copied';
            setTimeout(function () { label.textContent = original; }, 2000);
          }
          showToast('UPI ID copied — paste it in your UPI app');
        };

        try {
          // The Clipboard API needs a secure context; plain http falls back below.
          await navigator.clipboard.writeText(value);
          confirmCopy();
        } catch (e) {
          const field = document.createElement('textarea');
          field.value = value;
          field.setAttribute('readonly', '');
          field.style.position = 'fixed';
          field.style.opacity = '0';
          document.body.appendChild(field);
          field.select();
          let copied = false;
          try { copied = document.execCommand('copy'); } catch (err) { copied = false; }
          document.body.removeChild(field);

          if (copied) { confirmCopy(); } else { showToast('Copy this UPI ID: ' + value); }
        }
      });
    });
  }

  /* ---------------- Newsletter ---------------- */
  function initNewsletter() {
    const forms = document.querySelectorAll('[data-newsletter-form]');
    if (!forms.length) return;

    forms.forEach(function (form) {
      const status = $('[data-newsletter-status]', form.parentNode) || $('[data-newsletter-status]', form);
      const endpoint = form.getAttribute('data-newsletter-endpoint') || '/newsletter/subscribe';

      function say(message, ok) {
        if (!status) { showToast(message); return; }
        status.textContent = message;
        status.classList.toggle('tv-newsletter__status--ok', !!ok);
        status.classList.toggle('tv-newsletter__status--error', !ok);
      }

      form.addEventListener('submit', function (e) {
        e.preventDefault();
        const input = $('input[type="email"]', form);
        if (!input) return;

        if (!input.checkValidity()) {
          say('Please enter a valid email address', false);
          showToast('Please enter a valid email address');
          input.focus();
          return;
        }

        const button = $('button[type="submit"]', form);
        const original = button ? button.textContent : '';
        if (button) { button.disabled = true; button.textContent = 'Sending...'; }

        fetch(endpoint, {
          method: 'POST',
          headers: { 'Content-Type': 'application/x-www-form-urlencoded; charset=UTF-8' },
          body: new URLSearchParams(new FormData(form)).toString()
        })
          .then(function (response) {
            return response.json().catch(function () {
              return { ok: response.ok, message: response.ok ? 'Thanks!' : 'Something went wrong.' };
            });
          })
          .then(function (data) {
            say(data.message || (data.ok ? 'Thanks!' : 'Something went wrong.'), !!data.ok);
            showToast(data.message || (data.ok ? 'Thanks!' : 'Something went wrong.'));
            if (data.ok) form.reset();
          })
          .catch(function () {
            say('Could not reach the server. Please try again.', false);
          })
          .finally(function () {
            if (button) { button.disabled = false; button.textContent = original; }
          });
      });
    });
  }

  /* ---------------- Supporters wall ---------------- */
  function initSupporters() {
    const forms = document.querySelectorAll('[data-supporter-form]');
    if (!forms.length) return;

    forms.forEach(function (form) {
      const status = $('[data-supporter-status]', form.parentNode) || $('[data-supporter-status]', form);
      const endpoint = form.getAttribute('data-supporter-endpoint') || '/supporters/join';

      function say(message, ok) {
        if (!status) { showToast(message); return; }
        status.textContent = message;
        status.classList.toggle('tv-newsletter__status--ok', !!ok);
        status.classList.toggle('tv-newsletter__status--error', !ok);
      }

      form.addEventListener('submit', function (e) {
        e.preventDefault();

        const name = $('input[name="name"]', form);
        const consent = $('input[name="consent"]', form);

        if (!name || !name.value.trim()) {
          say('Please enter the name you want shown', false);
          showToast('Please enter the name you want shown');
          if (name) name.focus();
          return;
        }

        if (!consent || !consent.checked) {
          say('Please tick the box to allow your name to be shown', false);
          showToast('Please tick the box to allow your name to be shown');
          return;
        }

        const button = $('button[type="submit"]', form);
        const original = button ? button.textContent : '';
        if (button) { button.disabled = true; button.textContent = 'Adding...'; }

        fetch(endpoint, {
          method: 'POST',
          headers: { 'Content-Type': 'application/x-www-form-urlencoded; charset=UTF-8' },
          body: new URLSearchParams(new FormData(form)).toString()
        })
          .then(function (response) {
            return response.json().catch(function () {
              return { ok: response.ok, message: response.ok ? 'Thank you - your name is on the wall.' : 'Something went wrong.' };
            });
          })
          .then(function (data) {
            const message = data.message || (data.ok ? 'Thank you - your name is on the wall.' : 'Something went wrong.');
            say(message, !!data.ok);
            showToast(message);
            if (data.ok) form.reset();
          })
          .catch(function () {
            say('Could not reach the server. Please try again.', false);
          })
          .finally(function () {
            if (button) { button.disabled = false; button.textContent = original; }
          });
      });
    });
  }

  /* ---------------- Support prompt (moment of value) ---------------- */
  // The tip card is only shown once the visitor has actually used the site a few
  // times - asking on the first page reads as a paywall, asking after a few topics
  // reads as a thank-you.
  var MIN_TOPICS_BEFORE_TIP = 3;

  function initSupportPrompt() {
    var prompt = $('[data-support-prompt]');
    if (!prompt) return;

    var viewed = readRecent().length;
    if (viewed < MIN_TOPICS_BEFORE_TIP) return;

    prompt.hidden = false;
    prompt.classList.add('tv-reveal', 'is-visible');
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
    var yesterday = $('[data-visitors-yesterday]');

    if (!online && !today && !total && !views && !yesterday) return;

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
          set(yesterday, data.visitorsYesterday);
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
    initSupportPrompt();
    initShare();
    initCopyButtons();
    initNewsletter();
    initSupporters();
    initClock();
    initAutoRefresh();
    initVisitorStats();
  });
})();
