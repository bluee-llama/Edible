(() => {
    const page = document.getElementById("create-recipe-page");
    const form = document.getElementById("create-recipe-form");
    if (!page || !form) return;

    const ingredients = JSON.parse(page.dataset.ingredients || "[]");
    const ingredientSearch = document.getElementById("ingredient-search");
    const suggestions = document.getElementById("ingredient-suggestions");
    const ingredientList = document.getElementById("ingredient-list");
    const searchMessage = document.getElementById("ingredient-search-message");
    const stepsList = document.getElementById("recipe-steps");
    const mainScreen = document.getElementById("recipe-main-screen");
    const stepEditor = document.getElementById("step-editor");
    const stepName = document.getElementById("step-name");
    const stepDescription = document.getElementById("step-description");
    const stepImageMount = document.getElementById("step-image-mount");
    const stepImageError = document.getElementById("step-image-error");
    const clearStepImageButton = document.getElementById("step-image-clear");
    const stepImagePrompt = document.getElementById("step-image-prompt");
    const editorError = document.getElementById("step-editor-error");
    const saveStepButton = document.getElementById("step-save");
    const deleteStepButton = document.getElementById("step-delete");
    const stepImageHint = document.querySelector(".create-recipe-step-photo-hint");
    const stepImagePreview = document.createElement("img");
    const maxFileSize = Number(page.dataset.maxFileSize) || 5242880;
    let activeCard = null;
    let activeFileInput = null;
    let pendingRemoveStepImage = false;
    let objectUrls = new WeakMap();

    stepImagePreview.className = "create-recipe-step-preview";
    stepImagePreview.alt = "Vista previa de la foto del paso";
    stepImagePreview.hidden = true;
    document.getElementById("step-image-drop").prepend(stepImagePreview);

    const normalized = value => value.trim().toLocaleLowerCase("es");
    const validImage = file => {
        if (!file) return "";
        if (!["image/jpeg", "image/png"].includes(file.type)) return "El archivo debe ser una imagen JPG o PNG.";
        if (file.size > maxFileSize) return "La imagen no puede superar los 5 MB.";
        return "";
    };

    const renumberIngredients = () => {
        ingredientList.querySelectorAll("[data-ingredient-row]").forEach((row, index) => {
            const rowId = row.querySelector("[data-line-id]");
            const hidden = row.querySelector("[data-ingredient-id]");
            const quantity = row.querySelector("[data-ingredient-quantity]");
            const unit = row.querySelector("[data-ingredient-unit]");
            rowId.name = `Lineas[${index}].Id`;
            hidden.name = `Lineas[${index}].IngredienteCatalogoId`;
            quantity.name = `Lineas[${index}].CantidadNecesaria`;
            unit.name = `Lineas[${index}].UnidadMedida`;
            quantity.id = `ingredient-quantity-${index}`;
            unit.id = `ingredient-unit-${index}`;
        });
    };

    const createIngredientRow = ingredient => {
        const row = document.createElement("div");
        row.className = "create-recipe-ingredient-row";
        row.dataset.ingredientRow = "";

        const remove = document.createElement("button");
        remove.type = "button";
        remove.className = "create-recipe-remove-ingredient";
        remove.dataset.removeIngredient = "";
        remove.setAttribute("aria-label", `Eliminar ${ingredient.name}`);
        remove.innerHTML = '<i class="bi bi-x-lg" aria-hidden="true"></i>';

        const hidden = document.createElement("input");
        hidden.type = "hidden";
        hidden.dataset.ingredientId = "";
        hidden.value = ingredient.id;

        const rowId = document.createElement("input");
        rowId.type = "hidden";
        rowId.dataset.lineId = "";
        rowId.value = "0";

        const name = document.createElement("span");
        name.className = "create-recipe-ingredient-name";
        name.textContent = ingredient.name;

        const quantity = document.createElement("input");
        quantity.type = "number";
        quantity.min = "1";
        quantity.max = "100000";
        quantity.value = ingredient.unit === "ud" ? "1" : "100";
        quantity.className = "create-recipe-quantity";
        quantity.dataset.ingredientQuantity = "";
        quantity.setAttribute("aria-label", `Cantidad de ${ingredient.name}`);

        const quantityStepper = document.createElement("div");
        quantityStepper.className = "edible-number-stepper create-recipe-ingredient-stepper";
        quantityStepper.dataset.qtyStepper = "";
        quantityStepper.innerHTML = '<button type="button" data-qty-minus aria-label="Restar una unidad"><i class="bi bi-dash-lg" aria-hidden="true"></i></button><button type="button" data-qty-plus aria-label="Sumar una unidad"><i class="bi bi-plus-lg" aria-hidden="true"></i></button>';
        quantityStepper.insertBefore(quantity, quantityStepper.lastElementChild);

        const unitLabel = document.createElement("span");
        unitLabel.className = "create-recipe-unit";
        unitLabel.dataset.unitLabel = "";
        unitLabel.textContent = ingredient.unit;
        unitLabel.setAttribute("aria-label", `Unidad de ${ingredient.name}`);

        const unit = document.createElement("input");
        unit.type = "hidden";
        unit.dataset.ingredientUnit = "";
        unit.value = ingredient.unit;

        row.append(remove, rowId, hidden, name, quantityStepper, unitLabel, unit);
        ingredientList.append(row);
        renumberIngredients();
    };

    const hideSuggestions = () => {
        suggestions.hidden = true;
        suggestions.replaceChildren();
    };

    const showSuggestions = () => {
        const query = normalized(ingredientSearch.value);
        if (!query) {
            hideSuggestions();
            searchMessage.textContent = "Escribe para buscar en el catálogo de ingredientes.";
            return;
        }

        const existingIds = new Set(
            [...ingredientList.querySelectorAll("[data-ingredient-row] [data-ingredient-id]")]
                .map(input => input.value)
        );
        const matches = ingredients
            .filter(item => normalized(item.name).includes(query) && !existingIds.has(item.id))
            .slice(0, 8);
        suggestions.replaceChildren();
        suggestions.hidden = matches.length === 0;
        searchMessage.textContent = matches.length ? "Selecciona un ingrediente para añadirlo." : "No se encontraron ingredientes disponibles.";

        matches.forEach(ingredient => {
            const option = document.createElement("button");
            option.type = "button";
            option.className = "create-recipe-suggestion";
            option.setAttribute("role", "option");
            option.textContent = ingredient.name;
            option.addEventListener("click", () => {
                createIngredientRow(ingredient);
                ingredientSearch.value = "";
                hideSuggestions();
                searchMessage.textContent = `${ingredient.name} añadido.`;
                ingredientSearch.focus();
            });
            suggestions.append(option);
        });
    };

    ingredientSearch.addEventListener("input", showSuggestions);
    ingredientSearch.addEventListener("keydown", event => {
        if (event.key === "Escape") hideSuggestions();
        if (event.key === "Enter" && !suggestions.hidden) {
            const first = suggestions.querySelector("button");
            if (first) {
                event.preventDefault();
                first.click();
            }
        }
    });
    document.addEventListener("click", event => {
        if (!event.target.closest(".create-recipe-ingredient-search")) hideSuggestions();
    });
    ingredientList.addEventListener("click", event => {
        const button = event.target.closest("[data-remove-ingredient]");
        if (!button) return;
        button.closest("[data-ingredient-row]").remove();
        renumberIngredients();
    });
    renumberIngredients();

    const revokePreview = image => {
        const url = objectUrls.get(image);
        if (url) URL.revokeObjectURL(url);
        objectUrls.delete(image);
        image.removeAttribute("src");
        image.hidden = true;
    };

    document.querySelectorAll("[data-recipe-photo-slot]").forEach(slot => {
        const input = slot.querySelector("[data-recipe-photo-input]");
        const preview = slot.querySelector(".create-recipe-photo-preview");
        const prompt = slot.querySelector(".create-recipe-photo-prompt");
        const remove = slot.querySelector("[data-delete-recipe-photo]");
        const validation = slot.querySelector("[data-photo-validation]");
        const deleteExisting = slot.querySelector("[data-delete-existing-photo]");
        const existingSrc = slot.dataset.existingSrc;

        const restoreExistingPhoto = () => {
            if (existingSrc && deleteExisting.value !== "true") {
                preview.src = existingSrc;
                preview.hidden = false;
                prompt.hidden = true;
                remove.hidden = false;
                return;
            }
            revokePreview(preview);
            prompt.hidden = false;
            remove.hidden = true;
        };

        restoreExistingPhoto();

        input.addEventListener("change", () => {
            validation.textContent = "";
            const file = input.files[0];
            const error = validImage(file);
            if (error) {
                input.value = "";
                validation.textContent = error;
                restoreExistingPhoto();
                return;
            }
            if (!file) return;
            deleteExisting.value = "false";
            revokePreview(preview);
            const url = URL.createObjectURL(file);
            objectUrls.set(preview, url);
            preview.src = url;
            preview.hidden = false;
            prompt.hidden = true;
            remove.hidden = false;
        });

        remove.addEventListener("click", () => {
            input.value = "";
            validation.textContent = "";
            deleteExisting.value = existingSrc ? "true" : "false";
            revokePreview(preview);
            prompt.hidden = false;
            remove.hidden = true;
            input.focus();
        });
    });

    const updateStepNames = () => {
        [...stepsList.querySelectorAll("[data-step-card]")].forEach((card, index) => {
            card.querySelector("[data-step-number]").textContent = String(index + 1);
            card.querySelector("[data-step-id]").name = `Pasos[${index}].Id`;
            card.querySelector("[data-step-name]").name = `Pasos[${index}].Nombre`;
            card.querySelector("[data-step-description-value]").name = `Pasos[${index}].Descripcion`;
            card.querySelector("[data-step-order]").name = `Pasos[${index}].Orden`;
            card.querySelector("[data-step-delete-image]").name = `Pasos[${index}].EliminarImagen`;
            card.querySelector("[data-step-order]").value = String(index + 1);
            card.querySelector("[data-step-image]").name = `Pasos[${index}].ImagenUpload`;
        });
    };

    const updateStepPreview = () => {
        if (!activeFileInput || !activeFileInput.files.length) {
            revokePreview(stepImagePreview);
            const existingSrc = activeCard?.dataset.stepImageSrc;
            if (existingSrc && !pendingRemoveStepImage) {
                stepImagePreview.src = existingSrc;
                stepImagePreview.hidden = false;
                stepImagePrompt.hidden = true;
                stepImageHint.hidden = true;
                clearStepImageButton.hidden = false;
            } else {
                stepImagePrompt.hidden = false;
                stepImageHint.hidden = false;
                clearStepImageButton.hidden = true;
            }
            return;
        }
        const file = activeFileInput.files[0];
        const error = validImage(file);
        stepImageError.textContent = error;
        if (error) {
            activeFileInput.value = "";
            revokePreview(stepImagePreview);
            updateStepPreview();
            return;
        }
        pendingRemoveStepImage = false;
        revokePreview(stepImagePreview);
        const url = URL.createObjectURL(file);
        objectUrls.set(stepImagePreview, url);
        stepImagePreview.src = url;
        stepImagePreview.hidden = false;
        stepImagePrompt.hidden = true;
        stepImageHint.hidden = true;
        clearStepImageButton.hidden = false;
    };

    const openStepEditor = card => {
        activeCard = card;
        pendingRemoveStepImage = card
            ? card.querySelector("[data-step-delete-image]").value === "true"
            : false;
        editorError.hidden = true;
        editorError.textContent = "";
        stepImageError.textContent = "";
        if (card) {
            stepName.value = card.querySelector("[data-step-name]").value;
            stepDescription.value = card.querySelector("[data-step-description-value]").value;
            activeFileInput = card.querySelector("[data-step-image]");
            document.getElementById("step-editor-title").textContent = "Editar paso";
            saveStepButton.textContent = "Guardar cambios";
            deleteStepButton.hidden = false;
        } else {
            stepName.value = "";
            stepDescription.value = "";
            activeFileInput = document.createElement("input");
            activeFileInput.type = "file";
            activeFileInput.accept = "image/png,image/jpeg";
            activeFileInput.className = "create-recipe-file-input";
            activeFileInput.dataset.stepImage = "";
            activeFileInput.setAttribute("aria-label", "Seleccionar foto del paso");
            document.getElementById("step-editor-title").textContent = "Añadir paso";
            saveStepButton.textContent = "Añadir paso";
            deleteStepButton.hidden = true;
        }
        stepImageMount.replaceChildren(activeFileInput);
        activeFileInput.setAttribute("aria-label", "Seleccionar o reemplazar foto del paso");
        activeFileInput.onchange = updateStepPreview;
        updateStepPreview();
        mainScreen.hidden = true;
        stepEditor.hidden = false;
        stepName.focus();
    };

    const closeStepEditor = () => {
        if (activeCard && activeCard.isConnected && activeFileInput) {
            activeCard.querySelector("[data-step-file-holder]").append(activeFileInput);
        } else if (activeFileInput && !activeFileInput.closest("[data-step-file-holder]")) {
            activeFileInput.remove();
        }
        activeFileInput = null;
        activeCard = null;
        pendingRemoveStepImage = false;
        mainScreen.hidden = false;
        stepEditor.hidden = true;
        editorError.hidden = true;
        stepImageError.textContent = "";
        revokePreview(stepImagePreview);
        stepImageHint.hidden = false;
    };

    const createStepCard = (title, description, fileInput) => {
        const card = document.createElement("article");
        card.className = "create-recipe-step";
        card.dataset.stepCard = "";
        card.innerHTML = `
            <button type="button" class="create-recipe-drag-handle" data-step-drag aria-label="Mover paso" title="Arrastra para cambiar el orden"><i class="bi bi-grip-vertical" aria-hidden="true"></i></button>
            <span class="create-recipe-step-number" data-step-number></span>
            <div class="create-recipe-step-summary"><strong data-step-title></strong><span data-step-description></span></div>
            <div class="create-recipe-step-file-holder" data-step-file-holder></div>
            <button type="button" class="create-recipe-edit-step" data-edit-step aria-label="Editar paso"><i class="bi bi-pencil" aria-hidden="true"></i></button>
            <button type="button" class="create-recipe-remove-step" data-remove-step aria-label="Eliminar paso"><i class="bi bi-trash3" aria-hidden="true"></i></button>
            <div class="create-recipe-step-fields" hidden>
                <input type="hidden" data-step-id value="0">
                <input type="hidden" data-step-name>
                <input type="hidden" data-step-description-value>
                <input type="hidden" data-step-order>
                <input type="hidden" data-step-delete-image value="false">
            </div>`;
        card.querySelector("[data-step-title]").textContent = title;
        card.querySelector("[data-step-description]").textContent = description;
        card.querySelector("[data-step-name]").value = title;
        card.querySelector("[data-step-description-value]").value = description;
        card.querySelector("[data-step-file-holder]").append(fileInput);
        stepsList.append(card);
        updateStepNames();
        return card;
    };

    document.getElementById("add-step").addEventListener("click", () => openStepEditor(null));
    document.getElementById("step-editor-back").addEventListener("click", () => closeStepEditor());
    document.getElementById("step-editor-cancel").addEventListener("click", () => closeStepEditor());
    clearStepImageButton.addEventListener("click", () => {
        if (!activeFileInput) return;
        pendingRemoveStepImage = Boolean(activeCard?.dataset.stepImageSrc);
        activeFileInput.value = "";
        stepImageError.textContent = "";
        updateStepPreview();
    });
    stepsList.addEventListener("click", event => {
        const edit = event.target.closest("[data-edit-step]");
        const remove = event.target.closest("[data-remove-step]");
        if (edit) openStepEditor(edit.closest("[data-step-card]"));
        if (remove) {
            remove.closest("[data-step-card]").remove();
            updateStepNames();
        }
    });
    saveStepButton.addEventListener("click", () => {
        const title = stepName.value.trim();
        const description = stepDescription.value.trim();
        if (!title || !description) {
            editorError.textContent = "Completa el título y la descripción del paso.";
            editorError.hidden = false;
            return;
        }
        const fileError = validImage(activeFileInput.files[0]);
        if (fileError) {
            stepImageError.textContent = fileError;
            return;
        }
        if (activeCard) {
            activeCard.querySelector("[data-step-title]").textContent = title;
            activeCard.querySelector("[data-step-description]").textContent = description;
            activeCard.querySelector("[data-step-name]").value = title;
            activeCard.querySelector("[data-step-description-value]").value = description;
            activeCard.querySelector("[data-step-delete-image]").value = String(pendingRemoveStepImage);
            activeCard.dataset.removeExistingImage = String(pendingRemoveStepImage);
            activeCard.querySelector("[data-step-file-holder]").append(activeFileInput);
            updateStepNames();
        } else {
            createStepCard(title, description, activeFileInput);
        }
        closeStepEditor();
    });
    deleteStepButton.addEventListener("click", () => {
        if (!activeCard) return;
        activeCard.remove();
        updateStepNames();
        closeStepEditor();
    });

    let pointerDrag = null;
    stepsList.addEventListener("pointerdown", event => {
        const handle = event.target.closest("[data-step-drag]");
        if (!handle || event.button !== 0) return;
        pointerDrag = { card: handle.closest("[data-step-card]"), pointerId: event.pointerId, startY: event.clientY, moved: false };
        event.preventDefault();
        handle.setPointerCapture(event.pointerId);
        handle.focus();
    });
    stepsList.addEventListener("pointermove", event => {
        if (!pointerDrag || pointerDrag.pointerId !== event.pointerId) return;
        if (!pointerDrag.moved && Math.abs(event.clientY - pointerDrag.startY) < 5) return;
        pointerDrag.moved = true;
        event.preventDefault();
        pointerDrag.card.classList.add("is-dragging");
        const target = document.elementFromPoint(event.clientX, event.clientY)?.closest("[data-step-card]");
        if (!target || target === pointerDrag.card) return;
        const rect = target.getBoundingClientRect();
        stepsList.insertBefore(pointerDrag.card, event.clientY < rect.top + rect.height / 2 ? target : target.nextSibling);
    });
    const finishPointerDrag = event => {
        if (!pointerDrag || pointerDrag.pointerId !== event.pointerId) return;
        pointerDrag.card.classList.remove("is-dragging");
        if (pointerDrag.moved) updateStepNames();
        pointerDrag = null;
    };
    stepsList.addEventListener("pointerup", finishPointerDrag);
    stepsList.addEventListener("pointercancel", finishPointerDrag);
    stepsList.addEventListener("keydown", event => {
        const handle = event.target.closest("[data-step-drag]");
        if (!handle || !["ArrowUp", "ArrowDown"].includes(event.key)) return;
        event.preventDefault();
        const card = handle.closest("[data-step-card]");
        if (event.key === "ArrowUp" && card.previousElementSibling) stepsList.insertBefore(card, card.previousElementSibling);
        if (event.key === "ArrowDown" && card.nextElementSibling) stepsList.insertBefore(card.nextElementSibling, card);
        updateStepNames();
    });

    const difficultyInput = document.getElementById("recipe-difficulty");
    const difficultyLabel = document.getElementById("difficulty-label");
    const difficultyNames = ["Fácil", "Medio", "Difícil"];
    const difficultyButtons = [...document.querySelectorAll("[data-difficulty]")];
    const setDifficulty = (level, animate = false) => {
        const selectedLevel = Math.min(difficultyButtons.length, Math.max(1, Number(level) || 1));
        difficultyInput.value = String(selectedLevel);
        difficultyLabel.textContent = difficultyNames[selectedLevel - 1];
        difficultyButtons.forEach(button => {
            const selected = Number(button.dataset.difficulty) <= selectedLevel;
            button.setAttribute("aria-checked", Number(button.dataset.difficulty) === selectedLevel ? "true" : "false");
            button.classList.toggle("is-selected", selected);
            button.classList.remove("is-animating");
        });
        if (animate) {
            void difficultyButtons[0].offsetWidth;
            difficultyButtons.slice(0, selectedLevel).forEach(button => button.classList.add("is-animating"));
        }
    };
    difficultyButtons.forEach(button => {
        button.addEventListener("click", () => {
            setDifficulty(Number(button.dataset.difficulty), true);
        });
    });
    setDifficulty(Number(difficultyInput.value) || 1);

    form.addEventListener("submit", event => {
        if (!stepEditor.hidden) {
            event.preventDefault();
            saveStepButton.click();
            return;
        }
        if (!stepsList.querySelector("[data-step-card]")) {
            event.preventDefault();
            openStepEditor(null);
            editorError.textContent = "Añade al menos un paso antes de publicar.";
            editorError.hidden = false;
            return;
        }
        let invalidFile = false;
        document.querySelectorAll("[data-recipe-photo-input], [data-step-image]").forEach(input => {
            const error = validImage(input.files[0]);
            if (!error) return;
            invalidFile = true;
            const slot = input.closest("[data-recipe-photo-slot]");
            if (slot) slot.querySelector("[data-photo-validation]").textContent = error;
        });
        if (invalidFile) {
            event.preventDefault();
            document.querySelector(".field-validation:not(:empty)")?.scrollIntoView({ behavior: "smooth", block: "center" });
            return;
        }
        updateStepNames();
        renumberIngredients();
    });

    updateStepNames();
})();
