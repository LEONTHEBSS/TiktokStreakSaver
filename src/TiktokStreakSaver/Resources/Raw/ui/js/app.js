// Streak Saver UI. All data comes from window.StreakBridge (js/bridge.js).
const B = window.StreakBridge;
const $ = s => document.querySelector(s);
const root = document.documentElement;
const stage = $('#stage');
const osReduce = matchMedia('(prefers-reduced-motion:reduce)');
const esc = s => String(s).replace(/[&<>"]/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c]));

/* ---------- words ---------- */
const W = {
  he: {
    lobby: 'ראשי', friends: 'צ׳אטים', history: 'היסטוריה', achievements: 'הישגים', settings: 'הגדרות',
    morning: 'בוקר טוב', noon: 'צהריים טובים', evening: 'ערב טוב', night: 'לילה טוב',
    dayStreak: 'ימים ברצף', hint: 'הקשה: ניצוצות. לחיצה ארוכה: שליחה לכל הנבחרים',
    holdLabel: 'הלהבה שלך. לחיצה ארוכה שולחת לכל הנבחרים',
    nextSend: 'השליחה הבאה בעוד', at: 'בשעה {t}', selected: '{n} נבחרו',
    sendAll: 'שליחה לכל הנבחרים ({n})', sending: 'שולחים…', sent: 'נשלח ל-{n} חברים', noneSel: 'קודם בוחרים חברים בצ׳אטים',
    today: 'היום', sentToday: 'נשלח היום', pending: 'ממתין להיום', appStreak: 'ימים שפתחת את האפליקציה', seeAll: 'לכל הצ׳אטים',
    friendsSub: 'בוחרים למי לשלוח. רצפים מופיעים ראשונים.', search: 'חיפוש חבר',
    all: 'הכול', withStreak: 'עם רצף', favs: 'מועדפים', chosen: 'נבחרים', selectAll: 'בחירת כולם', clear: 'ניקוי',
    ago: 'נשלח לפני {x}', left: 'עוד {h} ש׳', h: '{n} ש׳', m: '{n} דק׳', fav: 'מועדף', streakOf: 'רצף של {n} ימים',
    noMatch: 'אין תוצאות', noMatchP: 'נסו שם אחר או נקו את הסינון.',
    autoSend: 'שליחה אוטומטית יומית', autoOff: 'שליחה אוטומטית כבויה', update: 'בדיקת עדכון', started: 'השליחה התחילה', noChats: 'עדיין אין צ׳אטים', noChatsP: 'לחצו רענון כדי לייבא את רשימת הצ׳אטים מ-TikTok.', refresh: 'רענון', est: 'הערכה', estNote: 'המספרים הם הערכה של האפליקציה: עד +1 ליום לכל חבר, רק אחרי שליחה מאושרת. הם לא נקראים מ-TikTok.', setStreak: 'עריכת הרצף', openChat: 'פתיחת הצ׳אט', importing: 'מייבאים את רשימת הצ׳אטים…', importFail: 'לא הצלחנו לייבא צ׳אטים', importFailP: 'ודאו שאתם מחוברים ונסו שוב. אם זה נכשל שוב, פתחו את הצ׳אטים ב-TikTok וחזרו.', retry: 'ניסיון חוזר', skippedN: '{n} כבר קיבלו היום ודולגו', ftime: 'שעת שליחה לחבר', ftimeP: 'ברירת המחדל היא {t}. אפשר לקבוע שעה אחרת רק לחבר הזה.', ftimeReset: 'חזרה לשעה הרגילה', save: 'שמירה',
    back: 'חזרה לצ׳אטים', pickSel: 'בחרו מדבקה לשליחה', stickers: 'מדבקות', sendSticker: 'שליחה',
    picked: 'נבחרה: {s}', sendingMsg: 'שולח…', delivered: 'נשלח', notSent: 'לא נשלח', selectFriend: 'בחירה לשליחה אוטומטית',
    chatEmpty: 'עוד אין הודעות', chatEmptyP: 'בחרו מדבקה ולחצו על שליחה כדי להתחיל.',
    streakUp: 'הרצף עלה ל-{n}', sentKeep: 'המדבקה נשלחה', sendFailed: 'השליחה נכשלה. הרצף לא השתנה.', stkSoon: 'באייפון שליחת מדבקות מהאפליקציה תגיע בקרוב. הודעת הרצף היומית נשלחת כרגיל.', chatLoadFail: 'לא הצלחנו לטעון את השיחה', you: 'אתם',
    login: 'צריך להתחבר ל-TikTok', loginP: 'כדי לטעון את הצ׳אטים והרצפים שלכם. ההתחברות נשמרת רק במכשיר הזה.', signIn: 'התחברות', signedIn: 'מחובר',
    rate: 'הצלחה', month: 'שליחות החודש', longest: 'הרצף הארוך', recent: 'שליחות אחרונות',
    ok: 'נשלח', miss: 'פוספס', runSent: '{n} הודעות נשלחו', runFail: '{f} נכשלו', noRuns: 'עוד אין שליחות', noRunsP: 'אחרי השליחה הראשונה כל יום יופיע כאן.', sendNow: 'שליחה עכשיו',
    rank: 'להבה כתומה', points: '{n} הודעות נשלחו', toNext: 'עוד {n} לדרגה הבאה', earned: 'הושג', close: 'סגירה',
    concept: 'קונספט', conceptP: 'כל קונספט משנה צבעים, כרטיסים, מספרים ולוגו. אחר כך אפשר לשנות כל דבר.',
    glass: 'זכוכית נוזלית', neon: 'ניאון עתידני', real3d: 'תלת־ממד', game: 'משחק יוקרתי', minimal: 'יוקרה נקייה',
    look: 'מראה', mode: 'תצוגה', dark: 'כהה', light: 'בהיר', auto: 'כמו המכשיר', lang: 'שפה',
    motion: 'הפחתת תנועה', motionP: 'מכבה אנימציות וניצוצות',
    sending2: 'שליחה', time: 'שעת שליחה יומית', msg: 'ההודעה', msgP: 'נשלחת כמו שהיא לכל הנבחרים',
    remind: 'תזכורת לפני השליחה', remindP: 'התראה שעה ו-10 דקות לפני השליחה האוטומטית', skip: 'לדלג על מי שכבר קיבל הודעה היום', skipP: 'בשליחה ידנית תוצג אפשרות לשלוח שוב',
    account: 'חשבון', frame: 'מסגרת לפרופיל', signOut: 'התנתקות', signOutQ: 'להתנתק מ-TikTok?', signOutP: 'השליחה האוטומטית תיעצר עד שתתחברו שוב.', cancel: 'ביטול',
    preview: 'מצבי תצוגה (אב־טיפוס)', demoOut: 'להציג כמנותק', demoEmpty: 'להציג בלי נתונים',
  },
  en: {
    lobby: 'Home', friends: 'Chats', history: 'History', achievements: 'Awards', settings: 'Settings',
    morning: 'Good morning', noon: 'Good afternoon', evening: 'Good evening', night: 'Good night',
    dayStreak: 'day streak', hint: 'Tap for sparks. Hold to send to everyone selected.',
    holdLabel: 'Your flame. Hold to send to everyone selected',
    nextSend: 'Next send in', at: 'at {t}', selected: '{n} selected',
    sendAll: 'Send to all selected ({n})', sending: 'Sending…', sent: 'Sent to {n} friends', noneSel: 'Choose friends in Chats first',
    today: 'Today', sentToday: 'Sent today', pending: 'Pending today', appStreak: 'days you opened the app', seeAll: 'All chats',
    friendsSub: 'Choose who gets your message. Streaks come first.', search: 'Search friends',
    all: 'All', withStreak: 'With streak', favs: 'Favourites', chosen: 'Selected', selectAll: 'Select all', clear: 'Clear',
    ago: 'Sent {x} ago', left: '{h}h left', h: '{n}h', m: '{n}m', fav: 'Favourite', streakOf: '{n} day streak',
    noMatch: 'No matches', noMatchP: 'Try another name or clear the filter.',
    autoSend: 'Send automatically every day', autoOff: 'Automatic sending is off', update: 'Check for update', started: 'Sending started', noChats: 'No chats yet', noChatsP: 'Tap refresh to import your TikTok chat list.', refresh: 'Refresh', est: 'estimate', estNote: "Numbers are the app's own estimate: at most +1 per day per friend, only after a confirmed send. They are not read from TikTok.", setStreak: 'Edit streak', openChat: 'Open chat', importing: 'Importing your chat list…', importFail: 'Could not import chats', importFailP: 'Make sure you are signed in and try again. If it fails again, open your chats in TikTok and come back.', retry: 'Try again', skippedN: '{n} already sent today, skipped', ftime: 'Send time for this friend', ftimeP: 'The default is {t}. Set a different time for this friend only.', ftimeReset: 'Use the shared time', save: 'Save',
    back: 'Back to chats', pickSel: 'Pick a sticker to send', stickers: 'Stickers', sendSticker: 'Send',
    picked: 'Selected: {s}', sendingMsg: 'Sending…', delivered: 'Sent', notSent: 'Not sent', retry: 'Retry', selectFriend: 'Include in automatic send',
    chatEmpty: 'No messages yet', chatEmptyP: 'Pick a sticker and press Send to start.',
    streakUp: 'Streak is now {n}', sentKeep: 'Sticker sent', sendFailed: 'Send failed. Your streak did not change.', stkSoon: 'On iPhone, sending stickers from the app is coming soon. The daily streak message still goes out.', chatLoadFail: 'Could not load this chat', you: 'You',
    login: 'Sign in to TikTok', loginP: 'to load your chats and streaks. Your sign-in is kept on this device only.', signIn: 'Sign in', signedIn: 'Signed in',
    rate: 'Success rate', month: 'Sends this month', longest: 'Longest streak', recent: 'Recent sends',
    ok: 'Sent', miss: 'Missed', runSent: '{n} messages sent', runFail: '{f} failed', noRuns: 'No sends yet', noRunsP: 'After your first send, every day shows up here.', sendNow: 'Send now',
    rank: 'Orange flame', points: '{n} messages sent', toNext: '{n} to the next rank', earned: 'Earned', close: 'Close',
    concept: 'Concept', conceptP: 'Each concept changes colours, cards, numbers and the logo. You can still change anything after.',
    glass: 'Liquid Glass', neon: 'Neon Futurist', real3d: 'Realistic 3D', game: 'Luxury Game', minimal: 'Luxury Minimal',
    look: 'Look', mode: 'Theme', dark: 'Dark', light: 'Light', auto: 'Device', lang: 'Language',
    motion: 'Reduce motion', motionP: 'Turns off animation and sparks',
    sending2: 'Sending', time: 'Daily send time', msg: 'Message', msgP: 'Sent as written to everyone selected',
    remind: 'Reminder before sending', remindP: 'A notice 1 hour and 10 minutes before the automatic send', skip: 'Skip friends you already messaged today', skipP: 'Manual sends offer an option to send again',
    account: 'Account', frame: 'Profile frame', signOut: 'Sign out', signOutQ: 'Sign out of TikTok?', signOutP: 'Automatic sending stops until you sign in again.', cancel: 'Cancel',
    preview: 'Preview states (prototype)', demoOut: 'Show signed out', demoEmpty: 'Show with no data',
  },
};
let S = { view: 'lobby', filter: 'all', q: '', settings: {}, state: {}, friends: [], hist: { runs: [], days: {} }, ach: [], chat: null };
const L = () => S.settings.lang || 'he';
const tr = (k, v = {}) => (W[L()][k] || k).replace(/\{(\w+)\}/g, (_, x) => v[x]);
const nm = o => esc(o[L()]);
const fmtN = n => n.toLocaleString(L() === 'he' ? 'he-IL' : 'en-US');

/* ---------- art: the site's flame, tiers and logo ---------- */
const TONES = { orange: ['#ff6a1a', '#ffb01f', '#fff1c2'], redpink: ['#ff2468', '#ff6fa0', '#ffe0ec'], purple: ['#8f3dff', '#d070ff', '#f4e1ff'], cyan: ['#2f8cff', '#4fe6f0', '#e8feff'], yellow: ['#ffb300', '#ffe23d', '#fffbe0'], blue: ['#2456ff', '#3fb2ff', '#e0f4ff'], emerald: ['#00a35c', '#35f0a0', '#e4fff2'], gold: ['#c98a00', '#ffcf4a', '#fff6d6'], rainbow: ['#8f3dff', '#ff5c7a', '#fff4d0'], grey: ['#6d6a82', '#9a97b0', '#d9d7e6'] };
const TIERS = [['yellow', 0], ['orange', 7], ['redpink', 60], ['blue', 200], ['purple', 300], ['emerald', 500], ['gold', 700], ['rainbow', 1000]];
const tone = n => TIERS.filter(t => n >= t[1]).pop()[0];
const FLAME = 'M52 2C58 28 90 42 90 76c0 25-18 42-40 42S10 101 10 77c0-17 9-29 18-37 0 12 5 18 11 20C33 38 40 17 52 2Z';
let uid = 0;
function flame(k, s, cls = '') {
  const c = TONES[k], id = 'fg' + uid++;
  const stops = k === 'rainbow' ? ['#ffd23d', '#ff7a1a', '#ff2468', '#8f3dff', '#25d8ee'] : [c[1], c[0]];
  return `<svg class="fl ${cls}" style="--g:${c[0]}" width="${s}" height="${Math.round(s * 1.2)}" viewBox="0 0 100 120" aria-hidden="true"><defs><linearGradient id="${id}" x1="0" y1="1" x2="0" y2="0">${stops.map((x, i) => `<stop offset="${i / (stops.length - 1)}" stop-color="${x}"/>`).join('')}</linearGradient></defs><path fill="url(#${id})" d="${FLAME}"/><path fill="${c[1]}" d="M52 44c4 18 22 27 22 45 0 15-11 25-24 25S26 105 26 91c0-12 7-19 13-26 1 8 4 11 8 12-2-13 0-24 5-33Z"/><path fill="${c[2]}" d="M50 76c3 11 13 16 13 26 0 8-6 13-13 13s-13-5-13-12c0-10 9-15 13-27Z"/></svg>`;
}
const LOGO = 'M58,22 C59,33 66,38 71,45 C75,50.5 78,56 78,63 C78,76.5 67.5,86 54,86 C40.5,86 30,76.5 30,63 C30,54 34,47 40,41 C40.5,47 43,51 47,52.5 C45,40 49,29 58,22 Z M41.5,64.5 L51.5,74.5 L68,58 L63,53 L51.5,64.5 L46.5,59.5 Z';
// same flame-with-check, one dressing per concept
function logo(c, s = 44) {
  const id = 'lg' + uid++;
  const L = {
    glass: [['#FE2C55', '#A66BFF', '#25F4EE'], '#0B0B10', ''],
    neon: [['#ff1f6b', '#b44bff', '#00fff0'], '#04030a', `<path d="${LOGO}" fill="none" stroke="#00fff0" stroke-width="1.6" opacity=".9" transform="translate(-1.5 0)"/>`],
    real3d: [['#ff6a1a', '#ff2468', '#a66bff'], 'url(#b' + id + ')', `<path d="${LOGO}" fill="#3a0d2a" transform="translate(0 3)"/>`],
    game: [['#c98a00', '#ffcf4a', '#fff6d6'], '#2a1048', ''],
    minimal: [['#e8164a', '#7a3fe0', '#7a3fe0'], '#ffffff', ''],
  }[c];
  const rim = c === 'game' ? '<rect x="3" y="3" width="102" height="102" rx="22" fill="none" stroke="#ffcf4a" stroke-width="3"/>' : c === 'minimal' ? '<rect x="1" y="1" width="106" height="106" rx="23" fill="none" stroke="#17123022" stroke-width="2"/>' : '';
  return `<svg width="${s}" height="${s}" viewBox="0 0 108 108" aria-hidden="true"><defs><linearGradient id="${id}" x1="38" y1="84" x2="68" y2="24" gradientUnits="userSpaceOnUse">${L[0].map((x, i) => `<stop offset="${i / 2}" stop-color="${x}"/>`).join('')}</linearGradient><linearGradient id="b${id}" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#3a3354"/><stop offset="1" stop-color="#0f0c1c"/></linearGradient></defs><rect width="108" height="108" rx="24" fill="${L[1]}"/>${rim}${L[2]}<path fill="url(#${id})" d="${LOGO}"${c === 'neon' ? ' style="filter:drop-shadow(0 0 4px #ff1f6b)"' : ''}/></svg>`;
}
const I = {
  lobby: '<path d="M12 3c.6 3.5 5 5.5 5 10a5 5 0 0 1-10 0c0-2.3 1.2-3.8 2.4-5 .1 1.6.8 2.5 1.6 2.8C10.2 8 10.6 5 12 3Z"/>',
  friends: '<path d="M4 5h16v11H9l-5 4z"/><path d="M8 10h8M8 13h5"/>',
  history: '<rect x="3.5" y="5" width="17" height="15" rx="3"/><path d="M3.5 10h17M8 3v4M16 3v4"/>',
  achievements: '<circle cx="12" cy="9" r="5.5"/><path d="M8.5 13.5 7 21l5-2.5 5 2.5-1.5-7.5"/>',
  settings: '<circle cx="12" cy="12" r="3"/><path d="M12 2.5v3M12 18.5v3M2.5 12h3M18.5 12h3M5.3 5.3l2.1 2.1M16.6 16.6l2.1 2.1M5.3 18.7l2.1-2.1M16.6 7.4l2.1-2.1"/>',
  search: '<circle cx="11" cy="11" r="6.5"/><path d="m16 16 4.5 4.5"/>',
  send: '<path d="M21 3 10 14M21 3l-7 18-4-7-7-4z"/>',
  chev: '<path d="m9 6 6 6-6 6"/>',
  star: '<path d="m12 3 2.7 5.6 6.1.8-4.5 4.2 1.1 6L12 16.7 6.6 19.6l1.1-6L3.2 9.4l6.1-.8z"/>',
};
const ic = (k, cls = 'ic') => `<svg class="${cls}" viewBox="0 0 24 24" aria-hidden="true">${I[k]}</svg>`;
const hue = id => [262, 330, 190, 20, 290, 160, 210, 45][id.charCodeAt(1) % 8];
const avatar = f => `<span class="av" style="--avc:hsl(${hue(f.id)} 45% 22%)" aria-hidden="true">${esc([...f.name[L()]][0] || '?')}</span>`;
const VIEWS = ['lobby', 'friends', 'history', 'achievements', 'settings'];
// shared gradients used by checkboxes, the hold ring and empty-state art
document.body.insertAdjacentHTML('afterbegin', '<svg width="0" height="0" style="position:absolute" aria-hidden="true"><defs><linearGradient id="chkGrad" x1="0" y1="1" x2="0" y2="0"><stop offset="0" stop-color="#ff2468"/><stop offset=".6" stop-color="#ff7a1a"/><stop offset="1" stop-color="#ffd36b"/></linearGradient><linearGradient id="ringGrad"><stop offset="0" stop-color="#fe2c55"/><stop offset=".5" stop-color="#a66bff"/><stop offset="1" stop-color="#25f4ee"/></linearGradient><linearGradient id="artGrad" x1="0" y1="1" x2="0" y2="0"><stop offset="0" stop-color="#fe2c55"/><stop offset="1" stop-color="#25f4ee"/></linearGradient></defs></svg><div id="fx" aria-hidden="true"></div>');

/* ---------- helpers ---------- */
const hoursSince = iso => (Date.now() - new Date(iso)) / 36e5;
const since = iso => { const h = hoursSince(iso); return h < 1 ? tr('m', { n: Math.max(1, Math.round(h * 60)) }) : tr('h', { n: Math.round(h) }); };
const greet = () => { const h = new Date().getHours(); return tr(h < 5 ? 'night' : h < 12 ? 'morning' : h < 17 ? 'noon' : h < 22 ? 'evening' : 'night'); };
const selCount = () => S.friends.filter(f => f.selected && !f.paused).length;
const sortFriends = l => [...l].sort((a, b) => (b.streak > 0) - (a.streak > 0) || b.favorite - a.favorite || b.streak - a.streak);
const calm = () => osReduce.matches || S.settings.reduceMotion;
const card = (html, cls = '', em = true) => `<section class="card ${cls}"${em ? ' data-em' : ''}>${html}</section>`;
const art = () => `<div class="art"><svg class="outline" viewBox="0 0 100 120"><path d="${FLAME}"/></svg><i class="spark" style="top:24px;inset-inline-start:30px"></i><i class="spark" style="top:44px;inset-inline-end:22px;animation-delay:-1.2s"></i><i class="spark" style="top:12px;inset-inline-end:46px;animation-delay:-2s"></i></div>`;
const empty = (t, p, btn, act) => card(`${art()}<h2>${t}</h2><p>${p}</p>${btn ? `<button class="btn" data-act="${act}">${btn}</button>` : ''}`, 'empty');
const loginCard = () => empty(tr('login'), tr('loginP'), tr('signIn'), 'signin');
const sw = (k, on) => `<button class="sw" role="switch" aria-checked="${!!on}" data-set="${k}" aria-labelledby="l-${k}"></button>`;
const seg = (k, opts, cur) => `<div class="seg" role="radiogroup" aria-labelledby="l-${k}">${opts.map(([v, label]) => `<button role="radio" aria-checked="${cur === v}" data-seg="${k}" data-v="${v}">${label}</button>`).join('')}</div>`;

/* ---------- screens ---------- */
function lobby() {
  const st = S.state, n = selCount();
  const head = `<header class="hd"><div class="grow"><p class="sub">${greet()}</p><h1>${st.signedIn ? tr('dayStreak').replace(/^./, c => c.toUpperCase()) : 'Streak Saver'}</h1></div></header>`;
  if (!st.signedIn) return `<div class="screen">${head}${loginCard()}</div>`;
  const k = tone(st.streak);
  const today = sortFriends(S.friends).filter(f => f.selected).slice(0, 3);
  return `<div class="screen">${head}<div class="lobby">
   ${card(`<button class="hold" id="hold" style="--g:${TONES[k][0]}" aria-label="${tr('holdLabel')}"><i class="halo"></i><svg class="ring" viewBox="0 0 100 100"><circle class="track" cx="50" cy="50" r="47"/><circle class="prog" id="prog" pathLength="1" cx="50" cy="50" r="47"/></svg>${flame(k, 150)}</button>
     <div class="num" data-count="${st.streak}">${fmtN(st.streak)}</div><p>${tr('dayStreak')}</p><p class="hint">${tr('hint')}</p><p class="hint">${tr('estNote')}</p>`, 'hero fire')}
   ${card(`<p class="sub">${tr('nextSend')}</p><div class="row"><div class="count" id="countdown">--:--:--</div></div><div class="row"><span class="sub">${st.auto ? tr('at', { t: esc(st.sendTime) }) : tr('autoOff')}</span><span class="stack">${today.map(avatar).join('')}</span></div>`)}
   <button class="btn big" data-act="send" data-em>${ic('send', 'ic flip')}<span>${tr('sendAll', { n })}</span></button>
   ${card(`<div class="row"><h2 class="grow">${tr('today')}</h2><button class="ghost" data-go="friends">${tr('seeAll')}${ic('chev', 'ic flip')}</button></div><div class="list">${today.map(f => `<div class="row">${avatar(f)}<div class="grow"><b>${nm(f.name)}</b><small class="sub" style="display:block">${f.pendingToday ? tr('pending') : tr('sentToday')}</small></div><span class="badge${f.pendingToday ? ' grey' : ''}">${flame(f.pendingToday ? 'grey' : tone(f.streak), 24)}${fmtN(f.streak)}</span></div>`).join('')}</div>
     <div class="row" style="margin-top:14px"><span class="sub grow">${fmtN(st.appStreak)} ${tr('appStreak')}</span><b>${fmtN(st.appStreak)}/30</b></div><div class="prog-line" style="--p:${st.appStreak / 30 * 100}%"><i></i></div>`)}
  </div></div>`;
}
function friendRow(f, i) {
  const pend = f.pendingToday, k = pend ? 'grey' : tone(f.streak), left = f.lastSent ? Math.max(0, Math.round(24 - hoursSince(f.lastSent))) : 0;
  return `<div class="card friend${f.selected ? ' fire' : ''}${f.paused ? ' paused' : ''}" role="checkbox" tabindex="0" aria-checked="${f.selected}" data-id="${f.id}" data-em style="--t1:${TONES[k][0]}">
   <span class="chk"><svg viewBox="0 0 100 120"><path d="${FLAME}"/></svg></span>${avatar(f)}
   <span class="grow"><b>${nm(f.name)}</b><small>${pend ? tr('pending') : f.lastSent ? tr('ago', { x: since(f.lastSent) }) : ''}</small><small>${nm(f.message)}</small></span>
   <span class="end"><button class="badge${pend ? ' grey' : ''}" data-streak="${f.id}" aria-label="${tr('setStreak')}">${flame(k, 22, 'still')}${fmtN(f.streak)}</button><small>${tr('est')}</small><button class="link" data-ftime="${f.id}" dir="ltr" aria-label="${tr('ftime')}">${f.sendTime ? '★ ' : ''}${esc(f.effectiveTime || '')}</button></span>
   <span class="acts"><button class="star" aria-pressed="${f.favorite}" aria-label="${tr('fav')}" data-fav="${f.id}">${ic('star', '')}</button><button class="star" aria-label="${tr('openChat')}" data-chat="${f.id}">${ic('friends', '')}</button></span></div>`;
}
function friends() {
  const head = `<header class="hd"><div class="grow"><h1>${tr('friends')}</h1><p class="sub">${tr('friendsSub')}</p></div>${S.state.signedIn ? `<button class="ghost" data-act="refresh" aria-label="${tr('refresh')}"><svg class="ic" viewBox="0 0 24 24" aria-hidden="true"><path d="M20 12a8 8 0 1 1-2.6-5.9"/><path d="M20 4v5h-5"/></svg><span class="rl">${tr('refresh')}</span></button>` : ''}</header>`;
  if (!S.state.signedIn) return `<div class="screen">${head}${loginCard()}</div>`;
  if (S.importing) return `<div class="screen">${head}${empty(tr('importing'), '')}</div>`;
  if (!S.friends.length) return `<div class="screen">${head}${S.importFailed ? empty(tr('importFail'), tr('importFailP'), tr('retry'), 'refresh') : empty(tr('noChats'), tr('noChatsP'), tr('refresh'), 'refresh')}</div>`;
  return `<div class="screen">${head}<div class="fr"><div class="col" style="display:flex;flex-direction:column;gap:14px">
   <label class="search">${ic('search')}<span class="sr">${tr('search')}</span><input id="q" type="search" placeholder="${tr('search')}" value="${esc(S.q)}" autocomplete="off"></label>
   <div class="chips" role="radiogroup" aria-label="${tr('all')}">${['all', 'withStreak', 'favs', 'chosen'].map(f => `<button class="ghost" role="radio" aria-pressed="${S.filter === f}" aria-checked="${S.filter === f}" data-filter="${f}">${tr(f)}</button>`).join('')}<button class="ghost" data-act="selall">${tr('selectAll')}</button><button class="ghost" data-act="clear">${tr('clear')}</button></div>
   <div class="list" id="flist"></div>
   <div class="selbar"><span class="grow" id="selN">${tr('selected', { n: selCount() })}</span><button class="btn" data-act="send">${ic('send', 'ic flip')}${tr('sendNow')}</button></div>
  </div><aside class="aside">${card(`<p class="sub">${tr('chosen')}</p><div class="num" id="selBig">${fmtN(selCount())}</div><p class="sub">${tr('at', { t: esc(S.state.sendTime) })}</p><button class="btn big" data-act="send" style="margin-top:14px">${ic('send', 'ic flip')}${tr('sendNow')}</button>`, 'fire', true)}</aside></div></div>`;
}
function friendList() {
  const q = S.q.trim().toLowerCase();
  const l = sortFriends(S.friends).filter(f => (!q || f.name.he.includes(q) || f.name.en.toLowerCase().includes(q)) &&
    (S.filter === 'all' || (S.filter === 'withStreak' && f.streak > 0) || (S.filter === 'favs' && f.favorite) || (S.filter === 'chosen' && f.selected)));
  return l.length ? l.map(friendRow).join('') : empty(tr('noMatch'), tr('noMatchP'));
}
function history() {
  const head = `<header class="hd"><h1 class="grow">${tr('history')}</h1></header>`;
  if (!S.state.signedIn) return `<div class="screen">${head}${loginCard()}</div>`;
  const { runs, days } = S.hist;
  if (!runs.length) return `<div class="screen">${head}${empty(tr('noRuns'), tr('noRunsP'), tr('sendNow'), 'send')}</div>`;
  const now = new Date(), y = now.getFullYear(), m = now.getMonth(), first = new Date(y, m, 1), dim = new Date(y, m + 1, 0).getDate();
  const loc = L() === 'he' ? 'he-IL' : 'en-US';
  const wk = [...Array(7)].map((_, i) => new Date(2024, 0, 7 + i).toLocaleDateString(loc, { weekday: 'narrow' }));
  let cells = wk.map(d => `<span>${d}</span>`).join('') + '<i style="visibility:hidden"></i>'.repeat(first.getDay());
  let ok = 0, tot = 0;
  for (let d = 1; d <= dim; d++) {
    const key = new Date(Date.UTC(y, m, d)).toISOString().slice(0, 10), st = days[key];
    const cls = d > now.getDate() ? 'future' : d === now.getDate() ? 'today ' + (st || '') : st || 'future';
    if (st && d <= now.getDate()) { tot++; if (st === 'ok') ok++; }
    cells += `<i class="${cls}">${fmtN(d)}</i>`;
  }
  const rate = runs.reduce((a, r) => a + r.sent, 0) / runs.reduce((a, r) => a + r.sent + r.failed, 0);
  return `<div class="screen">${head}<div class="hist">
   <div class="stats">${[[Math.round(rate * 100) + '%', tr('rate')], [fmtN(ok), tr('month')], [fmtN(S.state.streak), tr('longest')]].map(([b, s]) => card(`<b>${b}</b><small>${s}</small>`, 'stat')).join('')}</div>
   ${card(`<h2>${first.toLocaleDateString(loc, { month: 'long', year: 'numeric' })}</h2><div class="cal">${cells}</div><div class="legend"><span><i style="background:var(--grad)"></i>${tr('ok')}</span><span><i style="box-shadow:inset 0 0 0 1.5px var(--a2)"></i>${tr('miss')}</span><span><i style="box-shadow:inset 0 0 0 2px var(--a1)"></i>${tr('today')}</span></div>`)}
   ${card(`<h2>${tr('recent')}</h2><ol class="tl">${runs.slice(0, 7).map(r => { const d = new Date(r.at); return `<li class="${r.failed ? 'bad' : ''}"><time>${d.toLocaleDateString(loc, { day: 'numeric', month: 'short' })}, ${d.toLocaleTimeString(loc, { hour: '2-digit', minute: '2-digit' })}</time><b>${tr('runSent', { n: r.sent })}</b>${r.failed ? `<small>${tr('runFail', { f: r.failed })}</small>` : ''}</li>`; }).join('')}</ol>`)}
  </div></div>`;
}
function achievements() {
  const st = S.state;
  return `<div class="screen"><header class="hd"><h1 class="grow">${L() === 'he' ? 'הישגים' : 'Achievements'}</h1></header>
   ${card(`<div class="player">${myAv()}<div class="grow"><b style="font-size:20px">${nm(st.account.name)}</b><p class="sub">${tr('points', { n: fmtN(st.points) })}</p></div>${flame('orange', 48)}</div><div class="prog-line" style="--p:${S.ach.filter(a => a.have >= a.need).length / (S.ach.length || 1) * 100}%"><i></i></div><p class="sub" style="margin-top:8px">${fmtN(S.ach.filter(a => a.have >= a.need).length)}/${fmtN(S.ach.length)}</p>`, 'fire')}
   <div class="medals">${S.ach.map((a, i) => { const done = a.have >= a.need; return `<button class="card medal${done ? '' : ' locked'}" data-medal="${i}" data-em><span class="disc" style="--g:${TONES[a.tone][0]}">${flame(a.tone, 52)}</span><b>${nm(a.title)}</b><small>${nm(a.desc)}</small>${done ? `<small style="color:var(--a1)">${tr('earned')}</small>` : `<div class="prog-line" style="--p:${a.have / a.need * 100}%"><i></i></div><small dir="ltr">${fmtN(a.have)} / ${fmtN(a.need)}</small>`}</button>`; }).join('')}</div></div>`;
}
function settings() {
  const s = S.settings, row = (k, label, ctl, small = '') => `<div class="set"><div class="lbl" id="l-${k}">${label}${small ? `<small>${small}</small>` : ''}</div>${ctl}</div>`;
  return `<div class="screen"><header class="hd"><h1 class="grow">${tr('settings')}</h1></header><div class="sets">
   ${card(`<h2 id="l-concept">${tr('concept')}</h2><p class="sub" style="margin-bottom:12px">${tr('conceptP')}</p><div class="concepts" role="radiogroup" aria-labelledby="l-concept">${['neon', 'glass', 'real3d', 'game', 'minimal'].map(c => `<button class="concept" role="radio" aria-checked="${s.concept === c}" data-concept="${c}">${logo(c, 64)}<span>${tr(c)}</span></button>`).join('')}</div>`, 'wide')}
   ${card(`<h2>${tr('look')}</h2>${row('mode', tr('mode'), seg('mode', [['dark', tr('dark')], ['light', tr('light')], ['auto', tr('auto')]], s.mode))}${row('lang', tr('lang'), seg('lang', [['he', 'עברית'], ['en', 'English']], s.lang))}${row('reduceMotion', tr('motion'), sw('reduceMotion', s.reduceMotion), tr('motionP'))}`)}
   ${card(`<h2 id="l-frame">${tr('frame')}</h2><div class="frames" role="radiogroup" aria-labelledby="l-frame">${FRAMES.map(([k, he, en]) => `<button class="frm" role="radio" aria-checked="${myFrame() === k}" data-frame="${k}">${framed(`<span class="av" style="--avc:#2a1450">${esc(S.state.account.initial[L()])}</span>`, k)}<small>${L() === 'he' ? he : en}</small></button>`).join('')}</div>`)}
   ${card(`<h2>${tr('sending2')}</h2>${row('time', tr('time'), `<input class="field" type="time" id="time" value="${esc(s.sendTime)}" aria-labelledby="l-time">`)}<div class="set" style="flex-wrap:wrap"><label class="lbl" for="msg" id="l-msg">${tr('msg')}<small>${tr('msgP')}</small></label><textarea class="field" id="msg" rows="2" dir="auto">${esc(s.message)}</textarea></div>${row('auto', tr('autoSend'), sw('auto', s.auto))}${row('remind', tr('remind'), sw('remind', s.remind), tr('remindP'))}${row('skipSent', tr('skip'), sw('skipSent', s.skipSent), tr('skipP'))}`)}
   ${card(`<h2>${tr('account')}</h2><div class="set">${S.state.signedIn ? `${myAv()}<div class="lbl"><b dir="ltr">${esc(S.state.account.handle)}</b><small>${tr('signedIn')}</small></div><button class="ghost" data-act="signout">${tr('signOut')}</button>` : `<div class="lbl">${tr('login')}</div><button class="btn" data-act="signin">${tr('signIn')}</button>`}</div>`)}
   ${card(`<div class="set"><div class="lbl" dir="auto">Streak Saver ${esc(s.version)}</div><button class="ghost" data-act="update">${tr('update')}</button></div>`)}
  </div></div>`;
}
/* ---------- profile frames: the same five as on the site ---------- */
const FRAMES = [['none', 'בלי מסגרת', 'No frame'], ['gold', 'טבעת זהב עם ניצוצות', 'Gold ring with sparks'], ['halo', 'הילה לבנה פועמת', 'Pulsing white halo'], ['bolt', 'ברקים סביב הפרופיל', 'Lightning around the profile'], ['stars', 'כוכבים מסתובבים', 'Orbiting stars'], ['fire', 'טבעת אש מהבהבת', 'Flickering fire ring']];
// the iPhone view may refuse storage for local files: the frame then just is not remembered
const store = { get(k) { try { return localStorage.getItem(k); } catch { return null; } }, set(k, v) { try { localStorage.setItem(k, v); } catch {} } };
let frameNow = null;
const myFrame = () => frameNow || store.get('ss_frame') || 'gold';
const BOLT = '<svg class="pf-arc" viewBox="0 0 140 140" fill="none" stroke="#e6f9ff" stroke-width="2.6" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M70 2 L60 26 L76 32 L62 58"/><path d="M138 70 L114 62 L120 80 L98 92"/><path d="M6 102 L30 90 L24 110 L44 122"/></svg>';
function framed(av, k = myFrame()) {
  if (k === 'none') return av;
  const deco = k === 'gold' ? '<i class="pf-ring"></i><b class="pf-spark"><i></i><i></i></b>' : k === 'stars' ? '<b class="pf-orb"><i></i><i></i></b>' : k === 'bolt' ? '<i class="pf-ring"></i>' + BOLT : '<i class="pf-ring"></i>';
  return `<span class="pfw pf-${k}">${deco}${av}</span>`;
}
const myAv = () => `<span class="myav">${framed(`<span class="av" style="--avc:#2a1450">${esc(S.state.account.initial[L()])}</span>`)}</span>`;
const STICKERS = [
  ['fire', '🔥', 'להבה', 'Flame'], ['heart', '❤️', 'לב', 'Heart'], ['laugh', '😂', 'צוחק', 'Laughing'], ['cool', '😎', 'מגניב', 'Cool'],
  ['party', '🥳', 'חגיגה', 'Party'], ['wave', '👋', 'היי', 'Hi'], ['moon', '🌙', 'לילה טוב', 'Good night'], ['muscle', '💪', 'כוח', 'Strong'],
].map(([id, e, he, en]) => ({ id, e, label: { he, en } }));
const stk = id => STICKERS.find(s => s.id === id) || STICKERS[0];
/* ---------- chat with one friend ---------- */
const tm = iso => new Date(iso).toLocaleTimeString(L() === 'he' ? 'he-IL' : 'en-US', { hour: '2-digit', minute: '2-digit' });
function chatTop() {
  const c = S.chat, f = c.friend, pend = f.pendingToday, k = pend ? 'grey' : tone(f.streak);
  return `<button class="ghost back" data-act="chat-back" aria-label="${tr('back')}">${ic('chev', 'ic back-ic')}</button>${avatar(f)}
   <div class="grow"><h2>${nm(f.name)}</h2><small class="sub" id="chatState">${f.streak === 0 ? '' : pend ? tr('pending') : tr('sentToday')}</small></div>
   ${f.streak ? `<span class="badge${pend ? ' grey' : ''}" id="chatStreak" aria-label="${tr('streakOf', { n: f.streak })}">${flame(k, 26, 'still')}<span class="n">${fmtN(f.streak)}</span></span>` : ''}`;
}
function bubble(m) {
  const mine = m.from === 'me', st = m.status;
  const body = m.type === 'sticker' ? `<span class="stk" role="img" aria-label="${nm(stk(m.sticker).label)}">${stk(m.sticker).e}</span>` : `<span>${nm(m.text)}</span>`;
  const meta = !mine ? tm(m.at) : st === 'sending' ? tr('sendingMsg') : st === 'failed' ? `<b class="bad">${tr('notSent')}</b> <button class="link" data-retry="${esc(m.id)}">${tr('retry')}</button>` : `${tm(m.at)} · ${tr('delivered')}`;
  return `<div class="bub ${mine ? 'me' : 'them'}${m.type === 'sticker' ? ' isstk' : ''}${st === 'sending' ? ' pend' : ''}${st === 'failed' ? ' fail' : ''}" data-mid="${esc(m.id)}">${body}<small>${meta}</small></div>`;
}
function chatMsgs() {
  const m = S.chat.messages;
  return m.length ? m.map(bubble).join('') : `<div class="chatempty"><b>${tr('chatEmpty')}</b><span class="sub">${tr('chatEmptyP')}</span></div>`;
}
function chatComposer() {
  const c = S.chat, p = c.pick ? stk(c.pick) : null;
  return `<div class="tray" role="radiogroup" aria-label="${tr('stickers')}">${STICKERS.map(s => `<button class="stkbtn" role="radio" aria-checked="${c.pick === s.id}" data-pick="${s.id}" aria-label="${nm(s.label)}"${c.sending ? ' disabled' : ''}><span>${s.e}</span><small>${nm(s.label)}</small></button>`).join('')}</div>
   <div class="sendrow"><span class="pickd grow" aria-live="polite">${p ? `<span class="big">${p.e}</span>${tr('picked', { s: nm(p.label) })}` : tr('pickSel')}</span>
   <button class="btn" data-act="chat-send"${p && !c.sending ? '' : ' disabled'}>${c.sending ? tr('sending') : `${ic('send', 'ic flip')}<span>${tr('sendSticker')}</span>`}</button></div>`;
}
function chat() {
  if (!S.chat) return friends();
  return `<div class="screen chat"><div class="card chat-top" id="chatTop">${chatTop()}</div>
   <div class="msgs" id="msgs" role="log" aria-live="polite">${chatMsgs()}</div>
   <div class="card composer"><div id="chatCmp">${chatComposer()}</div></div></div>`;
}
function paintChat(scroll = true) {
  if (S.view !== 'chat' || !S.chat) return;
  $('#chatTop').innerHTML = chatTop(); $('#msgs').innerHTML = chatMsgs(); $('#chatCmp').innerHTML = chatComposer();
  if (scroll) scrollTo({ top: document.body.scrollHeight, behavior: calm() ? 'auto' : 'smooth' });
}
async function prepChat(id) {
  const r = await B.getChat(id);
  if (!r) { toast(tr('chatLoadFail')); return false; }
  S.chat = { id, friend: r.friend, messages: r.messages, pick: null, sending: false };
  return true;
}
async function openChat(id) { if (await prepChat(id)) go('chat'); }
async function sendSticker(retryId) {
  const c = S.chat;
  if (!c || c.sending) return;
  let m = retryId && c.messages.find(x => x.id === retryId);
  const sid = m ? m.sticker : c.pick;
  if (!sid) return;
  c.sending = true;
  if (m) m.status = 'sending';
  else { m = { id: 'tmp' + Date.now(), from: 'me', type: 'sticker', sticker: sid, at: new Date().toISOString(), status: 'sending' }; c.messages.push(m); c.pick = null; }
  paintChat();
  let r;
  try { r = await B.sendSticker(c.id, sid); } catch (e) { r = { ok: false }; }
  c.sending = false;
  // the iPhone engine sends only the daily message for now: no failed bubble, just say so
  if (r && r.error === 'not-supported') { c.messages = c.messages.filter(x => x !== m); paintChat(false); toast(tr('stkSoon')); return; }
  if (!r || !r.ok) { m.status = 'failed'; paintChat(); toast(tr('sendFailed')); return; }
  // confirmed: only now do the message and the streak change
  const before = c.friend.streak;
  m.id = r.message.id; m.at = r.message.at; m.status = 'sent';
  c.friend.streak = r.streak; c.friend.pendingToday = r.pendingToday; c.friend.lastSent = r.message.at;
  S.friends = await B.getFriends();
  paintChat();
  const badge = $('#chatStreak');
  if (r.streak > before) { sparks(badge, 28); if (badge) emerge(badge, 0, tone(r.streak)); toast(`${flame(tone(r.streak), 22, 'still')}${tr('streakUp', { n: fmtN(r.streak) })}`); }
  else toast(tr('sentKeep'));
}
const RENDER = { lobby, friends, history, achievements, settings, chat };
const tabOf = v => (v === 'chat' ? 'friends' : v);

/* ---------- emerge: a rounded flame bursts up, the element opens out of it ---------- */
const fx = $('#fx');
function burstAt(x, y, size, k, delay = 0, dur = .9) {
  if (calm()) return;
  const c = TONES[k] || TONES.orange, d = document.createElement('div');
  d.className = 'burst';
  d.style.cssText = `left:${x}px;top:${y}px;--s:${size}px;--c:${c[0]};--d:${dur}s;animation-delay:${delay}s`;
  d.innerHTML = flame(k, size, 'still');
  fx.appendChild(d);
  setTimeout(() => d.remove(), (delay + dur) * 1000 + 50);
}
function emerge(el, i = 0, k = 'orange', big = false) {
  if (calm()) return;
  const w = i * .07;
  el.style.setProperty('--w', w + 's');
  el.classList.remove('emerge'); void el.offsetWidth; el.classList.add('emerge');
  const r = el.getBoundingClientRect();
  if (r.bottom < 0 || r.top > innerHeight || i > 7) return;
  const s = Math.max(60, Math.min(big ? 300 : 170, r.height * 1.25, r.width * .8));
  burstAt(r.left + r.width / 2, r.top + r.height * .95, s, k, w + (stage.querySelector('.screen.in') ? .1 : 0));
}
// Phones: fewer simultaneous flame bursts on a screen change, so the WebView keeps up.
const phone = () => innerWidth < 960;
function emergeAll(scope) {
  [...scope.querySelectorAll('[data-em]')].slice(0, phone() ? 3 : Infinity).forEach((el, i) => {
    const t = el.style.getPropertyValue('--t1');
    const k = Object.keys(TONES).find(x => TONES[x][0] === t) || ['orange', 'redpink', 'purple', 'cyan'][i % 4];
    emerge(el, i, k, el.classList.contains('hero'));
  });
}

/* ---------- navigation ---------- */
function paintNav() {
  $('#tabs').innerHTML = VIEWS.map(v => `<button class="tab" role="tab" aria-selected="${S.view === v}" data-go="${v}">${ic(v, '')}<span>${tr(v)}</span></button>`).join('') + '<i class="pill" aria-hidden="true"></i>';
  $('#tabs').style.setProperty('--tab', VIEWS.indexOf(S.view));
  $('#brandLogo').innerHTML = logo(S.settings.concept, 44);
  const st = S.state;
  $('#me').innerHTML = st.account ? `${myAv()}<div><b dir="ltr">${esc(st.account.handle)}</b><small>${st.signedIn ? tr('signedIn') : tr('login')}</small></div>` : '';
}
/* Screen changes (picked in the round-2 questionnaire, see js/gfx.js):
   another tab: a purple plasma portal opens out of the tapped tab, the home tab gets the fire portal from below;
   a chat and back: the screens slide in layers under a sweep of light;
   app start: the first screen rises out of a warm dark with embers. The tab marker moves like a liquid drop. */
function go(view, anim = true, src = null) {
  const srcR = src && src.getBoundingClientRect(); // where the finger was, before the screens move
  const prev = S.view, from = VIEWS.indexOf(tabOf(prev)), to = VIEWS.indexOf(tabOf(view));
  const fwd = view === 'chat' ? true : prev === 'chat' && view === 'friends' ? false : to >= from;
  const motion = anim && !calm() && !!window.GFX;
  S.view = view;
  [...$('#tabs').children].forEach(b => b.dataset.go && b.setAttribute('aria-selected', b.dataset.go === tabOf(view)));
  // a change that is still running ends at once
  if (window.GFX) GFX.settle();
  stage.querySelectorAll('.screen.out').forEach(s => s.remove());
  if (motion && from !== to) GFX.liquid($('#tabs .pill'), from, to, root.dir === 'rtl');
  $('#tabs').style.setProperty('--tab', to);
  const old = stage.querySelector('.screen');
  const wrap = document.createElement('div');
  wrap.innerHTML = RENDER[view]();
  const el = wrap.firstElementChild;
  const dx = (fwd ? 40 : -40) * (root.dir === 'rtl' ? -1 : 1);
  if (old) { if (motion) old.classList.add('out', 'held'); else old.remove(); }
  stage.appendChild(el);
  if (view === 'friends' && $('#flist')) $('#flist').innerHTML = friendList();
  afterRender(el);
  scrollTo({ top: view === 'chat' ? document.body.scrollHeight : 0 });
  if (!motion) return;
  const kind = !old ? 'intro' : prev === 'chat' || view === 'chat' ? 'slide' : 'portal';
  let o = { x: innerWidth / 2, y: innerHeight + 10 }, c = GFX.FIRE, d = 1100;
  if (kind === 'portal' && view !== 'lobby') {
    // out of the button that was tapped: a tab, or a link inside the screen such as "see all"
    const t = $(`#tabs [data-go="${tabOf(view)}"]`), r = srcR || (t && t.getBoundingClientRect());
    if (r) { o = { x: r.left + r.width / 2, y: r.top + r.height / 2 }; GFX.ripple(fx, o.x, o.y); }
    c = GFX.PURPLE; d = 1050;
  }
  // the big flame still rises under the home screen's hero card as the portal reaches it
  const onReveal = (e, t) => {
    if (!e.classList.contains('hero')) return;
    const r = e.getBoundingClientRect(), s = Math.max(60, Math.min(300, r.height * 1.25, r.width * .8));
    burstAt(r.left + r.width / 2, r.top + r.height * .95, s, tone(S.state.streak), t / 1000);
  };
  GFX.swap({ kind, from: old, to: el, o, c, d, dx, onReveal }).then(() => old && old.remove());
}
function refreshView() { go(S.view, false); }

/* ---------- live bits ---------- */
let cdTimer;
function afterRender(el) {
  clearInterval(cdTimer);
  const cd = el.querySelector('#countdown');
  if (cd) {
    const tick = () => {
      if (!S.state.auto) return;
  const [h, m] = S.state.sendTime.split(':').map(Number), n = new Date(), t = new Date(n); t.setHours(h, m, 0, 0);
      if (t <= n) t.setDate(t.getDate() + 1);
      const s = Math.floor((t - n) / 1000), p = x => String(x).padStart(2, '0');
      cd.textContent = `${p(Math.floor(s / 3600))}:${p(Math.floor(s / 60) % 60)}:${p(s % 60)}`;
    };
    tick(); cdTimer = setInterval(tick, 1000);
  }
  const num = el.querySelector('[data-count]');
  if (num && !calm()) {
    const target = +num.dataset.count, t0 = performance.now() + 350;
    num.textContent = fmtN(0);
    requestAnimationFrame(function step(now) {
      const p = Math.min(1, Math.max(0, (now - t0) / 1500));
      num.textContent = fmtN(Math.round(target * (1 - (1 - p) ** 3)));
      if (p < 1) requestAnimationFrame(step);
    });
  }
  const hold = el.querySelector('#hold');
  if (hold) wireHold(hold);
}
function wireHold(h) {
  const prog = h.querySelector('#prog');
  let t0 = 0, raf = 0, done = false;
  const set = v => prog.style.strokeDashoffset = 1 - v;
  const stop = () => { cancelAnimationFrame(raf); h.classList.remove('charging'); set(0); };
  h.addEventListener('pointerdown', e => {
    if (e.button) return;
    h.setPointerCapture(e.pointerId); t0 = performance.now(); done = false; h.classList.add('charging');
    const step = now => { const p = Math.min(1, (now - t0) / 900); set(p); if (p < 1) raf = requestAnimationFrame(step); else { done = true; stop(); sendAll(h); } };
    raf = requestAnimationFrame(step);
  });
  h.addEventListener('pointerup', () => { if (!done && performance.now() - t0 < 900) { stop(); sparks(h, 22); } });
  h.addEventListener('pointercancel', stop);
  h.addEventListener('keydown', e => { if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); sparks(h, 22); } });
  h.addEventListener('contextmenu', e => e.preventDefault());
}
let toastT;
function toast(html) { const t = $('#toast'); t.innerHTML = html; t.classList.add('on'); clearTimeout(toastT); toastT = setTimeout(() => t.classList.remove('on'), 2600); }
let busy = false;
async function sendAll(src) {
  if (busy) return;
  if (!selCount()) { toast(tr('noneSel')); return; }
  busy = true;
  const btns = [...stage.querySelectorAll('[data-act=send]')];
  btns.forEach(b => { b.dataset.label = b.innerHTML; b.innerHTML = tr('sending'); b.disabled = true; });
  const r = await B.sendToSelected();
  busy = false;
  await load();
  btns.forEach(b => { b.disabled = false; b.innerHTML = b.dataset.label; });
  if (!r.started) return;
  const rect = src.getBoundingClientRect();
  burstAt(rect.left + rect.width / 2, rect.top + rect.height * .9, Math.min(240, rect.width), 'orange', 0, 1.1);
  sparks(src, 40);
  toast(`${flame('orange', 22, 'still')}${tr('started')}${r.skipped ? '. ' + tr('skippedN', { n: r.skipped }) : ''}`);
  if (S.view !== 'lobby') refreshView();
}

