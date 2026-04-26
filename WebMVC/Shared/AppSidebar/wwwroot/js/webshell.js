// =============================================================================
// WebShell — sidebar toggle, theme switcher, flyout menu
// Drop into any ASP.NET Core MVC app that uses _WebShellLayout.cshtml
// =============================================================================
(function () {
    var sidebar = document.getElementById('sidebar');
    var overlay = document.getElementById('sidebarOverlay');
    if (!sidebar) return;

    // ── Collapse / expand ────────────────────────────────────────────────────
    function isMobile() { return window.innerWidth < 768; }

    var toggleBtn = document.getElementById('toggleSidebar');

    function syncToggleTitle() {
        if (toggleBtn) {
            toggleBtn.title = sidebar.classList.contains('collapsed')
                ? 'Expand sidebar'
                : 'Collapse sidebar';
        }
    }

    function openSidebar() {
        sidebar.classList.remove('collapsed');
        if (isMobile() && overlay) overlay.classList.add('active');
        syncToggleTitle();
    }

    function closeSidebar() {
        sidebar.classList.add('collapsed');
        if (overlay) overlay.classList.remove('active');
        syncToggleTitle();
    }

    if (toggleBtn) toggleBtn.addEventListener('click', function () {
        sidebar.classList.contains('collapsed') ? openSidebar() : closeSidebar();
    });

    // Mobile hamburger button (inside the page header)
    var mobileToggle = document.getElementById('mobileToggle');
    if (mobileToggle) mobileToggle.addEventListener('click', openSidebar);

    // Tap overlay to close on mobile
    if (overlay) overlay.addEventListener('click', closeSidebar);

    // Collapse on resize to mobile, clear overlay on resize to desktop
    window.addEventListener('resize', function () {
        if (isMobile()) { closeSidebar(); }
        else if (overlay) { overlay.classList.remove('active'); }
    });

    // Start collapsed on mobile; sync title for initial state
    if (isMobile()) closeSidebar();
    else syncToggleTitle();

    // ── Theme switcher ───────────────────────────────────────────────────────
    function applyTheme(name) {
        if (name === 'default') {
            document.documentElement.removeAttribute('data-theme');
        } else {
            document.documentElement.setAttribute('data-theme', name);
        }
        localStorage.setItem('claude-theme', name);
        document.querySelectorAll('.theme-option').forEach(function (btn) {
            btn.classList.toggle('active', btn.dataset.theme === name);
        });
    }

    // Restore persisted theme on load
    applyTheme(localStorage.getItem('claude-theme') || 'default');

    // ── Themes flyout (position:fixed escapes sidebar overflow:hidden) ───────
    var themesLi    = document.querySelector('.themes-menu-item');
    var themesPanel = document.getElementById('themesPanel');

    if (themesLi && themesPanel) {
        themesLi.addEventListener('mouseenter', function () {
            var rect = themesLi.getBoundingClientRect();
            themesPanel.style.top  = rect.top + 'px';
            themesPanel.style.left = (rect.right + 4) + 'px';
            themesPanel.style.visibility = 'visible';
            themesPanel.style.opacity    = '1';
        });

        themesLi.addEventListener('mouseleave', function (e) {
            if (!themesPanel.contains(e.relatedTarget)) {
                themesPanel.style.visibility = 'hidden';
                themesPanel.style.opacity    = '0';
            }
        });

        themesPanel.addEventListener('mouseleave', function (e) {
            if (!themesLi.contains(e.relatedTarget)) {
                themesPanel.style.visibility = 'hidden';
                themesPanel.style.opacity    = '0';
            }
        });

        document.querySelectorAll('.theme-option').forEach(function (btn) {
            btn.addEventListener('click', function (e) {
                e.stopPropagation();
                applyTheme(this.dataset.theme);
            });
        });
    }
})();
