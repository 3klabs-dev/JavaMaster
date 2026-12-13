// Profile Dropdown functionality
(function () {
    const profileButton = document.getElementById('profileButton');
    const dropdownMenu = document.getElementById('dropdownMenu');
    if (!profileButton || !dropdownMenu) return;   // page without the top bar

    const dropdownIcon = profileButton.querySelector('.dropdown-icon');

    profileButton.setAttribute('aria-haspopup', 'true');
    profileButton.setAttribute('aria-expanded', 'false');

    function setOpen(open) {
        dropdownMenu.classList.toggle('active', open);
        if (dropdownIcon) dropdownIcon.classList.toggle('rotated', open);
        profileButton.setAttribute('aria-expanded', String(open));
    }

    profileButton.addEventListener('click', function (e) {
        e.stopPropagation();
        setOpen(!dropdownMenu.classList.contains('active'));
    });

    // Close when clicking anywhere outside the button/menu
    document.addEventListener('click', function (e) {
        if (!e.target.closest('.profile-button') && !e.target.closest('.dropdown-menu')) {
            setOpen(false);
        }
    });

    // Close with the Escape key
    document.addEventListener('keydown', function (e) {
        if (e.key === 'Escape' && dropdownMenu.classList.contains('active')) {
            setOpen(false);
            profileButton.focus();
        }
    });

    // Close after choosing an item (helps when the page doesn't fully reload)
    dropdownMenu.querySelectorAll('.dropdown-item').forEach(function (item) {
        item.addEventListener('click', function () { setOpen(false); });
    });

    // Close when coming back with the Back button (page restored from cache)
    window.addEventListener('pageshow', function (e) {
        if (e.persisted) setOpen(false);
    });

    // Logout: ask first, then end the server session and clear the browser copy.
    const logoutBtn = document.getElementById('logoutBtn');
    if (logoutBtn) {
        let modal = document.getElementById('jmLogoutModal');
        if (!modal) {
            modal = document.createElement('div');
            modal.id = 'jmLogoutModal';
            modal.className = 'jm-logout-overlay';
            modal.hidden = true;
            modal.innerHTML = `
                <div class="jm-logout-card" role="dialog" aria-modal="true" aria-labelledby="jmLogoutTitle">
                    <h2 id="jmLogoutTitle">Log out of Java Master?</h2>
                    <p>You can sign back in with your username and password.</p>
                    <div class="jm-logout-actions">
                        <button type="button" class="jm-logout-cancel">Cancel</button>
                        <button type="button" class="jm-logout-confirm">Log out</button>
                    </div>
                </div>`;
            document.body.appendChild(modal);
        }

        const cancel = modal.querySelector('.jm-logout-cancel');
        const confirm = modal.querySelector('.jm-logout-confirm');
        let lastFocus = null;

        function closeLogout() {
            modal.hidden = true;
            if (lastFocus) lastFocus.focus();
        }

        function openLogout() {
            lastFocus = document.activeElement;
            modal.hidden = false;
            cancel.focus();
        }

        cancel.addEventListener('click', closeLogout);
        modal.addEventListener('click', function (e) {
            if (e.target === modal) closeLogout();
        });
        document.addEventListener('keydown', function (e) {
            if (e.key === 'Escape' && !modal.hidden) closeLogout();
        });

        logoutBtn.addEventListener('click', function (e) {
            e.preventDefault();
            openLogout();
        });

        confirm.addEventListener('click', async function () {
            confirm.disabled = true;
            try {
                if (typeof JM !== 'undefined') await JM.logout();
            } catch (err) {
                // Already signed out on the server, or the request failed.
                console.error('Could not end the session cleanly', err);
            }

            localStorage.removeItem('loggedInUsername');
            localStorage.removeItem('loggedInPassword');
            window.location.href = '/pages/Log in page.html';
        });
    }

    // Initialize notification badge
    window.addEventListener('DOMContentLoaded', function () {
        if (typeof NotificationManager !== 'undefined') {
            NotificationManager.updateBadge();
        }
    });
})();