/**
 * CKEditor 5 Base64 Upload Adapter
 * Converts uploaded images to base64 data URLs for inline storage.
 * Works with the free CKEditor 5 Classic build CDN.
 */

class Base64UploadAdapter {
    constructor(loader) {
        this.loader = loader;
    }

    upload() {
        return this.loader.file.then(
            file => {
                if (file && file.size > 2 * 1024 * 1024) {
                    return Promise.reject('حجم تصویر نباید بیشتر از ۲ مگابایت باشد.');
                }
                return new Promise((resolve, reject) => {
                    const reader = new FileReader();
                    reader.onload = function () {
                        resolve({ default: reader.result });
                    };
                    reader.onerror = function (error) {
                        reject(error);
                    };
                    reader.readAsDataURL(file);
                });
            }
        );
    }

    abort() {
        if (this.reader) {
            this.reader.abort();
        }
    }
}

class Base64UploadAdapterPlugin {
    constructor(editor) {
        try {
            editor.plugins.get('FileRepository').createUploadAdapter = function (loader) {
                return new Base64UploadAdapter(loader);
            };
        } catch (e) {
            console.warn('FileRepository not available; image upload will not work.', e);
        }
    }

    static get pluginName() {
        return 'Base64UploadAdapter';
    }
}

// Resolve the correct editor class (super-build vs classic CDN)
function getEditorClass() {
    if (typeof CKEDITOR !== 'undefined' && CKEDITOR.ClassicEditor) {
        return CKEDITOR.ClassicEditor;
    }
    if (typeof ClassicEditor !== 'undefined') {
        return ClassicEditor;
    }
    return null;
}

// Global helper to create a rich CKEditor instance with image support.
// Toolbar is limited to plugins available in the FREE Classic build:
//   https://cdn.ckeditor.com/ckeditor5/41.0.0/classic/ckeditor.js
function createRichEditor(selector, previewConfig) {
    var EditorClass = getEditorClass();
    if (!EditorClass) {
        console.error('CKEditor not loaded. Make sure the CKEditor CDN script is included before this file.');
        return Promise.reject('CKEditor not loaded');
    }

    // Only include toolbar items that exist in the free Classic build
    var toolbarItems = [
        'undo', 'redo', '|',
        'heading', '|',
        'bold', 'italic', '|',
        'link', 'imageUpload', 'mediaEmbed', 'insertTable', 'blockQuote', '|',
        'bulletedList', 'numberedList', 'outdent', 'indent'
    ];

    var config = {
        language: 'fa',
        toolbar: toolbarItems,
        extraPlugins: [Base64UploadAdapterPlugin],
        image: {
            toolbar: [
                'toggleImageCaption', 'imageTextAlternative'
            ]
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
        placeholder: 'متن خود را اینجا بنویسید...'
    };

    var element = document.querySelector(selector);
    if (!element) {
        console.error('CKEditor target element not found for selector:', selector);
        return Promise.reject('Target element not found: ' + selector);
    }

    return EditorClass.create(element, config)
        .then(function (editor) {
            if (previewConfig && typeof initCkePreview === 'function') {
                initCkePreview(
                    editor,
                    previewConfig.contentId,
                    previewConfig.placeholder || 'پیش‌نمایش...'
                );
            }
            return editor;
        })
        .catch(function (error) {
            console.error('CKEditor init error:', error);
            return Promise.reject(error);
        });
}
