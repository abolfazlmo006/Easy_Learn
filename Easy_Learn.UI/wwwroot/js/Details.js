// ============================================================
// Course Details interactive logic
// - Hardened SignalR comments, replies, reactions & AddToCart
//   (automatic reconnect, safe error clearing, loading states, cart badge sync)
// - AJAX Favorite toggle with optimistic UI + rollback
// - Share / Copy course link button
// - Sticky section jump & enroll bar (IntersectionObserver + scrollspy)
// - Video lesson auto-pause + localStorage progress & resume
// ============================================================

var ui = window.EasyLearnUI || {
    setButtonLoading: function (btn, loading) { if (btn) btn.disabled = !!loading; },
    updateHeaderCartBadge: function () { },
    toast: function () { },
    confirmAction: function (o) { return Promise.resolve(window.confirm((o && o.text) || 'مطمئن هستید؟')); },
    prefersReducedMotion: function () { return false; }
};

var inFlightButtons = {
    cart: null,
    create: null,
    update: null
};

var connection = null;
var hubReady = false;

if (typeof signalR !== 'undefined') {
    connection = new signalR.HubConnectionBuilder()
        .withUrl("/commentHub")
        .withAutomaticReconnect()
        .build();

    function clearErrorList(el) {
        if (el) el.replaceChildren();
    }

    function showErrorList(el, errors) {
        if (!el || !errors) return;
        clearErrorList(el);
        for (var i = 0; i < errors.length; i++) {
            var li = document.createElement("li");
            li.textContent = errors[i];
            el.appendChild(li);
        }
    }

    function swalPopup(opts) {
        return Swal.fire(Object.assign({
            customClass: {
                popup: 'vazir ui-swal-popup',
                header: 'vazir',
                title: 'vazir',
                htmlContainer: 'vazir',
                confirmButton: 'vazir',
                cancelButton: 'vazir',
                footer: 'vazir'
            }
        }, opts));
    }

    function ensureConnected() {
        if (!connection) return false;
        if (connection.state === signalR.HubConnectionState.Connected) return true;
        ui.toast('warning', 'اتصال زنده برقرار نیست. لطفاً چند لحظه صبر کنید و دوباره تلاش کنید.');
        return false;
    }

    connection.on("ResponseCreateComment", function (successful, message, errors) {
        if (inFlightButtons.create) {
            ui.setButtonLoading(inFlightButtons.create, false);
            inFlightButtons.create = null;
        }
        if (!successful) {
            if (errors != null) {
                showErrorList(document.getElementById("errors"), errors);
            } else {
                swalPopup({ icon: "error", text: message });
            }
        } else {
            clearErrorList(document.getElementById("errors"));
            var priv = document.getElementById("CreateCommentVM_Private");
            if (priv) priv.checked = false;
            if (typeof createEditor !== 'undefined' && createEditor) {
                createEditor.setData('');
            } else {
                var el = document.getElementById("create-comment-editor");
                if (el) el.value = "";
            }
            swalPopup({ icon: "success", text: message });
        }
    });

    connection.on("ResponseUpdateComment", function (successful, message, errors) {
        if (inFlightButtons.update) {
            ui.setButtonLoading(inFlightButtons.update, false);
            inFlightButtons.update = null;
        }
        if (!successful) {
            if (errors != null) {
                showErrorList(document.getElementById("errorsEdit"), errors);
            } else {
                swalPopup({ icon: "error", text: message });
            }
        } else {
            clearErrorList(document.getElementById("errorsEdit"));
            var createForm = document.getElementById("CreateForm");
            var editForm = document.getElementById("EditForm");
            if (createForm) createForm.style.display = "block";
            if (editForm) editForm.style.display = "none";
            var idEl = document.getElementById("commentId");
            if (idEl) idEl.value = "";
            if (typeof updateEditor !== 'undefined' && updateEditor) {
                updateEditor.setData('');
            } else {
                var el = document.getElementById("edit-comment-editor");
                if (el) el.value = "";
            }
            if (typeof createEditor !== 'undefined' && createEditor) {
                createEditor.editing.view.focus();
            }

            swalPopup({ icon: "success", text: message }).then(function (result) {
                if (result.isConfirmed) {
                    location.reload();
                }
            });
        }
    });

    connection.on("ResponseEditComment", function (title, Id) {
        var createForm = document.getElementById("CreateForm");
        var editForm = document.getElementById("EditForm");
        if (createForm) createForm.style.display = "none";
        if (editForm) {
            editForm.style.display = "block";
            editForm.scrollIntoView({ behavior: ui.prefersReducedMotion() ? 'auto' : 'smooth', block: 'center' });
        }
        var idEl = document.getElementById("commentId");
        if (idEl) idEl.value = Id;
        if (typeof updateEditor !== 'undefined' && updateEditor) {
            updateEditor.setData(title);
            updateEditor.editing.view.focus();
        } else {
            var el = document.getElementById("edit-comment-editor");
            if (el) {
                el.value = title;
                el.focus();
            }
        }
    });

    connection.on("ResponseDeleteCommentError", function (message) {
        swalPopup({ title: "خطا!", text: message || "حذف دیدگاه با خطا مواجه شد.", icon: "error" });
    });

    connection.on("ResponseDeleteComment", function () {
        swalPopup({ title: "حذف شد!", text: "دیدگاه شما حذف شد.", icon: "success" }).then(function (result) {
            if (result.isConfirmed) {
                location.reload();
            }
        });
    });

    connection.on("ResponseAddToCart", function (successful, message) {
        if (inFlightButtons.cart) {
            ui.setButtonLoading(inFlightButtons.cart, false);
            if (successful) {
                var btn = inFlightButtons.cart;
                var span = btn.querySelector('span');
                if (span) span.textContent = "به سبد خرید اضافه شد";
                setTimeout(function () {
                    if (span) span.textContent = "افزودن به سبد خرید";
                }, 2500);
            }
            inFlightButtons.cart = null;
        }
        if (successful) {
            ui.updateHeaderCartBadge(1, false);
            ui.toast('success', message, 3200);
        } else {
            ui.toast('error', message, 3200);
        }
    });

    connection.on("ResponseAddReply", function (successful, message) {
        if (!successful) {
            swalPopup({ icon: "error", text: message });
        } else {
            swalPopup({ icon: "success", text: message }).then(function (result) {
                if (result.isConfirmed) {
                    location.reload();
                }
            });
        }
    });

    connection.on("ResponseDeleteReplyError", function (message) {
        swalPopup({ title: "خطا!", text: message || "حذف پاسخ با خطا مواجه شد.", icon: "error" });
    });

    connection.on("ResponseDeleteReply", function () {
        swalPopup({ title: "حذف شد!", text: "پاسخ شما با موفقیت حذف شد.", icon: "success" }).then(function (result) {
            if (result.isConfirmed) {
                location.reload();
            }
        });
    });

    connection.on("ResponseAddReaction", function (successful, message, commentId, isLike) {
        if (successful) {
            updateReactionUI(commentId, isLike);
            ui.toast('success', message, 2000);
        } else {
            ui.toast('error', message, 2000);
        }
    });

    connection.onreconnecting(function () {
        hubReady = false;
    });
    connection.onreconnected(function () {
        hubReady = true;
    });

    connection.start()
        .then(function () { hubReady = true; })
        .catch(function (err) {
            hubReady = false;
            console.warn("SignalR connection failed:", err);
        });
}

