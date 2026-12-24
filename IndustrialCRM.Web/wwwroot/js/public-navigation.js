(() => {
    const nav = document.getElementById("sanayiMainNav");
    const header = nav.closest("header");
    const desktop = window.matchMedia("(min-width: 992px)");
    let activeButton = null;
    let closeTimer;

    new ResizeObserver(() => {
        header.style.setProperty("--sanayi-header-height", `${header.getBoundingClientRect().height}px`);
    }).observe(header);

    function setMenu(button) {
        clearTimeout(closeTimer);
        if (button === activeButton) return;
        activeButton?.setAttribute("aria-expanded", "false");
        activeButton = button;
        activeButton?.setAttribute("aria-expanded", "true");
    }

    for (const group of nav.querySelectorAll(".sanayi-dropdown")) {
        const button = group.querySelector("button");
        button.addEventListener("click", () => setMenu(button === activeButton ? null : button));

        group.addEventListener("pointerenter", event => {
            if (desktop.matches && event.pointerType === "mouse") {
                setMenu(button);
            }
        });

        group.addEventListener("pointerleave", event => {
            if (event.pointerType === "mouse" && desktop.matches && activeButton === button) {
                closeTimer = setTimeout(() => setMenu(null), 160);
            }
        });

        group.addEventListener("focusout", event => {
            if (activeButton === button && !group.contains(event.relatedTarget)) {
                setMenu(null);
            }
        });

        group.addEventListener("keydown", event => {
            if (event.key === "ArrowDown" || event.key === "ArrowUp") {
                event.preventDefault();
                setMenu(button);
                const links = Array.from(group.querySelectorAll("a"));
                const index = links.indexOf(event.target);
                const next = event.key === "ArrowDown" ? index + 1 : (index < 0 ? -1 : index - 1);
                links.at(next % links.length).focus();
            }
        });
    }

    document.addEventListener("keydown", event => {
        if (event.key === "Escape" && activeButton) {
            const button = activeButton;
            setMenu(null);
            if (button.parentElement.contains(event.target)) button.focus();
        }
    });

    document.addEventListener("pointerdown", event => {
        if (activeButton && !activeButton.parentElement.contains(event.target)) {
            setMenu(null);
        }
    });
    nav.addEventListener("hide.bs.offcanvas", () => setMenu(null));
    desktop.addEventListener("change", () => setMenu(null));
})();
