const industrialThemeKey = "industrialcrm.admin.theme";
const industrialRoot = document.documentElement;
if (localStorage.getItem(industrialThemeKey) === "dark") {
    industrialRoot.dataset.adminTheme = "dark";
}

document.addEventListener("DOMContentLoaded", () => {
    const themeButtons = document.querySelectorAll("[data-industrial-theme]");
    function applyTheme(theme) {
        industrialRoot.dataset.adminTheme = theme;
        themeButtons.forEach(button => button.setAttribute("aria-pressed", String(button.dataset.industrialTheme === theme)));
    }
    themeButtons.forEach(button => button.addEventListener("click", () => {
        applyTheme(button.dataset.industrialTheme);
        localStorage.setItem(industrialThemeKey, button.dataset.industrialTheme);
    }));
    applyTheme(industrialRoot.dataset.adminTheme ?? "light");

    const search = document.querySelector("[data-account-search]");
    if (!search) return;
    const role = document.querySelector("[data-account-role]");
    const status = document.querySelector("[data-account-status]");
    const count = document.querySelector("[data-account-count]");
    const empty = document.querySelector("[data-account-empty]");
    const rows = [...document.querySelectorAll("[data-account-row]")];
    const format = new Intl.NumberFormat("fa-IR");
    const normalize = value => value.trim().toLocaleLowerCase().replaceAll("ي", "ی").replaceAll("ك", "ک");
    function filterAccounts() {
        const query = normalize(search.value);
        let visible = 0;
        rows.forEach(row => {
            const account = row.dataset;
            row.hidden = !(normalize(account.name + " " + account.username).includes(query)
                && (!role.value || JSON.parse(account.roles).includes(role.value))
                && (!status.value || account.status === status.value));
            if (!row.hidden) visible++;
        });
        count.textContent = format.format(visible) + " نفر";
        empty.hidden = visible !== 0;
    }
    search.addEventListener("input", filterAccounts);
    role.addEventListener("change", filterAccounts);
    status.addEventListener("change", filterAccounts);
    filterAccounts();
});
