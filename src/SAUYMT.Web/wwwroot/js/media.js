(() => {
    const board = document.querySelector('[data-media-board]');
    if (!board) return;
    let moving = null;
    board.addEventListener('dragstart', event => {
        const card = event.target.closest('[data-media-card]');
        if (!card || card.getAttribute('aria-busy') === 'true') return;
        moving = card;
        event.dataTransfer.effectAllowed = 'move';
        event.dataTransfer.setData('text/plain', card.querySelector('[name=id]').value);
    });
    board.addEventListener('dragover', event => {
        if (!moving || !event.target.closest('[data-stage]')) return;
        event.preventDefault(); event.dataTransfer.dropEffect = 'move';
        const bounds = board.getBoundingClientRect();
        if (event.clientX > bounds.right - 50) board.scrollLeft += 18;
        else if (event.clientX < bounds.left + 50) board.scrollLeft -= 18;
    });
    board.addEventListener('drop', async event => {
        const target = event.target.closest('[data-stage]');
        if (!target || !moving) return;
        event.preventDefault();
        const card = moving; moving = null;
        const previous = card.closest('[data-stage]');
        if (previous === target) return;
        const nextSibling = card.nextSibling;
        const form = card.querySelector('form');
        const message = document.getElementById('media-board-message');
        target.append(card); card.draggable = false; card.setAttribute('aria-busy', 'true');
        try {
            const response = await fetch('/Media/Move', {
                method: 'POST', headers: {'Content-Type': 'application/json', RequestVerificationToken: form.elements.__RequestVerificationToken.value},
                body: JSON.stringify({id: form.elements.id.value, version: form.elements.version.value, next: Number(target.dataset.status)})
            });
            const data = response.headers.get('content-type')?.includes('application/json') ? await response.json() : null;
            if (!response.ok || !data?.ok) throw new Error(data?.error ?? 'Değişiklik kaydedilemedi. Yetkinizi kontrol edin veya sayfayı yenileyin.');
            form.elements.version.value = data.version;
            message.className = 'alert alert-success'; message.textContent = 'Medya talebinin durumu güncellendi.';
        } catch (error) {
            previous.insertBefore(card, nextSibling);
            message.className = 'alert alert-danger'; message.textContent = error.message;
        } finally {
            message.hidden = false; card.removeAttribute('aria-busy'); card.draggable = true;
        }
    });
    board.addEventListener('dragend', () => { moving = null; });
})();
