(function () {
    'use strict';

    var tablist = document.querySelector('.uds-pills-nav[role="tablist"]');
    if (!tablist) return;

    var tabs = Array.prototype.slice.call(tablist.querySelectorAll('[role="tab"]'));
    if (tabs.length === 0) return;

    function activateTab(selectedTab, updateHash) {
        var targetId = selectedTab.getAttribute('aria-controls') || selectedTab.getAttribute('data-tab-target');

        tabs.forEach(function (tab) {
            var isSelected = tab === selectedTab;
            tab.classList.toggle('active', isSelected);
            tab.setAttribute('aria-selected', isSelected ? 'true' : 'false');
            tab.setAttribute('tabindex', isSelected ? '0' : '-1');

            var panelId = tab.getAttribute('aria-controls') || tab.getAttribute('data-tab-target');
            var panel = panelId ? document.getElementById(panelId) : null;
            if (panel) {
                panel.hidden = !isSelected;
            }
        });

        if (updateHash) {
            var hash = selectedTab.getAttribute('data-tab-hash');
            if (hash && window.location.hash !== hash && window.history && typeof window.history.replaceState === 'function') {
                window.history.replaceState(null, '', hash);
            }
        }

        if (targetId) {
            var activePanel = document.getElementById(targetId);
            if (activePanel) activePanel.hidden = false;
        }
    }

    function activateByHash() {
        var hash = (window.location.hash || '').toLowerCase();
        var match = null;

        if (hash === '#answers' || hash === '#answers-panel') {
            match = tabs.find(function (t) {
                return t.getAttribute('data-tab-hash') === '#answers' || t.getAttribute('aria-controls') === 'answers-panel';
            });
        } else if (hash === '#questions' || hash === '#questions-panel') {
            match = tabs.find(function (t) {
                return t.getAttribute('data-tab-hash') === '#questions' || t.getAttribute('aria-controls') === 'questions-panel';
            });
        }

        activateTab(match || tabs[0], false);
    }

    tabs.forEach(function (tab, index) {
        tab.addEventListener('click', function () {
            activateTab(tab, true);
        });

        tab.addEventListener('keydown', function (e) {
            var nextIndex = -1;
            if (e.key === 'ArrowLeft') {
                nextIndex = (index + 1) % tabs.length;
            } else if (e.key === 'ArrowRight') {
                nextIndex = (index - 1 + tabs.length) % tabs.length;
            } else if (e.key === 'Home') {
                nextIndex = 0;
            } else if (e.key === 'End') {
                nextIndex = tabs.length - 1;
            }

            if (nextIndex !== -1) {
                e.preventDefault();
                tabs[nextIndex].focus();
                activateTab(tabs[nextIndex], true);
            }
        });
    });

    window.addEventListener('hashchange', activateByHash);
    activateByHash();
})();
