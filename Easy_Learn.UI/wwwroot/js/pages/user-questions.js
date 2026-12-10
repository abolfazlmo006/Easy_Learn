
        document.querySelectorAll('.uds-pills-nav a').forEach(function (tab) {
            tab.addEventListener('click', function (e) {
                e.preventDefault();
                document.querySelectorAll('.uds-pills-nav a').forEach(function (t) { t.classList.remove('active'); });
                this.classList.add('active');
                var target = this.getAttribute('href').substring(1);
                document.getElementById(target).scrollIntoView({ behavior: 'smooth', block: 'start' });
            });
        });
    