(() => {
    const element = document.getElementById('club-calendar');
    if (!element || !window.FullCalendar) return;
    const compact = element.dataset.compact === 'true';
    // Fixed +03:00 conversion is deliberate: Istanbul has no DST since 2016.
    // Core's named-zone UTC coercion would otherwise ignore offset-bearing strings.
    const shiftToIstanbulWallTime = value => {
        const instant = new Date(value); return new Date(instant.getTime() + 3 * 3600000).toISOString().replace('Z', '');
    };
    const calendar = new FullCalendar.Calendar(element, {
        locale: 'tr', timeZone: 'UTC', firstDay: 1, initialView: 'dayGridMonth',
        initialDate: shiftToIstanbulWallTime(new Date().toISOString()),
        now: () => shiftToIstanbulWallTime(new Date().toISOString()),
        height: 'auto', dayMaxEvents: compact ? 2 : 4, nowIndicator: true,
        headerToolbar: { left: 'prev,next today', center: 'title', right: compact ? '' : 'dayGridMonth,timeGridWeek,timeGridDay' },
        buttonIcons: false,
        buttonText: { prev: '‹', next: '›', today: 'Bugün', month: 'Ay', week: 'Hafta', day: 'Gün' },
        allDayText: 'Tüm gün', noEventsText: 'Kayıt bulunmuyor', moreLinkText: 'kayıt daha',
        eventTimeFormat: { hour: '2-digit', minute: '2-digit', hour12: false },
        events: async (info, success, failure) => {
            element.setAttribute('aria-busy', 'true');
            try {
                const params = new URLSearchParams({ start: info.startStr.replace('Z', '+03:00'), end: info.endStr.replace('Z', '+03:00') });
                if (element.dataset.termId) params.set('termId', element.dataset.termId);
                const response = await fetch(`/Home/CalendarData?${params}`, { headers: { Accept: 'application/json' } });
                if (!response.ok || !response.headers.get('content-type')?.includes('application/json')) throw new Error('calendar');
                const events = await response.json();
                success(events.map(event => ({ ...event, start: shiftToIstanbulWallTime(event.start), end: shiftToIstanbulWallTime(event.end) })));
                document.getElementById('calendar-error').hidden = true;
            } catch (error) { document.getElementById('calendar-error').hidden = false; failure(error); }
            finally { element.setAttribute('aria-busy', 'false'); }
        }
    });
    calendar.render();
})();