function updateReactionUI(commentId, isLike) {
    var commentEl = document.querySelector('[data-comment-id="' + commentId + '"]');
    if (!commentEl) return;

    var reactionBar = commentEl.querySelector('.reaction-bar');
    if (!reactionBar) return;

    var likeCountSpan = reactionBar.querySelector('.like-count');
    var dislikeCountSpan = reactionBar.querySelector('.dislike-count');
    var likeBtn = likeCountSpan ? likeCountSpan.parentElement : null;
    var dislikeBtn = dislikeCountSpan ? dislikeCountSpan.parentElement : null;
    if (!likeBtn || !dislikeBtn) return;

    var likeSvg = likeBtn.querySelector('svg');
    var dislikeSvg = dislikeBtn.querySelector('svg');

    var likeActive = likeBtn.classList.contains('active');
    var dislikeActive = dislikeBtn.classList.contains('active');
    var likeCount = parseInt(likeCountSpan ? likeCountSpan.textContent : '0', 10) || 0;
    var dislikeCount = parseInt(dislikeCountSpan ? dislikeCountSpan.textContent : '0', 10) || 0;

    if (isLike) {
        if (likeActive) {
            likeCount--;
            likeActive = false;
        } else if (dislikeActive) {
            dislikeCount--;
            dislikeActive = false;
            likeCount++;
            likeActive = true;
        } else {
            likeCount++;
            likeActive = true;
        }
    } else {
        if (dislikeActive) {
            dislikeCount--;
            dislikeActive = false;
        } else if (likeActive) {
            likeCount--;
            likeActive = false;
            dislikeCount++;
            dislikeActive = true;
        } else {
            dislikeCount++;
            dislikeActive = true;
        }
    }

    if (likeCountSpan) likeCountSpan.textContent = likeCount;
    if (dislikeCountSpan) dislikeCountSpan.textContent = dislikeCount;

    likeBtn.classList.toggle('active', likeActive);
    likeBtn.setAttribute('aria-pressed', likeActive ? 'true' : 'false');
    if (likeSvg) likeSvg.setAttribute('fill', likeActive ? '#22c55e' : 'currentColor');

    dislikeBtn.classList.toggle('active', dislikeActive);
    dislikeBtn.setAttribute('aria-pressed', dislikeActive ? 'true' : 'false');
    if (dislikeSvg) dislikeSvg.setAttribute('fill', dislikeActive ? '#ef4444' : 'currentColor');
}

