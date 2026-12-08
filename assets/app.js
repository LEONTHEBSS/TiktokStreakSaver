// Flip to true once a GitHub release with an APK exists.
const ANDROID_RELEASED = true;
const ANDROID_URL = 'https://github.com/LEONTHEBSS/TiktokStreakSaver/releases/download/v0.1.102/StreakSaver-0.1.102.apk';

const $ = id => document.getElementById(id);
const root = document.documentElement;
const reduce = matchMedia('(prefers-reduced-motion:reduce)');
const t = (he, en) => `<span lang="he">${he}</span><span lang="en">${en}</span>`;

let uid = 0;
const TONES = {orange:['#ff6a1a','#ffb01f','#fff1c2'],pink:['#ff2468','#ff6fa0','#ffe0ec'],purple:['#8f3dff','#d070ff','#f4e1ff'],cyan:['#2f8cff','#4fe6f0','#e8feff']};
function flame(k, s) {
  const c = TONES[k], id = 'g' + uid++;
  return `<svg class="fl" style="--g:${c[0]}" width="${s}" height="${s*1.2}" viewBox="0 0 100 120" aria-hidden="true"><defs><linearGradient id="${id}" x1="0" y1="1" x2="0" y2="0"><stop offset="0" stop-color="${c[1]}"/><stop offset="1" stop-color="${c[0]}"/></linearGradient></defs><path fill="url(#${id})" d="M52 2C58 28 90 42 90 76c0 25-18 42-40 42S10 101 10 77c0-17 9-29 18-37 0 12 5 18 11 20C33 38 40 17 52 2Z"/><path fill="${c[1]}" d="M52 44c4 18 22 27 22 45 0 15-11 25-24 25S26 105 26 91c0-12 7-19 13-26 1 8 4 11 8 12-2-13 0-24 5-33Z"/><path fill="${c[2]}" d="M50 76c3 11 13 16 13 26 0 8-6 13-13 13s-13-5-13-12c0-10 9-15 13-27Z"/></svg>`;
}

// phone screen (illustration, placeholder names)
const card = (i, h, cls = 'row') => `<div class="c ${cls}" style="--i:${i}">${h}</div>`;
const friend = (i, he, en, n, k) => card(i, `<div class="av"><i>${t(he,en)}</i></div><div class="grow"><b>${t('חבר '+he,'Friend '+en)}</b><small>${t('נשלח היום','Sent today')}</small></div><div class="badge">${flame(k,34)}${n}</div>`);
$('app').innerHTML = `<div class="h">${t('ערב טוב','Good evening')}</div>`
  + card(1, `${flame('orange',104)}<div><div class="big" data-n="47">47</div><small>${t('ימים ברצף','day streak')}</small></div>`, 'row mid')
  + card(2, `<div class="grow"><small>${t('השליחה הבאה','Next send')}</small><b style="font-size:40px">23:00</b></div><div class="badge">3 <small>${t('חברים','friends')}</small></div>`)
  + friend(3,'א','A',214,'purple') + friend(4,'ב','B',58,'pink') + friend(5,'ג','C',12,'orange')
  + `<div class="cta">${t('שליחה עכשיו','Send now')}</div>`;

// side thickness of the phone
for (let i = 1; i <= 20; i++) {
  const d = document.createElement('div');
  d.className = 'slab';
  d.style.cssText = `transform:translateZ(${-i*2}px);background:${i<4?'#6c6a86':'linear-gradient(120deg,#3a3952,#17161f 50%,#4a2a55)'};${i===20?'box-shadow:-40px 70px 100px 10px #000b':''}`;
  $('phone').prepend(d);
}
const float = (x, y, r, delay, c, html) => `<div class="f" style="left:${x}px;top:${y}px;--r:${r}deg;--c:${c};animation-delay:-${delay}s">${html}</div>`;
$('float').innerHTML =
  float(0,360,-10,0,'#a66bff',`${flame('purple',86)}<strong>214</strong>`) +
  float(655,180,10,2,'#fe2c55',`${flame('pink',86)}<strong>58</strong>`) +
  float(0,860,-7,3,'#25f4ee',`<strong>23:00</strong>${t('שליחה יומית','Daily send')}`) +
  float(655,900,8,1,'#25f4ee',`<strong>✓</strong>${t('נשלח היום','Sent today')}`);
document.querySelectorAll('[data-flame]').forEach(e => e.innerHTML = flame(e.dataset.flame, 40));

for (let i = 0; i < 28; i++) {
  const d = document.createElement('i'), c = ['#25f4ee','#fe2c55','#ffb01f','#d070ff'][i%4], w = 2 + Math.random()*4;
  d.className = 'sp';
  d.style.cssText = `left:${Math.random()*100}%;width:${w}px;height:${w}px;background:${c};box-shadow:0 0 ${w*3}px ${c};opacity:0;--x:${Math.random()*160-80}px;animation-duration:${9+Math.random()*14}s;animation-delay:-${Math.random()*20}s`;
  $('sparks').append(d);
}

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
$('motion').onclick = () => $('motion').setAttribute('aria-pressed', root.classList.toggle('still'));

if (ANDROID_RELEASED) {
  const a = $('android');
  a.href = ANDROID_URL;
  a.removeAttribute('aria-disabled');
  a.removeAttribute('role');
  a.innerHTML = t('הורדת APK','Download APK');
}

// scroll reveal
if ('IntersectionObserver' in window) {
  root.classList.add('js');
  const io = new IntersectionObserver(es => es.forEach(e => { if (e.isIntersecting) { e.target.classList.add('on'); io.unobserve(e.target); } }), {threshold:.1});
  document.querySelectorAll('.reveal').forEach(e => io.observe(e));
}

// pointer tilt of the phone (mouse only)
const calm = () => reduce.matches || root.classList.contains('still');
addEventListener('pointermove', e => {
  if (calm() || e.pointerType !== 'mouse') return;
  $('phone').style.setProperty('--ry', (e.clientX/innerWidth - .5)*22 + 'deg');
  $('phone').style.setProperty('--rx', (.5 - e.clientY/innerHeight)*12 + 'deg');
}, {passive:true});

// streak counter
if (!calm()) {
  const el = document.querySelector('[data-n]'), t0 = performance.now();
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
const mine = os === 'android' ? document.querySelector('#download .android') : byName(os);
if (mine) {
  mine.classList.add('mine');
  const top = document.querySelector('.hero .actions .cta');
  top.innerHTML = os === 'android' ? t('הורדה לאנדרואיד','Download for Android') : os === 'Windows' ? t('תצוגה ל-Windows','Windows preview') : t('מצב הגרסה ל-' + os, os + ' status');
}
document.querySelector('#download .android p').insertAdjacentHTML('afterend', `<p>${t('התקנה: מורידים, פותחים את הקובץ ומאשרים התקנה ממקור לא מוכר. נבדק באמולטור בלבד.','Install: download, open the file and allow unknown sources. Tested on an emulator only.')}</p>`);