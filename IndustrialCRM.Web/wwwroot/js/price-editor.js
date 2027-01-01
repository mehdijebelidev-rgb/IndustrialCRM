(() => {
    const form = document.querySelector('#price-editor');
    const save = form.querySelector('.quote-save button[type=submit]');
    const review = form.querySelector('[data-review]');
    const summary = form.querySelector('.quote-save [role=status]');
    const error = form.querySelector('#price-error');
    const edits = new Map();
    const tabs = new Map();
    const number = n => n.toLocaleString('fa-IR');
    const fields = ['tab', 'category', 'mill', 'q', 'page'];
    const filters = () => Object.fromEntries(fields.map(key => [key, form.elements[key].value]));
    let panel = form.querySelector('#pricing-panel');
    let displayed = filters();
    let request, timer, submitting = false;

    function describeEdits() {
        const shown = Array.from(panel.querySelectorAll('tr[data-id]')).filter(row => edits.has(row.dataset.id)).length;
        const hidden = edits.size - shown;
        summary.textContent = !edits.size ? 'فقط قیمت‌های واردشده ذخیره می‌شوند.'
            : hidden ? number(hidden) + ' تغییر خارج از این صفحه هم ذخیره می‌شود.'
            : 'همه تغییرات در همین صفحه هستند.';
        review.hidden = !hidden;
        review.disabled = !!request;
        save.disabled = !edits.size || !!request || submitting;
        save.textContent = edits.size ? 'ذخیره ' + number(edits.size) + ' تغییر' : 'ذخیره تغییرات قیمت';
    }

    function restoreEdits() {
        for (const row of panel.querySelectorAll('tr[data-id]')) {
            const draft = edits.get(row.dataset.id);
            if (!draft) continue;
            row.querySelector('.sale-price').value = draft.amount;
            const publish = row.querySelector('.publish');
            if (publish) publish.checked = draft.publish;
            row.classList.add('has-price-edit');
        }
    }

    function load(next, delay = 0, focusId = null, invalid = false) {
        clearTimeout(timer);
        request?.abort();
        const current = request = new AbortController();
        panel.setAttribute('aria-busy', 'true');
        error.hidden = true;
        form.elements.mill.disabled = next.category !== displayed.category;
        describeEdits();
        timer = setTimeout(async () => {
            try {
                const url = new URL(form.dataset.pricing, location.href);
                for (const [key, value] of Object.entries(next)) {
                    if (value) url.searchParams.set(key, value);
                }
                const response = await fetch(url, {
                    signal: current.signal, headers: { 'X-Requested-With': 'XMLHttpRequest' }
                });
                if (!response.ok || response.redirected) throw new Error();
                const template = document.createElement('template');
                template.innerHTML = await response.text();
                if (current.signal.aborted) return;
                const replacement = template.content.querySelector('#pricing-panel');
                if (!replacement) throw new Error();
                const focus = document.activeElement;
                const caret = focus.name === 'q' ? focus.selectionStart : null;
                const paged = displayed.page !== String(next.page) && displayed.tab === next.tab;
                tabs.set(displayed.tab, displayed);
                panel.replaceWith(replacement);
                panel = replacement;
                displayed = filters();
                url.searchParams.set('page', displayed.page);
                history.replaceState(null, '', url);
                restoreEdits();
                if (focus.name && fields.includes(focus.name)) {
                    form.elements[focus.name].focus({ preventScroll: true });
                    if (caret != null) form.elements.q.setSelectionRange(caret, caret);
                } else if (focus.matches('[data-tab]')) {
                    panel.querySelector('[aria-pressed=true]').focus({ preventScroll: true });
                }
                if (paged) panel.scrollIntoView({ block: 'start' });
                if (invalid) showInvalid(focusId);
                else if (focusId) panel.querySelector('tr[data-id="' + focusId + '"] .sale-price')?.focus();
            } catch {
                if (current.signal.aborted) return;
                for (const key of fields) form.elements[key].value = displayed[key];
                error.textContent = 'دریافت فهرست انجام نشد. تغییرات شما محفوظ است. دوباره تلاش کنید.';
                error.hidden = false;
            } finally {
                if (current === request) {
                    request = null;
                    panel.removeAttribute('aria-busy');
                    form.elements.mill.disabled = false;
                    describeEdits();
                }
            }
        }, delay);
    }

    form.addEventListener('click', event => {
        const button = event.target.closest('button[type=button]');
        if (!button) return;
        if (button === review) {
            const outside = Array.from(edits).find(([id]) => !panel.querySelector('tr[data-id="' + id + '"]'));
            if (outside) {
                const [id, draft] = outside;
                // Rotate through edits across three or more pages instead of alternating between two.
                edits.delete(id);
                edits.set(id, draft);
                load(draft.location, 0, id);
            }
            return;
        }
        const { tab, page } = button.dataset;
        if (tab && tab !== displayed.tab) load(tabs.get(tab) ?? { tab, page: 1 });
        if (page) load({ ...filters(), page });
        if (button.hasAttribute('data-reset')) load({ tab: displayed.tab, page: 1 });
    });
    form.addEventListener('change', event => {
        if (event.target.name === 'category') {
            form.elements.mill.value = '';
            load({ ...filters(), page: 1 });
        } else if (event.target.name === 'mill') load({ ...filters(), page: 1 });
    });
    form.addEventListener('keydown', event => {
        if (event.target.name === 'q' && event.key === 'Enter') event.preventDefault();
    });
    form.addEventListener('input', event => {
        if (event.target.name === 'q') return load({ ...filters(), page: 1 }, 280);
        if (!event.target.matches('.sale-price, .publish')) return;
        const row = event.target.closest('tr');
        const amount = row.querySelector('.sale-price').value.trim();
        const publish = row.querySelector('.publish');
        const id = row.dataset.id;
        if (amount) {
            // Keep the original timestamp even if the row was reloaded after a concurrent edit.
            edits.set(id, { version: edits.get(id)?.version ?? row.dataset.version,
                amount, publish: !!publish?.checked, location: displayed });
        } else {
            edits.delete(id);
            if (publish) publish.checked = false;
        }
        row.classList.toggle('has-price-edit', !!amount);
        describeEdits();
    });

    function showInvalid(id) {
        const input = panel.querySelector('tr[data-id="' + id + '"] .sale-price');
        if (!input) {
            error.textContent = 'کالای دارای قیمت نامعتبر در این صفحه یافت نشد.';
            error.hidden = false;
            return;
        }
        input.focus();
        input.setCustomValidity('قیمت مثبت با حداکثر دو رقم اعشار وارد کنید.');
        input.reportValidity();
        input.setCustomValidity('');
    }

    form.addEventListener('submit', event => {
        if (!edits.size || request || submitting) return event.preventDefault();
        for (const [id, draft] of edits) {
            const value = draft.amount.replace(/[۰-۹٠-٩]/g, c => c.charCodeAt(0) % 16)
                .replaceAll('٬', ',').replace('٫', '.');
            if (!/^(?:\d{1,3}(?:,\d{3})+|\d+)(?:\.\d{1,2})?$/.test(value) ||
                !(Number(value.replaceAll(',', '')) > 0) || Number(value.replaceAll(',', '')) >= 1e16) {
                event.preventDefault();
                if (panel.querySelector('tr[data-id="' + id + '"]')) showInvalid(id);
                else load(draft.location, 0, id, true);
                return;
            }
        }
        submitting = true;
        save.disabled = true;
    });
    form.addEventListener('formdata', event => {
        let i = 0;
        for (const [id, draft] of edits) {
            const prefix = 'changes[' + i++ + '].';
            event.formData.append(prefix + 'Id', id);
            event.formData.append(prefix + 'Version', draft.version);
            event.formData.append(prefix + 'Amount', draft.amount);
            event.formData.append(prefix + 'Publish', draft.publish ? 'true' : 'false');
        }
    });
    window.addEventListener('beforeunload', event => {
        if (!submitting && edits.size) event.preventDefault();
    });
})();
