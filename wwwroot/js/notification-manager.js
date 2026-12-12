// notification-manager.js - server-backed notifications for Java Master
(function () {
    'use strict';

    async function getData() {
        // Use the shared API helper so an expired cookie follows the same
        // login redirect and error shape as the rest of the app.
        return api('/notifications');
    }

    let lastUnread = null;
    let pollTimer = null;

    function playNotificationSound() {
        if (localStorage.getItem('notificationSoundsEnabled') === 'false') return;
        const sound = new Audio('/sounds/hint_sound-efx.wav');
        sound.volume = 0.35;
        sound.play().catch(() => { /* autoplay may be blocked */ });
    }

    window.NotificationManager = {
        async getAll() {
            const data = await getData();
            return (data.notifications || []).map(n => ({
                id: n.id,
                message: n.message,
                icon: n.icon,
                type: n.type,
                timestamp: n.createdAt,
                read: n.isRead
            }));
        },

        async getUnreadCount() {
            const data = await getData();
            return data.unread || 0;
        },

        async markAllRead() {
            await api('/notifications/read', { method: 'POST' });
        },

        async markRead(id) {
            return api('/notifications/' + encodeURIComponent(id) + '/read', { method: 'POST' });
        },

        async markUnread(id) {
            return api('/notifications/' + encodeURIComponent(id) + '/unread', { method: 'POST' });
        },

        async deleteOne(id) {
            return api('/notifications/' + encodeURIComponent(id), { method: 'DELETE' });
        },

        async clearAll() {
            await api('/notifications', { method: 'DELETE' });
        },

        async updateBadge(options = {}) {
            try {
                const unread = await this.getUnreadCount();

                // A new notification appeared since the last check. Do not play
                // the sound when the user themselves marks something unread.
                if (!options.silent && lastUnread !== null && unread > lastUnread && unread > 0)
                    playNotificationSound();
                lastUnread = unread;

                const badge = document.getElementById('notificationBadge');
                if (badge) badge.classList.toggle('hidden', unread === 0);
            } catch (e) {
                console.error('Could not update the notification badge', e);
            }
        },

        formatTime(timestamp) {
            const now = new Date();
            const notifTime = new Date(timestamp);
            const diffMs = now - notifTime;
            const diffMins = Math.floor(diffMs / 60000);
            const diffHours = Math.floor(diffMs / 3600000);
            const diffDays = Math.floor(diffMs / 86400000);

            if (diffMins < 1) return 'Just now';
            if (diffMins < 60) return `${diffMins} minute${diffMins > 1 ? 's' : ''} ago`;
            if (diffHours < 24) return `${diffHours} hour${diffHours > 1 ? 's' : ''} ago`;
            if (diffDays < 7) return `${diffDays} day${diffDays > 1 ? 's' : ''} ago`;
            return notifTime.toLocaleDateString();
        }
    };

    // Near-live updates without a WebSocket: check while the tab is visible.
    function startPolling() {
        if (pollTimer) return;
        pollTimer = setInterval(function () {
            if (document.visibilityState === 'visible') NotificationManager.updateBadge();
        }, 20000);

        document.addEventListener('visibilitychange', function () {
            if (document.visibilityState === 'visible') NotificationManager.updateBadge();
        });
    }

    window.addEventListener('DOMContentLoaded', startPolling);
})();
