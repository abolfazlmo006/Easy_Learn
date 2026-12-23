
        document.addEventListener("DOMContentLoaded", function () {
            ClassicEditor
                .create(document.querySelector('#Description'), {
                    language: 'fa',
                    toolbar: [
                        'heading', '|',
                        'bold', 'italic', '|',
                        'link', 'imageUpload', 'mediaEmbed', 'insertTable', 'blockQuote', '|',
                        'bulletedList', 'numberedList', 'outdent', 'indent', '|',
                        'undo', 'redo'
                    ],
                    extraPlugins: [Base64UploadAdapterPlugin],
                    image: {
                        toolbar: ['toggleImageCaption', 'imageTextAlternative']
                    },
                    table: {
                        contentToolbar: ['tableColumn', 'tableRow', 'mergeTableCells']
                    },
                    heading: {
                        options: [
                            { model: 'paragraph', title: 'پاراگراف', class: 'ck-heading_paragraph' },
                            { model: 'heading1', view: 'h1', title: 'عنوان ۱', class: 'ck-heading_heading1' },
                            { model: 'heading2', view: 'h2', title: 'عنوان ۲', class: 'ck-heading_heading2' },
                            { model: 'heading3', view: 'h3', title: 'عنوان ۳', class: 'ck-heading_heading3' }
                        ]
                    },
                    link: {
                        addTargetToExternalLinks: true,
                        defaultProtocol: 'https://'
                    },
                    placeholder: 'توضیحات کامل دوره را اینجا وارد کنید...'
                })
                .then(editor => {
                    initCkePreview(editor, 'course-description-preview-content', 'توضیحات شما اینجا نمایش داده می‌شود...');
                    var preview = document.getElementById('course-description-preview-content');
                    if (preview) {
                        var data = editor.getData();
                        preview.innerHTML = data.trim() === '' ? '<p class="ck-preview-placeholder">توضیحات شما اینجا نمایش داده می‌شود...</p>' : data;
                    }
                })
                .catch(error => { console.error(error); });
        });

        document.getElementById('free').addEventListener('change', function () {
            var priceGroup = document.getElementById('priceInput');
            if (this.checked) {
                priceGroup.disabled = true;
                priceGroup.value = '';
            } else {
                priceGroup.disabled = false;
            }
        });
    