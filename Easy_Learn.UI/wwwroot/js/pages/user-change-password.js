(function () {
    'use strict';

    var pwd = document.getElementById('new-password');
    var bars = [
        document.getElementById('cp-bar-1'),
        document.getElementById('cp-bar-2'),
        document.getElementById('cp-bar-3')
    ];
    var label = document.getElementById('cp-strength-label');

    function score(value) {
        var s = 0;
        if (value.length >= 6) s++;
        if (value.length >= 10 && /[A-Za-z]/.test(value) && /\d/.test(value)) s++;
        if (/[^A-Za-z0-9]/.test(value) || (value.length >= 12 && /[A-Z]/.test(value) && /[a-z]/.test(value) && /\d/.test(value))) s++;
        return s;
    }

    var labels = ['', 'ضعیف', 'متوسط', 'قوی'];
    var classes = ['', 'is-weak', 'is-medium', 'is-strong'];

    if (pwd && label && bars.every(Boolean)) {
        pwd.addEventListener('input', function () {
            var value = pwd.value || '';
            var level = value ? score(value) : 0;
            for (var i = 0; i < bars.length; i++) {
                bars[i].className = 'cp-strength-bar' + (i < level ? ' ' + classes[level] : '');
            }
            label.textContent = level ? labels[level] : '\u00a0';
            label.className = 'cp-strength-label' + (level ? ' ' + classes[level] : '');
        });
    }

    var confirmInput = document.getElementById('confirm-new-password');
    var matchHint = document.getElementById('cp-match-hint');
    if (pwd && confirmInput && matchHint) {
        function updateMatch() {
            var matched = confirmInput.value.length > 0 && confirmInput.value === pwd.value;
            matchHint.hidden = !matched;
        }
        pwd.addEventListener('input', updateMatch);
        confirmInput.addEventListener('input', updateMatch);
    }
})();
