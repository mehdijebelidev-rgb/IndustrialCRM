(() => {
    const modal = document.querySelector("#goods-delete");
    for (const button of document.querySelectorAll("[data-delete]")) {
        button.addEventListener("click", () => {
            modal.querySelector('[name="id"]').value = button.dataset.delete;
            modal.querySelector("strong").textContent = button.dataset.title;
            modal.showModal();
        });
    }
    document.querySelector("#goods-cancel").addEventListener("click", () => modal.close());

    const search = document.querySelector("#goods-search");
    if (!search) return;
    const state = document.querySelector("#goods-state");
    const rows = document.querySelectorAll(".goods-row");
    const normalize = s => s.toLowerCase().replace(/ي/g, "ی").replace(/ك/g, "ک")
        .replace(/[۰-۹٠-٩]/g, c => c.charCodeAt(0) % 16).replace(/\u200c/g, " ");
    function refresh() {
        const words = normalize(search.value).trim().split(/\s+/);
        let count = 0;
        for (const row of rows) {
            const text = normalize(row.dataset.query);
            row.hidden = (!!state.value && state.value !== row.dataset.state) || !words.every(w => text.includes(w));
            if (!row.hidden) count++;
        }
        document.querySelector("#goods-empty").hidden = count > 0;
    }
    search.addEventListener("input", refresh);
    state.addEventListener("change", refresh);
    refresh();
})();
