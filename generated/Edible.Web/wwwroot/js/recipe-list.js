(() => {
    const dialog = document.querySelector("[data-recipe-delete-dialog]");
    if (!dialog) return;

    const message = dialog.querySelector("[data-recipe-delete-message]");
    const cancelButton = dialog.querySelector("[data-cancel-recipe-delete]");
    const confirmButton = dialog.querySelector("[data-confirm-recipe-delete]");
    let pendingForm = null;
    let confirmedForm = null;

    document.querySelectorAll("[data-recipe-delete-form]").forEach(form => {
        form.addEventListener("submit", event => {
            if (form === confirmedForm) {
                confirmedForm = null;
                return;
            }

            event.preventDefault();
            pendingForm = form;
            const recipeName = form.dataset.recipeName;
            message.textContent = recipeName
                ? `¿Seguro que quieres eliminar «${recipeName}»? No podrás deshacer esta acción.`
                : "¿Seguro que quieres eliminar esta receta? No podrás deshacer esta acción.";
            dialog.showModal();
        });
    });

    cancelButton.addEventListener("click", () => {
        pendingForm = null;
        dialog.close();
    });

    confirmButton.addEventListener("click", () => {
        if (!pendingForm) return;
        confirmedForm = pendingForm;
        pendingForm = null;
        dialog.close();
        confirmedForm.requestSubmit();
    });

    dialog.addEventListener("click", event => {
        if (event.target === dialog) {
            pendingForm = null;
            dialog.close();
        }
    });

    dialog.addEventListener("cancel", () => {
        pendingForm = null;
    });
})();
