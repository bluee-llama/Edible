(() => {
    document.querySelectorAll("[data-username-availability]").forEach(form => {
        const input = form.querySelector("[data-username-input]");
        const message = form.querySelector("[data-username-message]");
        const url = form.dataset.nameCheckUrl;
        if (!input || !message || !url) return;

        const excludingId = form.dataset.excludingId;
        let timer;
        let requestId = 0;
        let controller;

        const check = async () => {
            const name = input.value.trim();
            const currentRequest = ++requestId;
            if (controller) controller.abort();

            if (name.length < 2) {
                message.textContent = "";
                message.classList.remove("text-success", "text-danger");
                return;
            }

            controller = new AbortController();
            message.textContent = "Comprobando disponibilidad...";
            message.classList.remove("text-success", "text-danger");

            const query = new URLSearchParams({ name });
            if (excludingId) query.set("excludingId", excludingId);

            try {
                const response = await fetch(`${url}?${query.toString()}`, {
                    headers: { Accept: "application/json" },
                    signal: controller.signal
                });
                if (!response.ok) throw new Error(`Name availability check failed (${response.status}).`);
                const result = await response.json();
                if (currentRequest !== requestId) return;
                message.textContent = result.message;
                message.classList.toggle("text-success", result.available);
                message.classList.toggle("text-danger", !result.available);
            } catch (error) {
                if (error.name === "AbortError" || currentRequest !== requestId) return;
                message.textContent = "No se ha podido comprobar el nombre. Se validará al guardar.";
                message.classList.add("text-danger");
                console.error(error);
            }
        };

        input.addEventListener("input", () => {
            window.clearTimeout(timer);
            timer = window.setTimeout(check, 350);
        });
        input.addEventListener("blur", () => {
            window.clearTimeout(timer);
            check();
        });
    });
})();
