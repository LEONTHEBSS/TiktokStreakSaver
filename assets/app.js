// Flip to true once a GitHub release with an APK exists.
const ANDROID_RELEASED = true;
const ANDROID_URL = 'https://github.com/LEONTHEBSS/TiktokStreakSaver/releases/download/v0.1.111/StreakSaver-0.1.111.apk';
// iPhone test build: unsigned IPA, installed from a computer with Sideloadly
const IPHONE_URL = 'https://github.com/LEONTHEBSS/TiktokStreakSaver/releases/download/v0.1.111/StreakSaver-0.1.111-unsigned.ipa';

const $ = id => document.getElementById(id);
const root = document.documentElement;
const reduce = matchMedia('(prefers-reduced-motion:reduce)');
const t = (he, en) => `<span lang="he">${he}</span><span lang="en">${en}</span>`;

let uid = 0;
const TONES = {orange:['#ff6a1a','#ffb01f','#fff1c2'],pink:['#ff2468','#ff6fa0','#ffe0ec'],purple:['#8f3dff','#d070ff','#f4e1ff'],cyan:['#2f8cff','#4fe6f0','#e8feff']};
const FLAME = 'M52 2C58 28 90 42 90 76c0 25-18 42-40 42S10 101 10 77c0-17 9-29 18-37 0 12 5 18 11 20C33 38 40 17 52 2Z';
Object.assign(TONES, {yellow:['#ffb300','#ffe23d','#fffbe0'],redpink:TONES.pink,blue:['#2456ff','#3fb2ff','#e0f4ff'],emerald:['#00a35c','#35f0a0','#e4fff2'],gold:['#c98a00','#ffcf4a','#fff6d6'],rainbow:['#8f3dff','#ff5c7a','#fff4d0']});
function flame(k, s) {
  const c = TONES[k], id = 'g' + uid++;
  const stops = k === 'rainbow' ? ['#ffd23d','#ff7a1a','#ff2468','#8f3dff','#25d8ee'] : [c[1], c[0]];
  return `<svg class="fl" style="--g:${c[0]}" width="${s}" height="${s*1.2}" viewBox="0 0 100 120" aria-hidden="true"><defs><linearGradient id="${id}" x1="0" y1="1" x2="0" y2="0">${stops.map((x,i) => `<stop offset="${i/(stops.length-1)}" stop-color="${x}"/>`).join('')}</linearGradient></defs><path fill="url(#${id})" d="${FLAME}"/><path fill="${c[1]}" d="M52 44c4 18 22 27 22 45 0 15-11 25-24 25S26 105 26 91c0-12 7-19 13-26 1 8 4 11 8 12-2-13 0-24 5-33Z"/><path fill="${c[2]}" d="M50 76c3 11 13 16 13 26 0 8-6 13-13 13s-13-5-13-12c0-10 9-15 13-27Z"/></svg>`;
}

// phone screens (illustration, placeholder names)
const card = (i, h, cls = 'row') => `<div class="c ${cls}" style="--i:${i}">${h}</div>`;
const friend = (i, he, en, n, k) => card(i, `<div class="av"><i>${t(he,en)}</i></div><div class="grow"><b>${t('חבר '+he,'Friend '+en)}</b><small>${t('נשלח היום','Sent today')}</small></div><div class="badge">${flame(k,34)}${n}</div>`);
const badge = (i, k, he, en, whe, wen, on) => card(i, `${flame(k,58)}<b>${t(he,en)}</b><small>${t(whe,wen)}</small>`, 'medal' + (on ? '' : ' locked'));
const head = (he, en) => `<div class="h">${t(he,en)}</div>`;
const views = [
  head('ערב טוב','Good evening')
  + card(1, `${flame('orange',104)}<div><div class="big" data-n="47">47</div><small>${t('ימים ברצף','day streak')}</small></div>`, 'row mid')
  + card(2, `<div class="grow"><small>${t('השליחה הבאה','Next send')}</small><b style="font-size:40px">23:00</b></div><div class="badge">3 <small>${t('חברים','friends')}</small></div>`)
  + friend(3,'א','A',340,'purple') + friend(4,'ב','B',74,'pink')
  + `<div class="cta">${t('שליחה עכשיו','Send now')}</div>`,
  head('חברים','Friends')
  + friend(1,'א','A',340,'purple') + friend(2,'ב','B',74,'pink') + friend(3,'ג','C',12,'orange') + friend(4,'ד','D',215,'blue') + friend(5,'ה','E',3,'yellow'),
  head('הישגים','Achievements') + '<div class="medals">'
  + badge(1,'yellow','ניצוץ ראשון','First spark','הודעה ראשונה','First message',1)
  + badge(2,'orange','שבוע שלם','One week','7 ימים ברצף','7 days in a row',1)
  + badge(3,'pink','חודש שלם','One month','30 ימים ברצף','30 days in a row',1)
  + badge(4,'blue','יהלום','Diamond','47 / 100','47 / 100')
  + badge(5,'purple','חבורה','Squad','3 / 5','3 / 5')
  + badge(6,'gold','שנה שלמה','One year','47 / 365','47 / 365') + '</div>'];
