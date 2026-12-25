(() => {
    const catalog = document.querySelector(".products-catalog-master-card");
    const buttons = catalog.querySelectorAll("[data-filter]");
    const cards = catalog.querySelectorAll(".product-card-col");
    const count = catalog.querySelector(".products-page-count span");
    const total = count.textContent;
    const empty = catalog.querySelector(".products-empty-state");
    const track = catalog.querySelector(".steel-track");
    const clear = catalog.querySelector(".steel-clear");
    const prices = catalog.querySelector("#rebarPrices");

    function filterPrices() {
        const mill = prices.querySelector('[name="mill"]').value;
        const size = prices.querySelector('[name="size"]')?.value;
        let visible = 0;
        for (const row of prices.querySelectorAll("tbody tr")) {
            const matches = (!mill || row.dataset.mill === mill) && (!size || row.dataset.size === size);
            row.hidden = !matches;
            if (!row.hidden) visible++;
        }
        prices.querySelector('[role="status"]').hidden = visible > 0;
        count.textContent = prices.dataset.countTemplate.replace("#", visible.toLocaleString(document.documentElement.lang));
    }

    prices?.addEventListener("change", filterPrices);

    function applyFilter(selected) {
        const filter = selected?.dataset.filter ?? "all";
        const showPrices = selected?.getAttribute("aria-controls") === "rebarPrices";
        if (prices) {
            prices.hidden = !showPrices;
            if (!showPrices) {
                for (const select of prices.querySelectorAll("select")) select.value = "";
            }
        }
        for (const button of buttons) {
            const active = button === selected;
            button.classList.toggle("active", active);
            button.setAttribute("aria-pressed", String(active));
        }

        let hasResults = false;
        for (const card of cards) {
            const matches = !showPrices && (filter === "all" || card.dataset.subcategory === filter);
            card.classList.toggle("d-none", !matches);
            if (matches) hasResults = true;
        }
        if (showPrices) filterPrices();
        else count.textContent = selected?.dataset.count ?? total;
        empty.hidden = hasResults || showPrices;
        if (clear) clear.hidden = filter === "all";
    }

    for (const button of buttons) {
        button.addEventListener("click", () => {
            const reset = track && button.getAttribute("aria-pressed") === "true";
            applyFilter(reset ? null : button);
        });
    }

    if (!track) return;
    clear.addEventListener("click", () => applyFilter(null));
    const slider = track.closest(".steel-slider");
    const rail = track.querySelector(".steel-rail");
    const playback = catalog.querySelector(".steel-playback");
    const direction = getComputedStyle(track).direction === "rtl" ? 1 : -1;
    const reducedMotion = window.matchMedia("(prefers-reduced-motion: reduce)");
    let motion;
    let manual = false;
    let pending = 0;
    let timer;
    let touching = false;
    let hovered = slider.matches(":hover");

    function stride() {
        const [first, second] = rail.children;
        return Math.abs(second.getBoundingClientRect().left - first.getBoundingClientRect().left);
    }

    // Transfer the exact visual position to native scrolling before a swipe or keyboard navigation.
    function releaseTrack() {
        clearTimeout(timer);
        pending = 0;
        manual = false;
        if (motion) {
            const offset = rail.getBoundingClientRect().left - track.getBoundingClientRect().left;
            motion.cancel();
            motion = null;
            track.scrollLeft = -offset;
        }
        track.classList.remove("is-sliding");
    }

    function pause() {
        clearTimeout(timer);
        if (!manual) motion?.pause();
    }

    function resume() {
        clearTimeout(timer);
        if (manual || hovered || touching || document.hidden || slider.querySelector(":focus-visible") ||
            playback.getAttribute("aria-pressed") !== "true" || track.scrollWidth <= track.clientWidth) return;
        if (motion) motion.play();
        else move(1, false);
    }

    function resumeLater() {
        clearTimeout(timer);
        timer = setTimeout(resume, 1500);
    }

    function move(step, byUser) {
        clearTimeout(timer);
        if (manual) {
            pending += step;
            return;
        }
        const width = stride();
        if (!width || track.scrollWidth <= track.clientWidth) return;

        // A transform keeps fractional pixels and runs independently of native scroll snapping.
        let start = (rail.getBoundingClientRect().left - track.getBoundingClientRect().left) * direction;
        motion?.cancel();
        track.classList.add("is-sliding");
        track.scrollLeft = 0;
        while (start >= width - 0.5) {
            rail.append(rail.firstElementChild);
            start -= width;
        }
        if (step < 0 && start < 0.5) {
            rail.prepend(rail.lastElementChild);
            start += width;
        }
        const end = step > 0 ? width : 0;
        const speed = reducedMotion.matches ? 28 : 48;
        manual = byUser;
        motion = rail.animate([
            { transform: `translate3d(${direction * start}px, 0, 0)` },
            { transform: `translate3d(${direction * end}px, 0, 0)` }
        ], {
            duration: byUser ? 420 : Math.abs(end - start) * 1000 / speed,
            easing: byUser ? "ease-in-out" : "linear",
            fill: "both"
        });
        motion.onfinish = () => {
            if (step > 0) rail.append(rail.firstElementChild);
            motion.cancel();
            motion = null;
            manual = false;
            if (pending) {
                const next = Math.sign(pending);
                pending -= next;
                move(next, true);
            } else if (byUser) resumeLater();
            else resume();
        };
    }

    playback.hidden = false;
    playback.addEventListener("click", () => {
        const playing = playback.getAttribute("aria-pressed") === "true";
        playback.setAttribute("aria-pressed", String(!playing));
        if (playing) pause();
        else resume();
    });
    slider.addEventListener("pointerenter", event => {
        if (event.pointerType !== "mouse") return;
        hovered = true;
        pause();
    });
    slider.addEventListener("pointerleave", event => {
        if (event.pointerType !== "mouse") return;
        hovered = false;
        resume();
    });
    slider.addEventListener("focusin", event => {
        if (event.target.matches(":focus-visible")) releaseTrack();
    });
    slider.addEventListener("focusout", resumeLater);
    slider.addEventListener("touchstart", () => {
        touching = true;
        pause();
    }, { passive: true });
    for (const event of ["touchend", "touchcancel"]) {
        slider.addEventListener(event, () => {
            touching = false;
            resumeLater();
        });
    }
    for (const event of ["touchmove", "wheel", "keydown"]) {
        track.addEventListener(event, () => {
            releaseTrack();
            resumeLater();
        }, { passive: true });
    }
    document.addEventListener("visibilitychange", () => document.hidden ? pause() : resume());
    new ResizeObserver(() => {
        releaseTrack();
        resume();
    }).observe(track);
    for (const arrow of catalog.querySelectorAll(".steel-arrow")) {
        arrow.addEventListener("click", () => move(Number(arrow.dataset.step), true));
    }
    resume();
})();
