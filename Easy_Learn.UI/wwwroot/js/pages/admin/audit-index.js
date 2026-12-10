
    // ===== apply filters immediately (server-side + instant UX like the demos) =====
    (function () {
        var form = document.getElementById('audit-filter-form');
        if (!form) return;

        var loading = document.getElementById('audit-loading');
        var debounceTimer = null;

        function submitNow() {
            if (loading) loading.hidden = false;
            form.submit(); // ناوبری کامل — state در URL حفظ می‌شود
        }

        // debounced submit (400ms like Metronic)
        function submitDebounced() {
            clearTimeout(debounceTimer);
            debounceTimer = setTimeout(submitNow, 400);
        }

        // 1) select/pill change -> immediate
        form.querySelectorAll('input[type=radio]').forEach(function (r) {
            r.addEventListener('change', submitNow);
        });

        // 2) typing in search and user -> debounce
        ['audit-q', 'audit-user'].forEach(function (id) {
            var el = document.getElementById(id);
            if (el) el.addEventListener('input', submitDebounced);
        });

        // 3) prevent a manual Enter submit from firing again (keeps the same debounce)
        form.addEventListener('submit', function (e) {
            if (debounceTimer) { clearTimeout(debounceTimer); debounceTimer = null; }
            if (loading) loading.hidden = false;
        });
    })();
