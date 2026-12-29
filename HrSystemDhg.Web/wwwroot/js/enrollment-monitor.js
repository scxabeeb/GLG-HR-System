(() => {
    const labels = {
        queued: 'Queued · waiting for terminal',
        'waiting-user': 'Capture requested · waiting at terminal',
        acknowledged: 'Terminal acknowledged · verify enrollment',
        failed: 'Enrollment request failed',
        expired: 'Enrollment request timed out'
    };
    const label = row => row.deletion ? ({ queued: 'Deletion queued · waiting for terminal', 'waiting-user': 'Deletion sent · awaiting terminal', acknowledged: 'Deletion acknowledged · check reader', failed: 'Deletion failed', expired: 'Deletion request timed out' }[row.stage] || row.stage) : (labels[row.stage] || row.stage);
    const text = (tag, value, className) => {
        const element = document.createElement(tag);
        element.textContent = value;
        if (className) element.className = className;
        return element;
    };
    document.querySelectorAll('[data-enrollment-monitor]').forEach(panel => {
        const summary = panel.querySelector('[data-enrollment-summary]');
        const items = panel.querySelector('[data-enrollment-items]');
        let busy = false, previous = '';
        async function update(force = false) {
            if (busy || document.hidden || !force && !panel.getClientRects().length) return;
            busy = true;
            const controller = new AbortController();
            const timeout = setTimeout(() => controller.abort(), 8000);
            try {
                const response = await fetch(panel.dataset.statusUrl, { credentials: 'same-origin', cache: 'no-store', signal: controller.signal, headers: { Accept: 'application/json' } });
                if (!response.ok || !response.headers.get('content-type')?.includes('application/json')) throw new Error('Unavailable');
                const rows = await response.json();
                const signature = JSON.stringify(rows.map(row => [row.id, row.stage, row.result]));
                if (signature !== previous) {
                    summary.textContent = rows.length ? 'Latest: ' + label(rows[0]) : 'No biometric requests yet. Select an employee and start enrollment.';
                    previous = signature;
                }
                items.replaceChildren(...rows.map((row, index) => {
                    const card = text('article', '', 'enrollment-request');
                    card.dataset.stage = row.stage;
                    card.append(text('strong', row.employee + ' · PIN ' + row.pin));
                    card.append(text('small', row.device + ' · ' + row.method));
                    card.append(text('span', label(row), 'enrollment-stage'));
                    if (row.stage === 'queued' || row.stage === 'waiting-user') {
                        card.append(text('p', row.deletion ? 'Wait for the terminal response. Do not start another enrollment until removal is confirmed on the reader.' : row.stage === 'queued'
                            ? 'Keep the terminal online and return it to the normal attendance screen.'
                            : 'Have the employee follow the reader prompts. The ERP cannot confirm whether its capture screen opened.'));
                        card.append(text('small', 'Request expires in ' + Math.floor(row.remaining / 60) + ':' + String(row.remaining % 60).padStart(2, '0')));
                    } else {
                        card.append(text('p', row.message));
                        if (row.stage === 'acknowledged' && !row.deletion) card.append(text('small', 'Finish capture, then make a normal verification scan. Acknowledgment alone does not prove a biometric was saved.'));
                    }
                    if (index === 0) card.classList.add('enrollment-latest');
                    return card;
                }));
            } catch {
                summary.textContent = 'Live status unavailable. Check your connection or sign in again, then refresh status. Existing requests are not resent.';
                previous = '';
            } finally { clearTimeout(timeout); busy = false; }
        }
        panel.querySelector('[data-enrollment-refresh]').addEventListener('click', () => update(true));
        document.addEventListener('visibilitychange', () => update());
        setInterval(() => update(), 5000);
        update();
    });
})();
