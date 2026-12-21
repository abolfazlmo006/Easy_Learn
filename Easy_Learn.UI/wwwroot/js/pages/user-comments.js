(function () {
    'use strict';

    var connection = null;

    function getAntiForgeryToken() {
        var input = document.querySelector('#ucCsrfForm input[name="__RequestVerificationToken"]') ||
            document.querySelector('input[name="__RequestVerificationToken"]');
        return input ? input.value : '';
    }

    function showToast(type, message) {
        if (window.ui && typeof window.ui.toast === 'function') {
            window.ui.toast(type, message);
            return;
        }
        if (window.Swal && typeof window.Swal.fire === 'function') {
            window.Swal.fire({
                toast: true,
                position: 'top-end',
                icon: type === 'error' ? 'error' : (type === 'warning' ? 'warning' : 'success'),
                title: message,
                showConfirmButton: false,
                timer: 3000
            });
            return;
        }
        window.alert(message);
    }

    function confirmAction(title, text) {
        if (window.ui && typeof window.ui.confirmAction === 'function') {
            return window.ui.confirmAction({
                title: title,
                text: text,
                confirmText: 'بله، حذف شود',
                cancelText: 'انصراف'
            });
        }
        if (window.Swal && typeof window.Swal.fire === 'function') {
            return window.Swal.fire({
                icon: 'warning',
                title: title,
                text: text,
                showCancelButton: true,
                confirmButtonText: 'بله، حذف شود',
                cancelButtonText: 'انصراف'
            }).then(function (result) {
                return !!result.isConfirmed;
            });
        }
        return Promise.resolve(window.confirm(text || title));
    }

    function ensureHubConnection() {
        if (typeof signalR === 'undefined') {
            return null;
        }

        if (connection) {
            return connection;
        }

        connection = new signalR.HubConnectionBuilder()
            .withUrl('/commentHub', {
                headers: getAntiForgeryToken()
                    ? { 'RequestVerificationToken': getAntiForgeryToken() }
                    : {}
            })
            .withAutomaticReconnect()
            .build();

        connection.on('ResponseDeleteCommentError', function (message) {
            showToast('error', message || 'حذف دیدگاه با خطا مواجه شد.');
        });

        connection.on('ResponseDeleteComment', function () {
            showToast('success', 'دیدگاه با موفقیت حذف شد.');
            window.location.reload();
        });

        connection.on('ResponseAddReply', function (successful, message) {
            if (successful) {
                showToast('success', message || 'پاسخ با موفقیت ثبت شد.');
                window.location.reload();
            } else {
                showToast('error', message || 'ثبت پاسخ با خطا مواجه شد.');
            }
        });

        connection.on('ResponseDeleteReplyError', function (message) {
            showToast('error', message || 'حذف پاسخ با خطا مواجه شد.');
        });

        connection.on('ResponseDeleteReply', function () {
            showToast('success', 'پاسخ با موفقیت حذف شد.');
            window.location.reload();
        });

        connection.on('ResponseAddReaction', function (successful, message) {
            if (successful) {
                window.location.reload();
            } else {
                showToast('error', message || 'ثبت واکنش با خطا مواجه شد.');
            }
        });

        connection.start().catch(function () {
            showToast('warning', 'اتصال زنده برقرار نشد. لطفاً صفحه را تازه کنید.');
        });

        return connection;
    }

    function isConnected() {
        return connection &&
            typeof signalR !== 'undefined' &&
            connection.state === signalR.HubConnectionState.Connected;
    }

    window.edit = function (event, commentId) {
        if (event) event.preventDefault();
        var wrapper = document.querySelector('[data-comment-wrapper="' + commentId + '"]');
        var courseId = wrapper ? wrapper.getAttribute('data-course-id') : '';
        var url = '/Comments/Edit/' + encodeURIComponent(commentId);
        if (courseId && Number(courseId) > 0) {
            url += '?courseId=' + encodeURIComponent(courseId);
        }
        window.location.href = url;
    };

    window.Delete = function (event, commentId) {
        if (event) event.preventDefault();
        confirmAction('حذف دیدگاه', 'آیا از حذف این دیدگاه مطمئن هستید؟').then(function (confirmed) {
            if (!confirmed) return;
            var hub = ensureHubConnection();
            if (hub && isConnected()) {
                hub.invoke('DeleteComment', Number(commentId)).catch(function () {
                    showToast('error', 'حذف دیدگاه با خطا مواجه شد.');
                });
                return;
            }
            window.location.href = '/Comments/Delete/' + encodeURIComponent(commentId);
        });
    };

    window.addReaction = function (event, commentId, isLike) {
        if (event) event.preventDefault();
        var hub = ensureHubConnection();
        if (!hub || !isConnected()) {
            showToast('warning', 'اتصال زنده برقرار نیست. لطفاً چند لحظه صبر کنید.');
            return;
        }
        hub.invoke('AddReaction', Number(commentId), Boolean(isLike)).catch(function () {
            showToast('error', 'ثبت واکنش با خطا مواجه شد.');
        });
    };

    window.toggleReplyForm = function (commentId) {
        var replyForm = document.getElementById('reply-form-' + commentId);
        if (!replyForm) return;
        var shouldShow = replyForm.style.display === 'none' || !replyForm.style.display;
        replyForm.style.display = shouldShow ? 'block' : 'none';
        if (shouldShow) {
            var ta = document.getElementById('reply-text-' + commentId);
            if (ta) ta.focus();
        }
    };

    window.submitReply = function (event, commentId) {
        if (event) event.preventDefault();
        var ta = document.getElementById('reply-text-' + commentId);
        var replyText = ta ? ta.value : '';
        if (!replyText || replyText.trim() === '') {
            showToast('error', 'لطفاً متن پاسخ را وارد کنید.');
            if (ta) ta.focus();
            return;
        }
        var hub = ensureHubConnection();
        if (!hub || !isConnected()) {
            showToast('warning', 'اتصال زنده برقرار نیست. لطفاً چند لحظه صبر کنید.');
            return;
        }
        hub.invoke('AddReply', replyText, Number(commentId)).catch(function () {
            showToast('error', 'ثبت پاسخ با خطا مواجه شد.');
        });
    };

    window.deleteReply = function (event, replyId) {
        if (event) event.preventDefault();
        confirmAction('حذف پاسخ', 'آیا از حذف این پاسخ مطمئن هستید؟').then(function (confirmed) {
            if (!confirmed) return;
            var hub = ensureHubConnection();
            if (!hub || !isConnected()) {
                showToast('warning', 'اتصال زنده برقرار نیست. لطفاً چند لحظه صبر کنید.');
                return;
            }
            hub.invoke('DeleteReply', Number(replyId)).catch(function () {
                showToast('error', 'حذف پاسخ با خطا مواجه شد.');
            });
        });
    };

    if (document.querySelector('.comment-card')) {
        ensureHubConnection();
    }
})();
