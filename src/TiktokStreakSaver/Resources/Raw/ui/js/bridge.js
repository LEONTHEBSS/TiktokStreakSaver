// StreakBridge: the ONLY place the UI reads or changes data. Answered by .NET (Pages/MainWebPage.cs).
(function () {
  const listeners = {}, pending = {};
  let seq = 0;
  const emit = (ev, data) => (listeners[ev] || []).forEach(f => f(data));
  const call = (name, args) => new Promise(res => {
    const id = ++seq; pending[id] = res;
    window.SSNative.call(id, name, JSON.stringify(args));
  });
  const names = ['getState', 'getFriends', 'getHistory', 'getAchievements', 'getSettings', 'setSetting',
    'setSelected', 'setFavorite', 'sendToSelected', 'signIn', 'signOut', 'checkUpdate', 'refreshChats', 'setStreak', 'openChat', 'getChat', 'sendSticker', 'setFriendTime'];
  window.StreakBridge = Object.fromEntries(names.map(k => [k, (...a) => call(k, a)]));
  window.StreakBridge.on = (ev, cb) => (listeners[ev] = listeners[ev] || []).push(cb);
  window.StreakBridge.emit = emit;
  window.StreakBridge.done = (id, value) => { const f = pending[id]; delete pending[id]; if (f) f(value); };
})();
