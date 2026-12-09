// init signalR
var connection = new signalR.HubConnectionBuilder()
    .withUrl("/commentHub")
    .build();

connection.on("ResponseCreateComment", function (successful, message, errors) {
    if (!successful) {
        if (errors != null) {
            for (var i = 0; i < document.getElementById("errors").childNodes.length; i++) {
                document.getElementById("errors").removeChild(document.getElementById("errors").childNodes[i]);
            }
            for (var i = 0; i < errors.length; i++) {
                var li = document.createElement("li");
                li.textContent = errors[i];
                document.getElementById("errors").appendChild(li);
            }
        } else {
            Swal.fire({
                icon: "error",
                text: message,
                customClass: {
                    popup: 'vazir',
                    header: 'vazir',
                    title: 'vazir',
                    content: 'vazir',
                    confirmButton: 'vazir',
                    cancelButton: 'vazir',
                    footer: 'vazir'
                }
            });
        }
    } else {
        document.getElementById("CreateCommentVM_Private").checked = false;
        if (typeof createEditor !== 'undefined' && createEditor) {
            createEditor.setData('');
        } else {
            var el = document.getElementById("create-comment-editor");
            if (el) el.value = "";
        }
        Swal.fire({
            icon: "success",
            text: message,
            customClass: {
                popup: 'vazir',
                header: 'vazir',
                title: 'vazir',
                content: 'vazir',
                confirmButton: 'vazir',
                cancelButton: 'vazir',
                footer: 'vazir'
            }
        });
    }
}
);

connection.on("ResponseUpdateComment", function (successful, message, errors) {
    if (!successful) {
        if (errors != null) {
            for (var i = 0; i < document.getElementById("errorsEdit").childNodes.length; i++) {
                document.getElementById("errorsEdit").removeChild(document.getElementById("errorsEdit").childNodes[i]);
            }
            for (var i = 0; i < errors.length; i++) {
                var li = document.createElement("li");
                li.textContent = errors[i];
                document.getElementById("errorsEdit").appendChild(li);
            }
        } else {
            Swal.fire({
                icon: "error",
                text: message,
                customClass: {
                    popup: 'vazir',
                    header: 'vazir',
                    title: 'vazir',
                    content: 'vazir',
                    confirmButton: 'vazir',
                    cancelButton: 'vazir',
                    footer: 'vazir'
                }
            });
        }
    } else {
        document.getElementById("CreateForm").style.display = "block";
        document.getElementById("EditForm").style.display = "none";
        document.getElementById("commentId").value = "";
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

        Swal.fire({
            icon: "success",
            text: message,
            customClass: {
                popup: 'vazir',
                header: 'vazir',
                title: 'vazir',
                content: 'vazir',
                confirmButton: 'vazir',
                cancelButton: 'vazir',
                footer: 'vazir'
            }
        }).then((result) => {
            if (result.isConfirmed) {
                location.reload();
            }
        });
    }
});

connection.on("ResponseEditComment", function (title, Id) {
    document.getElementById("CreateForm").style.display = "none";
    document.getElementById("EditForm").style.display = "block";
    document.getElementById("commentId").value = Id;
    if (typeof updateEditor !== 'undefined' && updateEditor) {
        updateEditor.setData(title);
    } else {
        var el = document.getElementById("edit-comment-editor");
        if (el) el.value = title;
    }
    if (typeof updateEditor !== 'undefined' && updateEditor) {
        updateEditor.editing.view.focus();
    } else {
        var el = document.getElementById("edit-comment-editor");
        if (el) el.focus();
    }
});

connection.on("ResponseDeleteCommentError", function (message) {
    Swal.fire({
        title: "خطا!",
        text: message || "حذف نظر با خطا مواجه شد.",
        icon: "error",
        customClass: {
            popup: 'vazir',
            title: 'vazir'
        }
    });
});