function create(event, id) {
    if (event) event.preventDefault();
    var privEl = document.getElementById("CreateCommentVM_Private");
    var isPrivate = privEl ? privEl.checked : false;
    var createEl = document.getElementById("create-comment-editor");
    var title = (typeof createEditor !== 'undefined' && createEditor) ? createEditor.getData() : (createEl ? createEl.value : "");
    var errEl = document.getElementById("titleError");
    if (title.trim() === "") {
        if (errEl) errEl.textContent = "این فیلد الزامی است";
        return;
    }
    if (errEl) errEl.textContent = "";
    if (!connection || connection.state !== signalR.HubConnectionState.Connected) {
        ui.toast('warning', 'اتصال زنده برقرار نیست. لطفاً چند لحظه صبر کنید.');
        return;
    }
    var btn = event && event.currentTarget ? event.currentTarget : null;
    inFlightButtons.create = btn;
    ui.setButtonLoading(btn, true, "در حال ارسال...");
    connection.invoke("CreateComment", title, isPrivate, id).catch(function () {
        ui.setButtonLoading(btn, false);
        inFlightButtons.create = null;
        ui.toast('error', 'ارسال دیدگاه با خطا مواجه شد.');
    });
}

function update(event) {
    if (event) event.preventDefault();
    var updateEl = document.getElementById("edit-comment-editor");
    var title = (typeof updateEditor !== 'undefined' && updateEditor) ? updateEditor.getData() : (updateEl ? updateEl.value : "");
    var commentId = Number(document.getElementById("commentId").value);
    var errEl = document.getElementById("titleErrorEdit");
    if (title.trim() === "") {
        if (errEl) errEl.textContent = "این فیلد الزامی است";
        return;
    }
    if (errEl) errEl.textContent = "";
    if (!connection || connection.state !== signalR.HubConnectionState.Connected) {
        ui.toast('warning', 'اتصال زنده برقرار نیست. لطفاً چند لحظه صبر کنید.');
        return;
    }
    var btn = event && event.currentTarget ? event.currentTarget : null;
    inFlightButtons.update = btn;
    ui.setButtonLoading(btn, true, "در حال ثبت...");
    connection.invoke("UpdateComment", title, commentId).catch(function () {
        ui.setButtonLoading(btn, false);
        inFlightButtons.update = null;
        ui.toast('error', 'ویرایش دیدگاه با خطا مواجه شد.');
    });
}

function edit(event, commentId) {
    if (event) event.preventDefault();
    if (!connection || connection.state !== signalR.HubConnectionState.Connected) {
        ui.toast('warning', 'اتصال زنده برقرار نیست.');
        return;
    }
    connection.invoke("EditComment", commentId).catch(function () {
        ui.toast('error', 'دریافت متن دیدگاه برای ویرایش ناموفق بود.');
    });
}

function cancelEdit(event) {
    if (event) event.preventDefault();
    var createForm = document.getElementById("CreateForm");
    var editForm = document.getElementById("EditForm");
    if (createForm) createForm.style.display = "block";
    if (editForm) editForm.style.display = "none";
    var idEl = document.getElementById("commentId");
    if (idEl) idEl.value = "";
    if (typeof updateEditor !== 'undefined' && updateEditor) {
        updateEditor.setData('');
    } else {
        var el = document.getElementById("edit-comment-editor");
        if (el) el.value = "";
    }
    if (typeof createEditor !== 'undefined' && createEditor) {
        createEditor.editing.view.focus();
    } else {
        var el = document.getElementById("create-comment-editor");
        if (el) el.focus();
    }
}

