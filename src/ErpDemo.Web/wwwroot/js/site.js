(function () {
    'use strict';
    var root = document.documentElement;
    var toggle = document.getElementById('theme-toggle');
    var label = document.getElementById('theme-label');
    var preference = window.matchMedia('(prefers-color-scheme: dark)');
    function sync(theme) {
        root.setAttribute('data-bs-theme', theme);
        root.style.colorScheme = theme;
        toggle.setAttribute('aria-pressed', String(theme === 'dark'));
        label.textContent = theme === 'dark' ? 'Koyu' : 'Açık';
    }
    sync(root.getAttribute('data-bs-theme'));
    toggle.addEventListener('click', function () {
        var theme = root.getAttribute('data-bs-theme') === 'dark' ? 'light' : 'dark';
        sync(theme);
        try { localStorage.setItem('erp-theme', theme); } catch (e) {}
    });
    preference.addEventListener('change', function (event) {
        var stored;
        try { stored = localStorage.getItem('erp-theme'); } catch (e) {}
        if (stored !== 'dark' && stored !== 'light') sync(event.matches ? 'dark' : 'light');
    });
    window.addEventListener('storage', function (event) {
        if (event.key === 'erp-theme') sync(event.newValue === 'dark' || event.newValue === 'light' ? event.newValue : preference.matches ? 'dark' : 'light');
    });
})();