$('app').innerHTML = views.map((v, i) => `<div class="view${i ? '' : ' cur'}">${v}</div>`).join('') + '<div class="nav"><i></i><i></i><i></i><s></s></div>';

// side thickness of the phone
for (let i = 1; i <= 18; i++) {
  const d = document.createElement('div');
  d.className = 'slab';
  d.style.cssText = `transform:translateZ(${-i*2.2}px);background:${i<3?'linear-gradient(150deg,#f1efff,#6c6a86 22%,#2e2d40 50%,#8a86ad 78%,#d9c4ff)':i>16?'#4b4962':'linear-gradient(120deg,#55536f,#17161f 30%,#23222f 70%,#6a3a6e)'}`;
  $('phone').prepend(d);
}
const float = (x, y, r, delay, c, html) => `<div class="f" style="left:${x}px;top:${y}px;--r:${r}deg;--c:${c};--k:${delay};animation-delay:${1+delay*.18}s,-${delay*1.3}s">${html}</div>`;
$('float').innerHTML =
  float(0,330,-10,0,'#a66bff',`${flame('purple',86)}<strong>340</strong>`) +
  float(640,170,10,1,'#fe2c55',`${flame('pink',86)}<strong>74</strong>`) +
  float(0,850,-7,2,'#25f4ee',`<strong>23:00</strong>${t('שליחה יומית','Daily send')}`) +
  float(640,890,8,3,'#25f4ee',`<strong>✓</strong>${t('נשלח היום','Sent today')}`);
document.querySelectorAll('[data-flame]').forEach(e => e.innerHTML = flame(e.dataset.flame, +e.dataset.size || 40));

// streak colours, same thresholds as the app
const TIERS = [['yellow',0,'צהוב','Yellow'],['orange',7,'כתום','Orange'],['redpink',60,'אדום ורוד','Red pink'],['blue',200,'כחול','Blue'],['purple',300,'סגול','Purple'],['emerald',500,'אזמרגד','Emerald'],['gold',700,'זהב','Gold'],['rainbow',1000,'קשת','Rainbow']];
$('tiers').innerHTML = TIERS.map(([k,n,he,en], i) => `<button type="button" aria-pressed="false" data-i="${i}" style="--g:${TONES[k][0]}">${flame(k,22)}<span><b>${t(he,en)}</b><small>${n ? t(`מ-${n} ימים`,`${n}+ days`) : t('מההתחלה','From the start')}</small></span></button>`).join('');
const big = $('tierflame');
big.innerHTML = TIERS.map(([k]) => flame(k, 250)).join('');
let tier = -1, tierHeld = false;
function setTier(i) {
  tier = i;
  [...big.children].forEach((s, j) => s.classList.toggle('cur', i === j));
  [...$('tiers').children].forEach((b, j) => b.setAttribute('aria-pressed', i === j));
  big.parentNode.style.setProperty('--g', TONES[TIERS[i][0]][0]);
}
$('tiers').onclick = e => { const b = e.target.closest('button'); if (b) { tierHeld = true; setTier(+b.dataset.i); } };
setTier(1);

// language: ?lang= wins, then the saved choice; Hebrew by default
const store = { get: k => { try { return localStorage.getItem(k) } catch { return null } }, set: (k, v) => { try { localStorage.setItem(k, v) } catch {} } };
function setLang(l) {
  root.lang = l;
  root.dir = l === 'he' ? 'rtl' : 'ltr';
  document.title = l === 'he' ? 'Streak Saver · שומרים על הלהבה' : 'Streak Saver · Keep the flame alive';
}
setLang((new URLSearchParams(location.search).get('lang') || store.get('lang')) === 'en' ? 'en' : 'he');
$('lang').hidden = false;
$('lang').onclick = () => { const l = root.lang === 'he' ? 'en' : 'he'; setLang(l); store.set('lang', l); };

