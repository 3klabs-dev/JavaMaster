/* Gold coin burst used by lessons, the daily challenge and deck study. */
(function () {
    'use strict';

    function create(canvasId) {
        var canvas = document.getElementById(canvasId);
        if (!canvas) return { burst: function () { } };

        var ctx = canvas.getContext('2d');
        var W = 0, H = 0;
        var coins = [], sparks = [];
        var playing = false, t0 = null, tl = null;
        var DURATION = 2000;
        var gold = ['#FFF2A1', '#FFDC57', '#E7A91D', '#D28A0B', '#FFF0A0'];

        function rand(a, b) { return a + Math.random() * (b - a); }

        function resize() {
            var d = Math.min(devicePixelRatio || 1, 2);
            W = innerWidth; H = innerHeight;
            canvas.width = W * d; canvas.height = H * d;
            ctx.setTransform(d, 0, 0, d, 0, 0);
        }

        function addCoins(x, y) {
            sparks.push({ x: x, y: y, r: rand(22, 34), life: 1 });
            var n = Math.round(Math.min(100, Math.max(55, W / 10)));
            for (var i = 0; i < n; i++) {
                var a = rand(-Math.PI, Math.PI), sp = rand(2.5, 10.5);
                coins.push({
                    x: x + rand(-7, 7), y: y + rand(-7, 7),
                    vx: Math.cos(a) * sp, vy: Math.sin(a) * sp - rand(1, 3),
                    r: rand(7, 13), depth: rand(.65, 1.2), angle: rand(0, 6.28),
                    spin: rand(-.2, .2), rot: rand(-.1, .1),
                    color: gold[Math.floor(Math.random() * gold.length)],
                    age: 0, wobble: rand(0, 6.28)
                });
            }
        }

        function drawCoin(c) {
            var p = Math.max(.12, Math.abs(Math.cos(c.angle)));
            var rx = c.r * p * c.depth, ry = c.r * c.depth;
            ctx.save(); ctx.translate(c.x, c.y); ctx.rotate(c.rot);
            ctx.beginPath(); ctx.ellipse(1.2, 1.8, rx + 1.3, ry + 1.3, 0, 0, 6.283);
            ctx.fillStyle = '#805008'; ctx.fill();
            var g = ctx.createLinearGradient(-rx, -ry, rx, ry);
            g.addColorStop(0, '#FFF4A4'); g.addColorStop(.22, '#FFD94B');
            g.addColorStop(.48, c.color); g.addColorStop(.72, '#D28A0B');
            g.addColorStop(1, '#FFF0A0');
            ctx.beginPath(); ctx.ellipse(0, 0, Math.max(.8, rx), ry, 0, 0, 6.283);
            ctx.fillStyle = g; ctx.fill();
            ctx.lineWidth = Math.max(.6, c.r * .09);
            ctx.strokeStyle = 'rgba(255,245,166,.95)'; ctx.stroke();
            if (p > .38) {
                ctx.beginPath(); ctx.ellipse(0, 0, Math.max(.4, rx * .72), ry * .72, 0, 0, 6.283);
                ctx.lineWidth = Math.max(.45, c.r * .055);
                ctx.strokeStyle = 'rgba(155,93,5,.7)'; ctx.stroke();
                ctx.save(); ctx.scale(p, 1);
                ctx.font = 'bold ' + Math.max(7, c.r * 1.25) + 'px Arial';
                ctx.textAlign = 'center'; ctx.textBaseline = 'middle';
                ctx.fillStyle = 'rgba(133,79,0,.7)'; ctx.fillText('$', .6, 1);
                ctx.fillStyle = 'rgba(255,249,190,.98)'; ctx.fillText('$', -.3, -.4);
                ctx.restore();
            }
            ctx.beginPath();
            ctx.ellipse(-rx * .28, -ry * .36, Math.max(.5, rx * .2), Math.max(.45, ry * .11), -.35, 0, 6.283);
            ctx.fillStyle = 'rgba(255,255,226,.78)'; ctx.fill();
            ctx.restore();
        }

        function glow() {
            ctx.clearRect(0, 0, W, H);
            var f = Math.max(0, 1 - (performance.now() - t0) / 420);
            if (f <= 0) return;
            var g = ctx.createRadialGradient(W / 2, H / 2, 0, W / 2, H / 2, Math.max(W, H) * .42);
            g.addColorStop(0, 'rgba(255,195,45,' + f * .14 + ')');
            g.addColorStop(1, 'rgba(255,195,45,0)');
            ctx.fillStyle = g; ctx.fillRect(0, 0, W, H);
        }

        function updateSparks(dt) {
            for (var i = sparks.length - 1; i >= 0; i--) {
                var s = sparks[i];
                s.life -= .045 * dt; s.r *= Math.pow(1.09, dt);
                if (s.life <= 0) { sparks.splice(i, 1); continue; }
                var g = ctx.createRadialGradient(s.x, s.y, 0, s.x, s.y, s.r);
                g.addColorStop(0, 'rgba(255,226,106,' + s.life * .65 + ')');
                g.addColorStop(.25, 'rgba(255,177,20,' + s.life * .2 + ')');
                g.addColorStop(1, 'rgba(255,170,0,0)');
                ctx.fillStyle = g; ctx.fillRect(s.x - s.r, s.y - s.r, s.r * 2, s.r * 2);
            }
        }

        function updateCoins(dt) {
            for (var i = coins.length - 1; i >= 0; i--) {
                var c = coins[i]; c.age += dt;
                c.vy += .105 * dt; c.vx *= Math.pow(.998, dt);
                c.x += c.vx * dt; c.y += c.vy * dt;
                c.angle += c.spin * dt; c.rot += c.spin * .13 * dt;
                c.wobble += .04 * dt; c.x += Math.sin(c.wobble) * .18 * dt;
                ctx.globalAlpha = Math.max(0, Math.min(Math.min(1, c.age / 5), Math.min(1, (120 - c.age) / 30)));
                drawCoin(c); ctx.globalAlpha = 1;
                if (c.age >= 120 || c.y > H + 60 || c.x < -70 || c.x > W + 70)
                    coins.splice(i, 1);
            }
        }

        function loop(ts) {
            if (!playing) return;
            if (tl === null) tl = ts;
            if (ts - t0 >= DURATION) {
                playing = false; coins = []; sparks = [];
                ctx.clearRect(0, 0, W, H);
                return;
            }
            var dt = Math.min(2, Math.max(0, (ts - tl) / 16.67)); tl = ts;
            glow(); updateSparks(dt); updateCoins(dt);
            requestAnimationFrame(loop);
        }

        function burst(x, y) {
            coins = []; sparks = [];
            t0 = performance.now(); tl = null; playing = true;
            addCoins(x, y);
            requestAnimationFrame(loop);
        }

        addEventListener('resize', resize);
        resize();
        return { burst: burst };
    }

    window.JMCoinBurst = { create: create };
})();
