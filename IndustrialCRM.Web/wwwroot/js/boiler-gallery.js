const boilerImage = document.getElementById('productMainImage');
const boilerLinks = document.querySelectorAll('.boiler-thumbs a');
if (boilerImage) {
    for (const link of boilerLinks) {
        link.addEventListener('click', event => {
            if (event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
            event.preventDefault();
            boilerImage.src = link.href;
            boilerImage.alt = link.querySelector('img').alt;
            for (const item of boilerLinks) item.setAttribute('aria-current', String(item === link));
        });
    }
}
