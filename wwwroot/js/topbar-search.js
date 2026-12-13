// Top-bar search: page jump list + deck search hand-off to the Lobby.
(function () {
    const topbar = document.querySelector('.top-navbar');
    if (!topbar || document.getElementById('jmSearch')) return;

    const PAGES = [
        { name: 'Home', href: '/pages/Home.html', keys: 'dashboard greeting daily challenge coins' },
        { name: 'Learn', href: '/pages/Learn.html', keys: 'lesson path modules study course' },
        { name: 'Progress', href: '/pages/Progress.html', keys: 'streak xp rank level coffee' },
        { name: 'Profile', href: '/pages/Profile.html', keys: 'account stats badges feed activity' },
        { name: 'Lobby', href: '/pages/Lobby.html', keys: 'decks play live quiz join host your decks' },
        { name: 'Shop', href: '/pages/Shop.html', keys: 'coins power ups potions hints repairs buy' },
        { name: 'Notifications', href: '/pages/Notifications.html', keys: 'bell activity messages alerts' },
        { name: 'Settings', href: '/pages/Settings.html', keys: 'account password username music sound delete' },
        { name: 'FAQ', href: '/pages/FAQ.html', keys: 'help questions support' }
    ];

    const form = document.createElement('form');
    form.className = 'jm-search';
    form.id = 'jmSearch';
    form.setAttribute('role', 'search');
    form.innerHTML = `
        <svg viewBox="0 0 24 24" aria-hidden="true">
            <circle cx="11" cy="11" r="7"></circle>
            <path d="M20 20l-4-4"></path>
        </svg>
        <input id="jmSearchInput" type="search" placeholder="Search decks, pages..."
               autocomplete="off" aria-label="Search decks and pages"
               aria-controls="jmSearchResults" aria-expanded="false">
        <kbd aria-hidden="true">/</kbd>
        <div class="jm-search-results" id="jmSearchResults" role="listbox" hidden></div>`;

    const firstIcon = topbar.querySelector('.icon-button');
    topbar.insertBefore(form, firstIcon || topbar.firstChild);

    const input = form.querySelector('input');
    const results = form.querySelector('.jm-search-results');

    function hideResults() {
        results.hidden = true;
        input.setAttribute('aria-expanded', 'false');
    }

    function addRow(href, label, hint, iconText) {
        const row = document.createElement('button');
        row.type = 'button';
        row.className = 'jm-search-result';
        row.setAttribute('role', 'option');
        row.dataset.href = href;

        const icon = document.createElement('span');
        icon.className = 'jm-search-result-icon';
        icon.textContent = iconText;
        const text = document.createElement('span');
        text.className = 'jm-search-result-label';
        text.textContent = label;
        row.append(icon, text);

        if (hint) {
            const small = document.createElement('small');
            small.textContent = hint;
            row.appendChild(small);
        }

        row.addEventListener('click', function () { location.href = href; });
        results.appendChild(row);
        return row;
    }

    function showResults() {
        const q = input.value.trim().toLowerCase();
        results.replaceChildren();

        if (!q) {
            hideResults();
            return;
        }

        const matches = PAGES
            .filter(p => (p.name + ' ' + p.keys).toLowerCase().includes(q))
            .slice(0, 5);

        matches.forEach(p => addRow(p.href, p.name, 'Page', '\u2192'));
        addRow('/pages/Lobby.html?q=' + encodeURIComponent(input.value.trim()),
            'Search decks for "' + input.value.trim() + '"', 'Lobby', '#');

        results.hidden = false;
        input.setAttribute('aria-expanded', 'true');
    }

    let activeIndex = -1;

    function setActive(i) {
        const rows = [...results.querySelectorAll('.jm-search-result')];
        if (!rows.length) return;
        activeIndex = (i + rows.length) % rows.length;
        rows.forEach((row, n) => row.classList.toggle('is-active', n === activeIndex));
    }

    input.addEventListener('input', function () {
        activeIndex = -1;
        showResults();
    });

    input.addEventListener('focus', function () {
        if (input.value.trim()) showResults();
    });

    input.addEventListener('keydown', function (e) {
        const rows = [...results.querySelectorAll('.jm-search-result')];
        if (e.key === 'ArrowDown' && rows.length) {
            e.preventDefault();
            setActive(activeIndex + 1);
        } else if (e.key === 'ArrowUp' && rows.length) {
            e.preventDefault();
            setActive(activeIndex - 1);
        } else if (e.key === 'Escape') {
            hideResults();
        } else if (e.key === 'Enter' && activeIndex >= 0 && rows[activeIndex]) {
            e.preventDefault();
            location.href = rows[activeIndex].dataset.href;
        }
    });

    form.addEventListener('submit', function (e) {
        e.preventDefault();
        const rows = [...results.querySelectorAll('.jm-search-result')];
        const target = rows[activeIndex] || rows[0];
        if (target) {
            location.href = target.dataset.href;
            return;
        }
        if (input.value.trim()) {
            location.href = '/pages/Lobby.html?q=' + encodeURIComponent(input.value.trim());
        }
    });

    document.addEventListener('click', function (e) {
        if (!form.contains(e.target)) hideResults();
    });

    document.addEventListener('keydown', function (e) {
        const tag = (document.activeElement && document.activeElement.tagName) || '';
        if (e.key === '/' && !/^(INPUT|TEXTAREA|SELECT)$/.test(tag)) {
            e.preventDefault();
            input.focus();
            input.select();
        }
    });
})();
