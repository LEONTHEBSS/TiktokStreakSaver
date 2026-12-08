// Flames burning along the whole border of every card, plus living background.
(() => {
  const CARDS = '.card,.concept,.tile,.android,.f,.pick,.btn.big,[data-fire]';
  const css = document.createElement('style');
  css.textContent = `
  #fire-fx{position:fixed;inset:0;width:100%;height:100%;pointer-events:none;z-index:40;mix-blend-mode:screen}
  body::after{content:"";position:fixed;inset:-25%;pointer-events:none;z-index:0;mix-blend-mode:screen;opacity:.5;
    background:radial-gradient(38% 34% at 20% 30%,#ff2d5555,transparent 70%),radial-gradient(34% 38% at 80% 25%,#25f4ee40,transparent 70%),radial-gradient(42% 36% at 55% 85%,#ff7a1a45,transparent 70%),radial-gradient(30% 30% at 75% 65%,#8f3dff55,transparent 70%);
    animation:fire-sky 16s ease-in-out infinite alternate}
  @keyframes fire-sky{0%{transform:translate(-6%,-3%) rotate(-6deg) scale(1)}50%{transform:translate(5%,4%) rotate(5deg) scale(1.15)}100%{transform:translate(-2%,6%) rotate(12deg) scale(1.05)}}
  @media (prefers-reduced-motion:reduce){body::after{animation:none}#fire-fx{display:none}}
  .still body::after{animation:none}.still #fire-fx{display:none}`;
  document.head.append(css);

  const reduce = matchMedia('(prefers-reduced-motion:reduce)');
  const canvas = document.createElement('canvas');
  canvas.id = 'fire-fx';
  canvas.setAttribute('aria-hidden', 'true');
  document.body.append(canvas);
  const g = canvas.getContext('2d');
  const small = matchMedia('(max-width:700px)').matches;
  const MAX = small ? 550 : 1400;
  let W, H, scale;
  const resize = () => {
    scale = Math.min(devicePixelRatio || 1, 1.5);
    W = innerWidth; H = innerHeight;
    canvas.width = W * scale; canvas.height = H * scale;
  };
  addEventListener('resize', resize); resize();

  // pre-rendered flame tongues: hot core to cool tip
  const sprite = (inner, outer) => {
    const c = document.createElement('canvas'); c.width = 64; c.height = 128;
    const x = c.getContext('2d');
    x.filter = 'blur(5px)';
    const fill = x.createRadialGradient(32, 94, 2, 32, 80, 62);
    fill.addColorStop(0, inner); fill.addColorStop(.45, outer); fill.addColorStop(1, 'rgba(255,0,60,0)');
    x.fillStyle = fill;
    x.beginPath(); x.moveTo(32, 6);
    x.bezierCurveTo(40, 45, 56, 64, 54, 90); x.bezierCurveTo(52, 122, 12, 122, 10, 90);
    x.bezierCurveTo(8, 66, 30, 48, 32, 6); x.fill();
    return c;
  };
  const SPRITES = [sprite('#fff6c8', '#ffb01f'), sprite('#ffc04d', '#ff5a12'), sprite('#ff7a2a', '#ff1f55')];

  let targets = [];
  const born = new WeakMap();
  const scan = () => { targets = [...document.querySelectorAll(CARDS)]; };
  scan(); setInterval(scan, 500);

  const parts = [], embers = [];
  for (let i = 0; i < (small ? 30 : 70); i++)
    embers.push({ x: Math.random() * innerWidth, y: Math.random() * innerHeight, v: 15 + Math.random() * 55, r: .6 + Math.random() * 2, p: Math.random() * 7 });

  // a point on the rounded border, d pixels along it
  function edge(b, d) {
    const w = b.width - 2 * b.r, h = b.height - 2 * b.r, arc = Math.PI * b.r / 2;
    const seg = [w, arc, h, arc, w, arc, h, arc];
    let i = 0; while (i < 7 && d > seg[i]) d -= seg[i++];
    const L = b.left, T = b.top, R = b.left + b.width, B = b.top + b.height, r = b.r;
    const corner = (cx, cy, a) => [cx + Math.cos(a) * r, cy + Math.sin(a) * r];
    const a = r ? d / r : 0;
    switch (i) {
      case 0: return [L + r + d, T];
      case 1: return corner(R - r, T + r, -Math.PI / 2 + a);
      case 2: return [R, T + r + d];
      case 3: return corner(R - r, B - r, a);
      case 4: return [R - r - d, B];
      case 5: return corner(L + r, B - r, Math.PI / 2 + a);
      case 6: return [L, B - r - d];
      default: return corner(L + r, T + r, Math.PI + a);
    }
  }
  const round = (b, inset) => {
    const x = b.left + inset, y = b.top + inset, w = b.width - inset * 2, h = b.height - inset * 2;
    const r = Math.max(0, Math.min(b.r - inset, w / 2, h / 2));
    g.beginPath(); g.moveTo(x + r, y);
    g.arcTo(x + w, y, x + w, y + h, r); g.arcTo(x + w, y + h, x, y + h, r);
    g.arcTo(x, y + h, x, y, r); g.arcTo(x, y, x + w, y, r); g.closePath();
  };

  let last = performance.now();
  function frame(now) {
    requestAnimationFrame(frame);
    const dt = Math.min(.05, (now - last) / 1000); last = now;
    if (reduce.matches || document.hidden || document.documentElement.classList.contains('still')) return;
    g.setTransform(scale, 0, 0, scale, 0, 0);
    g.clearRect(0, 0, W, H);

    const boxes = [];
    for (const el of targets) {
      const q = el.getBoundingClientRect();
      if (q.width < 40 || q.height < 30 || q.bottom < 0 || q.top > H || q.right < 0 || q.left > W) continue;
      const style = getComputedStyle(el);
      if (style.visibility === 'hidden' || +style.opacity < .05) continue;
      if (!born.has(el)) born.set(el, now);
      const r = Math.min(parseFloat(style.borderTopLeftRadius) || 16, q.width / 2, q.height / 2);
      boxes.push({ left: q.left, top: q.top, width: q.width, height: q.height, r, age: (now - born.get(el)) / 1000 });
    }

    const total = boxes.reduce((s, b) => s + 2 * (b.width + b.height), 0) || 1;
    for (const b of boxes) {
      const length = 2 * (b.width + b.height - 4 * b.r) + 2 * Math.PI * b.r;
      const burst = Math.max(0, 1 - b.age / 1.6);          // goes up in flames when it appears
      const share = Math.min(1, 3200 / total);
      let n = length * (.12 + burst * .7) * share * dt * 6;
      n = Math.floor(n) + (Math.random() < n % 1 ? 1 : 0);
      while (n-- > 0 && parts.length < MAX) {
        const [x, y] = edge(b, Math.random() * length);
        const life = .35 + Math.random() * .45 + burst * .35;
        parts.push({ x, y, vx: (Math.random() - .5) * 22, vy: -(34 + Math.random() * 62 + burst * 100), life, left: life,
          size: 11 + Math.random() * 17 + burst * 24, s: Math.random() * 3 | 0, p: Math.random() * 7 });
      }
    }

    g.globalCompositeOperation = 'lighter';
    for (let i = parts.length - 1; i >= 0; i--) {
      const p = parts[i];
      p.left -= dt;
      if (p.left <= 0) { parts[i] = parts[parts.length - 1]; parts.pop(); continue; }
      const k = p.left / p.life;
      p.x += (p.vx + Math.sin(now / 130 + p.p) * 26) * dt;
      p.y += p.vy * dt;
      const w = p.size * (.35 + k * .65), h = w * (2.1 + (1 - k) * 1.3);
      g.globalAlpha = Math.min(1, k * 1.5) * .8;
      g.drawImage(SPRITES[k > .66 ? p.s % 2 : k > .3 ? 1 : 2], p.x - w / 2, p.y - h * .72, w, h);
    }

    // keep the inside of every card clean so text stays readable
    g.globalCompositeOperation = 'destination-out';
    g.globalAlpha = 1;
    for (const b of boxes) { round(b, 3); g.fill(); }

    g.globalCompositeOperation = 'lighter';
    for (const b of boxes) {
      const flicker = .6 + Math.sin(now / 90 + b.top) * .18 + Math.sin(now / 47 + b.left) * .12;
      g.globalAlpha = flicker;
      g.strokeStyle = '#ff8a24'; g.lineWidth = 2; g.shadowColor = '#ff4a12'; g.shadowBlur = 16;
      round(b, 1); g.stroke();
    }
    g.shadowBlur = 0;

    g.fillStyle = '#ffb347';
    for (const e of embers) {
      e.y -= e.v * dt; e.x += Math.sin(now / 700 + e.p) * 12 * dt;
      if (e.y < -8) { e.y = H + 8; e.x = Math.random() * W; }
      g.globalAlpha = .35 + Math.sin(now / 160 + e.p) * .3;
      g.beginPath(); g.arc(e.x, e.y, e.r, 0, 7); g.fill();
    }
    g.globalAlpha = 1;
    g.globalCompositeOperation = 'source-over';
  }
  requestAnimationFrame(frame);
})();
