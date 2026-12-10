// Read-only list reader for "Pick friends from TikTok".
// Injected only after the user presses a load button. It opens chats / the user's own
// Following dialog and reads names. It never types, sends, follows or unfollows.
// Progress is left in window.__ssPicker, which the app polls.
// NOTE: none of the selectors below could be verified against the live site.
(function () {
    var config = /*__CONFIG__*/null;
    if (!config) return;
    if (!/(^|\.)tiktok\.com$/i.test(location.hostname)) return;

    var state = { done: false, error: '', account: null, items: [], skipped: 0, scanned: 0, capped: false, stop: false };
    window.__ssPicker = state;
    var seen = {};

    // Some accounts get the messages UI inside a same-origin iframe (Business Suite).
    // This local shadows the global so chat reading can target that frame.
    var document = self.document;
    var messagesFrameDocument = function () {
        var frames = self.document.querySelectorAll('iframe');
        for (var i = 0; i < frames.length; i++) {
            try {
                var w = frames[i].contentWindow;
                if (w.location.pathname.indexOf('/messages') === 0) return w.document;
            } catch (e) { }
        }
        return null;
    };

    var text = function (el) { return el ? (el.textContent || '').trim() : ''; };
    var first = function (root, selectors) {
        for (var i = 0; i < selectors.length; i++) {
            var el = root.querySelector(selectors[i]);
            if (el) return el;
        }
        return null;
    };
    var all = function (root, selectors) {
        for (var i = 0; i < selectors.length; i++) {
            var list = root.querySelectorAll(selectors[i]);
            if (list.length > 0) return Array.prototype.slice.call(list);
        }
        return [];
    };
    var handleFromHref = function (href) {
        var m = (href || '').match(/\/@([A-Za-z0-9._]{1,32})(?=$|[\/?#])/);
        return m ? m[1] : '';
    };
    var imageSrc = function (root) {
        var img = root ? root.querySelector('img') : null;
        var src = img ? (img.currentSrc || img.src || '') : '';
        return src.indexOf('https://') === 0 ? src : '';
    };
    var finish = function (error) {
        state.error = error || '';
        state.done = true;
    };
    var guard = function (fn) {
        return function () {
            try { fn.apply(null, arguments); }
            catch (e) { finish('script'); }
        };
    };
    var later = function (fn, ms) { setTimeout(guard(fn), ms); };
    var waitFor = function (probe, timeoutMs, callback) {
        var started = Date.now();
        var tick = function () {
            if (state.stop) { finish(''); return; }
            var value = probe();
            if (value || Date.now() - started > timeoutMs) { callback(value); return; }
            later(tick, 500);
        };
        guard(tick)();
    };
    var isBlocked = function () {
        var captcha = '[id*="captcha"], [class*="captcha_verify"], [class*="secsdk-captcha"]';
        return !!(self.document.querySelector(captcha) || document.querySelector(captcha));
    };

    // Only sources that are specific to the signed-in user; never an arbitrary profile link.
    var readAccountFrom = function (document) {
        var handle = '', name = '', avatar = '';
        try {
            var data = document.getElementById('__UNIVERSAL_DATA_FOR_REHYDRATION__');
            var user = JSON.parse(data.textContent).__DEFAULT_SCOPE__['webapp.app-context'].user;
            handle = user.uniqueId || '';
            name = user.nickName || user.nickname || '';
            var uri = user.avatarThumb || (user.avatarUri && user.avatarUri[0]) || '';
            avatar = typeof uri === 'string' && uri.indexOf('https://') === 0 ? uri : '';
        } catch (e) { }
        var nav = first(document, ['a[data-e2e="nav-profile"]', '[data-e2e="nav-profile"] a', 'a[data-e2e*="nav-profile"]']);
        if (!handle && nav) handle = handleFromHref(nav.getAttribute('href'));
        if (!avatar) avatar = imageSrc(first(document, ['[data-e2e="profile-icon"]', '[data-e2e="nav-profile"]']));
        return handle ? { handle: String(handle), name: String(name), avatar: avatar } : null;
    };

    var readAccount = function () {
        var frame = messagesFrameDocument();
        return readAccountFrom(self.document) || (frame ? readAccountFrom(frame) : null);
    };

    var add = function (kind, handle, name, avatar) {
        var key = kind + ':' + (kind === 'dm' ? handle : name).toLowerCase();
        if (seen[key]) return;
        seen[key] = true;
        if (state.items.length >= config.maxResults) { state.capped = true; return; }
        state.items.push({ kind: kind, handle: handle, name: name, avatar: avatar });
    };

    var scrollParent = function (el) {
        var node = el;
        while (node && node !== document.body) {
            if (node.scrollHeight > node.clientHeight + 10) return node;
            node = node.parentElement;
        }
        return null;
    };

    // ── Chats ──────────────────────────────────────────────────────────────
    // Same selectors as tiktok_automation.js, so what is picked here can be found there.
    var chatItems = function () {
        return all(document, [
            '[data-e2e*="dm-new-conversation-item"]', '[data-e2e*="conversation-item"]',
            '[data-e2e*="chat-list-item"]', '[data-e2e*="chat-item"]',
            '[class*="ConversationItem"]', '[class*="conversation-item"]', 'a[href*="/messages/"]']);
    };
    var chatHeader = function () {
        return first(document, ['[data-e2e="chat-header"]', '[class*="ChatHeader"]', '[class*="chatHeader"]', '[class*="DivChatHeader"]']);
    };
    var itemName = function (item) {
        var el = first(item, ['[data-e2e*="nickname"]', '[class*="Nickname"]', '[class*="nickname"]']);
        if (el) return text(el);
        var nodes = item.querySelectorAll('p, span, div');
        for (var i = 0; i < nodes.length; i++) {
            if (nodes[i].children.length === 0 && text(nodes[i])) return text(nodes[i]);
        }
        return '';
    };
    var headerShows = function (name) {
        var header = chatHeader();
        return header && name && text(header).toLowerCase().indexOf(name.toLowerCase()) !== -1 ? header : null;
    };

    var readChats = function () {
        var visited = {};
        var idleScrolls = 0;

        var nextUnvisited = function () {
            var items = chatItems();
            for (var i = 0; i < items.length; i++) {
                var name = itemName(items[i]);
                var key = name + '|' + imageSrc(items[i]).split('?')[0];
                if (!visited[key]) return { el: items[i], name: name, key: key };
            }
            return null;
        };

        var step = function () {
            if (state.stop) { finish(''); return; }
            if (isBlocked()) { finish('blocked'); return; }
            if (state.scanned >= config.maxChats || state.items.length >= config.maxResults) {
                state.capped = true;
                finish('');
                return;
            }
            var next = nextUnvisited();
            if (!next) {
                var items = chatItems();
                var box = items.length ? scrollParent(items[0].parentElement) : null;
                var before = box ? box.scrollTop : 0;
                if (box) box.scrollTop += Math.max(200, box.clientHeight * 0.8);
                if (!box || box.scrollTop <= before) idleScrolls++; else idleScrolls = 0;
                if (!box || idleScrolls >= 3) { finish(''); return; }
                later(step, 1500);
                return;
            }
            visited[next.key] = true;
            state.scanned++;
            var avatar = imageSrc(next.el);
            next.el.click();
            later(function () {
                // Wait until the header belongs to the clicked row, so a stale header is never used.
                waitFor(function () { return headerShows(next.name); }, 3000, function (header) {
                    if (!header) { state.skipped++; step(); return; }
                    var link = header.querySelector('a[href*="/@"]');
                    if (link) {
                        var handle = handleFromHref(link.getAttribute('href'));
                        if (handle) add('dm', handle, next.name, avatar);
                        else state.skipped++;
                    } else if (/\d+\s*member/i.test(text(header)) || header.querySelectorAll('img').length > 1 ||
                        header.querySelector('[class*="member"], [class*="Member"], [class*="GroupAvatar"]')) {
                        // The sender matches groups by header substring; next.name is verified to be one.
                        add('group', '', next.name, avatar);
                    } else {
                        state.skipped++;
                    }
                    step();
                });
            }, 1200);
        };

        var locate = function () {
            document = self.document;
            if (chatItems().length > 0) return true;
            document = messagesFrameDocument() || self.document;
            return chatItems().length > 0;
        };

        waitFor(locate, 30000, function (found) {
            state.account = state.account || readAccount();
            if (!found) { finish(isBlocked() ? 'blocked' : 'no-chat-list'); return; }
            step();
        });
    };

    // ── Chat list names only: never clicks or opens a conversation ──────────
    var readList = function () {
        var idle = 0, scrolls = 0, rows = {};
        var locate = function () {
            document = self.document;
            if (chatItems().length > 0) return true;
            document = messagesFrameDocument() || self.document;
            return chatItems().length > 0;
        };
        var step = function () {
            if (state.stop) { finish(''); return; }
            if (isBlocked()) { finish('blocked'); return; }
            var before = state.items.length;
            var counts = {};
            chatItems().forEach(function (row) {
                var el = first(row, ['[data-e2e="dm-new-conversation-nickname"]', '[data-e2e*="nickname"]', '[class*="Nickname"]']);
                var name = text(el);
                if (!name) return;
                counts[name] = (counts[name] || 0) + 1;
                // Two chats with one name cannot be told apart when sending.
                if (counts[name] > 1) rows[name] = false;
                if (rows[name] === undefined) { rows[name] = true; state.items.push({ kind: 'name', handle: '', name: name, avatar: '' }); }
            });
            state.items = state.items.filter(function (i) { return rows[i.name]; });
            var items = chatItems();
            var box = items.length ? scrollParent(items[0].parentElement) : null;
            var top = box ? box.scrollTop : 0;
            if (box) box.scrollTop += Math.max(200, box.clientHeight * 0.8);
            idle = state.items.length <= before && (!box || box.scrollTop <= top) ? idle + 1 : 0;
            if (!box || idle >= 3 || ++scrolls >= 100 || state.items.length >= config.maxResults) { finish(''); return; }
            later(step, 1200);
        };
        waitFor(locate, 30000, function (found) {
            if (!found) { finish(isBlocked() ? 'blocked' : 'no-chat-list'); return; }
            step();
        });
    };

    // ── Following (own profile only) ───────────────────────────────────────
    var followDialog = function () {
        return first(document, ['[data-e2e="follow-info-popup"]', '[role="dialog"]']);
    };
    var followLinks = function () {
        var dialog = followDialog();
        return dialog ? Array.prototype.slice.call(dialog.querySelectorAll('a[href*="/@"]')) : [];
    };

    var readFollowing = function () {
        var own = (config.ownHandle || '').toLowerCase();
        if (!own || handleFromHref(location.pathname).toLowerCase() !== own) { finish('not-own-profile'); return; }
        state.account = readAccount();
        var idle = 0, scrolls = 0;

        var collect = function () {
            followLinks().forEach(function (link) {
                var handle = handleFromHref(link.getAttribute('href'));
                if (!handle || handle.toLowerCase() === own) return;
                var row = link.closest('li') || link.parentElement;
                // Skip suggested accounts: their button offers to follow.
                var button = row ? row.querySelector('button') : null;
                if (button && /^follow( back)?$/i.test(text(button))) return;
                var nameEl = first(row || link, ['[data-e2e*="nickname"]', '[class*="Nickname"]']);
                add('dm', handle, text(nameEl), imageSrc(row || link));
            });
        };

        var step = function () {
            if (state.stop) { finish(''); return; }
            if (isBlocked()) { finish('blocked'); return; }
            var before = state.items.length;
            collect();
            state.scanned = state.items.length;
            if (state.capped || state.items.length >= config.maxResults) { state.capped = true; finish(''); return; }
            var links = followLinks();
            var box = links.length ? scrollParent(links[links.length - 1].parentElement) : null;
            if (box) box.scrollTop += Math.max(200, box.clientHeight * 0.8);
            idle = state.items.length === before ? idle + 1 : 0;
            if (!box || idle >= 5 || ++scrolls >= 150) {
                finish(state.items.length ? '' : 'no-following-list');
                return;
            }
            later(step, 1200);
        };

        var counter = function () {
            return first(document, ['[data-e2e="following-count"]', '[data-e2e="following"]']);
        };
        waitFor(counter, 15000, function (el) {
            if (!el) { finish(isBlocked() ? 'blocked' : 'no-following-button'); return; }
            (el.closest('button, a, [role="button"]') || el.parentElement || el).click();
            waitFor(function () { return followLinks().length > 0; }, 10000, function (found) {
                if (!found) { finish('no-following-list'); return; }
                step();
            });
        });
    };

    guard(function () {
        if (config.mode === 'account') {
            waitFor(readAccount, 20000, function (account) {
                state.account = account;
                finish(account ? '' : (isBlocked() ? 'blocked' : 'no-account'));
            });
        } else if (config.mode === 'list') {
            readList();
        } else if (config.mode === 'chats') {
            readChats();
        } else {
            readFollowing();
        }
    })();
})();