$('motion').hidden = false;
$('motion').onclick = () => { $('motion').setAttribute('aria-pressed', root.classList.toggle('still')); wake(); };

if (ANDROID_RELEASED) {
  const a = $('android');
  a.href = ANDROID_URL;
  a.removeAttribute('aria-disabled');
  a.removeAttribute('role');
  a.innerHTML = t('הורדת APK','Download APK');
}

const calm = () => reduce.matches || root.classList.contains('still');

// embers: one canvas, pre-drawn round glow sprites
const cv = $('embers'), cx = cv.getContext('2d');
const sprite = c => { const s = document.createElement('canvas'); s.width = s.height = 32; const g = s.getContext('2d'), r = g.createRadialGradient(16,16,0,16,16,16); r.addColorStop(0,'#fff'); r.addColorStop(.18,c); r.addColorStop(.45,c+'55'); r.addColorStop(1,c+'00'); g.fillStyle = r; g.fillRect(0,0,32,32); return s; };
const SPR = ['#ffb01f','#ff6a1a','#fe2c55','#d070ff','#25f4ee'].map(sprite);
let parts = [], W, H;
const size = () => { const d = Math.min(devicePixelRatio, 1.5); W = innerWidth; H = innerHeight; cv.width = W*d; cv.height = H*d; cx.setTransform(d,0,0,d,0,0); };
size(); addEventListener('resize', size);
const spark = (x, y, vx, vy, life, r, s) => parts.length < 130 && parts.push({x,y,vx,vy,life,age:0,r,s,p:Math.random()*7});
const rnd = (a, b) => a + Math.random()*(b-a);
const burst = el => { if (calm()) return; const b = el.getBoundingClientRect(); for (let i = 0; i < 14; i++) spark(b.left + rnd(.15,.85)*b.width, b.top + rnd(.4,.9)*b.height, rnd(-40,40), rnd(-120,-30), rnd(.7,1.5), rnd(5,11), SPR[i%3]); };

// reveal; feature tiles light up out of a flame outline
if ('IntersectionObserver' in window) {
  root.classList.add('js');
  document.querySelectorAll('.ignite').forEach(e => e.insertAdjacentHTML('beforeend', `<svg class="outline" viewBox="0 0 100 120" aria-hidden="true" style="--g:${TONES[e.dataset.tone][0]}"><path pathLength="1" d="${FLAME}"/></svg>`));
  const io = new IntersectionObserver(es => es.filter(e => e.isIntersecting).forEach((e, i) => {
    const el = e.target; io.unobserve(el);
    el.style.setProperty('--wait', i*130 + 'ms');
    el.classList.add('on');
    if (el.classList.contains('ignite')) setTimeout(() => burst(el), 380 + i*130);
  }), {threshold:.18});
  document.querySelectorAll('.reveal,.ignite,.fuse').forEach(e => io.observe(e));
}

// phone screens
let view = 0, since = 0;
const screens = [...document.querySelectorAll('.view')];
function show(i) {
  view = i; since = 0;
  screens.forEach((s, j) => { s.classList.toggle('cur', i === j); s.classList.toggle('past', j < i); });
  [...$('tabs').children].forEach((b, j) => b.setAttribute('aria-pressed', i === j));
  $('app').style.setProperty('--tab', i);
}
let held = false;
$('tabs').onclick = e => { const b = e.target.closest('button'); if (b) { held = true; show([...$('tabs').children].indexOf(b)); } };

// pointer position (mouse only)
let mx = 0, my = 0, moved = -1e9;
addEventListener('pointermove', e => {
  if (e.pointerType !== 'mouse') return;
  mx = e.clientX/innerWidth - .5; my = e.clientY/innerHeight - .5; moved = performance.now();
}, {passive:true});

