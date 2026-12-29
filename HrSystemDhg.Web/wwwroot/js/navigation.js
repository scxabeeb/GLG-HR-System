(() => {
    const sidebar = document.getElementById('workspace-nav');
    const groups = [...sidebar.querySelectorAll('details[data-menu]')];
    const expand = document.getElementById('expand-menus');
    const normalizePath = pathname => pathname.replace(/\/$/, '').replace(/\/(index)$/i, '').toLowerCase() || '/';
    const path = normalizePath(location.pathname);
    const params = new URLSearchParams(location.search);
    const defaults = {
        '/operations/tasks': { view: 'mine' },
        '/reports': { report: 'Employees' }
    };
    const valueFor = key => [...params].find(([name]) => name.toLowerCase() === key.toLowerCase())?.[1]
        ?? defaults[path]?.[key];
    const routes = (link, key) => (link.dataset[key] || '').split(' ').filter(Boolean).map(normalizePath);
    const matchesPrefix = prefix => path === prefix || path.startsWith(prefix + '/');

    function selectedLink(links) {
        const exact = links.filter(link => normalizePath(link.pathname) === path);
        return exact.find(link => link.search && [...new URLSearchParams(link.search)]
            .every(([key, value]) => valueFor(key)?.toLowerCase() === value.toLowerCase()))
            ?? exact.find(link => !link.search)
            ?? links.find(link => routes(link, 'routePrefix').some(matchesPrefix)
                && !routes(link, 'routeExclude').some(matchesPrefix));
    }

    function syncExpandButton() {
        const expanded = groups.every(group => group.open);
        expand.textContent = expanded ? 'Collapse all' : 'Expand all';
        expand.setAttribute('aria-label', expanded ? 'Collapse all menu groups' : 'Expand all menu groups');
    }

    const savedMenus = new Map(groups.map(group => {
        try { return [group, localStorage.getItem('dhg-menu-' + group.dataset.menu)]; } catch { return [group, null]; }
    }));
    groups.forEach(group => {
        const key = 'dhg-menu-' + group.dataset.menu;
        group.open = savedMenus.get(group) === 'open';
        const current = selectedLink([...group.querySelectorAll('a')]
            .filter(link => link.closest('details[data-menu]') === group));
        if (current) {
            current.setAttribute('aria-current', normalizePath(current.pathname) === path ? 'page' : 'location');
            for (let menu = group; menu; menu = menu.parentElement.closest('details[data-menu]')) {
                if (savedMenus.get(menu) !== 'closed') menu.open = true;
            }
        }
        group.addEventListener('toggle', () => {
            if (!document.getElementById('nav-search')?.value.trim()) {
                try { localStorage.setItem(key, group.open ? 'open' : 'closed'); } catch {}
            }
            syncExpandButton();
        });
    });
    if (expand && groups.length) {
        expand.addEventListener('click', () => {
            const open = !groups.every(group => group.open);
            groups.forEach(group => { group.open = open; try { localStorage.setItem('dhg-menu-' + group.dataset.menu, open ? 'open' : 'closed'); } catch {} });
            syncExpandButton();
        });
        syncExpandButton();
    }
    const hub = selectedLink([...sidebar.querySelectorAll('.nav-hubs a')]);
    if (hub) hub.setAttribute('aria-current', normalizePath(hub.pathname) === path ? 'page' : 'location');

    const toggle = document.querySelector('.menu-toggle');
    try { document.body.classList.toggle('nav-desktop-hidden', localStorage.getItem('dhg-sidebar-hidden') === 'true'); } catch {}
    function syncMenu() {
        const open = document.body.classList.contains('nav-open');
        const mobile = matchMedia('(max-width:760px)').matches;
        const visible = mobile ? open : !document.body.classList.contains('nav-desktop-hidden');
        document.querySelectorAll('.menu-toggle,[data-nav-toggle]').forEach(button => {
            button.setAttribute('aria-expanded', String(visible));
            const label = mobile ? visible ? 'Hide side menu' : 'Show side menu' : visible ? 'Collapse side menu' : 'Expand side menu';
            button.setAttribute('aria-label', label);
            if (button.hasAttribute('data-nav-toggle')) button.textContent = label;
        });
        sidebar.inert = mobile && !visible;
        const main = document.getElementById('main-content');
        if (main) main.inert = mobile && open;
    }
    window.toggleNavigation = () => {
        if (matchMedia('(max-width:760px)').matches) document.body.classList.toggle('nav-open');
        else {
            document.body.classList.toggle('nav-desktop-hidden');
            try { localStorage.setItem('dhg-sidebar-hidden', String(document.body.classList.contains('nav-desktop-hidden'))); } catch {}
        }
        syncMenu();
    };
    addEventListener('resize', syncMenu);
    syncMenu();
    sidebar.querySelectorAll('nav > details.nav-group > summary, .nav-hubs a').forEach(control => {
        const label = control.textContent.trim().replace(/\s+/g, ' ');
        control.setAttribute('title', label);
        control.setAttribute('aria-label', label);
    });
    sidebar.addEventListener('click', event => {
        const summary = event.target.closest('nav > details.nav-group > summary');
        if (!summary || matchMedia('(max-width:760px)').matches || !document.body.classList.contains('nav-desktop-hidden')) return;
        event.preventDefault();
        document.body.classList.remove('nav-desktop-hidden');
        try { localStorage.setItem('dhg-sidebar-hidden', 'false'); } catch {}
        summary.parentElement.open = true;
        syncMenu();
    });
    document.addEventListener('keydown', event => {
        if (event.key === 'Escape' && document.body.classList.contains('nav-open')) {
            window.toggleNavigation();
            toggle.focus();
        }
    });

    document.querySelectorAll('.civic-content table').forEach(table => {
        if (table.closest('.table-scroll')) return;
        const viewport = document.createElement('div');
        viewport.className = 'table-scroll';
        table.before(viewport);
        viewport.append(table);
    });
})();

// Search the existing accessible module groups without changing routes or permissions.
(() => {
    const input = document.getElementById('nav-search');
    const sidebar = document.getElementById('workspace-nav');
    if (!input || !sidebar) return;
    const roots = [...sidebar.querySelectorAll('nav > details.nav-group')];
    const hubs = [...sidebar.querySelectorAll('.nav-hubs a')];
    const message = document.getElementById('nav-no-results');
    let previous;
    input.addEventListener('input', () => {
        const query = input.value.trim().toLowerCase();
        if (query && !previous) previous = new Map([...sidebar.querySelectorAll('details[data-menu]')].map(group => [group, group.open]));
        [...roots, ...hubs].forEach(item => { item.hidden = !!query && !item.textContent.toLowerCase().includes(query); });
        if (query) roots.filter(item => !item.hidden).forEach(item => { item.open = true; item.querySelectorAll('details[data-menu]').forEach(child => { if (child.textContent.toLowerCase().includes(query)) child.open = true; }); });
        else if (previous) { previous.forEach((open, group) => { group.open = open; }); previous = undefined; }
        if (message) message.hidden = !query || [...roots, ...hubs].some(item => !item.hidden);
    });
})();