function Delete(event, commentId) {
    if (event) event.preventDefault();
    ui.confirmAction({
        title: "مطمئن هستید؟",
        text: "آیا می‌خواهید این دیدگاه حذف شود؟",
        confirmText: "بله، حذف شود",
        cancelText: "خیر"
    }).then(function (confirmed) {
        if (!confirmed) return;
        if (!connection || connection.state !== signalR.HubConnectionState.Connected) {
            ui.toast('warning', 'اتصال زنده برقرار نیست.');
            return;
        }
        connection.invoke("DeleteComment", Number(commentId));
    });
}

function AddToCart(event, courseId) {
    if (event) event.preventDefault();
    if (!connection || connection.state !== signalR.HubConnectionState.Connected) {
        ui.toast('warning', 'اتصال زنده برقرار نیست. لطفاً چند لحظه صبر کنید.');
        return;
    }
    var btn = (event && event.currentTarget) ? event.currentTarget : document.getElementById("add-to-cart-btn");
    inFlightButtons.cart = btn;
    ui.setButtonLoading(btn, true, "در حال افزودن...");
    connection.invoke("AddToCart", Number(courseId)).catch(function () {
        ui.setButtonLoading(btn, false);
        inFlightButtons.cart = null;
        ui.toast('error', 'افزودن به سبد خرید با خطا مواجه شد.');
    });
}

function toggleReplyForm(commentId) {
    var replyForm = document.getElementById('reply-form-' + commentId);
    if (!replyForm) return;
    var show = replyForm.style.display === "none" || !replyForm.style.display;
    replyForm.style.display = show ? "block" : "none";
    if (show) {
        var ta = document.getElementById('reply-text-' + commentId);
        if (ta) ta.focus();
    }
}

function submitReply(event, commentId) {
    if (event) event.preventDefault();
    var ta = document.getElementById('reply-text-' + commentId);
    var replyText = ta ? ta.value : "";
    if (replyText.trim() === "") {
        ui.toast('error', 'لطفاً متن پاسخ را وارد کنید');
        if (ta) ta.focus();
        return;
    }
    if (!connection || connection.state !== signalR.HubConnectionState.Connected) {
        ui.toast('warning', 'اتصال زنده برقرار نیست.');
        return;
    }
    connection.invoke("AddReply", replyText, commentId);
}

function deleteReply(event, replyId) {
    if (event) event.preventDefault();
    ui.confirmAction({
        title: "مطمئن هستید؟",
        text: "آیا می‌خواهید این پاسخ حذف شود؟",
        confirmText: "بله، حذف شود",
        cancelText: "خیر"
    }).then(function (confirmed) {
        if (!confirmed) return;
        if (!connection || connection.state !== signalR.HubConnectionState.Connected) {
            ui.toast('warning', 'اتصال زنده برقرار نیست.');
            return;
        }
        connection.invoke("DeleteReply", Number(replyId));
    });
}

function addReaction(event, commentId, isLike) {
    if (event) event.preventDefault();
    if (!connection || connection.state !== signalR.HubConnectionState.Connected) {
        ui.toast('warning', 'اتصال زنده برقرار نیست.');
        return;
    }
    connection.invoke("AddReaction", Number(commentId), isLike);
}

