/*
 * CKEditor 5 Preview Helper — EasyLearn
 * ---------------------------------------------------------------
 * این فایل قبلاً خالی بود و `initCkePreview` که در
 * ckeditor-base64-adapter.js از آن استفاده می‌شود وجود نداشت؛
 * یعنی پیش‌نمایش هیچ‌وقت کار نمی‌کرد.
 *
 * initCkePreview(editor, contentId, placeholder)
 *   ادیتور ساخته‌شده را به پنل پیش‌نمایش وصل می‌کند.
 *   پیش‌نمایش «اختیاری» است: پنل مخفی می‌ماند و یک دکمه‌ی «پیش‌نمایش»
 *   قبل از پنل اضافه می‌شود؛ با کلیک روی آن پنل باز/بسته می‌شود و
 *   محتوای لحظه‌ای ادیتور قبل از ارسال دیده می‌شود.
 *
 * توجه: createRichEditor در ckeditor-base64-adapter.js تعریف شده و
 * بعد از ساخت ادیتور، همین تابع را صدا می‌زند. این فایل نباید
 * createRichEditor را بازتعریف کند (ترتیب لود اسکریپت‌ها بین صفحات فرق دارد).
 */
(function () {
    'use strict';

    var DEFAULT_PLACEHOLDER = 'محتوایی برای پیش‌نمایش نیست';

    var EYE_SVG = '<svg xmlns="http://www.w3.org/2000/svg" width="15" height="15" fill="currentColor" viewBox="0 0 16 16" aria-hidden="true" focusable="false"><path d="M10.5 8a2.5 2.5 0 1 1-5 0 2.5 2.5 0 0 1 5 0z"/><path d="M0 8s3-5.5 8-5.5S16 8 16 8s-3 5.5-8 5.5S0 8 0 8zm8 3.5a3.5 3.5 0 1 0 0-7 3.5 3.5 0 0 0 0 7z"/></svg>';

    /** تشخیص خالی بودن محتوا — <p><br/></p> هم خالی حساب می‌شود */
    function isEmptyHtml(html) {
        if (!html) return true;
        var tmp = document.createElement('div');
        tmp.innerHTML = html;
        return tmp.textContent.trim().length === 0 &&
            !tmp.querySelector('img, table, video, iframe, audio, hr');
    }

    /** رندر محتوای ادیتور داخل ظرف پیش‌نمایش (با کلاس استایل محتوای غنی) */
    function render(container, editor, placeholder) {
        if (!container) return;
        var html = editor.getData();
        if (isEmptyHtml(html)) {
            container.innerHTML = '<p class="ck-preview-placeholder">' + (placeholder || DEFAULT_PLACEHOLDER) + '</p>';
            container.classList.remove('ck-rich');
        } else {
            container.innerHTML = html;
            container.classList.add('ck-rich');
        }
    }

    function initCkePreview(editor, contentId, placeholder) {
        if (!editor) return editor;

        var panel = contentId ? document.getElementById(contentId) : null;
        if (!panel) return editor;

        var body = panel.classList.contains('ck-preview-body')
            ? panel
            : panel.querySelector('.ck-preview-body');
        var previewPanel = panel.closest('.ck-preview-panel');
        if (!body) return editor;

        // ظرف استاندارد پنل نبود → مثل قبل زنده نمایش بده
        if (!previewPanel) {
            editor.model.document.on('change:data', function () {
                render(body, editor, placeholder);
            });
            render(body, editor, placeholder);
            return editor;
        }

        // حالت اختیاری: پنل مخفی + دکمه‌ی باز/بسته
        previewPanel.style.display = 'none';

        var toggleBtn = document.createElement('button');
        toggleBtn.type = 'button';
        toggleBtn.className = 'ck-preview-toggle';
        toggleBtn.setAttribute('aria-expanded', 'false');
        toggleBtn.innerHTML = EYE_SVG + '<span>پیش‌نمایش</span>';

        previewPanel.parentNode.insertBefore(toggleBtn, previewPanel);

        var isOpen = false;
        toggleBtn.addEventListener('click', function () {
            isOpen = !isOpen;
            previewPanel.style.display = isOpen ? 'block' : 'none';
            toggleBtn.classList.toggle('open', isOpen);
            toggleBtn.setAttribute('aria-expanded', isOpen ? 'true' : 'false');
            if (isOpen) {
                render(body, editor, placeholder);
                setTimeout(function () {
                    previewPanel.scrollIntoView({ behavior: 'smooth', block: 'nearest' });
                }, 60);
            }
        });

        // به‌روزرسانی زنده فقط وقتی پنل باز است (کار بی‌دلیل انجام نمی‌شود)
        editor.model.document.on('change:data', function () {
            if (isOpen) {
                render(body, editor, placeholder);
            }
        });

        return editor;
    }

    window.initCkePreview = initCkePreview;
})();
