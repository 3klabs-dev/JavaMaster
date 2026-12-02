async function api(path, options = {}) {
    const res = await fetch('/api' + path, {
        headers: { 'Content-Type': 'application/json' },
        ...options
    });
    const data = await res.json().catch(() => ({}));
    if (!res.ok) {
        const err = new Error(data.error || 'Something went wrong.');
        err.status = res.status;
        err.data = data;
        throw err;
    }
    return data;
}

const JM = {
    me:          ()               => api('/me'),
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
    completeDeck: (id, sessionId)  => api('/decks/' + encodeURIComponent(id) + '/complete', { method: 'POST', body: JSON.stringify({ sessionId }) })
};

/*
  The chosen avatar belongs to the account, so the navbar reads it from the
  server instead of from the browser. The profile page sets the avatar itself
  the moment it saves one, so it opts out of this.
*/
async function syncNavbarAvatar() {
    const el = document.getElementById('navbarAvatar');
    if (!el) return;
    try {
        const me = await JM.me();
        if (me && me.avatar) el.src = me.avatar;
    } catch (e) {
        console.error('Could not load the avatar from the server', e);
    }
}

window.addEventListener('DOMContentLoaded', function () {
    if (window.JM_OWNS_AVATAR) return;
    syncNavbarAvatar();
});