// ============================================================
// Course Detail UX Enhancements (Favorite, Share, Sticky Bar, Video Progress)
// ============================================================
document.addEventListener('DOMContentLoaded', function () {
    // ---- AJAX Favorite Toggle (optimistic UI + rollback) ----
    var favForm = document.getElementById('course-favorite-form');
    var favBtn = document.getElementById('course-favorite-btn');
    if (favForm && favBtn) {
        favForm.addEventListener('submit', function (e) {
            e.preventDefault();
            var wasActive = favBtn.getAttribute('aria-pressed') === 'true';
            var nextActive = !wasActive;

            function renderFavState(active) {
                favBtn.classList.toggle('is-active', active);
                favBtn.setAttribute('aria-pressed', active ? 'true' : 'false');
                var icon = favBtn.querySelector('i');
                var label = favBtn.querySelector('span');
                if (icon) {
                    icon.className = (active ? 'fas' : 'far') + ' fa-heart';
                }
                if (label) {
                    label.textContent = active ? 'ذخیره شده در علاقه‌مندی‌ها' : 'افزودن به علاقه‌مندی‌ها';
                }
            }

            renderFavState(nextActive);
            favBtn.disabled = true;

            fetch(favForm.action, {
                method: 'POST',
                headers: {
                    'X-Requested-With': 'fetch',
                    'Accept': 'application/json'
                },
                body: new FormData(favForm)
            })
                .then(function (res) {
                    return res.json().then(function (data) {
                        return { ok: res.ok && data && data.success, data: data };
                    });
                })
                .then(function (result) {
                    if (!result.ok) {
                        renderFavState(wasActive);
                        ui.toast('error', (result.data && result.data.message) || 'خطا در به‌روزرسانی علاقه‌مندی‌ها');
                    } else {
                        ui.toast('success', nextActive ? 'به علاقه‌مندی‌ها اضافه شد' : 'از علاقه‌مندی‌ها حذف شد', 2400);
                    }
                })
                .catch(function () {
                    renderFavState(wasActive);
                    ui.toast('error', 'خطا در ارتباط با سرور');
                })
                .finally(function () {
                    favBtn.disabled = false;
                });
        });
    }

    // ---- Share / Copy Link Button ----
    var shareBtn = document.getElementById('course-share-btn');
    if (shareBtn) {
        shareBtn.addEventListener('click', function () {
            var url = window.location.href;
            function markCopied() {
                shareBtn.classList.add('is-copied');
                var icon = shareBtn.querySelector('i');
                var label = shareBtn.querySelector('span');
                if (icon) icon.className = 'fas fa-check';
                if (label) label.textContent = 'کپی شد!';
                ui.toast('success', 'لینک دوره در حافظه کپی شد', 2000);
                setTimeout(function () {
                    shareBtn.classList.remove('is-copied');
                    if (icon) icon.className = 'fas fa-link';
                    if (label) label.textContent = 'کپی لینک دوره';
                }, 2000);
            }
            if (navigator.clipboard && navigator.clipboard.writeText) {
                navigator.clipboard.writeText(url).then(markCopied).catch(function () {
                    ui.toast('error', 'کپی لینک ناموفق بود');
                });
            } else {
                var input = document.createElement('input');
                input.value = url;
                document.body.appendChild(input);
                input.select();
                try {
                    document.execCommand('copy');
                    markCopied();
                } catch (err) {
                    ui.toast('error', 'کپی لینک ناموفق بود');
                }
                document.body.removeChild(input);
            }
        });
    }

    // ---- Sticky Course Action & Section Jump Bar ----
    var heroEl = document.getElementById('detail-hero');
    var stickyBar = document.getElementById('detail-sticky-bar');
    if (heroEl && stickyBar && 'IntersectionObserver' in window) {
        var heroObserver = new IntersectionObserver(function (entries) {
            entries.forEach(function (entry) {
                stickyBar.classList.toggle('visible', !entry.isIntersecting);
            });
        }, { threshold: 0.05 });
        heroObserver.observe(heroEl);

        var sectionLinks = Array.prototype.slice.call(stickyBar.querySelectorAll('.detail-sticky-link'));
        var sections = sectionLinks.map(function (a) {
            return document.querySelector(a.getAttribute('href'));
        }).filter(Boolean);

        if (sections.length) {
            var spyObserver = new IntersectionObserver(function (entries) {
                entries.forEach(function (entry) {
                    if (!entry.isIntersecting) return;
                    var id = '#' + entry.target.id;
                    sectionLinks.forEach(function (link) {
                        link.classList.toggle('active', link.getAttribute('href') === id);
                    });
                });
            }, { rootMargin: '-25% 0px -60% 0px' });
            sections.forEach(function (s) { spyObserver.observe(s); });
        }
    }

    // ---- Video Lesson Auto-Pause + localStorage Progress ----
    var accordion = document.getElementById('accordionFlushExample');
    if (accordion) {
        var courseId = accordion.getAttribute('data-course-id');
        var storageKey = 'easylearn:progress:course:' + courseId;
        var progressBox = document.getElementById('lesson-progress-box');
        var progressLabel = document.getElementById('lesson-progress-label');
        var progressFill = document.getElementById('lesson-progress-fill');
        var progressTrack = progressBox ? progressBox.querySelector('[role="progressbar"]') : null;
        var resumeBtn = document.getElementById('lesson-resume-btn');
        var totalLessons = progressBox ? parseInt(progressBox.getAttribute('data-total-lessons') || '0', 10) : 0;

        function readProgress() {
            try {
                var parsed = JSON.parse(localStorage.getItem(storageKey) || '{}');
                return {
                    watched: Array.isArray(parsed.watched) ? parsed.watched : [],
                    lastLesson: parsed.lastLesson || null
                };
            } catch (e) {
                return { watched: [], lastLesson: null };
            }
        }

        function saveProgress(state) {
            try {
                localStorage.setItem(storageKey, JSON.stringify(state));
            } catch (e) { }
        }

        function renderProgress() {
            var state = readProgress();
            accordion.querySelectorAll('[data-watched-badge]').forEach(function (badge) {
                var key = badge.getAttribute('data-watched-badge');
                badge.classList.toggle('d-none', state.watched.indexOf(key) === -1);
            });
            accordion.querySelectorAll('[data-toggle-watched]').forEach(function (btn) {
                var key = btn.getAttribute('data-toggle-watched');
                var watched = state.watched.indexOf(key) !== -1;
                btn.classList.toggle('is-watched', watched);
                btn.setAttribute('aria-pressed', watched ? 'true' : 'false');
                var icon = btn.querySelector('i');
                var span = btn.querySelector('span');
                if (icon) icon.className = (watched ? 'fas' : 'far') + ' fa-circle-check';
                if (span) span.textContent = watched ? 'مشاهده شده (لغو)' : 'علامت‌گذاری به عنوان دیده‌شده';
            });
            if (progressBox && totalLessons > 0) {
                var count = state.watched.length;
                var pct = Math.min(100, Math.round((count / totalLessons) * 100));
                if (progressLabel) progressLabel.textContent = count + ' از ' + totalLessons + ' جلسه دیده شده (' + pct + '٪)';
                if (progressFill) progressFill.style.width = pct + '%';
                if (progressTrack) progressTrack.setAttribute('aria-valuenow', String(count));
            }
            if (resumeBtn) {
                resumeBtn.classList.toggle('d-none', !state.lastLesson);
            }
        }

        function markWatched(key, watched) {
            var state = readProgress();
            var idx = state.watched.indexOf(key);
            if (watched && idx === -1) state.watched.push(key);
            if (!watched && idx !== -1) state.watched.splice(idx, 1);
            state.lastLesson = key;
            saveProgress(state);
            renderProgress();
        }

        // Pause any playing videos when another accordion item opens
        accordion.addEventListener('show.bs.collapse', function (e) {
            accordion.querySelectorAll('video').forEach(function (v) {
                if (!e.target.contains(v) && !v.paused) {
                    v.pause();
                }
            });
            var item = e.target.closest('[data-lesson-key]');
            if (item) {
                var state = readProgress();
                state.lastLesson = item.getAttribute('data-lesson-key');
                saveProgress(state);
                renderProgress();
            }
        });

        // Auto-mark watched at 85% or ended
        accordion.querySelectorAll('video[data-lesson-video]').forEach(function (v) {
            var key = v.getAttribute('data-lesson-video');
            v.addEventListener('ended', function () { markWatched(key, true); });
            v.addEventListener('timeupdate', function () {
                if (v.duration > 0 && v.currentTime / v.duration >= 0.85) {
                    var state = readProgress();
                    if (state.watched.indexOf(key) === -1) markWatched(key, true);
                }
            });
        });

        // Manual watched toggle
        accordion.addEventListener('click', function (e) {
            var btn = e.target.closest('[data-toggle-watched]');
            if (!btn) return;
            var key = btn.getAttribute('data-toggle-watched');
            var isWatched = btn.getAttribute('aria-pressed') === 'true';
            markWatched(key, !isWatched);
        });

        // Resume last lesson button
        if (resumeBtn) {
            resumeBtn.addEventListener('click', function () {
                var state = readProgress();
                if (!state.lastLesson) return;
                var target = document.getElementById('flush-collapse-' + state.lastLesson);
                if (!target) return;
                if (window.bootstrap && window.bootstrap.Collapse) {
                    new window.bootstrap.Collapse(target, { toggle: true });
                }
                target.scrollIntoView({ behavior: ui.prefersReducedMotion() ? 'auto' : 'smooth', block: 'center' });
            });
        }

        renderProgress();
    }
});
