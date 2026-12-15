(() => {
    const feedback = document.querySelector("[data-qty-feedback]");

    document.addEventListener("submit", async event => {
        const form = event.target.closest("form[data-qty-change]");
        if (!form) return;

        const stepper = form.closest(".pantry-stepper");
        const value = stepper?.querySelector("[data-qty-value]");
        const buttons = stepper ? [...stepper.querySelectorAll("button")] : [];
        if (!stepper || !value || !feedback) return;

        event.preventDefault();
        stepper.setAttribute("aria-busy", "true");
        buttons.forEach(button => button.disabled = true);

        try {
            const response = await fetch(form.action, {
                method: "POST",
                body: new FormData(form),
                headers: {
                    "Accept": "application/json",
                    "X-Requested-With": "XMLHttpRequest"
                },
                credentials: "same-origin"
            });

            if (!response.ok) {
                let message = "No se pudo actualizar la cantidad. Inténtalo de nuevo.";
                if (response.headers.get("content-type")?.includes("application/json")) {
                    const error = await response.json();
                    if (typeof error.message === "string" && error.message.trim()) {
                        message = error.message;
                    }
                }
                throw new Error(message);
            }

            const result = await response.json();
            if (!Number.isInteger(result.cantidad) || result.cantidad < 0) {
                throw new Error("La respuesta del servidor no contiene una cantidad válida.");
            }

            value.textContent = result.cantidad;
            feedback.className = "visually-hidden";
            feedback.setAttribute("role", "status");
            feedback.textContent = `Cantidad actualizada a ${result.cantidad}.`;
        } catch (error) {
            console.error("No se pudo actualizar la cantidad del ingrediente.", error);
            feedback.className = "alert alert-danger py-2 mb-3";
            feedback.setAttribute("role", "alert");
            feedback.textContent = error.message || "No se pudo actualizar la cantidad. Inténtalo de nuevo.";
        } finally {
            const cantidad = Number(value.textContent);
            const minimo = Number(stepper.dataset.qtyMin);
            stepper.querySelectorAll("form[data-qty-change]").forEach(changeForm => {
                const delta = Number(changeForm.querySelector('input[name="delta"]')?.value);
                const button = changeForm.querySelector("button");
                if (button) button.disabled = delta < 0 && cantidad <= minimo;
            });
            stepper.removeAttribute("aria-busy");
        }
    });
})();
