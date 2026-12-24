(() => { try { const mode = localStorage.getItem('sauymt-theme'); if (mode === 'dark' || mode === 'light') document.documentElement.dataset.bsTheme = mode; } catch {} })();