/* ---------- dialog ---------- */
function dialog(html) {
  const d = document.createElement('dialog');
  d.innerHTML = `<div class="card fire">${html}</div>`;
  document.body.appendChild(d);
  d.addEventListener('close', () => d.remove());
  d.addEventListener('click', e => { if (e.target === d || e.target.closest('[data-close]')) d.close(); });
  d.showModal();
  emerge(d.firstElementChild, 0, 'purple', true);
  return d;
}

/* ---------- events ---------- */
document.addEventListener('click', async e => {
  const t = e.target;
  const goEl = t.closest('[data-go]'); if (goEl) { if (goEl.dataset.go !== S.view) go(goEl.dataset.go, true, goEl); return; }
  const fav = t.closest('[data-fav]');
  const stk = t.closest('[data-streak]');
  if (stk) { await B.setStreak(stk.dataset.streak); await load(); paintList(false); return; }
  const ft = t.closest('[data-ftime]');
  if (ft) {
    const f = S.friends.find(x => x.id === ft.dataset.ftime); if (!f) return;
    const d = dialog(`<h2>${nm(f.name)}</h2><p>${tr('ftimeP', { t: esc(S.state.sendTime) })}</p><input class="field" type="time" id="ftimeIn" dir="ltr" value="${esc(f.effectiveTime || S.state.sendTime)}" aria-label="${tr('ftime')}"><button class="btn" data-act="ftime-save">${tr('save')}</button><button class="ghost" data-act="ftime-reset" style="width:100%">${tr('ftimeReset')}</button>`);
    const done = async v => { await B.setFriendTime(f.id, v); S.friends = await B.getFriends(); d.close(); paintList(false); };
    d.querySelector('[data-act=ftime-save]').onclick = () => { const v = d.querySelector('#ftimeIn').value; if (v) done(v); };
    d.querySelector('[data-act=ftime-reset]').onclick = () => done('');
    return;
  }
  const chat = t.closest('[data-chat]');
  if (chat) return openChat(chat.dataset.chat);
  const pk = t.closest('[data-pick]');
  if (pk && S.chat && !S.chat.sending) { S.chat.pick = S.chat.pick === pk.dataset.pick ? null : pk.dataset.pick; paintChat(false); return; }
  const rt = t.closest('[data-retry]'); if (rt) return sendSticker(rt.dataset.retry);
  if (fav) { const f = S.friends.find(x => x.id === fav.dataset.fav); f.favorite = !f.favorite; fav.setAttribute('aria-pressed', f.favorite); B.setFavorite(f.id, f.favorite); if (f.favorite) sparks(fav, 8); return; }
  const row = t.closest('.friend'); if (row) return toggleFriend(row);
  const fl = t.closest('[data-filter]'); if (fl) { S.filter = fl.dataset.filter; stage.querySelectorAll('[data-filter]').forEach(b => { b.setAttribute('aria-pressed', b === fl); b.setAttribute('aria-checked', b === fl); }); paintList(); return; }
  const c = t.closest('.concept'); if (c) return setConcept(c.dataset.concept);
  const fr = t.closest('[data-frame]'); if (fr) { frameNow = fr.dataset.frame; store.set('ss_frame', frameNow); document.querySelectorAll('.frm').forEach(b => b.setAttribute('aria-checked', b === fr)); document.querySelectorAll('.myav').forEach(e => { e.outerHTML = myAv(); }); sparks(fr, 12); return; }
  const sg = t.closest('[data-seg]'); if (sg) return setSetting(sg.dataset.seg, sg.dataset.v);
  const s = t.closest('.sw'); if (s) return setSetting(s.dataset.set, s.getAttribute('aria-checked') !== 'true');
  const m = t.closest('[data-medal]');
  if (m) { const a = S.ach[m.dataset.medal], done = a.have >= a.need; return dialog(`<span class="disc" style="--g:${TONES[a.tone][0]};width:120px;height:120px">${flame(a.tone, 80)}</span><h2>${nm(a.title)}</h2><p>${nm(a.desc)}</p><p><b>${done ? tr('earned') : fmtN(a.have) + ' / ' + fmtN(a.need)}</b></p><button class="btn" data-close>${tr('close')}</button>`); }
  const act = t.closest('[data-act]'); if (!act) return;
  const a = act.dataset.act;
  if (a === 'send') sendAll(act);
  else if (a === 'signin') { act.textContent = '…'; await B.signIn(); await load(); paintNav(); go(S.view); }
  else if (a === 'chat-send') sendSticker();
  else if (a === 'chat-back') go('friends');
  else if (a === 'refresh') { await B.refreshChats(); }
  else if (a === 'update') { await B.checkUpdate(); }
  else if (a === 'selall' || a === 'clear') { for (const f of S.friends) { f.selected = a === 'selall'; B.setSelected(f.id, f.selected); } paintList(); }
  else if (a === 'signout') {
    const d = dialog(`${art()}<h2>${tr('signOutQ')}</h2><p>${tr('signOutP')}</p><button class="btn" data-act="signout-yes">${tr('signOut')}</button><button class="ghost" data-close style="width:100%">${tr('cancel')}</button>`);
    d.querySelector('[data-act=signout-yes]').onclick = async () => { d.close(); await B.signOut(); await load(); paintNav(); refreshView(); };
  }
});
document.addEventListener('keydown', e => {
  const row = e.target.closest && e.target.closest('.friend');
  if (row && e.target === row && (e.key === ' ' || e.key === 'Enter')) { e.preventDefault(); toggleFriend(row); }
});
document.addEventListener('input', e => {
  if (e.target.id === 'q') { S.q = e.target.value; paintList(false); }
  if (e.target.id === 'msg') setSetting('message', e.target.value, false);
  if (e.target.id === 'time') setSetting('sendTime', e.target.value, false);
});
function toggleFriend(row) {
  const f = S.friends.find(x => x.id === row.dataset.id);
  f.selected = !f.selected; B.setSelected(f.id, f.selected);
  row.setAttribute('aria-checked', f.selected); row.classList.toggle('fire', f.selected);
  if (f.selected) sparks(row.querySelector('.chk'), 10);
  const n = selCount();
  if ($('#selN')) $('#selN').textContent = tr('selected', { n });
  if ($('#selBig')) $('#selBig').textContent = fmtN(n);
}
function paintList(anim = true) { const l = $('#flist'); if (!l) return; l.innerHTML = friendList(); if (anim) emergeAll(l); }
async function setSetting(k, v, repaint = true) {
  S.settings[k] = v; await B.setSetting(k, v);
  if (k === 'sendTime') S.state.sendTime = v;
  if (k === 'auto') { S.settings = await B.getSettings(); await load(); }
  if (k === 'demoSignedOut' || k === 'demoEmpty') await load();
  applyLook();
  if (repaint) { paintNav(); refreshView(); }
}
function setConcept(c) {
  // a concept is a preset: it also picks its own theme
  S.settings.concept = c; B.setSetting('concept', c);
  const mode = c === 'minimal' ? 'light' : 'dark';
  S.settings.mode = mode; B.setSetting('mode', mode);
  applyLook(); paintNav();
  stage.querySelectorAll('.concept').forEach(b => b.setAttribute('aria-checked', b.dataset.concept === c));
  stage.querySelectorAll('[data-seg=mode]').forEach(b => b.setAttribute('aria-checked', b.dataset.v === mode));
  const b = stage.querySelector(`.concept[data-concept=${c}]`); if (b) { emerge(b, 0, 'purple'); sparks(b, 14); }
}
function applyLook() {
  const s = S.settings;
  root.dataset.concept = s.concept;
  root.dataset.mode = s.mode === 'auto' ? (matchMedia('(prefers-color-scheme:light)').matches ? 'light' : 'dark') : s.mode;
  root.lang = s.lang; root.dir = s.lang === 'he' ? 'rtl' : 'ltr';
  root.classList.toggle('still', !!s.reduceMotion);
  document.querySelector('meta[name=theme-color]').content = getComputedStyle(root).getPropertyValue('--bg').trim() || '#080612';
}

