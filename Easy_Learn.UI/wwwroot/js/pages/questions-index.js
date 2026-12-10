
        document.addEventListener("DOMContentLoaded", function () {
            createRichEditor('#Description', {
                contentId: 'answer-preview-content',
                placeholder: 'پاسخ شما اینجا نمایش داده می‌شود...'
            }).then(function (editor) {
                answerEditor = editor;
            });
        });
    