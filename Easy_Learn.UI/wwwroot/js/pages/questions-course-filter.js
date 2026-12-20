(function () {
    'use strict';

    var input = document.getElementById('qa-search-input');
    var list = document.getElementById('qa-list-modern');
    var empty = document.getElementById('qa-filter-empty');
    var countEl = document.getElementById('qa-filter-count');
    var resetBtn = document.getElementById('qa-filter-reset');
    var pills = Array.prototype.slice.call(document.querySelectorAll('[data-qa-filter]'));
    if (!list || !input) return;

    var items = Array.prototype.slice.call(list.querySelectorAll('.qa-item-modern'));
    var statusFilter = 'all';

    function applyFilter() {
        var q = (input.value || '').trim().toLowerCase();
        var visible = 0;

        items.forEach(function (item) {
            var title = (item.getAttribute('data-qa-title') || '').toLowerCase();
            var answers = parseInt(item.getAttribute('data-qa-answers') || '0', 10) || 0;
            var matchText = !q || title.indexOf(q) !== -1;
            var matchStatus = statusFilter === 'all'
                || (statusFilter === 'answered' && answers > 0)
                || (statusFilter === 'unanswered' && answers === 0);

            var show = matchText && matchStatus;
            item.classList.toggle('d-none', !show);
            if (show) visible++;
        });

        if (countEl) countEl.textContent = visible + ' مورد';
        if (empty) empty.classList.toggle('d-none', visible > 0);
    }

    input.addEventListener('input', applyFilter);

    pills.forEach(function (pill) {
        pill.addEventListener('click', function () {
            statusFilter = pill.getAttribute('data-qa-filter') || 'all';
            pills.forEach(function (p) {
                var active = p === pill;
                p.classList.toggle('active', active);
                p.setAttribute('aria-pressed', active ? 'true' : 'false');
            });
            applyFilter();
        });
    });

    if (resetBtn) {
        resetBtn.addEventListener('click', function () {
            input.value = '';
            statusFilter = 'all';
            pills.forEach(function (p) {
                var active = p.getAttribute('data-qa-filter') === 'all';
                p.classList.toggle('active', active);
                p.setAttribute('aria-pressed', active ? 'true' : 'false');
            });
            applyFilter();
            input.focus();
        });
    }
})();
