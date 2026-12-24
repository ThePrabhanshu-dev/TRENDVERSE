/* ==========================================================================
   TRENDVERSE — client side interactions
   ========================================================================== */
(function () {
  'use strict';

  const STORAGE_THEME = 'trendverse.theme';
  const STORAGE_RECENT = 'trendverse.recent';
  const STORAGE_SAVED = 'trendverse.saved';
  const STORAGE_VOTED = 'trendverse.poll';
  const STORAGE_REACTED = 'trendverse.reacted';
  const MAX_RECENT = 8;
  const MAX_SAVED = 60;
  const CONSENT_COOKIE = 'trendverse.consent';
  const STORAGE_DAILY = 'trendverse.daily';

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
        const toastMessage = btn.getAttribute('data-copy-message') || 'Copied to clipboard';

        const confirmCopy = function () {
          if (label) {
            label.textContent = 'Copied';
            setTimeout(function () { label.textContent = original; }, 2000);
          }
          showToast(toastMessage);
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

          if (copied) { confirmCopy(); } else { showToast('Copy this value: ' + value); }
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

  /* ---------------- Engagement: anti-forgery token + form posts ---------------- */
  // The anonymous engagement endpoints (poll vote, reactions) are protected by the same
  // anti-forgery token as every other form on the site. The token is fetched once from a
  // same-origin endpoint and reused, so a vote costs a single extra request.
  var tokenPromise = null;

  function getEngagementToken() {
    if (tokenPromise) return tokenPromise;

    tokenPromise = fetch('/api/engagement/token', {
      headers: { 'Accept': 'application/json' },
      credentials: 'same-origin'
    })
      .then(function (r) { return r.ok ? r.json() : null; })
      .then(function (data) { return data && data.token ? data.token : null; })
      .catch(function () { tokenPromise = null; return null; });

    return tokenPromise;
  }

  function postForm(endpoint, fields) {
    var body = new URLSearchParams();
    Object.keys(fields).forEach(function (key) { body.append(key, fields[key]); });

    return getEngagementToken().then(function (token) {
      var headers = { 'Content-Type': 'application/x-www-form-urlencoded; charset=UTF-8' };
      if (token) headers['RequestVerificationToken'] = token;

      return fetch(endpoint, {
        method: 'POST',
        headers: headers,
        body: body.toString(),
        credentials: 'same-origin'
      });
    }).then(function (response) {
      return response.json()
        .catch(function () { return { ok: response.ok }; })
        .then(function (data) {
          return { ok: response.ok && data.ok !== false, data: data };
        });
    });
  }

  function readJson(key, fallback) {
    try {
      var raw = localStorage.getItem(key);
      var parsed = raw ? JSON.parse(raw) : fallback;
      return parsed === null || typeof parsed !== 'object' ? fallback : parsed;
    } catch (e) { return fallback; }
  }

  function writeJson(key, value) {
    try { localStorage.setItem(key, JSON.stringify(value)); } catch (e) { /* storage disabled */ }
  }

  /* ---------------- Daily poll ---------------- */
  function initPoll() {
    var root = $('[data-poll]');
    if (!root) return;

    var form = $('[data-poll-form]', root);
    if (!form) return;

    var endpoint = form.getAttribute('data-poll-endpoint') || '/api/poll/vote';
    var day = root.getAttribute('data-poll-day') || '';
    var status = $('[data-poll-status]', form);
    var total = $('[data-poll-total]', form);
    var submit = $('[data-poll-submit]', form);

    var store = readJson(STORAGE_VOTED, {});
    var voted = store && store.day === day ? store.optionId : null;

    var say = function (message, ok) {
      if (!status) { showToast(message); return; }
      status.textContent = message;
      status.classList.toggle('is-ok', !!ok);
      status.classList.toggle('is-error', !ok);
    };

    var paint = function (options, totalVotes) {
      options.forEach(function (option) {
        var row = $('[data-poll-option="' + option.id + '"]', form);
        if (!row) return;
        var bar = $('[data-poll-bar]', row);
        var share = $('[data-poll-share]', row);
        if (bar) bar.style.width = option.share + '%';
        if (share) share.textContent = option.share + '%';
        row.classList.toggle('is-voted', option.id === voted);
      });

      if (total) {
        total.textContent = totalVotes + (totalVotes === 1 ? ' vote' : ' votes') + ' so far';
      }
    };

    var lock = function () {
      $$('[data-poll-option] input', form).forEach(function (input) {
        input.disabled = true;
        if (input.value === voted) input.checked = true;
      });
      if (submit) submit.hidden = true;
    };

    if (voted) {
      lock();
      say('You have already voted today - the split keeps updating.', true);
    }

    form.addEventListener('submit', function (e) {
      e.preventDefault();

      var chosen = $('input[name="optionId"]:checked', form);
      if (!chosen) { say('Pick an option first.', false); return; }

      var optionId = chosen.value;
      if (submit) submit.disabled = true;
      say('Counting your vote...', true);

      postForm(endpoint, { optionId: optionId })
        .then(function (result) {
          if (!result.ok) {
            say((result.data && result.data.message) || 'Your vote could not be counted.', false);
            if (submit) submit.disabled = false;
            return;
          }

          voted = optionId;
          writeJson(STORAGE_VOTED, { day: day, optionId: optionId });
          paint(result.data.options || [], result.data.totalVotes || 0);
          lock();
          say('Thanks - your vote is in. Come back tomorrow for a new question.', true);
          showToast('Vote counted');
        })
        .catch(function () {
          say('Could not reach the server. Please try again.', false);
          if (submit) submit.disabled = false;
        });
    });
  }

  /* ---------------- Topic reactions ---------------- */
  function initReactions() {
    var root = $('[data-reactions]');
    if (!root) return;

    var topicId = root.getAttribute('data-topic-id');
    if (!topicId) return;

    var store = readJson(STORAGE_REACTED, {});
    var mine = store[topicId] || {};
    var buttons = $$('[data-reaction]', root);
    var totalNode = $('[data-reactions-total]', root) || $('[data-reactions-total]');

    var paint = function (counts) {
      buttons.forEach(function (button) {
        var kind = button.getAttribute('data-reaction');
        var counter = $('[data-reaction-count]', button);
        if (counter && counts && typeof counts[kind] === 'number') {
          counter.textContent = String(counts[kind]);
        }
        button.classList.toggle('is-active', !!mine[kind]);
        button.setAttribute('aria-pressed', mine[kind] ? 'true' : 'false');
      });

      if (totalNode && counts) {
        var sum = Object.keys(counts).reduce(function (acc, key) {
          return acc + (typeof counts[key] === 'number' ? counts[key] : 0);
        }, 0);
        totalNode.textContent = sum + (sum === 1 ? ' reaction' : ' reactions');
      }
    };

    buttons.forEach(function (button) {
      button.addEventListener('click', function () {
        var kind = button.getAttribute('data-reaction');
        if (!kind || mine[kind]) return;

        button.disabled = true;

        postForm('/api/reactions', { topicId: topicId, kind: kind })
          .then(function (result) {
            if (!result.ok) {
              showToast((result.data && result.data.message) || 'That reaction did not go through.');
              button.disabled = false;
              return;
            }

            mine[kind] = true;
            store[topicId] = mine;
            writeJson(STORAGE_REACTED, store);
            paint(result.data.counts);
            showToast('Reaction added');
          })
          .catch(function () { button.disabled = false; });
      });
    });

    // The server-rendered numbers are the first paint; this keeps them honest if the topic
    // picked up reactions since the page was served.
    fetch('/api/reactions/' + encodeURIComponent(topicId), { headers: { 'Accept': 'application/json' } })
      .then(function (r) { return r.ok ? r.json() : null; })
      .then(function (data) { if (data && data.counts) paint(data.counts); })
      .catch(function () { /* the server-rendered counts stay */ });

    paint(null);
  }

  /* ---------------- Saved topics (localStorage only) ---------------- */
  function readSaved() {
    var list = readJson(STORAGE_SAVED, []);
    return Array.isArray(list) ? list : [];
  }

  function writeSaved(list) {
    writeJson(STORAGE_SAVED, list.slice(0, MAX_SAVED));
  }

  function initBookmarks() {
    var buttons = $$('[data-bookmark]');
    var drawer = $('[data-saved-drawer]');
    var list = $('[data-saved-list]');
    var counter = $('[data-saved-count]');

    if (!buttons.length && !drawer && !counter) return;

    var paint = function () {
      var saved = readSaved();

      buttons.forEach(function (button) {
        var id = button.getAttribute('data-topic-id');
        var active = saved.some(function (t) { return t.id === id; });

        button.classList.toggle('is-active', active);
        button.setAttribute('aria-pressed', active ? 'true' : 'false');

        var icon = $('i', button);
        if (icon) icon.className = active ? 'bi bi-bookmark-fill' : 'bi bi-bookmark';

        var label = $('[data-bookmark-label]', button);
        if (label) label.textContent = active ? 'Saved' : 'Save';
      });

      if (counter) {
        counter.textContent = String(saved.length);
        counter.hidden = saved.length === 0;
      }

      if (list) {
        if (!saved.length) {
          list.innerHTML = '<p class="tv-drawer__empty">Nothing saved yet. Press "Save" on any topic and it will wait for you here.</p>';
        } else {
          list.innerHTML = saved.map(function (t) {
            return '<div class="tv-saved-item">' +
              '<a href="' + escapeHtml(t.url || '#') + '">' + escapeHtml(t.title || 'Untitled topic') +
              '<small>' + escapeHtml(t.source || '') + '</small></a>' +
              '<button class="tv-saved-item__remove" type="button" data-saved-remove="' + escapeHtml(t.id) + '" aria-label="Remove from saved">' +
              '<i class="bi bi-x-lg"></i></button>' +
              '</div>';
          }).join('');
        }
      }
    };

    buttons.forEach(function (button) {
      button.addEventListener('click', function () {
        var id = button.getAttribute('data-topic-id');
        if (!id) return;

        var current = readSaved();
        var exists = current.some(function (t) { return t.id === id; });
        var next = exists
          ? current.filter(function (t) { return t.id !== id; })
          : [{
              id: id,
              title: button.getAttribute('data-topic-title') || '',
              url: button.getAttribute('data-topic-url') || '',
              source: button.getAttribute('data-topic-source') || '',
              at: Date.now()
            }].concat(current);

        writeSaved(next);
        paint();
        showToast(exists ? 'Removed from saved' : 'Saved in this browser');
      });
    });

    if (list) {
      list.addEventListener('click', function (e) {
        var target = e.target.closest ? e.target.closest('[data-saved-remove]') : null;
        if (!target) return;

        var id = target.getAttribute('data-saved-remove');
        writeSaved(readSaved().filter(function (t) { return t.id !== id; }));
        paint();
      });
    }

    $$('[data-saved-open]').forEach(function (button) {
      button.addEventListener('click', function () {
        if (!drawer) return;
        drawer.hidden = false;
        paint();
      });
    });

    $$('[data-saved-close]').forEach(function (button) {
      button.addEventListener('click', function () { if (drawer) drawer.hidden = true; });
    });

    var clear = $('[data-saved-clear]');
    if (clear) {
      clear.addEventListener('click', function () {
        writeSaved([]);
        paint();
        showToast('Saved topics cleared');
      });
    }

    document.addEventListener('keydown', function (e) {
      if (e.key === 'Escape' && drawer && !drawer.hidden) drawer.hidden = true;
    });

    paint();
  }

  /* ---------------- Command palette ---------------- */
  var PALETTE_PAGES = [
    { title: 'Trending now', url: '/trending', icon: 'bi-fire', hint: 'Live' },
    { title: 'Trending today', url: '/trending/today', icon: 'bi-calendar3' },
    { title: 'This week', url: '/trending/week', icon: 'bi-calendar-week' },
    { title: 'Trending movers', url: '/movers', icon: 'bi-activity', hint: 'Original data' },
    { title: "Today's poll", url: '/poll', icon: 'bi-bar-chart' },
    { title: 'All categories', url: '/categories', icon: 'bi-folder2-open' },
    { title: 'Search topics', url: '/search', icon: 'bi-search' },
    { title: 'Explainer', url: '/explainer', icon: 'bi-lightbulb' },
    { title: 'Embed the widget', url: '/widget', icon: 'bi-code-slash' },
    { title: 'Developer API', url: '/api', icon: 'bi-braces' },
    { title: 'Newsletter', url: '/newsletter', icon: 'bi-envelope' },
    { title: 'Support TRENDVERSE', url: '/support', icon: 'bi-heart' }
  ];

  function initCommandPalette() {
    var root = $('[data-palette]');
    if (!root) return;

    var input = $('[data-palette-input]', root);
    var results = $('[data-palette-results]', root);
    var items = [];
    var active = 0;
    var timer = null;
    var requestId = 0;

    var highlight = function () {
      $$('[data-palette-index]', results).forEach(function (node) {
        node.classList.toggle('is-active', Number(node.getAttribute('data-palette-index')) === active);
      });
    };

    var paint = function (groups) {
      items = [];
      var html = '';

      groups.forEach(function (group) {
        if (!group.entries.length) return;

        html += '<div class="tv-palette__group">' + escapeHtml(group.label) + '</div>';

        group.entries.forEach(function (entry) {
          var index = items.length;
          items.push(entry);

          html += '<a class="tv-palette__item" role="option" data-palette-index="' + index + '" href="' + escapeHtml(entry.url) + '">' +
            '<i class="bi ' + escapeHtml(entry.icon || 'bi-arrow-right') + '"></i>' +
            '<span>' + escapeHtml(entry.title) + '</span>' +
            (entry.hint ? '<small>' + escapeHtml(entry.hint) + '</small>' : '') +
            '</a>';
        });
      });

      results.innerHTML = html || '<p class="tv-palette__empty">Nothing matches that. Try a topic, a category or "poll".</p>';
      active = 0;
      highlight();
    };

    var buildStatic = function (term) {
      var q = term.toLowerCase();
      var groups = [];

      var pages = PALETTE_PAGES.filter(function (p) {
        return !q || p.title.toLowerCase().indexOf(q) !== -1;
      });
      if (pages.length) groups.push({ label: 'Pages', entries: pages });

      if (!q) {
        var recent = readRecent().slice(0, 5).map(function (t) {
          return { title: t.title || 'Untitled topic', url: t.url || '#', icon: 'bi-clock-history', hint: t.source || '' };
        });
        if (recent.length) groups.push({ label: 'Recently viewed', entries: recent });
      }

      var saved = readSaved()
        .filter(function (t) { return !q || (t.title || '').toLowerCase().indexOf(q) !== -1; })
        .slice(0, 6)
        .map(function (t) {
          return { title: t.title || 'Untitled topic', url: t.url || '#', icon: 'bi-bookmark-fill', hint: 'Saved' };
        });
      if (saved.length) groups.push({ label: 'Saved', entries: saved });

      return groups;
    };

    var search = function (term) {
      if (!term || term.length < 2) { paint(buildStatic(term)); return; }

      var id = ++requestId;

      fetch('/api/trending/search?query=' + encodeURIComponent(term), { headers: { 'Accept': 'application/json' } })
        .then(function (r) { return r.ok ? r.json() : null; })
        .then(function (data) {
          if (id !== requestId) return;

          var groups = buildStatic(term);
          if (data && Array.isArray(data.results) && data.results.length) {
            groups.push({
              label: 'Trending topics',
              entries: data.results.slice(0, 6).map(function (t) {
                return { title: t.title, url: '/topic/' + t.id, icon: 'bi-fire', hint: t.category || '' };
              })
            });
          }
          paint(groups);
        })
        .catch(function () { if (id === requestId) paint(buildStatic(term)); });
    };

    var open = function () {
      root.hidden = false;
      if (input) { input.value = ''; input.focus(); }
      paint(buildStatic(''));
    };

    var close = function () { root.hidden = true; };

    if (input) {
      input.addEventListener('input', function () {
        var term = input.value.trim();
        if (timer) clearTimeout(timer);
        timer = setTimeout(function () { search(term); }, 220);
      });
    }

    $$('[data-palette-open]').forEach(function (button) {
      button.addEventListener('click', function (e) { e.preventDefault(); open(); });
    });

    $$('[data-palette-close]').forEach(function (button) {
      button.addEventListener('click', close);
    });

    document.addEventListener('keydown', function (e) {
      var target = e.target;
      var tag = target && target.tagName ? target.tagName : '';
      var typing = tag === 'INPUT' || tag === 'TEXTAREA' || tag === 'SELECT' || (target && target.isContentEditable);

      if ((e.key === 'k' || e.key === 'K') && (e.metaKey || e.ctrlKey)) { e.preventDefault(); open(); return; }
      if (e.key === '/' && !typing && !e.metaKey && !e.ctrlKey && !e.altKey) { e.preventDefault(); open(); return; }
      if (root.hidden) return;

      if (e.key === 'Escape') { close(); return; }

      if (e.key === 'ArrowDown' && items.length) {
        e.preventDefault();
        active = (active + 1) % items.length;
        highlight();
      } else if (e.key === 'ArrowUp' && items.length) {
        e.preventDefault();
        active = (active - 1 + items.length) % items.length;
        highlight();
      } else if (e.key === 'Enter' && items[active]) {
        e.preventDefault();
        window.location.href = items[active].url;
      }
    });
  }

  /* ---------------- Embed widget builder ---------------- */
  function initWidgetBuilder() {
    var category = $('[data-widget-category]');
    var count = $('[data-widget-count]');
    var snippet = $('[data-widget-snippet]');
    var preview = $('[data-widget-preview]');
    var copy = $('[data-widget-copy]');

    if (!snippet) return;

    var base = (copy && copy.getAttribute('data-widget-base')) ||
               (preview && preview.getAttribute('data-widget-base')) ||
               '/embed/trending';

    var build = function () {
      var params = [];
      if (category && category.value) params.push('category=' + encodeURIComponent(category.value));
      if (count && count.value) params.push('count=' + encodeURIComponent(count.value));

      var url = base + (params.length ? '?' + params.join('&') : '');
      var topics = count && count.value ? parseInt(count.value, 10) : 5;
      var height = 60 + (isNaN(topics) ? 5 : topics) * 52;

      var html = '<iframe src="' + url + '" width="100%" height="' + height +
        '" style="border:0;border-radius:14px;overflow:hidden;" loading="lazy" title="Trending on TRENDVERSE"></iframe>';

      snippet.textContent = html;
      if (copy) copy.setAttribute('data-copy-value', html);
      if (preview) { preview.src = url; preview.style.height = height + 'px'; }
    };

    if (category) category.addEventListener('change', build);
    if (count) count.addEventListener('change', build);

    build();
  }

  /* ---------------- PWA: install prompt + service worker ---------------- */
  function initInstallPrompt() {
    var deferred = null;
    var buttons = $$('[data-install-app]');

    var hide = function () {
      buttons.forEach(function (button) { button.hidden = true; });
    };

    window.addEventListener('beforeinstallprompt', function (e) {
      e.preventDefault();
      deferred = e;
      buttons.forEach(function (button) { button.hidden = false; });
    });

    buttons.forEach(function (button) {
      button.addEventListener('click', function () {
        if (!deferred) return;

        deferred.prompt();
        var choice = deferred.userChoice;
        deferred = null;
        hide();

        if (choice && typeof choice.then === 'function') {
          choice.then(function (result) {
            if (result && result.outcome === 'accepted') showToast('TRENDVERSE installed');
          }).catch(function () { /* the prompt was dismissed */ });
        }
      });
    });

    window.addEventListener('appinstalled', function () {
      deferred = null;
      hide();
      showToast('TRENDVERSE installed');
    });

    if ('serviceWorker' in navigator && window.location.protocol === 'https:') {
      window.addEventListener('load', function () {
        navigator.serviceWorker.register('/sw.js').catch(function () { /* offline support is a bonus */ });
      });
    }
  }

  /* ---------------- AI chat assistant ---------------- */
  // Talks to POST /api/chat. Replies are inserted with textContent so nothing the
  // server (or the visitor) sends can inject markup into the page.
  function initChat() {
    var root = $('[data-chat]');
    if (!root) return;

    var toggle = $('[data-chat-toggle]', root);
    var panel = $('[data-chat-panel]', root);
    var closeBtn = $('[data-chat-close]', root);
    var messages = $('[data-chat-messages]', root);
    var suggestionsBox = $('[data-chat-suggestions]', root);
    var form = $('[data-chat-form]', root);
    var input = $('[data-chat-input]', root) || $('.tv-chat__input', form);

    if (!toggle || !panel || !messages || !form || !input) return;

    var greeted = false;
    var busy = false;

    function setOpen(open) {
      panel.hidden = !open;
      root.classList.toggle('is-open', open);
      toggle.setAttribute('aria-expanded', open ? 'true' : 'false');
      if (open) {
        if (!greeted) {
          greeted = true;
          addBotMessage('Hi, I am TRENDVERSE AI. Ask me what is trending, about a category, or how the site works.');
          setSuggestions(['What\'s trending now?', 'Top Artificial Intelligence topics', 'How are topics ranked?', 'How can I contact the owner?']);
        }
        window.setTimeout(function () { input.focus(); }, 40);
      }
    }

    function scrollToEnd() {
      messages.scrollTop = messages.scrollHeight;
    }

    function addUserMessage(text) {
      var el = document.createElement('div');
      el.className = 'tv-chat__msg tv-chat__msg--user';
      el.textContent = text;
      messages.appendChild(el);
      scrollToEnd();
    }

    function addBotMessage(text) {
      var el = document.createElement('div');
      el.className = 'tv-chat__msg tv-chat__msg--bot';
      el.textContent = text;
      messages.appendChild(el);
      scrollToEnd();
      return el;
    }

    function addTopics(el, topics) {
      if (!topics || !topics.length) return;
      var list = document.createElement('div');
      list.className = 'tv-chat__topics';
      topics.forEach(function (topic) {
        var link = document.createElement('a');
        link.className = 'tv-chat__topic';
        link.href = topic.url || ('/topic/' + encodeURIComponent(topic.id));
        var title = document.createElement('span');
        title.textContent = topic.title;
        var meta = document.createElement('small');
        meta.textContent = topic.category || '';
        link.appendChild(title);
        link.appendChild(meta);
        list.appendChild(link);
      });
      el.appendChild(list);
      scrollToEnd();
    }

    function setSuggestions(items) {
      if (!suggestionsBox) return;
      suggestionsBox.textContent = '';
      (items || []).slice(0, 4).forEach(function (label) {
        var btn = document.createElement('button');
        btn.type = 'button';
        btn.className = 'tv-chat__chip';
        btn.textContent = label;
        btn.addEventListener('click', function () { send(label); });
        suggestionsBox.appendChild(btn);
      });
    }

    function showTyping() {
      var el = document.createElement('div');
      el.className = 'tv-chat__msg tv-chat__msg--bot tv-chat__typing';
      el.textContent = 'Thinking...';
      messages.appendChild(el);
      scrollToEnd();
      return el;
    }

    function send(text) {
      var message = (text || '').trim();
      if (!message || busy) return;

      busy = true;
      addUserMessage(message);
      input.value = '';
      setSuggestions([]);
      var typing = showTyping();
      var sendBtn = $('.tv-chat__send', form);
      if (sendBtn) sendBtn.disabled = true;

      fetch('/api/chat', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json', 'Accept': 'application/json' },
        body: JSON.stringify({ message: message })
      })
        .then(function (response) {
          return response.json().catch(function () { return null; });
        })
        .then(function (data) {
          if (typing.parentNode) typing.parentNode.removeChild(typing);
          if (!data || !data.reply) {
            addBotMessage('Sorry, I could not answer that right now. Please try again.');
            return;
          }
          var bubble = addBotMessage(data.reply);
          addTopics(bubble, data.topics);
          setSuggestions(data.suggestions);
        })
        .catch(function () {
          if (typing.parentNode) typing.parentNode.removeChild(typing);
          addBotMessage('Could not reach the server. Please check your connection and try again.');
        })
        .finally(function () {
          busy = false;
          if (sendBtn) sendBtn.disabled = false;
          input.focus();
        });
    }

    toggle.addEventListener('click', function () { setOpen(panel.hidden); });
    if (closeBtn) closeBtn.addEventListener('click', function () { setOpen(false); });
    document.addEventListener('keydown', function (e) {
      if (e.key === 'Escape' && !panel.hidden) setOpen(false);
    });
    $$('[data-chat-open]').forEach(function (el) {
      el.addEventListener('click', function (e) {
        e.preventDefault();
        setOpen(true);
      });
    });
    form.addEventListener('submit', function (e) {
      e.preventDefault();
      send(input.value);
    });
  }

  /* ---------------- Cookie consent + daily trending note ---------------- */
  // One small first-party cookie remembers the visitor's choice. Nothing is sent to
  // the server; when accepted, the browser shows one trending topic per day.
  function readConsent() {
    var parts = ('; ' + document.cookie).split('; ' + CONSENT_COOKIE + '=');
    if (parts.length < 2) return null;
    var value = parts.pop().split(';').shift();
    return value === 'accepted' || value === 'declined' ? value : null;
  }

  function writeConsent(value) {
    var cookie = CONSENT_COOKIE + '=' + value + '; Max-Age=31536000; Path=/; SameSite=Lax';
    if (window.location.protocol === 'https:') cookie += '; Secure';
    document.cookie = cookie;
  }

  function todayKey() {
    var d = new Date();
    var m = String(d.getMonth() + 1).padStart(2, '0');
    var day = String(d.getDate()).padStart(2, '0');
    return d.getFullYear() + '-' + m + '-' + day;
  }

  function initConsent() {
    var banner = $('[data-consent]');
    var card = $('[data-daily]');
    if (!banner && !card) return;

    var alertsBtn = card ? $('[data-daily-alerts]', card) : null;
    var lastTopic = null;

    function showBanner(show) {
      if (banner) banner.hidden = !show;
    }

    function canAlert() {
      return 'Notification' in window && Notification.permission === 'granted';
    }

    function sendBrowserAlert(topic) {
      if (!topic || !canAlert()) return;
      try {
        new Notification('Trending today on TRENDVERSE', {
          body: topic.title,
          icon: '/img/icon-192.png',
          tag: 'trendverse-daily'
        });
      } catch (e) { /* browsers that only allow alerts from a service worker */ }
    }

    function showDaily() {
      if (!card) return;
      var today = todayKey();
      // Without working localStorage the note cannot be kept to once a day, so skip it.
      try {
        if (localStorage.getItem(STORAGE_DAILY) === today) return;
      } catch (e) {
        return;
      }

      fetch('/api/trending/top?count=3', { headers: { Accept: 'application/json' } })
        .then(function (r) { return r.ok ? r.json() : null; })
        .then(function (data) {
          var list = (Array.isArray(data) ? data : []).filter(function (t) {
            return t && t.id && t.title;
          });
          if (!list.length) return;

          var top = list[0];
          lastTopic = top;
          var link = $('[data-daily-link]', card);
          var meta = $('[data-daily-meta]', card);
          if (link) {
            link.textContent = top.title;
            link.href = '/topic/' + encodeURIComponent(top.id);
          }
          if (meta) {
            var also = list.slice(1).map(function (t) { return t.title; });
            meta.textContent = also.length ? 'Also trending: ' + also.join(' · ') : (top.category || '');
            meta.hidden = !meta.textContent;
          }
          if (alertsBtn) alertsBtn.hidden = canAlert();

          try { localStorage.setItem(STORAGE_DAILY, today); } catch (e) { return; }
          card.hidden = false;
          sendBrowserAlert(top);
        })
        .catch(function () { /* the note is optional */ });
    }

    if (alertsBtn) {
      if (!('Notification' in window)) {
        alertsBtn.hidden = true;
      } else {
        alertsBtn.hidden = canAlert();
        alertsBtn.addEventListener('click', function () {
          var asked = Notification.requestPermission();
          if (!asked || !asked.then) return;
          asked.then(function (result) {
            if (result === 'granted') {
              alertsBtn.hidden = true;
              sendBrowserAlert(lastTopic);
              showToast('Daily trending alerts are on');
            } else {
              showToast('Alerts are blocked. You can allow them in your browser settings.');
            }
          }).catch(function () {
            showToast('Could not turn on browser alerts.');
          });
        });
      }
    }

    if (card) {
      var closeBtn = $('[data-daily-close]', card);
      if (closeBtn) closeBtn.addEventListener('click', function () { card.hidden = true; });
    }

    if (banner) {
      var accept = $('[data-consent-accept]', banner);
      var decline = $('[data-consent-decline]', banner);
      if (accept) accept.addEventListener('click', function () {
        writeConsent('accepted');
        showBanner(false);
        showDaily();
      });
      if (decline) decline.addEventListener('click', function () {
        writeConsent('declined');
        showBanner(false);
        if (card) card.hidden = true;
      });
    }

    $$('[data-consent-open]').forEach(function (el) {
      el.addEventListener('click', function (e) {
        e.preventDefault();
        showBanner(true);
      });
    });

    document.addEventListener('keydown', function (e) {
      if (e.key === 'Escape' && readConsent()) showBanner(false);
    });

    var consent = readConsent();
    if (consent === 'accepted') {
      showBanner(false);
      showDaily();
    } else if (consent === 'declined') {
      showBanner(false);
    } else {
      showBanner(true);
    }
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
    initPoll();
    initReactions();
    initBookmarks();
    initCommandPalette();
    initWidgetBuilder();
    initInstallPrompt();
    initChat();
    initConsent();
  });
})();
