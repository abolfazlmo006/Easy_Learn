(function () {
    'use strict';

    var root = document.getElementById('unxRoot');
    var timeline = document.getElementById('unxTimeline');
    var filterBar = document.getElementById('unxFilters');
    var filterEmpty = document.getElementById('unxFilterEmpty');
    var allEmpty = document.getElementById('unxAllEmpty');
    var headActions = document.querySelector('.unx-head-actions');
    var totalBadge = document.getElementById('unxTotalBadge');
    var unreadBadge = document.getElementById('unxUnreadBadge');
    var markAllBtn = document.getElementById('unxMarkAllBtn');
    var markAllForm = document.getElementById('unxMarkAllForm');

    var activeFilter = 'all';

    function getAntiForgeryToken(form) {
        var input = (form && form.querySelector('input[name="__RequestVerificationToken"]')) ||
            document.querySelector('#unxCsrfForm input[name="__RequestVerificationToken"]') ||
            document.querySelector('input[name="__RequestVerificationToken"]');
        return input ? input.value : '';
    }

    function updateCounters() {
        if (!timeline) return;
        var items = Array.prototype.slice.call(timeline.querySelectorAll('.unx-item'));
        var total = items.length;
        var unread = items.filter(function (el) {
            return el.getAttribute('data-read') === 'false';
        }).length;

        if (totalBadge) {
            totalBadge.textContent = String(total);
            totalBadge.classList.toggle('d-none', total === 0);
        }
        if (unreadBadge) {
            unreadBadge.textContent = unread + ' خوانده‌نشده';
            unreadBadge.classList.toggle('d-none', unread === 0);
        }
        if (markAllBtn) {
            markAllBtn.disabled = unread === 0;
        }
    }

    function applyFilter(filter) {
        activeFilter = filter || 'all';
        if (!timeline) return;

        var items = Array.prototype.slice.call(timeline.querySelectorAll('.unx-item'));
        var total = items.length;

        if (total === 0) {
            timeline.classList.add('d-none');
            if (filterBar) filterBar.classList.add('d-none');
            if (markAllForm) markAllForm.classList.add('d-none');
            if (headActions) headActions.classList.add('d-none');
            if (filterEmpty) filterEmpty.classList.add('d-none');
            if (allEmpty) allEmpty.classList.remove('d-none');
            return;
        }

        if (allEmpty) allEmpty.classList.add('d-none');
        var visible = 0;

        items.forEach(function (item) {
            var matched = true;
            if (activeFilter === 'unread') {
                matched = item.getAttribute('data-read') === 'false';
            } else if (activeFilter !== 'all') {
                matched = item.getAttribute('data-category') === activeFilter;
            }
            item.classList.toggle('d-none', !matched);
            if (matched) visible++;
        });

        if (filterEmpty) {
            filterEmpty.classList.toggle('d-none', visible > 0);
        }
    }

    function showError(msg) {
        if (window.Swal && typeof window.Swal.fire === 'function') {
            window.Swal.fire({
                icon: 'error',
                title: 'خطا',
                text: msg || 'عملیات ناموفق بود. دوباره تلاش کنید.',
                confirmButtonText: 'باشه'
            });
        }
    }

    function postForm(url, form, id) {
        var fd = new FormData();
        if (id !== undefined && id !== null) {
            fd.append('id', String(id));
        }
        var token = getAntiForgeryToken(form);
        if (token) {
            fd.append('__RequestVerificationToken', token);
        }

        return fetch(url, {
            method: 'POST',
            headers: {
                'X-Requested-With': 'fetch',
                'Accept': 'application/json'
            },
            body: fd
        }).then(function (res) {
            if (!res.ok) throw new Error('Request failed');
            return res.json();
        });
    }

    function markItemReadDom(item) {
        if (!item) return;
        item.classList.remove('unx-new');
        item.setAttribute('data-read', 'true');
        var badge = item.querySelector('.unx-new-badge');
        if (badge) badge.remove();
        var readForm = item.querySelector('.unx-read-form');
        if (readForm) readForm.remove();
    }

    // "Show more / less" for long texts
    document.addEventListener('click', function (e) {
        var btn = e.target.closest('.unx-more');
        if (!btn) return;
        var card = btn.closest('.unx-card');
        var msg = card && card.querySelector('.unx-msg');
        if (!msg) return;
        var expanded = msg.classList.toggle('unx-clamped') === false;
        btn.innerHTML = expanded
            ? '<span>نمایش کمتر</span> <i class="fas fa-chevron-up" aria-hidden="true"></i>'
            : '<span>نمایش بیشتر</span> <i class="fas fa-chevron-down" aria-hidden="true"></i>';
    });

    // Category filter chips
    if (filterBar) {
        var chips = Array.prototype.slice.call(filterBar.querySelectorAll('.unx-chip'));
        filterBar.addEventListener('click', function (e) {
            var chip = e.target.closest('.unx-chip');
            if (!chip) return;

            chips.forEach(function (c) {
                var isActive = c === chip;
                c.classList.toggle('active', isActive);
                c.setAttribute('aria-pressed', isActive ? 'true' : 'false');
            });

            applyFilter(chip.getAttribute('data-filter') || 'all');
        });
    }

    // AJAX single-item Mark Read & Delete
    if (root && timeline) {
        var markReadUrl = root.getAttribute('data-mark-read-url') || '/User/MarkNotificationRead';
        var markAllUrl = root.getAttribute('data-mark-all-url') || '/User/MarkAllNotificationsRead';
        var deleteUrl = root.getAttribute('data-delete-url') || '/User/DeleteNotification';

        timeline.addEventListener('submit', function (e) {
            var readForm = e.target.closest('.unx-read-form');
            if (readForm) {
                e.preventDefault();
                var readBtn = readForm.querySelector('.unx-read-btn');
                var id = readBtn && readBtn.getAttribute('data-id');
                if (!id || readBtn.disabled) return;

                readBtn.disabled = true;
                postForm(markReadUrl, readForm, id)
                    .then(function (data) {
                        if (!data || !data.success) throw new Error('Rejected');
                        markItemReadDom(readForm.closest('.unx-item'));
                        updateCounters();
                        applyFilter(activeFilter);
                    })
                    .catch(function () {
                        readBtn.disabled = false;
                        showError('ثبت وضعیت خوانده‌شده ناموفق بود.');
                    });
                return;
            }

            var delForm = e.target.closest('.unx-delete-form');
            if (delForm) {
                e.preventDefault();
                var delBtn = delForm.querySelector('.unx-delete-btn');
                var delId = delBtn && delBtn.getAttribute('data-id');
                if (!delId || delBtn.disabled) return;

                var runDelete = function () {
                    delBtn.disabled = true;
                    postForm(deleteUrl, delForm, delId)
                        .then(function (data) {
                            if (!data || !data.success) throw new Error('Rejected');
                            var item = delForm.closest('.unx-item');
                            if (item) item.remove();
                            updateCounters();
                            applyFilter(activeFilter);
                        })
                        .catch(function () {
                            delBtn.disabled = false;
                            showError('حذف اعلان ناموفق بود.');
                        });
                };

                if (window.Swal && typeof window.Swal.fire === 'function') {
                    window.Swal.fire({
                        icon: 'warning',
                        title: 'حذف اعلان',
                        text: 'آیا از حذف این اعلان مطمئن هستید؟',
                        showCancelButton: true,
                        confirmButtonText: 'بله، حذف شود',
                        cancelButtonText: 'انصراف'
                    }).then(function (res) {
                        if (res.isConfirmed) runDelete();
                    });
                } else {
                    runDelete();
                }
            }
        });

        if (markAllForm) {
            markAllForm.addEventListener('submit', function (e) {
                e.preventDefault();
                if (!markAllBtn || markAllBtn.disabled) return;

                markAllBtn.disabled = true;
                postForm(markAllUrl, markAllForm, null)
                    .then(function (data) {
                        if (!data || !data.success) throw new Error('Rejected');
                        var items = Array.prototype.slice.call(timeline.querySelectorAll('.unx-item'));
                        items.forEach(markItemReadDom);
                        updateCounters();
                        applyFilter(activeFilter);
                    })
                    .catch(function () {
                        markAllBtn.disabled = false;
                        showError('علامت‌گذاری همه اعلان‌ها ناموفق بود.');
                    });
            });
        }
    }
})();
