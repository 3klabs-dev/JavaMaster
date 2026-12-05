/* Shared sidebar used by the pages that have one.
   The page supplies <nav class="sidebar" data-nav="main|secondary" data-active="...">. */
(function () {
    'use strict';

    var nav = document.querySelector('nav.sidebar[data-nav]');
    if (!nav) return;

    var active = nav.dataset.active || '';

    function item(href, icon, label, key, alt) {
        var cls = key && key === active ? ' class="nav-item active"' : ' class="nav-item"';
        return '<a href="' + href + '"' + cls + '>' +
            '<img src="' + icon + '" alt="' + (alt || '') + '">' +
            label + '</a>';
    }

    var logo =
        '<div class="logo-section">' +
        '<img src="/logo/horizontal-logo-javamaster.webp" alt="Java Master logo" class="logo">' +
        '</div>';

    var main =
        logo +
        '<div class="nav-sections">' +
        item('Home.html', '/icons/home.png', 'Home', 'home', 'Home') +
        item('Learn.html', '/icons/toga cap.png', 'Learn', 'learn', 'Learn') +
        item('Progress.html', '/icons/coffee.png', 'Progress', 'progress', 'Progress') +
        item('Profile.html', '/icons/profile.png', 'Profile', 'profile', 'Profile') +
        item('Lobby.html', '/icons/lobby.png', 'Lobby', 'lobby', 'Lobby') +
        '</div>' +
        '<div class="action-buttons">' +
        '<a href="Learn.html" class="action-btn study-button">' +
        '<img src="/icons/game console.png" alt="Study">Study</a>' +
        '</div>';

    var secondary =
        logo +
        '<div class="nav-sections">' +
        item('Progress.html', '/icons/level_icon.png', 'My level', 'level', 'level icon') +
        item('Progress.html', '/icons/coffee.png', 'Progress', 'progress', 'coffee icon') +
        item('Profile.html', '/icons/profile.png', 'Profile', 'profile', 'profile icon') +
        item('Learn.html', '/icons/toga cap.png', 'Modules', 'modules', 'modules icon') +
        '</div>' +
        '<div class="action-buttons">' +
        '<a href="Learn.html" class="action-btn learn-button">Learn</a>' +
        '<a href="Daily Challenges.html" class="action-btn daily-challenges-button">Daily Challenges</a>' +
        '</div>' +
        '<div class="bottom-section">' +
        '<div class="coins-section">' +
        '<span class="coins-label">My coins</span>' +
        '<div class="coins-amount">' +
        '<img src="/icons/currency.png" alt="coins icon">' +
        '<span id="sidebar-coins">80</span>' +
        '</div></div>' +
        '<div class="shop-section">' +
        '<img src="/icons/gift-box.png" alt="shop icon" class="shop-icon">' +
        '<a href="Shop.html" class="shop-button">Shop</a>' +
        '</div></div>';

    nav.innerHTML = nav.dataset.nav === 'secondary' ? secondary : main;
})();
