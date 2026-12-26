(() => {
    const filter = document.querySelector('#filter'), state = document.querySelector('#state');
    const rows = [...document.querySelectorAll('tr[data-status]')];
    const key = 'mapping:' + document.querySelector('[name=sourceId]').value;
    const normalize = s => s.toLowerCase().replaceAll('ي','ی').replaceAll('ك','ک')
        .replace(/[۰-۹]/g, c => c.charCodeAt(0) - 1776).replace(/[\s\u200c]/g, '');
    const update = () => {
        const words = filter.value.trim().split(/\s+/).map(normalize);
        let count = 0;
        for (const row of rows) {
            const data = normalize(row.dataset.key);
            row.hidden = (state.value && state.value !== row.dataset.status) || !words.every(w => data.includes(w));
            if (!row.hidden) count++;
        }
        document.querySelector('#total').textContent = count + ' ردیف';
        document.querySelector('.pricing-empty').hidden = count !== 0;
    };
    filter.value = sessionStorage.getItem(key + ':filter') || '';
    state.value = sessionStorage.getItem(key + ':state') || '';
    update();
    filter.addEventListener('input', update);
    state.addEventListener('change', update);
    const catalog = new Map([...document.querySelector('#catalog').options].map(o => [o.value, o.textContent]));
    document.addEventListener('input', event => {
        if (!event.target.matches('[name=code]')) return;
        const cell = event.target.closest('td');
        cell.querySelector('.selection').textContent = catalog.get(event.target.value) || '';
        cell.querySelector('[name=terms]').checked = false;
    });
    document.addEventListener('submit', event => {
        const ask = event.submitter?.dataset.ask;
        if (ask && !confirm(ask)) return event.preventDefault();
        sessionStorage.setItem(key + ':filter', filter.value);
        sessionStorage.setItem(key + ':state', state.value);
        sessionStorage.setItem(key + ':scroll', window.scrollY);
    });
    const pos = sessionStorage.getItem(key + ':scroll');
    if (pos) {
        window.scrollTo(0, Number(pos));
        sessionStorage.removeItem(key + ':scroll');
    }
})();
