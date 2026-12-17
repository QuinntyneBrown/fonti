/* mock.js — tiny runtime for HTML mocks. No framework, no build step.
   - theme: ?theme=light|dark, localStorage, the mock bar toggle, or the `t` key
   - chrome: ?chrome=0 hides the mock bar and notes (used for screenshots)
   - data-state links: elements with [data-set-state] swap data-state on a target
   - [data-mock-href] on a button moves to the mock its action leads to (dialogs, next steps)
   - Escape on a dialog with [data-dismiss-href] returns to the page it opened from
   - [data-carousel-scroll] buttons scroll their carousel's track
   Everything degrades gracefully when JavaScript is off. */
(function () {
  var root = document.documentElement;
  var params = new URLSearchParams(location.search);

  function readStored(key) { try { return localStorage.getItem(key); } catch (e) { return null; } }
  function store(key, value) { try { localStorage.setItem(key, value); } catch (e) { /* private mode */ } }

  function currentTheme() {
    if (root.dataset.theme === 'dark' || root.dataset.theme === 'light') return root.dataset.theme;
    return window.matchMedia && window.matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light';
  }
  // choice is light, dark or system (Auto: no override, so the tokens follow the device).
  function applyTheme(choice, persist) {
    if (choice === 'system') delete root.dataset.theme;
    else root.dataset.theme = choice;
    if (persist) store('mock-theme', choice);
    document.querySelectorAll('.appearance input').forEach(function (input) { input.checked = input.value === choice; });
    var theme = currentTheme();
    document.querySelectorAll('[data-theme-toggle]').forEach(function (button) {
      button.setAttribute('aria-pressed', theme === 'dark' ? 'true' : 'false');
      button.textContent = theme === 'dark' ? '☀ Light' : '☾ Dark';
      button.setAttribute('aria-label', theme === 'dark' ? 'Switch to light theme' : 'Switch to dark theme');
    });
  }

  var requested = params.get('theme');
  if (requested === 'light' || requested === 'dark') applyTheme(requested, false);
  else applyTheme(readStored('mock-theme') || 'system', false);

  if (params.get('chrome') === '0') root.dataset.chrome = 'off';

  document.addEventListener('click', function (event) {
    var toggle = event.target.closest('[data-theme-toggle]');
    if (toggle) { applyTheme(currentTheme() === 'dark' ? 'light' : 'dark', true); return; }
    var chrome = event.target.closest('[data-chrome-toggle]');
    if (chrome) { root.dataset.chrome = root.dataset.chrome === 'off' ? 'on' : 'off'; return; }
    // Buttons stay buttons; in a mock they move to the state their action leads to.
    var go = event.target.closest('[data-mock-href]');
    if (go) { location.href = go.getAttribute('data-mock-href'); return; }
    var setter = event.target.closest('[data-set-state]');
    if (setter) {
      var target = document.querySelector(setter.getAttribute('data-target') || 'body');
      if (target) target.dataset.state = setter.getAttribute('data-set-state');
    }
  });

  // Pick strip (L2-236): a static mock cannot be swiped, so a state can start with a later card in view.
  document.querySelectorAll('[data-mock-scroll-to]').forEach(function (strip) {
    var card = strip.children[Number(strip.getAttribute('data-mock-scroll-to')) - 1];
    if (!card) return;
    strip.style.scrollBehavior = 'auto';
    strip.scrollLeft = card.offsetLeft - parseFloat(getComputedStyle(strip).paddingLeft || 0);
  });

  // Carousels (L2-136): the buttons move the track by 80% of its width and switch off at either end.
  document.querySelectorAll('.carousel').forEach(function (carousel) {
    var track = carousel.querySelector('.carousel__track');
    var buttons = carousel.querySelectorAll('[data-carousel-scroll]');
    if (!track || !buttons.length) return;
    function update() {
      var max = track.scrollWidth - track.clientWidth - 1;
      buttons.forEach(function (button) {
        button.disabled = button.dataset.carouselScroll === 'back' ? track.scrollLeft <= 0 : track.scrollLeft >= max;
      });
    }
    buttons.forEach(function (button) {
      button.addEventListener('click', function () {
        var calm = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
        track.scrollBy({ left: (button.dataset.carouselScroll === 'back' ? -1 : 1) * track.clientWidth * 0.8, behavior: calm ? 'auto' : 'smooth' });
      });
    });
    track.addEventListener('scroll', update, { passive: true });
    window.addEventListener('resize', update);
    update();
  });

  document.addEventListener('change', function (event) {
    if (event.target.closest('.appearance')) applyTheme(event.target.value, true);
  });

  if (document.querySelector('.adm, .adm-entry')) {
    var modal = document.querySelector('.dialog');
    var panel = document.querySelector('.adm-details');
    if (panel && !modal) {
      var narrow = window.matchMedia('(width < 62rem)');
      function updatePanel() {
        panel.setAttribute('role', narrow.matches ? 'dialog' : 'complementary');
        if (narrow.matches) panel.setAttribute('aria-modal', 'true');
        else panel.removeAttribute('aria-modal');
        document.querySelectorAll('.adm .app__side, .adm .app__top, .adm .bottom-nav, .adm main > :not(.adm-gallery), .adm-gallery section').forEach(function (node) {
          node.inert = narrow.matches;
        });
        modal = narrow.matches ? panel : null;
        if (modal) modal.querySelector('button:not(:disabled), textarea').focus();
      }
      updatePanel();
      narrow.addEventListener('change', updatePanel);
    }
    document.addEventListener('click', function (event) {
      var dismiss = event.target.closest('.toast .close');
      if (dismiss) dismiss.closest('.toast').remove();
      document.querySelectorAll('.adm details[open]').forEach(function (menu) {
        if (!menu.contains(event.target)) menu.open = false;
      });
    });
    document.addEventListener('keydown', function (event) {
      if (event.key === 'Escape') {
        var menu = event.target.closest('.adm details[open]');
        var overlay = modal || panel;
        if (menu) {
          menu.open = false;
          menu.querySelector('summary').focus();
        } else if (overlay && overlay.dataset.dismissHref) location.href = overlay.dataset.dismissHref;
        event.stopImmediatePropagation();
      }
      if (event.key !== 'Tab' || !modal) return;
      var controls = modal.querySelectorAll('button:enabled, a[href], input:enabled, textarea:enabled');
      var first = controls[0], last = controls[controls.length - 1];
      if (!first) event.preventDefault();
      else if (!modal.contains(event.target) || event.target === (event.shiftKey ? first : last)) {
        event.preventDefault();
        (event.shiftKey ? last : first).focus();
      }
    });
  }

  document.addEventListener('keydown', function (event) {
    if (event.target.matches('input, textarea, select, [contenteditable]')) return;
    if (event.key === 't' && !event.metaKey && !event.ctrlKey && !event.altKey) applyTheme(currentTheme() === 'dark' ? 'light' : 'dark', true);
    if (event.key === 'Escape') {
      var open = document.querySelector('[data-dismiss-on-escape]');
      if (open && open.getAttribute('data-dismiss-href')) location.href = open.getAttribute('data-dismiss-href');
      else if (open) open.hidden = true;
    }
  });

  // Carry the current theme across sibling-state links so a review stays consistent.
  document.querySelectorAll('.mock-bar a[href]').forEach(function (link) {
    link.addEventListener('click', function () {
      try {
        var url = new URL(link.href);
        url.searchParams.set('theme', currentTheme());
        if (root.dataset.chrome === 'off') url.searchParams.set('chrome', '0');
        link.href = url.toString();
      } catch (e) { /* relative file URLs in some viewers */ }
    });
  });
})();

// Keep the result count in view on small screens.
document.querySelectorAll('.picker-results details').forEach(function (details) {
  details.open = matchMedia('(min-width: 62rem)').matches;
});
