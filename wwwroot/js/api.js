async function api(path, options = {}) {
    const res = await fetch('/api' + path, {
        headers: { 'Content-Type': 'application/json' },
        ...options
    });
    const data = await res.json().catch(() => ({}));

    // A missing or expired cookie means "not signed in". Send the learner to
    // the login page, except on public pages, auth calls, and the settings
    // actions where a 401 means "current password is wrong".
    const credentialCheck = path === '/me/password'
        || path === '/me/delete'
        || path === '/me/username';
    if (res.status === 401 && !path.startsWith('/auth/') && !credentialCheck && !isPublicPage()) {
        window.location.replace('/pages/Log in page.html');
    }

    if (!res.ok) {
        const err = new Error(data.error || 'Something went wrong.');
        err.status = res.status;
        err.data = data;
        throw err;
    }
    return data;
}

function isPublicPage() {
    // Browsers keep spaces in a pathname percent-encoded, so decode it before
    // matching "Log in page.html" and "Sign up page.html".
    let path = window.location.pathname;
    try { path = decodeURIComponent(path); } catch (e) { /* keep the raw path */ }
    return path === '/' ||
        /index\.html$/i.test(path) ||
        /Home\.html$/i.test(path) ||
        /Log in page\.html$/i.test(path) ||
        /Sign up page\.html$/i.test(path);
}

const JM = {
    me:          ()               => api('/me'),
    signup:      (username, password) => api('/auth/signup', { method: 'POST', body: JSON.stringify({ username, password }) }),
    login:       (username, password, remember) => api('/auth/login', { method: 'POST', body: JSON.stringify({ username, password, remember }) }),
    logout:      ()               => api('/auth/logout', { method: 'POST' }),
    savePreferences: (prefs)      => api('/me/preferences', { method: 'PATCH', body: JSON.stringify(prefs) }),
    changeUsername:  (currentPassword, newUsername) => api('/me/username', { method: 'POST', body: JSON.stringify({ currentPassword, newUsername }) }),
    changePassword:  (currentPassword, newPassword) => api('/me/password', { method: 'POST', body: JSON.stringify({ currentPassword, newPassword }) }),
    deleteAccount:   (password)   => api('/me/delete', { method: 'POST', body: JSON.stringify({ password }) }),
    shop:        ()               => api('/shop'),
    buy:         (code, packSize) => api('/shop/buy', { method: 'POST', body: JSON.stringify({ code, packSize }) }),
    daily:       ()               => api('/daily'),
    dailyAnswer: (answer)         => api('/daily/answer', { method: 'POST', body: JSON.stringify({ answer }) }),
    repair:      ()               => api('/streak/repair', { method: 'POST' }),
    saveProfile: (profile)        => api('/me/profile', { method: 'PATCH', body: JSON.stringify(profile) }),
    useItem:     (code, quantity) => api('/me/items/use', { method: 'POST', body: JSON.stringify({ code, quantity }) }),
    notifications: ()             => api('/notifications'),
    markNotificationsRead: ()     => api('/notifications/read', { method: 'POST' }),
    clearNotifications: ()        => api('/notifications', { method: 'DELETE' }),
    decks:        ()               => api('/decks'),
    deck:         (id)             => api('/decks/' + encodeURIComponent(id)),
    createDeck:   (deck)           => api('/decks', { method: 'POST', body: JSON.stringify(deck) }),
    deckByCode:   (code)           => api('/decks/code/' + encodeURIComponent(code)),
    updateDeck:   (id, deck)       => api('/decks/' + encodeURIComponent(id), { method: 'PATCH', body: JSON.stringify(deck) }),
    setDeckShare: (id, share)      => api('/decks/' + encodeURIComponent(id) + '/share', { method: 'PATCH', body: JSON.stringify({ share }) }),
    studyDeck:    (id)             => api('/decks/' + encodeURIComponent(id) + '/study'),
    checkDeck:    (id, answer)     => api('/decks/' + encodeURIComponent(id) + '/check', { method: 'POST', body: JSON.stringify(answer) }),
    revealDeck:   (id, card)       => api('/decks/' + encodeURIComponent(id) + '/reveal', { method: 'POST', body: JSON.stringify(card) }),
    hintDeck:     (id, card)       => api('/decks/' + encodeURIComponent(id) + '/hint', { method: 'POST', body: JSON.stringify(card) }),
    completeDeck: (id, sessionId)  => api('/decks/' + encodeURIComponent(id) + '/complete', { method: 'POST', body: JSON.stringify({ sessionId }) }),
    deckLeaderboard: (id)          => api('/decks/' + encodeURIComponent(id) + '/leaderboard'),
    archiveDeck:  (id, archived)   => api('/decks/' + encodeURIComponent(id) + '/archive', { method: 'PATCH', body: JSON.stringify({ archived }) }),
    deleteDeck:   (id)             => api('/decks/' + encodeURIComponent(id), { method: 'DELETE' })
};

/*
  The chosen avatar and sound settings belong to the account, not the browser.
  Every signed-in page reads them once, so a new device uses the saved settings
  without first opening Settings. The profile page sets its own avatar, so it
  opts out of the avatar part with JM_OWNS_AVATAR.
*/
function applyAccountPreferences(me) {
    if (!me || !me.preferences) return;
    localStorage.setItem('backgroundMusicEnabled', me.preferences.musicOn !== false);
    localStorage.setItem('soundEffectsEnabled', me.preferences.sfxOn !== false);
    localStorage.setItem('notificationSoundsEnabled', me.preferences.notifSoundOn !== false);
}

async function syncNavbarProfile() {
    if (isPublicPage()) return;
    const el = document.getElementById('navbarAvatar');
    try {
        const me = await JM.me();
        applyAccountPreferences(me);
        if (!window.JM_OWNS_AVATAR && el && me.avatar) el.src = me.avatar;
    } catch (e) {
        console.error('Could not load the profile from the server', e);
    }
}

window.addEventListener('DOMContentLoaded', function () {
    syncNavbarProfile();
});
