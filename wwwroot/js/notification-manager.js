// notification-manager.js - server-backed notifications for Java Master
(function () {
    'use strict';

    async function getData() {
        const response = await fetch('/api/notifications');
        if (!response.ok) throw new Error('Could not load notifications.');
        return response.json();
    }

    let lastUnread = null;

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
            const response = await fetch('/api/notifications/read', { method: 'POST' });
            if (!response.ok) throw new Error('Could not mark notifications as read.');
        },

        async markRead(id) {
            const response = await fetch('/api/notifications/' + encodeURIComponent(id) + '/read', { method: 'POST' });
            if (!response.ok) throw new Error('Could not update that notification.');
            return response.json();
        },

        async markUnread(id) {
            const response = await fetch('/api/notifications/' + encodeURIComponent(id) + '/unread', { method: 'POST' });
            if (!response.ok) throw new Error('Could not update that notification.');
            return response.json();
        },

        async deleteOne(id) {
            const response = await fetch('/api/notifications/' + encodeURIComponent(id), { method: 'DELETE' });
            if (!response.ok) throw new Error('Could not delete that notification.');
            return response.json();
        },

        async clearAll() {
            const response = await fetch('/api/notifications', { method: 'DELETE' });
            if (!response.ok) throw new Error('Could not clear notifications.');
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
})();
