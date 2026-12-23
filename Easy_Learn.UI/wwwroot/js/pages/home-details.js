
var createEditor, updateEditor;
document.addEventListener("DOMContentLoaded", function () {
    var createEl = document.querySelector('#create-comment-editor');
    if (createEl) {
        ClassicEditor
            .create(createEl, {
                language: 'fa',
                toolbar: ['heading', '|', 'bold', 'italic', 'link', 'bulletedList', 'numberedList', 'blockQuote', '|', 'undo', 'redo']
            })
            .then(editor => {
                createEditor = editor;
                initCkePreview(editor, 'comment-create-preview-content', 'نظر شما اینجا نمایش داده می‌شود...');
            })
            .catch(error => { console.error(error); });
    }

    var editEl = document.querySelector('#edit-comment-editor');
    if (editEl) {
        ClassicEditor
            .create(editEl, {
                language: 'fa',
                toolbar: ['heading', '|', 'bold', 'italic', 'link', 'bulletedList', 'numberedList', 'blockQuote', '|', 'undo', 'redo']
            })
            .then(editor => {
                updateEditor = editor;
                initCkePreview(editor, 'comment-edit-preview-content', 'نظر ویرایش‌شده اینجا نمایش داده می‌شود...');
            })
            .catch(error => { console.error(error); });
    }
});
    