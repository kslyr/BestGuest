// BestGuest: спільні скрипти інтерфейсу

// Спливаюче повідомлення замість alert()
window.showToast = function (message) {
    let stack = document.querySelector('.toast-stack');
    if (!stack) {
        stack = document.createElement('div');
        stack.className = 'toast-stack';
        document.body.appendChild(stack);
    }
    const item = document.createElement('div');
    item.className = 'toast-item';
    item.innerHTML = '<i class="bi bi-check-circle-fill"></i><span></span>';
    item.querySelector('span').textContent = message;
    stack.appendChild(item);
    setTimeout(function () {
        item.classList.add('hide');
        setTimeout(function () { item.remove(); }, 300);
    }, 2400);
};

document.addEventListener('DOMContentLoaded', function () {
    // Поточна сторінка в меню
    var path = location.pathname.replace(/\/+$/, '').toLowerCase() || '/';
    document.querySelectorAll('.nav-center .nav-link[href]').forEach(function (a) {
        var href = (a.getAttribute('href') || '').split(/[?#]/)[0].replace(/\/+$/, '').toLowerCase() || '/';
        if (href === path || (href === '/' && path === '/index')) a.classList.add('nav-active');
    });

    // Поява блоків при прокручуванні
    var items = document.querySelectorAll('.reveal');
    if ('IntersectionObserver' in window) {
        var io = new IntersectionObserver(function (entries) {
            entries.forEach(function (e) {
                if (e.isIntersecting) { e.target.classList.add('in'); io.unobserve(e.target); }
            });
        }, { threshold: 0.12, rootMargin: '0px 0px -40px 0px' });
        items.forEach(function (el, i) {
            el.style.transitionDelay = (el.classList.contains('p-card') || el.classList.contains('how-card')) ? ((i % 4) * 0.08) + 's' : '0s';
            io.observe(el);
        });
    } else {
        items.forEach(function (el) { el.classList.add('in'); });
    }

    // Лічильники в hero рахують від нуля
    document.querySelectorAll('[data-count]').forEach(function (el) {
        var target = parseInt(el.getAttribute('data-count'), 10) || 0;
        var start = null;
        function step(ts) {
            if (!start) start = ts;
            var p = Math.min((ts - start) / 1200, 1);
            el.textContent = Math.round(target * (1 - Math.pow(1 - p, 3)));
            if (p < 1) requestAnimationFrame(step);
        }
        el.textContent = '0';
        setTimeout(function () { requestAnimationFrame(step); }, 600);
    });

    // «Стрибок» лічильника кошика при зміні
    var badge = document.getElementById('cart-badge');
    if (badge && 'MutationObserver' in window) {
        new MutationObserver(function () {
            badge.classList.remove('badge-pop');
            void badge.offsetWidth;
            badge.classList.add('badge-pop');
        }).observe(badge, { childList: true, characterData: true, subtree: true });
    }

    // Кошик: показуємо кількість на всіх сторінках
    try {
        var c = JSON.parse(localStorage.getItem('cart')) || [];
        if (badge) badge.textContent = c.reduce(function (s, i) { return s + i.quantity; }, 0);
    } catch (e) { }
});
