/* ============================================================
   Accessible dashboard sidebar drawer controller
   - Manages aria-expanded on the toggle button
   - Creates & manages mobile backdrop overlay
   - Closes on backdrop click or Escape key and restores focus
   - Keeps active state clean across viewport resizes
   ============================================================ */
(function () {
    'use strict';

    var configEl = document.getElementById('sidebar-toggle-config');
    if (!configEl) return;

    var config;
    try {
        config = JSON.parse(configEl.textContent);
    } catch (e) {
        return;
    }

    var toggle = document.querySelector(config.toggle);
    var sidebar = document.querySelector(config.sidebar);
    if (!toggle || !sidebar) return;

    // Give the sidebar an id for aria-controls if missing
    if (!sidebar.id) {
        sidebar.id = 'dashboard-sidebar-nav';
    }
    toggle.setAttribute('aria-controls', sidebar.id);
    toggle.setAttribute('aria-expanded', 'false');

    // Create mobile backdrop once
    var backdrop = document.querySelector('.dashboard-sidebar-backdrop');
    if (!backdrop) {
        backdrop = document.createElement('div');
        backdrop.className = 'dashboard-sidebar-backdrop';
        backdrop.hidden = true;
        document.body.appendChild(backdrop);
    }

    function isMobile() {
        return window.innerWidth < 992;
    }

    function setOpen(open) {
        if (isMobile()) {
            sidebar.classList.toggle('open', open);
            backdrop.hidden = !open;
            document.body.style.overflow = open ? 'hidden' : '';
            toggle.setAttribute('aria-expanded', open ? 'true' : 'false');
            if (open) {
                var firstLink = sidebar.querySelector('a, button');
                if (firstLink) firstLink.focus();
            } else {
                toggle.focus();
            }
        } else {
            // Desktop: toggle compact collapsed state cleanly
            var wrapper = sidebar.closest('.dashboard-wrapper, .uds-wrapper');
            var collapsed = open === false ? true : (wrapper ? !wrapper.classList.contains('sidebar-collapsed') : false);
            if (wrapper) {
                wrapper.classList.toggle('sidebar-collapsed', collapsed);
            }
            sidebar.classList.toggle('open', false);
            backdrop.hidden = true;
            toggle.setAttribute('aria-expanded', collapsed ? 'false' : 'true');
        }
    }

    toggle.addEventListener('click', function () {
        if (isMobile()) {
            setOpen(!sidebar.classList.contains('open'));
        } else {
            var wrapper = sidebar.closest('.dashboard-wrapper, .uds-wrapper');
            if (wrapper) {
                var nextCollapsed = !wrapper.classList.contains('sidebar-collapsed');
                wrapper.classList.toggle('sidebar-collapsed', nextCollapsed);
                toggle.setAttribute('aria-expanded', nextCollapsed ? 'false' : 'true');
            }
        }
    });

    backdrop.addEventListener('click', function () {
        setOpen(false);
    });

    document.addEventListener('keydown', function (e) {
        if (e.key === 'Escape' && isMobile() && sidebar.classList.contains('open')) {
            setOpen(false);
        }
    });

    window.addEventListener('resize', function () {
        if (!isMobile()) {
            sidebar.classList.remove('open');
            backdrop.hidden = true;
            document.body.style.overflow = '';
        }
    });
})();
