(function () {
    'use strict';

    var palette = document.getElementById('udCommandPalette');
    if (!palette) return;

    var input = document.getElementById('udCmdInput');
    var list = document.getElementById('udCmdList');
    var emptyState = document.getElementById('udCmdEmpty');
    if (!input || !list) return;

    var items = Array.prototype.slice.call(list.querySelectorAll('li[role="option"]'));
    var activeIndex = -1;
    var lastFocused = null;

    function normalize(text) {
        return (text || '')
            .toLowerCase()
            .replace(/ي/g, 'ی')
            .replace(/ك/g, 'ک')
            .replace(/\s+/g, ' ')
            .trim();
    }

    function getVisibleItems() {
        return items.filter(function (li) {
            return !li.hidden;
        });
    }

    function setActive(index) {
        var visible = getVisibleItems();
        items.forEach(function (li) {
            li.classList.remove('is-active');
            li.setAttribute('aria-selected', 'false');
        });

        if (!visible.length) {
            activeIndex = -1;
            return;
        }

        if (index < 0) index = visible.length - 1;
        if (index >= visible.length) index = 0;

        activeIndex = index;
        var current = visible[activeIndex];
        current.classList.add('is-active');
        current.setAttribute('aria-selected', 'true');
        if (typeof current.scrollIntoView === 'function') {
            current.scrollIntoView({ block: 'nearest' });
        }
    }

    function filterItems() {
        var q = normalize(input.value);
        var matchCount = 0;

        items.forEach(function (li) {
            var haystack = normalize(li.textContent + ' ' + (li.getAttribute('data-keywords') || ''));
            var matched = !q || haystack.indexOf(q) !== -1;
            li.hidden = !matched;
            if (matched) matchCount++;
        });

        if (emptyState) {
            emptyState.hidden = matchCount > 0;
        }

        setActive(matchCount > 0 ? 0 : -1);
    }

    function openPalette() {
        if (!palette.hidden) return;
        lastFocused = document.activeElement;
        palette.hidden = false;
        document.body.classList.add('ud-cmd-open');
        input.value = '';
        filterItems();
        window.setTimeout(function () {
            input.focus();
        }, 0);
    }

    function closePalette() {
        if (palette.hidden) return;
        palette.hidden = true;
        document.body.classList.remove('ud-cmd-open');
        if (lastFocused && typeof lastFocused.focus === 'function') {
            lastFocused.focus();
        }
    }

    document.addEventListener('click', function (e) {
        if (e.target.closest('[data-ud-cmd-open]')) {
            e.preventDefault();
            openPalette();
            return;
        }
        if (e.target.closest('[data-ud-cmd-close]')) {
            e.preventDefault();
            closePalette();
        }
    });

    document.addEventListener('keydown', function (e) {
        if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') {
            e.preventDefault();
            if (palette.hidden) {
                openPalette();
            } else {
                closePalette();
            }
            return;
        }

        if (palette.hidden) return;

        if (e.key === 'Escape') {
            e.preventDefault();
            closePalette();
        } else if (e.key === 'ArrowDown') {
            e.preventDefault();
            setActive(activeIndex + 1);
        } else if (e.key === 'ArrowUp') {
            e.preventDefault();
            setActive(activeIndex - 1);
        } else if (e.key === 'Enter') {
            if (e.isComposing || e.target !== input) return;
            var visible = getVisibleItems();
            if (activeIndex >= 0 && activeIndex < visible.length) {
                var link = visible[activeIndex].querySelector('a[href]');
                if (link) {
                    e.preventDefault();
                    window.location.href = link.getAttribute('href');
                }
            }
        }
    });

    input.addEventListener('input', filterItems);

    items.forEach(function (li) {
        li.addEventListener('mouseenter', function () {
            var visible = getVisibleItems();
            var idx = visible.indexOf(li);
            if (idx !== -1) setActive(idx);
        });
    });
})();
