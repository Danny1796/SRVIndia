/* SRV India — storefront interactions (no dependencies) */
(function () {
    'use strict';

    var doc = document;

    function ready(fn) {
        if (doc.readyState !== 'loading') fn();
        else doc.addEventListener('DOMContentLoaded', fn);
    }

    ready(function () {
        /* ---------- Sticky header shadow ---------- */
        var header = doc.getElementById('srvHeader');
        if (header) {
            var onScroll = function () {
                header.classList.toggle('is-scrolled', window.scrollY > 8);
            };
            onScroll();
            window.addEventListener('scroll', onScroll, { passive: true });
        }

        /* ---------- Desktop dropdowns: click / keyboard support ---------- */
        var toggles = doc.querySelectorAll('[data-menu-toggle]');
        function closeAll(except) {
            toggles.forEach(function (btn) {
                var li = btn.closest('li');
                if (li !== except) {
                    li.classList.remove('is-open');
                    btn.setAttribute('aria-expanded', 'false');
                }
            });
        }
        toggles.forEach(function (btn) {
            btn.addEventListener('click', function (e) {
                e.preventDefault();
                var li = btn.closest('li');
                var open = !li.classList.contains('is-open');
                closeAll(li);
                li.classList.toggle('is-open', open);
                btn.setAttribute('aria-expanded', String(open));
            });
            btn.closest('li').addEventListener('mouseleave', function () {
                this.classList.remove('is-open');
                btn.setAttribute('aria-expanded', 'false');
            });
        });
        doc.addEventListener('click', function (e) {
            if (!e.target.closest('.srv-nav')) closeAll(null);
        });
        doc.addEventListener('keydown', function (e) {
            if (e.key === 'Escape') {
                closeAll(null);
                closeDrawer();
                // Menus also show while focused; move focus out so Escape really closes them.
                if (doc.activeElement && doc.activeElement.closest && doc.activeElement.closest('.srv-nav')) doc.activeElement.blur();
                syncMenuLock();
            }
        });

        /* ---------- Lock page scroll while a desktop menu is showing ---------- */
        // A menu shows on hover, keyboard focus or click (.is-open); lock whenever any of those applies.
        var nav = doc.querySelector('.srv-nav');
        var menuItems = nav ? nav.querySelectorAll('li.has-mega, li.has-dropdown') : [];
        function isShowing(li) {
            return li.classList.contains('is-open') || li.matches(':hover') || li.matches(':focus-within');
        }
        function syncMenuLock() {
            var open = window.innerWidth > 1080 && Array.prototype.some.call(menuItems, isShowing);
            doc.documentElement.classList.toggle('srv-menu-lock', open);
        }
        function syncSoon() { window.requestAnimationFrame(syncMenuLock); }
        if (nav) {
            ['mouseover', 'mouseout', 'focusin', 'focusout', 'click'].forEach(function (ev) {
                nav.addEventListener(ev, syncSoon);
            });
            window.addEventListener('resize', syncSoon);
        }

        /* ---------- Mobile drawer ---------- */
        var drawer = doc.getElementById('srvDrawer');
        var overlay = doc.getElementById('srvDrawerOverlay');
        var burger = doc.getElementById('srvBurger');
        function openDrawer() {
            if (!drawer) return;
            drawer.classList.add('is-open');
            overlay && overlay.classList.add('is-open');
            drawer.setAttribute('aria-hidden', 'false');
            burger && burger.setAttribute('aria-expanded', 'true');
            doc.body.classList.add('srv-lock');
            var first = drawer.querySelector('button, a');
            first && first.focus();
        }
        function closeDrawer() {
            if (!drawer || !drawer.classList.contains('is-open')) return;
            drawer.classList.remove('is-open');
            overlay && overlay.classList.remove('is-open');
            drawer.setAttribute('aria-hidden', 'true');
            burger && burger.setAttribute('aria-expanded', 'false');
            doc.body.classList.remove('srv-lock');
            burger && burger.focus();
        }
        burger && burger.addEventListener('click', openDrawer);
        overlay && overlay.addEventListener('click', closeDrawer);
        doc.querySelectorAll('[data-drawer-close]').forEach(function (b) {
            b.addEventListener('click', closeDrawer);
        });
        window.addEventListener('resize', function () {
            if (window.innerWidth > 1080) closeDrawer();
        });

        /* ---------- Reveal on scroll ---------- */
        var reveals = doc.querySelectorAll('.reveal');
        if ('IntersectionObserver' in window) {
            var io = new IntersectionObserver(function (entries) {
                entries.forEach(function (entry) {
                    if (entry.isIntersecting) {
                        entry.target.classList.add('is-visible');
                        io.unobserve(entry.target);
                    }
                });
            }, { rootMargin: '0px 0px -8% 0px', threshold: 0.08 });
            reveals.forEach(function (el) { io.observe(el); });
        } else {
            reveals.forEach(function (el) { el.classList.add('is-visible'); });
        }

        /* ---------- Animated counters ---------- */
        var counters = doc.querySelectorAll('[data-count]');
        function runCounter(el) {
            var target = parseInt(el.getAttribute('data-count'), 10) || 0;
            var suffix = el.getAttribute('data-suffix') || '';
            var start = null, duration = 1400;
            function step(ts) {
                if (!start) start = ts;
                var p = Math.min((ts - start) / duration, 1);
                var eased = 1 - Math.pow(1 - p, 3);
                el.textContent = Math.round(target * eased) + suffix;
                if (p < 1) requestAnimationFrame(step);
            }
            requestAnimationFrame(step);
        }
        if (counters.length && 'IntersectionObserver' in window) {
            var co = new IntersectionObserver(function (entries) {
                entries.forEach(function (entry) {
                    if (entry.isIntersecting) { runCounter(entry.target); co.unobserve(entry.target); }
                });
            }, { threshold: 0.4 });
            counters.forEach(function (el) { co.observe(el); });
        } else {
            counters.forEach(function (el) {
                el.textContent = el.getAttribute('data-count') + (el.getAttribute('data-suffix') || '');
            });
        }

        /* ---------- Form result: bring the success / error message into view ---------- */
        var result = doc.querySelector('[data-autoscroll]');
        if (result) {
            var card = result.closest('.reveal');
            if (card) card.classList.add('is-visible');
            setTimeout(function () { result.scrollIntoView({ behavior: 'smooth', block: 'center' }); }, 150);
        }

        /* ---------- Prevent double submits on public forms ---------- */
        doc.querySelectorAll('button[data-loading-text]').forEach(function (btn) {
            if (!btn.form) return;
            var original = btn.innerHTML;
            window.addEventListener('pageshow', function () { btn.disabled = false; btn.innerHTML = original; });
            btn.form.addEventListener('submit', function (e) {
                if (e.defaultPrevented) return;
                var $ = window.jQuery;
                if ($ && $.fn.valid && $(btn.form).data('validator') && !$(btn.form).valid()) return;
                btn.disabled = true;
                btn.innerHTML = '<i class="fa-solid fa-spinner fa-spin"></i> ' + btn.getAttribute('data-loading-text');
            });
        });

        /* ---------- Product page tabs (if present) ---------- */
        var tabs = doc.querySelectorAll('.tab-item[data-tab]');
        if (tabs.length) {
            var panels = doc.querySelectorAll('.tab-panel');
            tabs.forEach(function (tab) {
                tab.setAttribute('tabindex', '0');
                function activate() {
                    tabs.forEach(function (t) { t.classList.remove('active'); t.setAttribute('aria-selected', 'false'); });
                    panels.forEach(function (p) { p.classList.remove('active'); });
                    tab.classList.add('active');
                    tab.setAttribute('aria-selected', 'true');
                    var target = doc.getElementById('tab-' + tab.dataset.tab);
                    if (target) target.classList.add('active');
                }
                tab.addEventListener('click', activate);
                tab.addEventListener('keydown', function (e) {
                    if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); activate(); }
                });
            });
        }
    });
})();
