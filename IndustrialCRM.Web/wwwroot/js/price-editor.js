(() => {
    const form = document.querySelector('#price-editor');
    const save = form.querySelector('.quote-save button');
    const edits = new Set();
    form.addEventListener('input', event => {
        if (!event.target.matches('.sale-price, .publish')) return;
        const row = event.target.closest('tr');
        const amount = row.querySelector('.sale-price');
        if (amount.value.trim()) edits.add(row);
        else edits.delete(row);
        const publish = row.querySelector('.publish');
        if (publish && !amount.value.trim()) publish.checked = false;
        save.disabled = edits.size === 0;
        save.textContent = 'ذخیره تغییرات قیمت' + (edits.size ? ' (' + edits.size + ')' : '');
    });
    form.addEventListener('submit', event => {
        if (!edits.size) return event.preventDefault();
        for (const row of edits) {
            const amount = row.querySelector('.sale-price');
            const value = amount.value.trim().replace(/[۰-۹]/g, c => c.charCodeAt(0) - 1776)
                .replace(/[٠-٩]/g, c => c.charCodeAt(0) - 1632).replaceAll('٬', ',').replace('٫', '.');
            if (!/^(?:\d{1,3}(?:,\d{3})+|\d+)(?:\.\d{1,2})?$/.test(value) ||
                !(Number(value.replaceAll(',', '')) > 0) || Number(value.replaceAll(',', '')) >= 1e16) {
                event.preventDefault();
                const panel = row.closest('.tab-pane');
                bootstrap.Tab.getOrCreateInstance(document.querySelector('[aria-controls="' + panel.id + '"]')).show();
                panel.querySelector('input[type=search]').value = '';
                panel.querySelector('input[type=search]').dispatchEvent(new Event('input'));
                amount.focus();
                amount.setCustomValidity('قیمت مثبت با حداکثر دو رقم اعشار وارد کنید.');
                amount.reportValidity();
                amount.setCustomValidity('');
                return;
            }
        }
        form.elements.tab.value = form.querySelector('[role=tab].active').id.split('-')[0];
        save.disabled = true;
    });
    form.addEventListener('formdata', event => {
        let i = 0;
        for (const row of edits) {
            const prefix = 'changes[' + i++ + '].';
            event.formData.append(prefix + 'Id', row.dataset.id);
            event.formData.append(prefix + 'Version', row.dataset.version);
            event.formData.append(prefix + 'Amount', row.querySelector('.sale-price').value.trim());
            event.formData.append(prefix + 'Publish', row.querySelector('.publish')?.checked ? 'true' : 'false');
        }
    });
})();