connection.on("ResponseDeleteComment", function () {
    Swal.fire({
        title: "حذف شد!",
        text: "نظر شما با موفقیت حذف شد.",
        icon: "success",
        customClass: {
            popup: 'vazir',
            header: 'vazir',
            title: 'vazir',
            content: 'vazir',
            confirmButton: 'vazir',
            cancelButton: 'vazir',
            footer: 'vazir'
        }
    }).then((result) => {
        if (result.isConfirmed) {
            location.reload();
        }
    });
});

connection.on("ResponseAddToCart", function (successful, message) {
    const Toast = Swal.mixin({
        toast: true,
        position: "bottom-end",
        showConfirmButton: false,
        timer: 3000,
        theme: 'bulma',
        timerProgressBar: true,
        didOpen: (toast) => {
            toast.onmouseenter = Swal.stopTimer;
            toast.onmouseleave = Swal.resumeTimer;
        }
    });

    if (!successful) {
        Toast.fire({
            icon: "error",
            theme: 'bulma',
            title: message,
            customClass: {
                popup: 'vazir',
                header: 'vazir',
                title: 'vazir',
                content: 'vazir',
                confirmButton: 'vazir',
                cancelButton: 'vazir',
                footer: 'vazir'
            }
        });
    } else {
        Toast.fire({
            icon: "success",
            theme: 'bulma',
            title: message,
            customClass: {
                popup: 'vazir',
                header: 'vazir',
                title: 'vazir',
                content: 'vazir',
                confirmButton: 'vazir',
                cancelButton: 'vazir',
                footer: 'vazir'
            }
        });
    }
});

// Reply functions
connection.on("ResponseAddReply", function (successful, message, errors) {
    if (!successful) {
        Swal.fire({
            icon: "error",
            text: message,
            customClass: {
                popup: 'vazir',
                title: 'vazir'
            }
        });
    } else {
        Swal.fire({
            icon: "success",
            text: message,
            customClass: {
                popup: 'vazir',
                title: 'vazir'
            }
        }).then((result) => {
            if (result.isConfirmed) {
                location.reload();
            }
        });
    }
});

connection.on("ResponseDeleteReplyError", function (message) {
    Swal.fire({
        title: "خطا!",
        text: message || "حذف پاسخ با خطا مواجه شد.",
        icon: "error",
        customClass: {
            popup: 'vazir',
            title: 'vazir'
        }
    });
});

connection.on("ResponseDeleteReply", function () {
    Swal.fire({
        title: "حذف شد!",
        text: "پاسخ شما با موفقیت حذف شد.",
        icon: "success",
        customClass: {
            popup: 'vazir',
            title: 'vazir'
        }
    }).then((result) => {
        if (result.isConfirmed) {
            location.reload();
        }
    });
});

// Reaction functions
connection.on("ResponseAddReaction", function (successful, message, commentId, isLike) {
    if (successful) {
        updateReactionUI(commentId, isLike);
        Swal.fire({
            toast: true,
            position: "bottom-end",
            icon: "success",
            text: message,
            showConfirmButton: false,
            timer: 2000,
            customClass: {
                popup: 'vazir'
            }
        });
    } else {
        Swal.fire({
            toast: true,
            position: "bottom-end",
            icon: "error",
            text: message,
            showConfirmButton: false,
            timer: 2000,
            customClass: {
                popup: 'vazir'
            }
        });
    }
});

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

    if (likeActive) {
        likeBtn.classList.add('active');
        if (likeSvg) likeSvg.setAttribute('fill', '#22c55e');
    } else {
        likeBtn.classList.remove('active');
        if (likeSvg) likeSvg.setAttribute('fill', 'currentColor');
    }

    if (dislikeActive) {
        dislikeBtn.classList.add('active');
        if (dislikeSvg) dislikeSvg.setAttribute('fill', '#ef4444');
    } else {
        dislikeBtn.classList.remove('active');
        if (dislikeSvg) dislikeSvg.setAttribute('fill', 'currentColor');
    }
}

