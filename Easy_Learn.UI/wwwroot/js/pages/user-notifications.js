
    // "Show more / less" for long texts - no library
    document.addEventListener('click', function (e) {
        var btn = e.target.closest('.unx-more');
        if (!btn) return;
        var msg = btn.parentElement.querySelector('.unx-msg');
        if (!msg) return;
        var expanded = msg.classList.toggle('unx-clamped') === false;
        btn.innerHTML = expanded
            ? '<span>نمایش کمتر</span> <i class="fas fa-chevron-up"></i>'
            : '<span>نمایش بیشتر</span> <i class="fas fa-chevron-down"></i>';
    });
