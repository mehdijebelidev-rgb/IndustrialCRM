(() => {
    const controls = document.querySelector('.sa-controls');
    const slides = document.querySelectorAll('.sa-slide');
    let current = 0;
    controls.hidden = slides.length < 2;
    controls.querySelector('button').addEventListener('click', () => {
        slides[current].hidden = true;
        current = (current + 1) % slides.length;
        slides[current].hidden = false;
    });
    const form = document.getElementById('homeContactForm');
    const status = form.querySelector('output');
    const preview = form.querySelector('[readonly]');
    for (const link of document.querySelectorAll('[data-inquiry]')) {
        link.addEventListener('click', event => {
            if (event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
            const subject = form.querySelector('#contactSubject');
            if (!subject.value.trim() || subject.value === subject.dataset.suggested) {
                subject.value = link.dataset.inquiry;
                subject.dataset.suggested = subject.value;
                subject.dispatchEvent(new Event('input', { bubbles: true }));
            }
        });
    }
    form.addEventListener('input', () => {
        status.textContent = '';
        preview.hidden = true;
    });
    form.addEventListener('submit', async event => {
        event.preventDefault();
        const draft = Array.from(form.querySelectorAll('label'))
            .map(label => {
                const value = label.querySelector('input,textarea').value.trim();
                return value && label.textContent.trim() + ' - ' + value;
            }).filter(Boolean).join('\n');
        try {
            await navigator.clipboard.writeText(draft);
            status.textContent = status.dataset.copied;
        } catch {
            preview.hidden = false;
            preview.value = draft;
            preview.select();
        }
    });
})();