// one frame loop: tilt, glass reflection, screen cycle, colour cycle, embers
const seen = {};
const watch = (k, el) => { seen[k] = true; if ('IntersectionObserver' in window) new IntersectionObserver(es => seen[k] = es[0].isIntersecting).observe(el); };
watch('phone', $('stage')); watch('tiers', document.querySelector('.colors')); watch('title', document.querySelector('h1'));
let ry = 0, rx = 0, last = 0, tierT = 0, emitT = 0, raf = 0;
function frame(now) {
  raf = 0;
  if (calm()) { cx.clearRect(0,0,W,H); parts = []; return; }
  const dt = Math.min(.05, (now - last)/1000 || .016); last = now;
  if (seen.phone) {
    const idle = now - moved > 2500;
    const ty = idle ? Math.sin(now/2300)*6 : mx*22, tx = idle ? Math.cos(now/3100)*3 : -my*12;
    const k = 1 - Math.exp(-dt*6); ry += (ty-ry)*k; rx += (tx-rx)*k;
    const p = $('phone').style;
    p.setProperty('--ry', ry.toFixed(2)+'deg'); p.setProperty('--rx', rx.toFixed(2)+'deg');
    p.setProperty('--gx', (-ry*3.2 - rx).toFixed(1)+'%');
    if (!held && (since += dt) > 4.2) show((view+1)%3);
  }
  if (seen.tiers && !tierHeld && (tierT += dt) > 2.4) { tierT = 0; setTier((tier+1)%TIERS.length); }
  if ((emitT += dt) > .16) {
    emitT = 0;
    spark(rnd(0,W), H+10, rnd(-14,14), rnd(-90,-40), rnd(6,11), rnd(4,9), SPR[Math.random()*5|0]);
    if (seen.title) { const b = document.querySelector('h1 em').getClientRects(); for (const r of b) if (r.width) { spark(r.left + rnd(.05,.95)*r.width, r.top + r.height*rnd(.2,.55), rnd(-10,10), rnd(-55,-25), rnd(1,2), rnd(4,8), SPR[Math.random()*3|0]); break; } }
  }
  cx.clearRect(0,0,W,H);
  cx.globalCompositeOperation = 'lighter';
  parts = parts.filter(q => (q.age += dt) < q.life);
  for (const q of parts) {
    q.x += (q.vx + Math.sin(q.p + q.age*2.4)*14)*dt; q.y += q.vy*dt;
    const f = q.age/q.life;
    cx.globalAlpha = Math.min(1, f*6) * (1-f) * .95;
    const d = q.r*(1.25 - f*.6);
    cx.drawImage(q.s, q.x-d, q.y-d, d*2, d*2);
  }
  raf = requestAnimationFrame(frame);
}
function wake() { if (!raf) { last = performance.now(); raf = requestAnimationFrame(frame); } }
reduce.addEventListener('change', wake);
wake();

// streak counter
if (!calm()) {
  const el = document.querySelector('[data-n]'), t0 = performance.now() + 600;
  requestAnimationFrame(function tick(now) {
    const p = Math.min(1, Math.max(0, (now - t0)/1600));
    el.textContent = Math.round(el.dataset.n * (1 - (1-p)**3));
    if (p < 1) requestAnimationFrame(tick);
  });
}

