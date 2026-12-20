// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.

var logoutForm = document.getElementById('logout-form');
if (logoutForm) {
    logoutForm.addEventListener('click', function () {
        logoutForm.submit();
    });
}

// ============================================
// Dark Mode Toggle
// ============================================
(function () {
    const html = document.documentElement;
    const body = document.body;
    const themeMeta = document.getElementById('theme-color-meta');

    function syncMetaAndA11y(enabled) {
        if (themeMeta) {
            themeMeta.setAttribute('content', enabled ? '#0b1220' : '#0f766e');
        }
        const toggle = document.getElementById('darkModeToggle');
        if (toggle) {
            toggle.setAttribute('aria-pressed', enabled ? 'true' : 'false');
        }
    }

    function setDarkMode(enabled) {
        if (enabled) {
            html.classList.add('dark-mode');
            body.classList.add('dark-mode');
        } else {
            html.classList.remove('dark-mode');
            body.classList.remove('dark-mode');
        }
        localStorage.setItem('darkMode', enabled ? 'true' : 'false');
        syncMetaAndA11y(enabled);
    }

    function isDarkMode() {
        return body.classList.contains('dark-mode') || html.classList.contains('dark-mode');
    }

    // Sync body with html in case the inline script already set it on html
    if (html.classList.contains('dark-mode') && !body.classList.contains('dark-mode')) {
        body.classList.add('dark-mode');
    }
    syncMetaAndA11y(isDarkMode());

    const toggle = document.getElementById('darkModeToggle');
    if (!toggle) return;

    toggle.addEventListener('click', function () {
        setDarkMode(!isDarkMode());
    });
})();


function shakeBell() {
    // The bell icon lives inside .header-bell in _Header.cshtml
    const bellIcon = document.querySelector('.header-bell svg');
    if (!bellIcon) return; // element not on this page — do nothing

    bellIcon.classList.add('shake');
    setTimeout(() => {
        bellIcon.classList.remove('shake');
    }, 500);
}