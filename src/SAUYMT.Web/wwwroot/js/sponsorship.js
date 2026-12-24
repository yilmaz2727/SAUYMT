(() => {
    const board = document.querySelector('.sponsor-board'); if (!board) return;
    let moving = null;
    board.addEventListener('dragstart', event => {
        const card = event.target.closest('.sponsor-card'); if (!card) return;
        moving = card; event.dataTransfer.effectAllowed = 'move'; event.dataTransfer.setData('text/plain', card.dataset.id);
    });
    board.addEventListener('dragover', event => { if (moving && event.target.closest('.sponsor-column')) { event.preventDefault(); event.dataTransfer.dropEffect = 'move'; const bounds=board.getBoundingClientRect();if(event.clientX>bounds.right-50)board.scrollLeft+=18;else if(event.clientX<bounds.left+50)board.scrollLeft-=18; } });
    board.addEventListener('drop', async event => {
        const column = event.target.closest('.sponsor-column'); if (!column || !moving) return;
        event.preventDefault(); const card = moving; moving = null;
        const previous = card.closest('.sponsor-column'); if (column === previous) return;
        const nextSibling = card.nextSibling; const target = column.querySelector('.sponsor-cards');
        let explanation = ''; const status = Number(column.dataset.status);
        if (status === 8) { explanation = window.prompt('Olumsuz sonuçlanma nedeni:') ?? ''; if (!explanation.trim()) return; }
        target.append(card); card.setAttribute('aria-busy', 'true'); card.draggable = false;
        const message = document.getElementById('sponsor-board-message');
        try {
            const token = document.querySelector('#sponsor-board-token input[name="__RequestVerificationToken"]').value;
            const response = await fetch('/Sponsorship/Move', { method: 'POST', headers: { 'Content-Type': 'application/json', RequestVerificationToken: token }, body: JSON.stringify({ id: card.dataset.id, version: card.dataset.version, status, explanation }) });
            const data = response.headers.get('content-type')?.includes('application/json') ? await response.json() : null;
            if (!response.ok || !data?.ok) throw new Error(data?.error ?? 'Değişiklik kaydedilemedi. Yetkinizi kontrol edin veya sayfayı yenileyin.');
            card.dataset.version = data.version;
            for (const [element, change] of [[previous, -1], [column, 1]]) { const count = element.querySelector('[data-total]'); const value = Number(count.dataset.total) + change; count.dataset.total = value; count.textContent = String(value); }
            message.className = 'alert alert-success mx-4 mt-3'; message.textContent = 'Görüşme durumu güncellendi.'; message.hidden = false;
        } catch (error) {
            previous.querySelector('.sponsor-cards').insertBefore(card, nextSibling);
            message.className = 'alert alert-danger mx-4 mt-3'; message.textContent = error.message; message.hidden = false;
        } finally { card.removeAttribute('aria-busy'); card.draggable = true; }
    });
    board.addEventListener('dragend', () => { moving = null; });
})();