/* ---------- embers (site) ---------- */
const cv = $('#embers'), cx = cv.getContext('2d');
const sprite = c => { const s = document.createElement('canvas'); s.width = s.height = 32; const g = s.getContext('2d'), r = g.createRadialGradient(16, 16, 0, 16, 16, 16); r.addColorStop(0, '#fff'); r.addColorStop(.18, c); r.addColorStop(.45, c + '55'); r.addColorStop(1, c + '00'); g.fillStyle = r; g.fillRect(0, 0, 32, 32); return s; };
const SPR = ['#ffb01f', '#ff6a1a', '#fe2c55', '#d070ff', '#25f4ee'].map(sprite);
let parts = [], CW, CH, raf = 0, last = 0, emitT = 0;
const size = () => { const d = Math.min(devicePixelRatio, 1.5); CW = innerWidth; CH = innerHeight; cv.width = CW * d; cv.height = CH * d; cx.setTransform(d, 0, 0, d, 0, 0); };
size(); addEventListener('resize', size);
const rnd = (a, b) => a + Math.random() * (b - a);
const spark = (x, y, vx, vy, life, r, s) => parts.length < 160 && parts.push({ x, y, vx, vy, life, age: 0, r, s, p: Math.random() * 7 });
function sparks(el, n) {
  if (calm() || !el) return;
  const b = el.getBoundingClientRect();
  for (let i = 0; i < n; i++) spark(b.left + rnd(.2, .8) * b.width, b.top + rnd(.3, .8) * b.height, rnd(-90, 90), rnd(-220, -50), rnd(.6, 1.3), rnd(5, 11), SPR[i % 3]);
  wake();
}
function frame(now) {
  raf = 0;
  if (calm()) { cx.clearRect(0, 0, CW, CH); parts = []; return; }
  const dt = Math.min(.05, (now - last) / 1000 || .016); last = now;
  if ((emitT += dt) > (S.settings.concept === 'minimal' ? .6 : .22)) { emitT = 0; spark(rnd(0, CW), CH + 10, rnd(-14, 14), rnd(-90, -40), rnd(6, 11), rnd(4, 8), SPR[Math.random() * 5 | 0]); }
  cx.clearRect(0, 0, CW, CH);
  cx.globalCompositeOperation = root.dataset.mode === 'light' ? 'source-over' : 'lighter';
  parts = parts.filter(q => (q.age += dt) < q.life);
  for (const q of parts) {
    q.x += (q.vx + Math.sin(q.p + q.age * 2.4) * 14) * dt; q.y += q.vy * dt; q.vy += 40 * dt * (q.life < 2 ? 1 : 0);
    const f = q.age / q.life, d = q.r * (1.25 - f * .6);
    cx.globalAlpha = Math.min(1, f * 6) * (1 - f) * .9;
    cx.drawImage(q.s, q.x - d, q.y - d, d * 2, d * 2);
  }
  raf = requestAnimationFrame(frame);
}
function wake() { if (!raf) { last = performance.now(); raf = requestAnimationFrame(frame); } }
osReduce.addEventListener('change', () => { wake(); });

/* ---------- start ---------- */
async function load() {
  [S.state, S.friends, S.hist, S.ach] = await Promise.all([B.getState(), B.getFriends(), B.getHistory(), B.getAchievements()]);
}
B.on('state', async () => { if (!S.state) return; S.settings = await B.getSettings(); await load(); applyLook(); paintNav(); refreshView(); });
B.on('toast', m => toast(esc(m)));
B.on('import', s => { S.importing = s === 'start'; S.importFailed = s === 'fail'; if (s === 'start' || s === 'fail') go('friends', false); else if (S.view === 'friends') refreshView(); });
B.on('go', v => { if (VIEWS.includes(v) && S.view !== v) go(v); });
B.on('friends', l => { S.friends = l; if (S.view === 'friends') paintList(false); });
(async () => {
  S.settings = await B.getSettings();
  const p = new URLSearchParams();
  await load();
  applyLook(); paintNav();
  S.view = VIEWS.includes(p.get('view')) ? p.get('view') : 'lobby';
  go(S.view, true);
  wake();
})();