// feature the visitor's own platform
const ua = navigator.userAgent;
const os = /android/i.test(ua) ? 'android' : /iphone|ipad|ipod/i.test(ua) || (/mac/i.test(ua) && navigator.maxTouchPoints > 1) ? 'iPhone' : /windows/i.test(ua) ? 'Windows' : /mac/i.test(ua) ? 'Mac' : '';
const cards = [...document.querySelectorAll('#download .grid .card')];
const byName = n => cards.find(c => c.querySelector('h3').textContent === n);
const win = byName('Windows');
if (win) {
  win.classList.remove('soon');
  win.querySelector('strong').innerHTML = t('תצוגה מקדימה','Preview');
  win.querySelector('p').innerHTML = t('לצפייה בעיצוב בלבד: התחברות ושליחה עוד לא פועלות. מחלצים את הקובץ ופותחים את TiktokStreakSaver.exe.','Look only: sign-in and sending do not work yet. Unzip and open TiktokStreakSaver.exe.');
  win.insertAdjacentHTML('beforeend', `<a class="ghost dl" href="https://github.com/LEONTHEBSS/TiktokStreakSaver/releases/download/v0.1.102/StreakSaver-Windows-preview.zip">${t('הורדה','Download')}</a>`);
}
const iph = byName('iPhone');
if (iph) {
  iph.classList.remove('soon');
  iph.querySelector('strong').innerHTML = t('גרסת ניסוי','Test version');
  iph.querySelector('p').innerHTML = t('עוד לא נוסתה על אייפון אמיתי. מתקינים מהמחשב עם Sideloadly ומחדשים את ההתקנה כל 7 ימים. לא אוטומטית לגמרי, ובלי שליחת מדבקות.','Not yet tried on a real iPhone. Install it from a computer with Sideloadly and renew the install every 7 days. Not fully automatic, and no sticker sending yet.');
  iph.insertAdjacentHTML('beforeend', `<a class="ghost dl" href="${IPHONE_URL}">${t('הורדה','Download')}</a>`);
}
const mine = os === 'android' ? document.querySelector('#download .android') : byName(os);
if (mine) {
  mine.classList.add('mine');
  const top = document.querySelector('.hero .actions .cta');
  top.innerHTML = os === 'android' ? t('הורדה לאנדרואיד','Download for Android') : os === 'Windows' ? t('תצוגה ל-Windows','Windows preview') : os === 'iPhone' ? t('גרסת ניסוי לאייפון','iPhone test version') : t('מצב הגרסה ל-' + os, os + ' status');
}
document.querySelector('#download .android p').insertAdjacentHTML('afterend', `<p>${t('התקנה: מורידים, פותחים את הקובץ ומאשרים התקנה ממקור לא מוכר. נבדק באמולטור בלבד.','Install: download, open the file and allow unknown sources. Tested on an emulator only.')}</p>`);
// things are born out of a flame: it bursts up, the element emerges from it
const fx = document.createElement('div');
fx.className = 'fx'; fx.setAttribute('aria-hidden','true'); document.body.append(fx);
let born = [];
function erupt(el, o = {}) {
  if (calm() || !el.animate) return;
  const {delay = 0, tone = 'orange', emerge = true, max = 300, text = false} = o;
  if (emerge) born.push(el.animate([
    {opacity:0, scale:'.35', translate:'0 50px'},
    {opacity:1, scale:'1.05', translate:'0 -6px', offset:.7},
    {opacity:1, scale:'1', translate:'0 0'}], {duration:850, delay:delay+230, easing:'cubic-bezier(.2,.8,.25,1)', fill:'backwards'}));
  const wait = setTimeout(() => {
    if (calm()) return;
    let r;
    if (text) { const g = document.createRange(); g.selectNodeContents(el); r = g.getBoundingClientRect(); } else r = el.getBoundingClientRect();
    if (!r.width || r.bottom < 0 || r.top > innerHeight) return;
    const s = Math.min(max, Math.max(70, r.height*1.05, text ? r.width*.35 : 0));
    const x = r.left + r.width/2 + scrollX, y = r.top + r.height*.82 + scrollY;
    [[0,1,0,0],[-.48,.62,-16,70],[.48,.55,18,120]].forEach(([dx, k, rot, lag]) => {
      const d = document.createElement('div'), w = s*k;
      d.innerHTML = flame(tone, w);
      d.style.cssText = `left:${x + dx*s - w/2}px;top:${y - w*1.2}px`;
      fx.append(d);
      born.push(d.animate([
        {opacity:0, transform:`translateY(30%) rotate(${rot}deg) scale(.2,.1)`},
        {opacity:.95, transform:`translateY(0) rotate(${rot/2}deg) scale(.9,1.18)`, offset:.32},
        {opacity:.7, transform:`translateY(-12%) rotate(${-rot/3}deg) scale(1.08,1)`, offset:.55},
        {opacity:0, transform:`translateY(-55%) rotate(0deg) scale(.45,1.35)`}], {duration:1050, delay:lag, easing:'ease-out', fill:'both'}));
      born[born.length-1].onfinish = () => d.remove();
    });
    burst(el);
  }, delay);
  born.push({cancel: () => clearTimeout(wait)});
}
$('motion').addEventListener('click', () => { if (calm()) { born.forEach(a => a.cancel()); born = []; fx.textContent = ''; } });

if ('IntersectionObserver' in window && !calm()) {
  root.classList.add('born');
  erupt(document.querySelector('h1'), {delay:80, max:240, tone:'pink'});
  erupt(document.querySelector('.rig'), {delay:250, max:420, tone:'orange'});
  document.querySelectorAll('.f').forEach((f, i) => erupt(f, {delay:900 + i*220, max:140, tone:['purple','pink','cyan','cyan'][i]}));
  const bio = new IntersectionObserver(es => es.filter(e => e.isIntersecting).forEach((e, i) => {
    const el = e.target; bio.unobserve(el);
    const tile = el.classList.contains('tile');
    erupt(el, {delay:i*130, emerge:!tile, text:el.tagName === 'H2', tone:el.dataset.tone || (el.tagName === 'H2' ? 'orange' : 'purple'), max:tile ? 210 : el.tagName === 'H2' ? 150 : 260});
  }), {threshold:.3});
  document.querySelectorAll('main h2, .tile, .android, #download .grid .card, .big-flame').forEach(e => bio.observe(e));
}
