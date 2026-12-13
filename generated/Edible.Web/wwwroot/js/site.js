(() => {
    const root = document.documentElement;
    const themeSwitches = document.querySelectorAll("[data-theme-switch]");
    const savedTheme = localStorage.getItem("edible-theme");
    const initialTheme = savedTheme === "dark" ? "dark" : "light";

    const applyTheme = (theme) => {
        root.setAttribute("data-bs-theme", theme);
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
