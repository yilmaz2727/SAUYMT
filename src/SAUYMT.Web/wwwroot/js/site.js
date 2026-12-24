(() => {
    document.getElementById('theme-toggle')?.addEventListener('click', () => {
        const theme = document.documentElement.dataset.bsTheme === 'dark' ? 'light' : 'dark';
        document.documentElement.dataset.bsTheme = theme;
        try { localStorage.setItem('sauymt-theme', theme); } catch {}
    });
    document.getElementById('menu-toggle')?.addEventListener('click', event => {
        const open = document.body.classList.toggle('menu-open');
        event.currentTarget.setAttribute('aria-expanded', String(open));
    });
    const closeMenu = () => {
        document.body.classList.remove('menu-open');
        document.getElementById('menu-toggle')?.setAttribute('aria-expanded', 'false');
        document.getElementById('menu-toggle')?.focus();
    };
    document.getElementById('menu-close')?.addEventListener('click', closeMenu);
    document.getElementById('menu-backdrop')?.addEventListener('click', closeMenu);
    document.addEventListener('keydown', event => { if (event.key === 'Escape' && document.body.classList.contains('menu-open')) closeMenu(); });
    document.querySelectorAll('.auto-submit').forEach(select => select.addEventListener('change', () => select.form.requestSubmit()));
    document.querySelectorAll('.confirm-form').forEach(form => form.addEventListener('submit', event => { if (!window.confirm(form.dataset.confirm)) event.preventDefault(); }));
    document.querySelectorAll('form').forEach(form => form.addEventListener('submit', event => {
        if (event.defaultPrevented || !form.checkValidity()) return;
        // Preserve named submit-button values before disabling controls (e.g. approve/cancel).
        if (event.submitter?.name) { const value = document.createElement('input'); value.type = 'hidden'; value.name = event.submitter.name; value.value = event.submitter.value; form.append(value); }
        form.querySelectorAll('button[type="submit"], button:not([type])').forEach(button => { button.disabled = true; button.setAttribute('aria-busy', 'true'); });
    }));
    const refreshCount = async () => {
        try {
            const response = await fetch('/Notifications/Count', { headers: { Accept: 'application/json' } });
            if (!response.ok || !response.headers.get('content-type')?.includes('application/json')) return;
            const data = await response.json(); const badge = document.getElementById('notification-count');
            if (badge) { badge.hidden = data.count === 0; badge.textContent = data.count > 99 ? '99+' : String(data.count); }
        } catch {}
    };
    refreshCount();
    if (window.signalR) {
        const connection = new signalR.HubConnectionBuilder().withUrl('/hubs/notifications').withAutomaticReconnect().build();
        connection.on('NotificationsChanged', refreshCount);
        connection.start().catch(() => {});
    }
    setInterval(refreshCount, 60000);
})();
