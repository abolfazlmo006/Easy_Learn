(function () {
    var configEl = document.getElementById('sidebar-toggle-config');
    if (!configEl) return;
    var config = JSON.parse(configEl.textContent);
    var toggle = document.querySelector(config.toggle);
    var sidebar = document.querySelector(config.sidebar);
    if (toggle && sidebar) {
        toggle.addEventListener('click', function () {
            sidebar.classList.toggle('open');
        });
    }
})();
