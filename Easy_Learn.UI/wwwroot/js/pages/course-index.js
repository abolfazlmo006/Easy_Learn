
    // filters apply immediately - radios and select without a button
    (function () {
        var form = document.getElementById('course-filter-form');
        if (!form) return;

        function submitNow() { form.submit(); }

        form.querySelectorAll('input[type=radio]').forEach(function (r) {
            r.addEventListener('change', submitNow);
        });

        var sort = document.getElementById('cfx-sort');
        if (sort) sort.addEventListener('change', submitNow);

        // search with debounce
        var search = document.getElementById('cfx-search');
        var timer = null;
        if (search) {
            search.addEventListener('input', function () {
                clearTimeout(timer);
                timer = setTimeout(submitNow, 500);
            });
        }
    })();
