(() => {
    const root = document.documentElement;
    const themeSwitches = document.querySelectorAll("[data-theme-switch]");
    const savedTheme = localStorage.getItem("edible-theme");
    const initialTheme = savedTheme === "dark" ? "dark" : "light";

    const applyTheme = (theme) => {
        root.setAttribute("data-bs-theme", theme);
        const favicon = document.getElementById("edibleFavicon");
        if (favicon) {
            favicon.href = theme === "dark"
                ? favicon.dataset.darkHref
                : favicon.dataset.lightHref;
        }
        document.getElementById("edibleThemeColor")?.setAttribute(
            "content",
            theme === "dark" ? "#1a080a" : "#720026"
        );
        themeSwitches.forEach((themeSwitch) => {
            themeSwitch.checked = theme === "dark";
        });
    };

    applyTheme(initialTheme);

    themeSwitches.forEach((themeSwitch) => {
        themeSwitch.addEventListener("change", () => {
            const theme = themeSwitch.checked ? "dark" : "light";
            localStorage.setItem("edible-theme", theme);
            applyTheme(theme);
        });
    });

    document.querySelectorAll("[data-auto-dismiss]").forEach((message) => {
        const delay = Number(message.dataset.autoDismiss) || 5000;
        window.setTimeout(() => {
            message.classList.add("is-dismissing");
            window.setTimeout(() => message.remove(), 250);
        }, delay);
    });

    document.addEventListener("click", (event) => {
        const dismissButton = event.target.closest("[data-dismiss-notification]");
        if (!dismissButton) return;

        dismissButton.closest(".edible-notification")?.remove();
    });

    document.addEventListener("click", (event) => {
        const button = event.target.closest("[data-qty-minus], [data-qty-plus]");
        if (!button) return;

        const stepper = button.closest("[data-qty-stepper]");
        const input = stepper?.querySelector("input[type='number']");
        if (!input || input.disabled) return;

        const min = input.min === "" ? Number.NEGATIVE_INFINITY : Number(input.min);
        const max = input.max === "" ? Number.POSITIVE_INFINITY : Number(input.max);
        const step = input.step === "" || input.step === "any" ? 1 : Number(input.step);
        const current = input.value === ""
            ? (Number.isFinite(min) ? min : 0)
            : Number(input.value);
        const direction = button.matches("[data-qty-minus]") ? -1 : 1;
        const next = Math.min(max, Math.max(min, current + direction * step));

        if (!Number.isFinite(next) || next === current) return;
        input.value = String(next);
        input.dispatchEvent(new Event("input", { bubbles: true }));
        input.dispatchEvent(new Event("change", { bubbles: true }));
    });

    document.querySelectorAll(".dropdown-menu .form-check").forEach((themeControl) => {
        themeControl.addEventListener("click", (event) => event.stopPropagation());
    });

    document.querySelectorAll("[data-chef-required]").forEach((button) => {
        button.addEventListener("click", () => {
            const toastElement = document.getElementById("chef-required-toast");
            if (toastElement) {
                bootstrap.Toast.getOrCreateInstance(toastElement).show();
            }
        });
    });
})();
