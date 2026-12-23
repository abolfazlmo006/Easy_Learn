var courseFormConfig = (function () {
    var el = document.getElementById('course-form-config');
    return el ? JSON.parse(el.textContent) : { includeFreeToggle: false, includeRemoveTodo: false };
})();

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
                        { model: 'paragraph', title: 'Paragraph', class: 'ck-heading_paragraph' },
                        { model: 'heading1', view: 'h1', title: 'Heading 1', class: 'ck-heading_heading1' },
                        { model: 'heading2', view: 'h2', title: 'Heading 2', class: 'ck-heading_heading2' },
                        { model: 'heading3', view: 'h3', title: 'Heading 3', class: 'ck-heading_heading3' }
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

if (courseFormConfig.includeFreeToggle) {
    document.getElementById('free').addEventListener('change', function () {
        var priceGroup = document.getElementById('priceInput');
        if (this.checked) {
            priceGroup.disabled = true;
            priceGroup.value = '';
        } else {
            priceGroup.disabled = false;
        }
    });
}

    document.addEventListener('DOMContentLoaded', function () {
        const todoList = document.getElementById('todo-items');
        const newTodoInput = document.getElementById('new-todo');
        const addTodoButton = document.getElementById('add-todo');

        // Monotonic index: deriving it from children.length reuses an index after
        // an item is removed, which produces duplicate TodoItems[n] form keys and
        // breaks model binding.
        let nextTodoIndex = todoList ? todoList.querySelectorAll('input[type="hidden"]').length : 0;

        addTodoButton.addEventListener('click', function () {
            const taskText = newTodoInput.value.trim();
            if (taskText !== '') {
                const index = nextTodoIndex++;
                const li = document.createElement('li');
                li.style.cssText = 'display:flex;align-items:center;justify-content:space-between;padding:10px 14px;background:var(--light);border:1px solid var(--border-color);border-radius:var(--radius-sm);margin-bottom:8px;color:var(--text-main);';

                const hiddenInput = document.createElement('input');
                hiddenInput.type = 'hidden';
                hiddenInput.name = `TodoItems[${index}]`;
                hiddenInput.value = taskText;

                const span = document.createElement('span');
                span.textContent = taskText;

                const removeButton = document.createElement('button');
                removeButton.type = 'button';
                removeButton.className = 'btn-action btn-action-delete';
                removeButton.innerHTML = '<i class="fas fa-trash"></i>';
                removeButton.addEventListener('click', function () {
                    todoList.removeChild(li);
                });

                li.appendChild(hiddenInput);
                li.appendChild(span);
                li.appendChild(removeButton);
                todoList.appendChild(li);

                newTodoInput.value = '';
            }
        });

    var courseForm = document.querySelector('form[data-unsaved-guard]');
    if (courseForm) {
        courseForm.addEventListener('submit', function () {
            if (typeof $ !== 'undefined' && typeof $.fn.valid === 'function' && !$(courseForm).valid()) {
                return;
            }
            var submitBtn = courseForm.querySelector('button[type="submit"]');
            if (submitBtn && !submitBtn.disabled) {
                submitBtn.disabled = true;
                submitBtn.dataset.submitted = 'true';
            }
        });
    }

    if (courseFormConfig.includeRemoveTodo) {
        document.querySelectorAll('.remove-todo').forEach(button => {
            button.addEventListener('click', function () {
                const li = button.closest('li');
                todoList.removeChild(li);
            });
        });
    }
    });
