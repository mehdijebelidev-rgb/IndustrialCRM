(() => {
    const catalog = document.querySelector(".products-catalog-master-card");
    const buttons = catalog.querySelectorAll("[data-filter]");
    const cards = catalog.querySelectorAll(".product-card-col");
    const count = catalog.querySelector(".products-page-count span");
    const total = count.textContent;
    const empty = catalog.querySelector(".products-empty-state");
    const track = catalog.querySelector(".steel-track");
    const clear = catalog.querySelector(".steel-clear");
    const prices = catalog.querySelector("#steelPrices");
    const fields = prices?.querySelectorAll("input, select");
    const reset = prices?.querySelector(".mill-reset");
    let category = "all";

    function normalize(value) {
        return value.toLowerCase().replace(/[۰-۹٠-٩]/g, digit => digit.charCodeAt(0) % 16)
            .replace(/ي/g, "ی").replace(/ك/g, "ک").replace(/\u200c/g, " ").trim();
    }

    const mills = Array.from(prices?.querySelectorAll(".mill-card") ?? [], card => ({
        card, badge: card.querySelector(".mill-count"),
        rows: Array.from(card.querySelectorAll(".mill-row"), row => ({
            row, text: normalize(row.dataset.search), size: normalize(row.dataset.size || ""),
            numbers: normalize(row.dataset.search).replace(/٫/g, ".").match(/\d+(?:\.\d+)?/g) ?? []
        }))
    }));

    function filterPrices() {
        const { query, mill, size, grade } = Object.fromEntries(Array.from(fields, f => [f.name, f.value]));
        const terms = normalize(query).match(/[a-z]+\d+|\d+(?:[.٫]\d+)?|[^\s\d]+/g) ?? [];
        const label = n => prices.dataset.countTemplate.replace("#", n.toLocaleString(document.documentElement.lang));
        const searching = Boolean(terms.length || mill || size || grade);
        let visible = 0;
        for (const group of mills) {
            let hits = 0;
            for (const entry of group.rows) {
                const { row, text } = entry;
                const data = row.dataset;
                row.hidden = (category !== "all" && data.category !== category)
                    || (!!mill && group.card.dataset.mill !== mill)
                    || (!!size && data.size !== size) || (!!grade && data.grade !== grade)
                    || !terms.every(term => /^\d/.test(term)
                        ? (data.category === "rebar" ? entry.size.replace("٫", ".") === term.replace("٫", ".")
                            : entry.numbers.includes(term.replace("٫", ".")))
                        : text.includes(term));
                if (!row.hidden) hits++;
            }
            if (searching) {
                group.beforeSearch ??= group.card.open;
                if (hits) group.card.open = true;
            } else if (group.beforeSearch !== undefined) {
                group.card.open = group.beforeSearch;
                delete group.beforeSearch;
            }
            group.card.hidden = !hits;
            group.badge.textContent = label(hits);
            visible += hits;
        }
        reset.hidden = !Array.from(fields).some(field => field.value);
        prices.querySelector('[role="status"]').hidden = visible > 0;
        count.textContent = label(visible);
    }

    prices?.addEventListener("input", filterPrices);
    reset?.addEventListener("click", () => {
        for (const field of fields) field.value = "";
        filterPrices();
        fields[0].focus();
    });

    function applyFilter(selected) {
        category = selected?.dataset.filter ?? "all";
        for (const button of buttons) {
            const active = button === selected;
            button.classList.toggle("active", active);
            button.setAttribute("aria-pressed", String(active));
        }
        if (prices) {
            if (clear) clear.hidden = category === "all";
            filterPrices();
            return;
        }
        let hasResults = false;
        for (const card of cards) {
            const matches = category === "all" || card.dataset.subcategory === category;
            card.classList.toggle("d-none", !matches);
            if (matches) hasResults = true;
        }
        count.textContent = selected?.dataset.count ?? total;
        empty.hidden = hasResults;
    }

    for (const button of buttons) {
        button.addEventListener("click", () => {
            const reset = track && button.getAttribute("aria-pressed") === "true";
            applyFilter(reset ? null : button);
        });
    }

    if (!track) {
        if (prices) filterPrices();
        return;
    }
    const rebar = track.querySelector('[data-default="true"]');
    if (rebar && prices) applyFilter(rebar);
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