connection.start();

function create(event, token, id) {
    let private = document.getElementById("CreateCommentVM_Private").checked;
    let createEl = document.getElementById("create-comment-editor");
    let title = (typeof createEditor !== 'undefined' && createEditor) ? createEditor.getData() : (createEl ? createEl.value : "");
    if (title.trim() == "") {
        document.getElementById("titleError").textContent = "این فیلد الزامی است";
    } else {
        document.getElementById("titleError").textContent = "";
        event.preventDefault();
        connection.invoke("CreateComment", token, title, private, id);
    }
}

function update(event, token) {
    let updateEl = document.getElementById("edit-comment-editor");
    let title = (typeof updateEditor !== 'undefined' && updateEditor) ? updateEditor.getData() : (updateEl ? updateEl.value : "");
    let commentId = Number(document.getElementById("commentId").value);
    if (title.trim() == "") {
        document.getElementById("titleErrorEdit").textContent = "این فیلد الزامی است";
    } else {
        document.getElementById("titleErrorEdit").textContent = "";
        event.preventDefault();
        connection.invoke("UpdateComment", token, title, commentId);
    }
}

function edit(event, token, commentId) {
    event.preventDefault();
    connection.invoke("EditComment", token, commentId);
}

function cancelEdit(event) {
    event.preventDefault();
    document.getElementById("CreateForm").style.display = "block";
    document.getElementById("EditForm").style.display = "none";
    document.getElementById("commentId").value = "";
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

function Delete(event, token, commentId) {
    Swal.fire({
        title: "مطمئن هستید؟",
        text: "آیا می خواهید این نظر حذف شود؟",
        icon: "warning",
        showCancelButton: true,
        cancelButtonText: "خیر",
        confirmButtonColor: "#3085d6",
        cancelButtonColor: "#d33",
        confirmButtonText: "بله، حذف شود",
        customClass: {
            popup: 'vazir',
            header: 'vazir',
            title: 'vazir',
            content: 'vazir',
            confirmButton: 'vazir',
            cancelButton: 'vazir',
            footer: 'vazir'
        }
    }).then((result) => {
        if (result.isConfirmed) {
            event.preventDefault();
            connection.invoke("DeleteComment", token, Number(commentId));
        }
    });
}


function AddToCart(event, token, courseId) {
    event.preventDefault();
    connection.invoke("AddToCart", token, Number(courseId));
}

// Toggle reply form visibility
function toggleReplyForm(commentId) {
    const replyForm = document.getElementById(`reply-form-${commentId}`);
    if (replyForm.style.display === "none") {
        replyForm.style.display = "block";
    } else {
        replyForm.style.display = "none";
    }
}

// Submit reply
function submitReply(event, token, commentId) {
    const replyText = document.getElementById(`reply-text-${commentId}`).value;
    if (replyText.trim() === "") {
        Swal.fire({
            icon: "error",
            text: "لطفاً متن پاسخ را وارد کنید",
            customClass: {
                popup: 'vazir',
                title: 'vazir'
            }
        });
        return;
    }
    event.preventDefault();
    connection.invoke("AddReply", token, replyText, commentId);
}

// Delete reply
function deleteReply(event, token, replyId) {
    Swal.fire({
        title: "مطمئن هستید؟",
        text: "آیا می خواهید این پاسخ حذف شود؟",
        icon: "warning",
        showCancelButton: true,
        cancelButtonText: "خیر",
        confirmButtonText: "بله، حذف شود",
        customClass: {
            popup: 'vazir',
            title: 'vazir'
        }
    }).then((result) => {
        if (result.isConfirmed) {
            event.preventDefault();
            connection.invoke("DeleteReply", token, Number(replyId));
        }
    });
}

// Add reaction (like/dislike)
function addReaction(event, token, commentId, isLike) {
    event.preventDefault();
    connection.invoke("AddReaction", token, Number(commentId), isLike);
}