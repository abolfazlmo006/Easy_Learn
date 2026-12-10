
        let createEditor, updateEditor;
        document.addEventListener("DOMContentLoaded", function () {
            ClassicEditor
                .create(document.querySelector('#create-comment-editor'), {
                    language: 'fa',
                    toolbar: ['heading', '|', 'bold', 'italic', 'link', 'bulletedList', 'numberedList', 'blockQuote', '|', 'undo', 'redo']
                })
                .then(editor => {
                    createEditor = editor;
                    initCkePreview(editor, 'comment-create-preview-content', 'نظر شما اینجا نمایش داده می‌شود...');
                })
                .catch(error => { console.error(error); });

            ClassicEditor
                .create(document.querySelector('#edit-comment-editor'), {
                    language: 'fa',
                    toolbar: ['heading', '|', 'bold', 'italic', 'link', 'bulletedList', 'numberedList', 'blockQuote', '|', 'undo', 'redo']
                })
                .then(editor => {
                    updateEditor = editor;
                    initCkePreview(editor, 'comment-edit-preview-content', 'نظر ویرایش‌شده اینجا نمایش داده می‌شود...');
                })
                .catch(error => { console.error(error); });
        });
    