// Shared frontend behavior for AcxiomCRM (confirmation dialogs)
document.addEventListener("DOMContentLoaded", function () {
    const deleteModal = document.getElementById("confirmDeleteModal");
    if (deleteModal) {
        deleteModal.addEventListener("show.bs.modal", function (event) {
            const trigger = event.relatedTarget;
            if (!trigger) return;

            const actionUrl = trigger.getAttribute("data-action");
            const message = trigger.getAttribute("data-message") || "Are you sure you want to proceed?";

            const form = document.getElementById("confirmDeleteForm");
            const messageEl = document.getElementById("confirmDeleteMessage");

            if (form && actionUrl) form.setAttribute("action", actionUrl);
            if (messageEl) messageEl.textContent = message;
        });
    }
});
