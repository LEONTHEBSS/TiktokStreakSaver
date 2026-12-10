// Card effect: light flowing around the border, a breathing glow and a pointer spotlight.
(() => {
  const CARDS = '.card,.concept,.tile,.android,.f,.pick,.btn.big,[data-fire]';
  const css = document.createElement('style');
  css.textContent = `
  @property --fx-a{syntax:'<angle>';inherits:false;initial-value:0deg}
  .fx-ring,.fx-glow{position:absolute;inset:0;border-radius:inherit;pointer-events:none;margin:0}
  .fx-ring{padding:1.5px;z-index:3;
    background:conic-gradient(from var(--fx-a),transparent 0 8%,#25f4ee 18%,#a66bff 25%,transparent 34% 58%,#fe2c55 68%,#ffb01f 75%,transparent 84%);
    -webkit-mask:linear-gradient(#000 0 0) content-box,linear-gradient(#000 0 0);-webkit-mask-composite:xor;mask-composite:exclude;
    animation:fx-turn 6s linear infinite}
  .fx-glow{z-index:2;mix-blend-mode:screen;
    background:radial-gradient(280px circle at var(--fx-x,50%) var(--fx-y,-40%),rgba(255,255,255,.13),transparent 60%);
    box-shadow:inset 0 0 34px -12px #a66bff;animation:fx-breathe 4s ease-in-out infinite alternate}
  @keyframes fx-turn{to{--fx-a:360deg}}
  @keyframes fx-breathe{from{box-shadow:inset 0 0 26px -16px #25f4ee}to{box-shadow:inset 0 0 40px -10px #fe2c55}}
  body::after{content:"";position:fixed;inset:-25%;pointer-events:none;z-index:0;mix-blend-mode:screen;opacity:.45;
    background:radial-gradient(38% 34% at 20% 30%,#ff2d5555,transparent 70%),radial-gradient(34% 38% at 80% 25%,#25f4ee40,transparent 70%),radial-gradient(42% 36% at 55% 85%,#ff7a1a38,transparent 70%),radial-gradient(30% 30% at 75% 65%,#8f3dff55,transparent 70%);
    animation:fx-sky 18s ease-in-out infinite alternate}
  @keyframes fx-sky{0%{transform:translate(-6%,-3%) rotate(-6deg)}50%{transform:translate(5%,4%) rotate(5deg) scale(1.14)}100%{transform:translate(-2%,6%) rotate(11deg)}}
  .still .fx-ring,.still .fx-glow,.still body::after{animation:none}
  @media (prefers-reduced-motion:reduce){.fx-ring,.fx-glow,body::after{animation:none}}`;
  document.head.append(css);

  function decorate() {
    for (const el of document.querySelectorAll(CARDS)) {
      if (el.querySelector(':scope > .fx-ring')) continue;
      if (getComputedStyle(el).position === 'static') el.style.position = 'relative';
      for (const name of ['fx-glow', 'fx-ring']) {
        const layer = document.createElement('i');
        layer.className = name;
        layer.setAttribute('aria-hidden', 'true');
        el.append(layer);
      }
    }
  }
  decorate();
  setInterval(decorate, 500);

  addEventListener('pointermove', e => {
    const el = e.target.closest?.(CARDS);
    const glow = el?.querySelector(':scope > .fx-glow');
    if (!glow) return;
    const box = el.getBoundingClientRect();
    glow.style.setProperty('--fx-x', e.clientX - box.left + 'px');
    glow.style.setProperty('--fx-y', e.clientY - box.top + 'px');
  }, { passive: true });
})();
