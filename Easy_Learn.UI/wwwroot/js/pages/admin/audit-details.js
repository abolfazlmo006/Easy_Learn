
        function copyDetails(btn) {
            var text = document.querySelector('.audit-details-pre').textContent;
            navigator.clipboard.writeText(text).then(function () {
                var old = btn.innerHTML;
                btn.innerHTML = '<i class="fas fa-check"></i> کپی شد';
                setTimeout(function () { btn.innerHTML = old; }, 2000);
            });
        }
    