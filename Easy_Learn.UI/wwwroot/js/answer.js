var ui = window.EasyLearnUI || {
    setButtonLoading: function (btn, loading) { if (btn) btn.disabled = !!loading; },
    toast: function () { },
    confirmAction: function (o) { return Promise.resolve(window.confirm((o && o.text) || 'مطمئن هستید؟')); }
};

var connection = new signalR.HubConnectionBuilder()
    .withUrl("/answersHub")
    .withAutomaticReconnect()
    .build();

var answerEditor;
var inFlightAnswerBtn = null;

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

connection.on("ResponseDeleteAnswerError", function (message) {
    swalPopup({
        title: "خطا!",
        text: message || "حذف پاسخ با خطا مواجه شد.",
        icon: "error"
    });
});

connection.on("ResponseDeleteAnswer", function () {
    swalPopup({
        title: "حذف شد!",
        text: "پاسخ شما حذف شد.",
        icon: "success"
    });
});

connection.on("ResponseAllDeleteAnswer", function (id) {
    var answer = document.getElementById("answers");
    var node = document.getElementsByClassName("answer-" + id)[0];
    if (answer && node) {
        answer.removeChild(node);
    }
});

connection.on("ResponseCreateAnswer", function (successful, message, errors) {
    if (inFlightAnswerBtn) {
        ui.setButtonLoading(inFlightAnswerBtn, false);
        inFlightAnswerBtn = null;
    }
    var errContainer = document.getElementById("answerError");
    if (!successful) {
        if (errors != null && errContainer) {
            errContainer.replaceChildren();
            for (var i = 0; i < errors.length; i++) {
                var li = document.createElement("li");
                li.textContent = errors[i];
                errContainer.appendChild(li);
            }
        } else {
            swalPopup({ icon: "error", text: message });
        }
    } else {
        if (errContainer) errContainer.replaceChildren();
        if (answerEditor) {
            answerEditor.setData("");
        } else {
            var descEl = document.getElementById("Description");
            if (descEl) descEl.value = "";
        }
        swalPopup({ icon: "success", text: message });
    }
});

connection.on("ResponseAllCreateAnswer", function (description, full_name, id, date) {
    var answersEl = document.getElementById("answers");
    var template = document.getElementsByClassName("exam")[0];
    if (!answersEl || !template) return;

    var clone = template.cloneNode(true);
    answersEl.appendChild(clone);

    var answer = document.getElementsByClassName("exam")[1];
    if (!answer) return;

    answer.classList.remove("exam");
    answer.classList.add("answer-" + id);
    answer.classList.remove("d-none");

    var descEl = answer.getElementsByClassName("exam-description")[0];
    var dateEl = answer.getElementsByClassName("exam-date")[0];
    var nameEl = answer.getElementsByClassName("exam-name")[0];

    if (descEl) {
        descEl.innerHTML = description;
        descEl.classList.remove("exam-description");
    }
    if (dateEl) {
        dateEl.textContent = date;
        dateEl.classList.remove("exam-date");
    }
    if (nameEl) {
        nameEl.textContent = full_name;
        nameEl.classList.remove("exam-name");
    }
});

connection.start().catch(function (err) {
    console.warn("AnswersHub connection failed:", err);
});

var descInput = document.getElementById("Description");
if (descInput) {
    descInput.addEventListener("input", function () {
        var errContainer = document.getElementById("answerError");
        if (errContainer && descInput.value.trim() !== "") errContainer.replaceChildren();
    });
}

function CreateAnswer(event, questionId) {
    if (event) event.preventDefault();
    var descEl = document.getElementById("Description");
    var text = answerEditor ? answerEditor.getData() : (descEl ? descEl.value : "");
    var errContainer = document.getElementById("answerError");
    if (text.trim() === "") {
        if (errContainer) errContainer.textContent = "فیلد الزامی است";
        return;
    }
    if (errContainer) errContainer.replaceChildren();
    if (connection.state !== signalR.HubConnectionState.Connected) {
        ui.toast('warning', 'اتصال زنده برقرار نیست. لطفاً چند لحظه صبر کنید.');
        return;
    }
    var btn = event && event.currentTarget ? event.currentTarget : null;
    inFlightAnswerBtn = btn;
    ui.setButtonLoading(btn, true, "در حال ارسال...");
    connection.invoke("CreateAnswer", text, questionId).catch(function () {
        ui.setButtonLoading(btn, false);
        inFlightAnswerBtn = null;
        ui.toast('error', 'ارسال پاسخ با خطا مواجه شد.');
    });
}

function DeleteAnswer(event, answerId) {
    if (event) event.preventDefault();
    ui.confirmAction({
        title: "مطمئن هستید؟",
        text: "آیا می‌خواهید این پاسخ حذف شود؟",
        confirmText: "بله، حذف شود",
        cancelText: "خیر"
    }).then(function (confirmed) {
        if (!confirmed) return;
        if (connection.state !== signalR.HubConnectionState.Connected) {
            ui.toast('warning', 'اتصال زنده برقرار نیست.');
            return;
        }
        connection.invoke("DeleteAnswer", answerId);
    });
}
