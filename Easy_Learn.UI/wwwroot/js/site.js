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
    const toggle = document.getElementById('darkModeToggle');
    if (!toggle) return;

    const html = document.documentElement;
    const body = document.body;

    function setDarkMode(enabled) {
        if (enabled) {
            html.classList.add('dark-mode');
            body.classList.add('dark-mode');
        } else {
            html.classList.remove('dark-mode');
            body.classList.remove('dark-mode');
        }
        localStorage.setItem('darkMode', enabled ? 'true' : 'false');
    }

    // Check current state
    function isDarkMode() {
        return body.classList.contains('dark-mode');
    }

    // Sync body with html in case the inline script already set it on html
    if (html.classList.contains('dark-mode') && !body.classList.contains('dark-mode')) {
        body.classList.add('dark-mode');
    }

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