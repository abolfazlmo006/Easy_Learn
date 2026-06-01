// Shared helper: wire a CKEditor instance to a live preview panel
function initCkePreview(editor, contentId, placeholderText) {
    let debounceTimer;
    editor.model.document.on('change:data', function () {
        clearTimeout(debounceTimer);
        debounceTimer = setTimeout(function () {
            var preview = document.getElementById(contentId);
            if (!preview) return;
            var data = editor.getData();
            if (data.trim() === '') {
                preview.innerHTML = '<p class="ck-preview-placeholder">' + (placeholderText || '') + '</p>';
            } else {
                preview.innerHTML = data;
            }
        }, 150);
    });
}
