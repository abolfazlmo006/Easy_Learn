/* ============================================================
   Course Catalog progressive AJAX filtering + skeleton states
   + accessible mobile Filter Drawer + Back/Forward history sync
   ============================================================ */
(function () {
    'use strict';

    var form = document.getElementById('course-filter-form');
    var resultsRegion = document.getElementById('cfx-results-region');
    if (!form || !resultsRegion) return;

    var searchInput = document.getElementById('cfx-search');
    var sortSelect = document.getElementById('cfx-sort');
    var subtitleEl = document.getElementById('cfx-subtitle');
    var titleEl = document.getElementById('cfx-page-title');
    var clearBtn = document.getElementById('cfx-clear-btn');
    var activeCountEl = document.getElementById('cfx-active-count');
    var mobileTotalEl = document.getElementById('cfx-mobile-total');

    var drawer = document.getElementById('cfx-sidebar-drawer');
    var drawerOpenBtn = document.getElementById('cfx-drawer-open');
    var drawerCloseBtn = document.getElementById('cfx-drawer-close');
    var drawerApplyBtn = document.getElementById('cfx-drawer-apply');
    var backdrop = document.getElementById('cfx-drawer-backdrop');

    var abortCtrl = null;
    var debounceTimer = null;
    var lastUrl = window.location.href;

    function buildUrlFromForm() {
        var params = new URLSearchParams();
        var fd = new FormData(form);
        fd.forEach(function (val, key) {
            var str = String(val || '').trim();
            if (key === 'categoryId' && (str === '' || str === '0')) return;
            if (str !== '') params.set(key, str);
        });
        params.set('page', '1');
        var qs = params.toString();
        return (form.getAttribute('action') || '/Course') + (qs ? '?' + qs : '');
    }

    function syncFormFromUrl(urlStr) {
        var url = new URL(urlStr, window.location.origin);
        var params = url.searchParams;

        if (searchInput) searchInput.value = params.get('search') || '';
        if (sortSelect) sortSelect.value = params.get('sort') || '';

        var cat = params.get('categoryId') || '0';
        var level = params.get('level') || '';
        var price = params.get('priceType') || '';

        function setRadioGroup(name, value) {
            form.querySelectorAll('input[type="radio"][name="' + name + '"]').forEach(function (r) {
                var matched = r.value === value;
                r.checked = matched;
                var label = r.closest('.cfx-radio');
                if (label) label.classList.toggle('active', matched);
            });
        }

        setRadioGroup('categoryId', cat);
        setRadioGroup('level', level);
        setRadioGroup('priceType', price);

        var count = 0;
        if (params.get('search')) count++;
        if (cat && cat !== '0') count++;
        if (level) count++;
        if (price) count++;

        if (activeCountEl) {
            activeCountEl.textContent = String(count);
            activeCountEl.classList.toggle('d-none', count === 0);
        }
        if (clearBtn) {
            clearBtn.classList.toggle('d-none', count === 0 && !params.get('sort'));
        }
    }

    function renderSkeletons() {
        var cards = '';
        for (var i = 0; i < 8; i++) {
            cards += '<div class="col-12 col-sm-6 col-lg-4 col-xl-3 mb-4">' +
                '<div class="cfx-skeleton-card">' +
                '<div class="ui-skeleton cfx-skeleton-img"></div>' +
                '<div class="cfx-skeleton-body">' +
                '<div class="ui-skeleton cfx-skeleton-line w-75"></div>' +
                '<div class="ui-skeleton cfx-skeleton-line w-100"></div>' +
                '<div class="ui-skeleton cfx-skeleton-line w-50"></div>' +
                '</div></div></div>';
        }
        resultsRegion.setAttribute('aria-busy', 'true');
        resultsRegion.innerHTML = '<div class="row cfx-grid" aria-label="در حال بارگذاری دوره‌ها">' + cards + '</div>';
    }

    function renderError(targetUrl) {
        resultsRegion.removeAttribute('aria-busy');
        resultsRegion.innerHTML =
            '<div class="cfx-empty" role="alert">' +
            '<div class="cfx-empty-icon"><i class="fas fa-triangle-exclamation" aria-hidden="true"></i></div>' +
            '<div class="cfx-empty-title">دریافت فهرست دوره‌ها ناموفق بود</div>' +
            '<div class="cfx-empty-desc">اتصال اینترنت یا سرور در دسترس نیست. لطفاً دوباره تلاش کنید.</div>' +
            '<button type="button" class="cfx-empty-btn" id="cfx-retry-btn"><i class="fas fa-rotate-right" aria-hidden="true"></i> تلاش مجدد</button>' +
            '</div>';
        var retry = document.getElementById('cfx-retry-btn');
        if (retry) {
            retry.addEventListener('click', function () {
                loadResults(targetUrl, { pushHistory: false, scrollTop: false });
            });
        }
    }

    function loadResults(url, opts) {
        opts = opts || {};
        lastUrl = url;
        if (abortCtrl) abortCtrl.abort();
        abortCtrl = new AbortController();

        syncFormFromUrl(url);
        renderSkeletons();

        fetch(url, {
            signal: abortCtrl.signal,
            headers: { 'X-Requested-With': 'fetch' }
        })
            .then(function (res) {
                if (!res.ok) throw new Error('HTTP ' + res.status);
                var total = res.headers.get('X-Course-TotalCount');
                var rawTitle = res.headers.get('X-Course-Title');
                return res.text().then(function (html) {
                    return { html: html, total: total, title: rawTitle ? decodeURIComponent(rawTitle) : null };
                });
            })
            .then(function (payload) {
                resultsRegion.removeAttribute('aria-busy');
                resultsRegion.innerHTML = payload.html;

                if (payload.total != null) {
                    if (subtitleEl) {
                        subtitleEl.textContent = payload.total + ' دوره پیدا شد. با فیلترهای کنار صفحه سریع‌تر به دوره مناسب خود برسید.';
                    }
                    if (mobileTotalEl) {
                        mobileTotalEl.textContent = payload.total + ' دوره';
                    }
                }
                if (payload.title && titleEl) {
                    var span = titleEl.querySelector('span');
                    if (span) span.textContent = payload.title;
                    document.title = payload.title + ' | ایزی لرن';
                }

                if (opts.pushHistory !== false) {
                    history.pushState({ url: url }, '', url);
                }
                if (opts.scrollTop) {
                    resultsRegion.scrollIntoView({ behavior: window.EasyLearnUI && window.EasyLearnUI.prefersReducedMotion() ? 'auto' : 'smooth', block: 'start' });
                }
            })
            .catch(function (err) {
                if (err && err.name === 'AbortError') return;
                renderError(url);
            });
    }

    // ---- Form events ----
    form.addEventListener('submit', function (e) {
        e.preventDefault();
        clearTimeout(debounceTimer);
        loadResults(buildUrlFromForm(), { pushHistory: true, scrollTop: false });
        if (window.innerWidth < 992) setDrawerOpen(false);
    });

    form.querySelectorAll('input[type="radio"]').forEach(function (r) {
        r.addEventListener('change', function () {
            loadResults(buildUrlFromForm(), { pushHistory: true, scrollTop: false });
        });
    });

    if (sortSelect) {
        sortSelect.addEventListener('change', function () {
            loadResults(buildUrlFromForm(), { pushHistory: true, scrollTop: false });
        });
    }

    if (searchInput) {
        searchInput.addEventListener('input', function () {
            clearTimeout(debounceTimer);
            debounceTimer = setTimeout(function () {
                loadResults(buildUrlFromForm(), { pushHistory: true, scrollTop: false });
            }, 350);
        });
    }

    if (clearBtn) {
        clearBtn.addEventListener('click', function (e) {
            e.preventDefault();
            loadResults(clearBtn.href, { pushHistory: true, scrollTop: false });
        });
    }

    // ---- Intercept links inside results (chips, quick sort, pagination, empty reset) ----
    resultsRegion.addEventListener('click', function (e) {
        var link = e.target.closest('a.cfx-chip-x, a.cfx-quicksort-btn, a.cfx-page-btn, a.cfx-empty-btn');
        if (!link) return;
        if (e.metaKey || e.ctrlKey || e.shiftKey || e.altKey) return;
        e.preventDefault();
        var shouldScroll = link.classList.contains('cfx-page-btn');
        loadResults(link.href, { pushHistory: true, scrollTop: shouldScroll });
    });

    // ---- Browser Back / Forward ----
    window.addEventListener('popstate', function () {
        loadResults(window.location.href, { pushHistory: false, scrollTop: false });
    });

    // ---- Accessible Mobile Filter Drawer ----
    function setDrawerOpen(open) {
        if (!drawer || !drawerOpenBtn) return;
        drawer.classList.toggle('open', open);
        drawerOpenBtn.setAttribute('aria-expanded', open ? 'true' : 'false');
        if (backdrop) backdrop.hidden = !open;
        if (window.innerWidth < 992) {
            document.body.style.overflow = open ? 'hidden' : '';
        }
        if (open && drawerCloseBtn) {
            drawerCloseBtn.focus();
        } else if (!open && drawerOpenBtn) {
            drawerOpenBtn.focus();
        }
    }

    if (drawerOpenBtn) {
        drawerOpenBtn.addEventListener('click', function () {
            setDrawerOpen(!drawer.classList.contains('open'));
        });
    }
    if (drawerCloseBtn) {
        drawerCloseBtn.addEventListener('click', function () { setDrawerOpen(false); });
    }
    if (drawerApplyBtn) {
        drawerApplyBtn.addEventListener('click', function () { setDrawerOpen(false); });
    }
    if (backdrop) {
        backdrop.addEventListener('click', function () { setDrawerOpen(false); });
    }
    document.addEventListener('keydown', function (e) {
        if (e.key === 'Escape' && drawer && drawer.classList.contains('open')) {
            setDrawerOpen(false);
        }
    });
    window.addEventListener('resize', function () {
        if (window.innerWidth >= 992 && drawer && drawer.classList.contains('open')) {
            drawer.classList.remove('open');
            if (backdrop) backdrop.hidden = true;
            document.body.style.overflow = '';
            if (drawerOpenBtn) drawerOpenBtn.setAttribute('aria-expanded', 'false');
        }
    });
})();
