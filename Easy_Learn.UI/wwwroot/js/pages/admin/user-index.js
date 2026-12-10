
    // apply filters immediately (like the action report)
    (function () {
        var form = document.getElementById('user-filter-form');
        if (!form) return;

        var loading = document.getElementById('user-loading');
        var debounceTimer = null;

        function submitNow() {
            if (loading) loading.hidden = false;
            form.submit();
        }

        function submitDebounced() {
            clearTimeout(debounceTimer);
            debounceTimer = setTimeout(submitNow, 400);
        }

        form.querySelectorAll('input[type=radio]').forEach(function (r) {
            r.addEventListener('change', submitNow);
        });

        var search = document.getElementById('user-search');
        if (search) search.addEventListener('input', submitDebounced);

        form.addEventListener('submit', function () {
            if (loading) loading.hidden = false;
        });
    })();
