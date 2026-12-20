(function () {
    'use strict';

    // ---- Interactive 7-day sales chart readout ----
    var readout = document.getElementById('ad-chart-readout');
    var bars = Array.prototype.slice.call(document.querySelectorAll('.ad-bar-item[data-bar-date]'));

    if (readout && bars.length) {
        function selectBar(bar) {
            bars.forEach(function (b) { b.classList.toggle('is-selected', b === bar); });
            var date = bar.getAttribute('data-bar-date');
            var amount = bar.getAttribute('data-bar-amount');
            var share = bar.getAttribute('data-bar-share');
            readout.innerHTML =
                '<span>تاریخ: <strong>' + date + '</strong></span>' +
                '<span>فروش: <strong>' + amount + ' تومان</strong> (' + share + '٪ از مجموع هفته)</span>';
        }

        bars.forEach(function (bar) {
            bar.addEventListener('mouseenter', function () { selectBar(bar); });
            bar.addEventListener('focus', function () { selectBar(bar); });
            bar.addEventListener('click', function () { selectBar(bar); });
        });
    }

    // ---- Live Admin course grid search + status tabs ----
    var searchInput = document.getElementById('ad-course-search');
    var grid = document.getElementById('ad-course-grid');
    var emptyEl = document.getElementById('ad-course-empty');
    var tabs = Array.prototype.slice.call(document.querySelectorAll('[data-course-filter]'));

    if (grid && searchInput) {
        var cards = Array.prototype.slice.call(grid.querySelectorAll('.course-card[data-course-status]'));
        var status = 'all';

        function applyCourseFilter() {
            var q = (searchInput.value || '').trim().toLowerCase();
            var visible = 0;

            cards.forEach(function (card) {
                var name = (card.getAttribute('data-course-name') || '').toLowerCase();
                var st = card.getAttribute('data-course-status');
                var match = (!q || name.indexOf(q) !== -1) && (status === 'all' || st === status);
                card.classList.toggle('d-none', !match);
                if (match) visible++;
            });

            if (emptyEl) emptyEl.classList.toggle('d-none', visible > 0);
        }

        searchInput.addEventListener('input', applyCourseFilter);
        tabs.forEach(function (tab) {
            tab.addEventListener('click', function () {
                status = tab.getAttribute('data-course-filter') || 'all';
                tabs.forEach(function (t) {
                    var active = t === tab;
                    t.classList.toggle('active', active);
                    t.setAttribute('aria-pressed', active ? 'true' : 'false');
                });
                applyCourseFilter();
            });
        });
    }
})();
