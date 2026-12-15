(() => {
    const description = document.querySelector("[data-recipe-description]");
    const toggle = document.querySelector("[data-description-toggle]");
    if (!description || !toggle) return;

    let expanded = false;
    const updateDescription = () => {
        description.classList.remove("is-collapsed");
        const fullHeight = description.scrollHeight;
        description.classList.add("is-collapsed");
        const collapsedHeight = description.clientHeight;
        const overflows = fullHeight > collapsedHeight + 1;

        toggle.hidden = !overflows;
        description.classList.toggle("is-collapsed", overflows && !expanded);
        toggle.setAttribute("aria-expanded", String(!overflows || expanded));
        toggle.innerHTML = expanded
            ? 'Ver menos <i class="bi bi-chevron-up" aria-hidden="true"></i>'
            : 'Ver más <i class="bi bi-chevron-down" aria-hidden="true"></i>';
    };

    toggle.addEventListener("click", () => {
        expanded = !expanded;
        updateDescription();
    });

    window.addEventListener("resize", updateDescription, { passive: true });
    updateDescription();
})();
