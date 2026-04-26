// Claude Sidebar: toggle, themes, flyout
// Ported from claude-poc — https://github.com/srinivasponnada/claude-poc

(function () {
    var sidebar = document.getElementById('sidebar');
    var overlay = document.getElementById('sidebarOverlay');
    if (!sidebar) return;

    function isMobile() { return window.innerWidth < 768; }

    function openSidebar() {
        sidebar.classList.remove('collapsed');
        if (isMobile() && overlay) overlay.classList.add('active');
    }

    function closeSidebar() {
        sidebar.classList.add('collapsed');
        if (overlay) overlay.classList.remove('active');
    }

    var toggleBtn = document.getElementById('toggleSidebar');
    if (toggleBtn) toggleBtn.addEventListener('click', function () {
        sidebar.classList.contains('collapsed') ? openSidebar() : closeSidebar();
    });

    var mobileToggle = document.getElementById('mobileToggle');
    if (mobileToggle) mobileToggle.addEventListener('click', openSidebar);

    if (overlay) overlay.addEventListener('click', closeSidebar);

    window.addEventListener('resize', function () {
        if (isMobile()) { closeSidebar(); }
        else if (overlay) { overlay.classList.remove('active'); }
    });

    if (isMobile()) closeSidebar();

    // Theme switcher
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
    applyTheme(localStorage.getItem('claude-theme') || 'default');

    // Themes flyout (position:fixed escapes sidebar overflow:hidden)
    var themesLi    = document.querySelector('.themes-menu-item');
    var themesPanel = document.getElementById('themesPanel');
    if (themesLi && themesPanel) {
        themesLi.addEventListener('mouseenter', function () {
            var rect = themesLi.getBoundingClientRect();
            themesPanel.style.top        = rect.top + 'px';
            themesPanel.style.left       = (rect.right + 4) + 'px';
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
