/* ============================================================
   EasyLearn shared interactive helpers
   - Toast & confirmation modals (Easy Notebook themed SweetAlert2)
   - Async button loading state helper
   - Header cart badge updater
   - Header quick course search (Ctrl+K / '/', AbortController, keyboard nav)
   - Back-to-top button
   - Declarative data-confirm links/forms
   - Safe double-submit prevention on valid form submits
   - Opt-in unsaved-changes guard (data-unsaved-guard)
   ============================================================ */
(function () {
    'use strict';

    function prefersReducedMotion() {
        return window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    }

    function escapeHtml(str) {
        var div = document.createElement('div');
        div.textContent = str == null ? '' : String(str);
        return div.innerHTML;
    }

    function formatNumber(n) {
        var num = Number(n);
        if (isNaN(num)) return '';
        return num.toLocaleString('en-US');
    }

    function setButtonLoading(btn, loading, loadingText) {
        if (!btn) return;
        if (loading) {
            if (!btn.dataset.originalHtml) {
                btn.dataset.originalHtml = btn.innerHTML;
            }
            btn.disabled = true;
            btn.setAttribute('aria-busy', 'true');
            btn.classList.add('ui-btn-loading');
            var label = loadingText ? ' <span>' + escapeHtml(loadingText) + '</span>' : '';
            btn.innerHTML = '<span class="ui-spinner" aria-hidden="true"></span>' + label;
        } else {
            btn.disabled = false;
            btn.removeAttribute('aria-busy');
            btn.classList.remove('ui-btn-loading');
            if (btn.dataset.originalHtml) {
                btn.innerHTML = btn.dataset.originalHtml;
                delete btn.dataset.originalHtml;
            }
        }
    }

    function updateHeaderCartBadge(value, isAbsolute) {
        var badge = document.getElementById('header-cart-badge');
        if (!badge) return;
        var current = parseInt(badge.dataset.count || badge.textContent || '0', 10) || 0;
        var next = isAbsolute ? Math.max(0, Number(value) || 0) : Math.max(0, current + (Number(value) || 0));
        badge.dataset.count = String(next);
        badge.textContent = next > 99 ? '99+' : String(next);
        badge.setAttribute('aria-label', next + ' دوره در سبد خرید');
        badge.classList.toggle('d-none', next === 0);
    }

    function toast(icon, message, timerMs) {
        if (!window.Swal) return;
        var Toast = window.Swal.mixin({
            toast: true,
            position: 'bottom-end',
            showConfirmButton: false,
            timer: timerMs || 3000,
            timerProgressBar: true,
            didOpen: function (el) {
                el.onmouseenter = window.Swal.stopTimer;
                el.onmouseleave = window.Swal.resumeTimer;
            }
        });
        Toast.fire({
            icon: icon || 'info',
            title: message || '',
            customClass: { popup: 'vazir ui-swal-popup', title: 'vazir', htmlContainer: 'vazir' }
        });
    }

    function confirmAction(opts) {
        opts = opts || {};
        if (!window.Swal) {
            return Promise.resolve(window.confirm(opts.text || opts.title || 'مطمئن هستید؟'));
        }
        return window.Swal.fire({
            title: opts.title || 'مطمئن هستید؟',
            text: opts.text || '',
            icon: opts.icon || 'warning',
            showCancelButton: true,
            confirmButtonText: opts.confirmText || 'بله، ادامه بده',
            cancelButtonText: opts.cancelText || 'انصراف',
            confirmButtonColor: opts.danger === false ? '#0f766e' : '#b91c1c',
            cancelButtonColor: '#5b6472',
            reverseButtons: true,
            customClass: {
                popup: 'vazir ui-swal-popup',
                title: 'vazir',
                htmlContainer: 'vazir',
                confirmButton: 'vazir',
                cancelButton: 'vazir'
            }
        }).then(function (result) {
            return !!result.isConfirmed;
        });
    }

    window.EasyLearnUI = {
        setButtonLoading: setButtonLoading,
        updateHeaderCartBadge: updateHeaderCartBadge,
        toast: toast,
        confirmAction: confirmAction,
        prefersReducedMotion: prefersReducedMotion
    };

    // ---- Declarative data-confirm handler ----
    document.addEventListener('click', function (e) {
        var trigger = e.target.closest('[data-confirm]');
        if (!trigger) return;
        if (trigger.dataset.confirmBypass === 'true') {
            delete trigger.dataset.confirmBypass;
            return;
        }
        var message = trigger.getAttribute('data-confirm');
        var title = trigger.getAttribute('data-confirm-title') || 'تایید عملیات';
        var confirmText = trigger.getAttribute('data-confirm-ok') || 'بله، حذف شود';

        e.preventDefault();
        confirmAction({
            title: title,
            text: message,
            confirmText: confirmText,
            cancelText: 'انصراف',
            danger: true
        }).then(function (confirmed) {
            if (!confirmed) return;
            if (trigger.tagName === 'A' && trigger.href) {
                window.location.href = trigger.href;
            } else if (trigger.form) {
                trigger.dataset.confirmBypass = 'true';
                trigger.form.submit();
            } else if (trigger.tagName === 'BUTTON') {
                trigger.dataset.confirmBypass = 'true';
                trigger.click();
            }
        });
    });

    // ---- Prevent double submit on valid forms ----
    document.addEventListener('submit', function (e) {
        var form = e.target;
        if (!form || form.hasAttribute('data-no-loading')) return;
        if (form.dataset.submitting === 'true') {
            e.preventDefault();
            return;
        }
        // Respect HTML5 and jQuery unobtrusive validation
        if (typeof form.checkValidity === 'function' && !form.checkValidity()) return;
        if (window.jQuery && window.jQuery(form).data('validator') && !window.jQuery(form).valid()) return;

        var submitBtn = form.querySelector('button[type="submit"], input[type="submit"]');
        if (!submitBtn || submitBtn.disabled) return;
        var loadingText = submitBtn.getAttribute('data-loading-text') || form.getAttribute('data-loading-text');
        if (!loadingText && !submitBtn.hasAttribute('data-auto-loading')) return;

        form.dataset.submitting = 'true';
        setButtonLoading(submitBtn, true, loadingText);
    });

    // ---- Unsaved changes guard for long forms ----
    function initUnsavedGuards() {
        var forms = document.querySelectorAll('form[data-unsaved-guard]');
        if (!forms.length) return;
        forms.forEach(function (form) {
            var dirty = false;
            var submitting = false;

            form.addEventListener('input', function () { dirty = true; });
            form.addEventListener('change', function () { dirty = true; });
            form.addEventListener('submit', function () { submitting = true; dirty = false; });

            window.addEventListener('beforeunload', function (e) {
                if (dirty && !submitting) {
                    e.preventDefault();
                    e.returnValue = '';
                }
            });
        });
    }

    // ---- Back to top button ----
    function initBackToTop() {
        if (!document.querySelector('.site-header')) return;
        if (document.getElementById('ui-back-to-top')) return;
        var btn = document.createElement('button');
        btn.type = 'button';
        btn.id = 'ui-back-to-top';
        btn.className = 'ui-back-to-top';
        btn.setAttribute('aria-label', 'بازگشت به بالای صفحه');
        btn.title = 'بازگشت به بالا';
        btn.innerHTML = '<i class="fas fa-chevron-up" aria-hidden="true"></i>';
        document.body.appendChild(btn);

        function onScroll() {
            btn.classList.toggle('visible', window.scrollY > 400);
        }
        window.addEventListener('scroll', onScroll, { passive: true });
        onScroll();

        btn.addEventListener('click', function () {
            window.scrollTo({
                top: 0,
                behavior: prefersReducedMotion() ? 'auto' : 'smooth'
            });
        });
    }

    // ---- Header Quick Search ----
    function initQuickSearch() {
        var trigger = document.getElementById('headerSearchToggle');
        var panel = document.getElementById('headerSearchPanel');
        if (!trigger || !panel) return;

        var input = document.getElementById('headerSearchInput');
        var closeBtn = document.getElementById('headerSearchClose');
        var resultsEl = document.getElementById('headerSearchResults');
        var allLink = document.getElementById('headerSearchAllLink');
        var abortCtrl = null;
        var debounceTimer = null;
        var activeIndex = -1;
        var lastFocused = null;

        function setOpen(open) {
            panel.hidden = !open;
            trigger.setAttribute('aria-expanded', open ? 'true' : 'false');
            if (open) {
                lastFocused = document.activeElement;
                document.body.style.overflow = 'hidden';
                if (input) {
                    input.focus();
                    input.select();
                }
            } else {
                document.body.style.overflow = '';
                activeIndex = -1;
                if (abortCtrl) {
                    abortCtrl.abort();
                    abortCtrl = null;
                }
                if (lastFocused && typeof lastFocused.focus === 'function') {
                    lastFocused.focus();
                }
            }
        }

        function updateActiveItem(items, nextIdx) {
            items.forEach(function (el, idx) {
                el.classList.toggle('active', idx === nextIdx);
                if (idx === nextIdx) {
                    el.setAttribute('aria-selected', 'true');
                    el.scrollIntoView({ block: 'nearest' });
                } else {
                    el.removeAttribute('aria-selected');
                }
            });
            activeIndex = nextIdx;
        }

        function renderSkeleton() {
            resultsEl.innerHTML =
                '<div class="header-search-loading" aria-busy="true" aria-label="در حال جستجو">' +
                '<div class="ui-skeleton header-search-skeleton-row"></div>' +
                '<div class="ui-skeleton header-search-skeleton-row"></div>' +
                '<div class="ui-skeleton header-search-skeleton-row"></div>' +
                '</div>';
        }

        function runSearch(term) {
            term = (term || '').trim();
            if (allLink) {
                allLink.href = term ? '/Course?search=' + encodeURIComponent(term) : '/Course';
            }
            if (term.length < 2) {
                resultsEl.innerHTML = '<div class="header-search-hint">حداقل ۲ حرف برای جستجوی دوره‌ها وارد کنید</div>';
                activeIndex = -1;
                return;
            }

            if (abortCtrl) abortCtrl.abort();
            abortCtrl = new AbortController();
            renderSkeleton();

            fetch('/Course/QuickSearch?q=' + encodeURIComponent(term), {
                signal: abortCtrl.signal,
                headers: { 'Accept': 'application/json' }
            })
                .then(function (res) {
                    if (!res.ok) throw new Error('HTTP ' + res.status);
                    return res.json();
                })
                .then(function (data) {
                    activeIndex = -1;
                    var items = (data && data.items) || [];
                    if (!items.length) {
                        resultsEl.innerHTML = '<div class="header-search-empty">دوره‌ای با عبارت «' + escapeHtml(term) + '» پیدا نشد</div>';
                        return;
                    }
                    var html = items.map(function (c) {
                        var priceText = c.isFree ? 'رایگان' : formatNumber(c.price) + ' تومان';
                        var imgSrc = c.image ? '/Images/course/' + encodeURIComponent(c.image) : '/Images/easy-learn.png';
                        return '<a href="' + escapeHtml(c.url) + '" class="header-search-item" role="option">' +
                            '<img class="header-search-thumb" src="' + imgSrc + '" alt="" width="56" height="36" loading="lazy">' +
                            '<span class="header-search-item-body">' +
                            '<span class="header-search-item-title d-block">' + escapeHtml(c.name) + '</span>' +
                            '<span class="header-search-item-meta d-block">' + escapeHtml(c.teacher || 'مدرس ایزی لرن') + '</span>' +
                            '</span>' +
                            '<span class="header-search-item-price">' + escapeHtml(priceText) + '</span>' +
                            '</a>';
                    }).join('');
                    resultsEl.innerHTML = html;
                    if (allLink && data.total > items.length) {
                        allLink.textContent = 'مشاهده همه ' + data.total + ' نتیجه';
                    } else if (allLink) {
                        allLink.textContent = 'مشاهده همه دوره‌ها';
                    }
                })
                .catch(function (err) {
                    if (err && err.name === 'AbortError') return;
                    resultsEl.innerHTML = '<div class="header-search-error">دریافت نتایج جستجو ناموفق بود. لطفاً دوباره تلاش کنید.</div>';
                });
        }

        trigger.addEventListener('click', function () {
            setOpen(panel.hidden);
        });

        if (closeBtn) {
            closeBtn.addEventListener('click', function () {
                setOpen(false);
            });
        }

        panel.addEventListener('click', function (e) {
            if (e.target === panel) setOpen(false);
        });

        if (input) {
            input.addEventListener('input', function () {
                clearTimeout(debounceTimer);
                debounceTimer = setTimeout(function () {
                    runSearch(input.value);
                }, 250);
            });

            input.addEventListener('keydown', function (e) {
                var items = Array.prototype.slice.call(resultsEl.querySelectorAll('.header-search-item'));
                if (e.key === 'ArrowDown') {
                    if (!items.length) return;
                    e.preventDefault();
                    updateActiveItem(items, (activeIndex + 1) % items.length);
                } else if (e.key === 'ArrowUp') {
                    if (!items.length) return;
                    e.preventDefault();
                    updateActiveItem(items, activeIndex <= 0 ? items.length - 1 : activeIndex - 1);
                } else if (e.key === 'Enter') {
                    if (activeIndex >= 0 && items[activeIndex]) {
                        e.preventDefault();
                        window.location.href = items[activeIndex].href;
                    } else if (input.value.trim()) {
                        e.preventDefault();
                        window.location.href = '/Course?search=' + encodeURIComponent(input.value.trim());
                    }
                }
            });
        }

        document.addEventListener('keydown', function (e) {
            if (e.key === 'Escape' && !panel.hidden) {
                e.preventDefault();
                setOpen(false);
                return;
            }
            var tag = e.target && e.target.tagName;
            var typing = tag === 'INPUT' || tag === 'TEXTAREA' || tag === 'SELECT' || (e.target && e.target.isContentEditable);
            if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') {
                e.preventDefault();
                setOpen(true);
            } else if (!typing && e.key === '/' && panel.hidden) {
                e.preventDefault();
                setOpen(true);
            }
        });
    }

    document.addEventListener('DOMContentLoaded', function () {
        initQuickSearch();
        initBackToTop();
        initUnsavedGuards();
    });
})();
