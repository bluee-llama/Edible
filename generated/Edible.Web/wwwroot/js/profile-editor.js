(() => {
    const form = document.querySelector("[data-profile-editor]");
    if (!form) return;

    const photoInput = form.querySelector("[data-photo-input]");
    const removePhoto = form.querySelector("[data-remove-photo]");
    const image = form.querySelector("[data-avatar-image]");
    const placeholder = form.querySelector("[data-avatar-placeholder]");
    const photoDialog = form.querySelector("[data-photo-dialog]");
    const openDialog = form.querySelector("[data-open-photo-dialog]");
    const closeDialog = form.querySelector("[data-close-photo-dialog]");
    const deletePhoto = form.querySelector("[data-delete-photo]");
    const privacyToggle = form.querySelector("[data-profile-privacy]");
    const privacyIcon = form.querySelector("[data-privacy-icon]");
    const privacyLabel = form.querySelector("[data-privacy-label]");
    const privacyHelp = form.querySelector("[data-privacy-help]");
    let previewUrl;

    const showPreview = file => {
        if (!file) return;
        if (previewUrl) URL.revokeObjectURL(previewUrl);
        previewUrl = URL.createObjectURL(file);
        image.src = previewUrl;
        image.hidden = false;
        if (placeholder) placeholder.hidden = true;
        removePhoto.checked = false;
        if (deletePhoto) deletePhoto.hidden = false;
    };

    openDialog.addEventListener("click", () => photoDialog.showModal());
    closeDialog.addEventListener("click", () => photoDialog.close());
    photoDialog.addEventListener("click", event => {
        if (event.target === photoDialog) photoDialog.close();
    });

    photoInput.addEventListener("change", () => {
        if (photoInput.files.length > 0) {
            showPreview(photoInput.files[0]);
            photoDialog.close();
        }
    });

    if (deletePhoto) {
        deletePhoto.addEventListener("click", () => {
            removePhoto.checked = true;
            photoInput.value = "";
            if (previewUrl) {
                URL.revokeObjectURL(previewUrl);
                previewUrl = undefined;
            }
            image.removeAttribute("src");
            image.hidden = true;
            if (placeholder) placeholder.hidden = false;
            deletePhoto.hidden = true;
            photoDialog.close();
        });
    }

    const updatePrivacyChoice = () => {
        const isPublic = privacyToggle.checked;
        privacyIcon.className = isPublic ? "bi bi-unlock-fill" : "bi bi-lock-fill";
        privacyLabel.textContent = isPublic ? "Perfil público" : "Perfil privado";
        privacyHelp.textContent = isPublic
            ? "Otros usuarios pueden ver tu perfil y seguirte."
            : "Solo tú puedes ver tu perfil; otros usuarios no pueden seguirte.";
    };

    updatePrivacyChoice();
    privacyToggle.addEventListener("change", updatePrivacyChoice);

    const allergenInput = document.getElementById("profile-allergen-entry");
    const suggestions = document.getElementById("profile-allergen-suggestions");
    const chips = document.getElementById("profile-allergen-chips");
    const options = [...document.querySelectorAll("#profile-allergen-options [data-autocomplete-option]")]
        .map(option => ({ id: option.dataset.id, label: option.dataset.label }));

    const selectedIds = () => new Set([...chips.querySelectorAll("[data-chip-value]")].map(chip => chip.dataset.chipValue));
    const hideSuggestions = () => {
        suggestions.hidden = true;
        suggestions.replaceChildren();
        allergenInput.setAttribute("aria-expanded", "false");
    };

    const bindRemoveButton = chip => {
        const remove = chip.querySelector("button");
        if (!remove) return;
        remove.addEventListener("click", () => chip.remove());
    };

    chips.querySelectorAll("[data-chip-value]").forEach(bindRemoveButton);

    const addAllergen = allergen => {
        if (selectedIds().has(allergen.id)) return;
        const chip = document.createElement("span");
        chip.className = "edible-filter-chip";
        chip.dataset.chipValue = allergen.id;
        chip.append(document.createTextNode(allergen.label));

        const remove = document.createElement("button");
        remove.type = "button";
        remove.setAttribute("aria-label", `Quitar ${allergen.label}`);
        remove.textContent = "×";

        const value = document.createElement("input");
        value.type = "hidden";
        value.name = "Alergenos";
        value.value = allergen.id;
        chip.append(remove, value);
        chips.append(chip);
        bindRemoveButton(chip);
    };

    allergenInput.addEventListener("input", () => {
        const query = allergenInput.value.trim().toLocaleLowerCase("es");
        suggestions.replaceChildren();
        if (!query) {
            hideSuggestions();
            return;
        }

        const matches = options.filter(option =>
            option.label.toLocaleLowerCase("es").includes(query) && !selectedIds().has(option.id));
        if (!matches.length) {
            hideSuggestions();
            return;
        }

        matches.forEach(option => {
            const button = document.createElement("button");
            button.type = "button";
            button.className = "edible-filter-suggestion";
            button.setAttribute("role", "option");
            button.textContent = option.label;
            button.addEventListener("click", () => {
                addAllergen(option);
                allergenInput.value = "";
                hideSuggestions();
                allergenInput.focus();
            });
            suggestions.append(button);
        });
        suggestions.hidden = false;
        allergenInput.setAttribute("aria-expanded", "true");
    });

    allergenInput.addEventListener("keydown", event => {
        if (event.key === "Escape") hideSuggestions();
        if (event.key === "Enter" && !suggestions.hidden) {
            event.preventDefault();
            suggestions.querySelector("button")?.click();
        }
    });

    document.addEventListener("click", event => {
        if (!event.target.closest("#profile-allergen-autocomplete")) hideSuggestions();
    });

    window.addEventListener("pagehide", () => {
        if (previewUrl) URL.revokeObjectURL(previewUrl);
    }, { once: true });
})();
