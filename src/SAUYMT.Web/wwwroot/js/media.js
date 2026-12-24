(() => {const board=document.querySelector('[data-media-board]');if(!board)return;let card;
board.addEventListener('dragstart',e=>{card=e.target.closest('[data-media-card]');if(card)e.dataTransfer.setData('text/plain',card.querySelector('[name=id]').value);});
board.querySelectorAll('[data-stage]').forEach(column=>{column.addEventListener('dragover',e=>e.preventDefault());column.addEventListener('drop',e=>{e.preventDefault();if(!card)return;const form=card.querySelector('form');form.elements.next.value=column.dataset.stage;form.requestSubmit();});});})();
