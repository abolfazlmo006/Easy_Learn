(function () {
    'use strict';

    var root = document.getElementById('udDashboard');
    if (!root) return;

    function normalize(text) {
        return (text || '')
            .toLowerCase()
            .replace(/ي/g, 'ی')
            .replace(/ك/g, 'ک')
            .replace(/\s+/g, ' ')
            .trim();
    }

    function getAntiForgeryToken() {
        var input = document.querySelector('#udCsrfForm input[name="__RequestVerificationToken"]') ||
            document.querySelector('input[name="__RequestVerificationToken"]');
        return input ? input.value : '';
    }

    // 1. Live course search filter
    var courseSearch = document.getElementById('udCourseSearch');
    var courseGrid = document.getElementById('udCourseGrid');
    var courseEmpty = document.getElementById('udCourseEmptyFilter');
    if (courseSearch && courseGrid) {
        var courseItems = Array.prototype.slice.call(courseGrid.querySelectorAll('.ud-course-item'));
        courseSearch.addEventListener('input', function () {
            var q = normalize(courseSearch.value);
            var visibleCount = 0;

            courseItems.forEach(function (card) {
                var haystack = normalize(card.getAttribute('data-course-search') || card.textContent);
                var matched = !q || haystack.indexOf(q) !== -1;
                card.classList.toggle('d-none', !matched);
                if (matched) visibleCount++;
            });

            if (courseEmpty) {
                courseEmpty.classList.toggle('d-none', visibleCount > 0);
            }
        });
    }

    // 2. Unified activity chip filtering
    var filterBar = document.getElementById('udActivityFilters');
    var activityList = document.getElementById('udActivityList');
    var activityEmpty = document.getElementById('udActivityEmptyFilter');
    if (filterBar && activityList) {
        var chips = Array.prototype.slice.call(filterBar.querySelectorAll('.ud-filter-chip'));
        var rows = Array.prototype.slice.call(activityList.querySelectorAll('[data-activity-kind]'));

        filterBar.addEventListener('click', function (e) {
            var btn = e.target.closest('.ud-filter-chip');
            if (!btn) return;

            var kind = btn.getAttribute('data-activity-filter') || 'all';
            chips.forEach(function (chip) {
                var isActive = chip === btn;
                chip.classList.toggle('active', isActive);
                chip.classList.toggle('btn-success', isActive);
                chip.classList.toggle('btn-outline-secondary', !isActive);
                chip.setAttribute('aria-pressed', isActive ? 'true' : 'false');
            });

            var visibleCount = 0;
            rows.forEach(function (row) {
                var matched = kind === 'all' || row.getAttribute('data-activity-kind') === kind;
                row.classList.toggle('d-none', !matched);
                if (matched) visibleCount++;
            });

            if (activityEmpty) {
                activityEmpty.classList.toggle('d-none', visibleCount > 0);
            }
        });
    }

    // 3. Avatar file preview & client-side validation before submit
    var avatarInput = document.getElementById('udAvatarInput');
    var avatarPreviewImg = document.getElementById('udAvatarPreviewImg');
    var avatarPreviewFallback = document.getElementById('udAvatarPreviewFallback');
    var avatarError = document.getElementById('udAvatarPreviewError');
    var avatarSubmitBtn = document.getElementById('udAvatarSubmitBtn');
    var previewObjectUrl = null;
    var maxAvatarBytes = 5 * 1024 * 1024;
    var allowedExtPattern = /\.(jpe?g|png|webp)$/i;

    if (avatarInput) {
        var initialAvatarSrc = avatarPreviewImg ? (avatarPreviewImg.getAttribute('src') || '') : '';
        var initialAvatarImgHidden = avatarPreviewImg ? avatarPreviewImg.classList.contains('d-none') : true;
        var initialAvatarFallbackHidden = avatarPreviewFallback ? avatarPreviewFallback.classList.contains('d-none') : false;

        function restoreInitialAvatar() {
            if (avatarPreviewImg) {
                if (initialAvatarSrc) {
                    avatarPreviewImg.setAttribute('src', initialAvatarSrc);
                } else {
                    avatarPreviewImg.removeAttribute('src');
                }
                avatarPreviewImg.classList.toggle('d-none', initialAvatarImgHidden);
            }
            if (avatarPreviewFallback) {
                avatarPreviewFallback.classList.toggle('d-none', initialAvatarFallbackHidden);
            }
        }

        avatarInput.addEventListener('change', function () {
            if (previewObjectUrl) {
                URL.revokeObjectURL(previewObjectUrl);
                previewObjectUrl = null;
            }

            if (avatarError) {
                avatarError.textContent = '';
                avatarError.classList.add('d-none');
            }
            if (avatarSubmitBtn) {
                avatarSubmitBtn.disabled = false;
            }

            var file = avatarInput.files && avatarInput.files[0];
            if (!file) {
                restoreInitialAvatar();
                return;
            }

            if (!allowedExtPattern.test(file.name)) {
                if (avatarError) {
                    avatarError.textContent = 'فرمت تصویر مجاز نیست؛ فقط jpg، jpeg، png و webp پذیرفته می‌شود.';
                    avatarError.classList.remove('d-none');
                }
                avatarInput.value = '';
                restoreInitialAvatar();
                if (avatarSubmitBtn) avatarSubmitBtn.disabled = true;
                return;
            }

            if (file.size > maxAvatarBytes) {
                if (avatarError) {
                    avatarError.textContent = 'حجم تصویر نباید بیشتر از ۵ مگابایت باشد.';
                    avatarError.classList.remove('d-none');
                }
                avatarInput.value = '';
                restoreInitialAvatar();
                if (avatarSubmitBtn) avatarSubmitBtn.disabled = true;
                return;
            }

            previewObjectUrl = URL.createObjectURL(file);
            if (avatarPreviewImg) {
                avatarPreviewImg.src = previewObjectUrl;
                avatarPreviewImg.classList.remove('d-none');
            }
            if (avatarPreviewFallback) {
                avatarPreviewFallback.classList.add('d-none');
            }
        });
    }

    // 4. AJAX inline mark-as-read for Inbox Preview card
    var inboxList = document.getElementById('udInboxList');
    var unreadBadge = document.getElementById('udUnreadCountBadge');
    var markReadUrl = root.getAttribute('data-mark-read-url') || '/User/MarkNotificationRead';

    if (inboxList) {
        inboxList.addEventListener('click', function (e) {
            var btn = e.target.closest('.ud-mark-read-btn');
            if (!btn || btn.disabled) return;

            var id = btn.getAttribute('data-mark-read-id');
            if (!id) return;

            var token = getAntiForgeryToken();
            var formData = new FormData();
            formData.append('id', id);
            if (token) {
                formData.append('__RequestVerificationToken', token);
            }

            btn.disabled = true;
            var originalHtml = btn.innerHTML;
            btn.textContent = 'در حال ثبت...';

            fetch(markReadUrl, {
                method: 'POST',
                headers: {
                    'X-Requested-With': 'fetch',
                    'Accept': 'application/json'
                },
                body: formData
            })
                .then(function (res) {
                    if (!res.ok) throw new Error('Request failed');
                    return res.json();
                })
                .then(function (data) {
                    if (!data || !data.success) throw new Error('API rejected');

                    var item = btn.closest('.ud-inbox-item');
                    if (item) {
                        item.classList.add('opacity-75');
                        var dot = item.querySelector('.ud-unread-dot');
                        if (dot) dot.remove();
                    }
                    btn.remove();

                    if (unreadBadge) {
                        var current = parseInt(unreadBadge.textContent || '0', 10);
                        if (!isNaN(current) && current > 0) {
                            var next = current - 1;
                            unreadBadge.textContent = String(next);
                            if (next === 0) unreadBadge.classList.add('d-none');
                        }
                    }
                })
                .catch(function () {
                    btn.disabled = false;
                    btn.innerHTML = originalHtml;
                    if (window.Swal && typeof window.Swal.fire === 'function') {
                        window.Swal.fire({
                            icon: 'error',
                            title: 'خطا',
                            text: 'ثبت وضعیت اعلان ناموفق بود. دوباره تلاش کنید.',
                            confirmButtonText: 'باشه'
                        });
                    }
                });
        });
    }
})();
