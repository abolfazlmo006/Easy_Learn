
        // ---- Password strength meter ----
        (function () {
            var pwd = document.getElementById('register-password');
            var bars = [
                document.getElementById('bar-1'),
                document.getElementById('bar-2'),
                document.getElementById('bar-3')
            ];
            var label = document.getElementById('strength-label');
            if (!pwd) return;

            function score(v) {
                var s = 0;
                if (v.length >= 6) s++;
                if (v.length >= 10 && /[A-Za-z]/.test(v) && /\d/.test(v)) s++;
                if (/[^A-Za-z0-9]/.test(v) || (v.length >= 12 && /[A-Z]/.test(v) && /[a-z]/.test(v) && /\d/.test(v))) s++;
                return s;
            }

            var labels = ['', 'ضعیف', 'متوسط', 'قوی'];
            pwd.addEventListener('input', function () {
                var v = pwd.value;
                var s = v ? score(v) : 0;
                for (var i = 0; i < 3; i++) {
                    bars[i].className = 'strength-bar' + (i < s ? ' active-' + s : '');
                }
                label.textContent = s ? labels[s] : '\u00a0';
            });
        })();

        // ---- Confirm password match indicator (live, before submit) ----
        (function () {
            var pwd = document.getElementById('register-password');
            var confirm = document.getElementById('confirm-password');
            var hint = document.getElementById('match-hint');
            if (!pwd || !confirm || !hint) return;

            function check() {
                hint.classList.toggle('show', confirm.value.length > 0 && confirm.value === pwd.value);
            }
            pwd.addEventListener('input', check);
            confirm.addEventListener('input', check);
        })();
    