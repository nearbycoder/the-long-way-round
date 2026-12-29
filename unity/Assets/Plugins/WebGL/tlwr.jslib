mergeInto(LibraryManager.library, {
  TlwrGet: function (k) { var v = null; try { v = localStorage.getItem(UTF8ToString(k)); } catch (e) {} v = v || ''; var n = lengthBytesUTF8(v) + 1, p = _malloc(n); stringToUTF8(v, p, n); return p; },
  TlwrSet: function (k, v) { try { localStorage.setItem(UTF8ToString(k), UTF8ToString(v)); return 1; } catch (e) { return 0; } },
  TlwrDel: function (k) { try { localStorage.removeItem(UTF8ToString(k)); } catch (e) {} },
  TlwrCopy: function (t) { var s = UTF8ToString(t); try { if (navigator.clipboard) navigator.clipboard.writeText(s); } catch (e) {} },
  TlwrQuery: function () { var v = (typeof location !== 'undefined' && location.search) || ''; var n = lengthBytesUTF8(v) + 1, p = _malloc(n); stringToUTF8(v, p, n); return p; },
  TlwrTell: function (t) { var s = UTF8ToString(t); if (typeof window !== 'undefined') { window.tlwr = window.tlwr || []; window.tlwr.push(s); if (window.tlwr.length > 400) window.tlwr.shift(); } },
  TlwrCalm: function () { try { return matchMedia('(prefers-reduced-motion: reduce)').matches ? 1 : 0; } catch (e) { return 0; } },
  TlwrBuzz: function (ms) { try { if (navigator.vibrate) navigator.vibrate(ms); } catch (e) {} },
  TlwrSafe: function () { var v = ''; try { v = window.kit.safe(); } catch (e) {} var n = lengthBytesUTF8(v) + 1, p = _malloc(n); stringToUTF8(v, p, n); return p; },
  TlwrFull: function () { try { window.kit.fullscreen(); } catch (e) {} },
  TlwrWatch: function () {
    function say(m) { try { SendMessage('Game', 'Hidden', m); } catch (e) {} }
    function wake() { try { var c = (typeof WEBAudio !== 'undefined' && WEBAudio.audioContext) || null; if (c && c.state !== 'running' && !document.hidden) c.resume(); } catch (e) {} }
    document.addEventListener('visibilitychange', function () { say(document.hidden ? '1' : '0'); wake(); }); window.addEventListener('pagehide', function () { say('1'); });
    ['pointerdown', 'pointerup', 'touchend', 'keydown'].forEach(function (e) { window.addEventListener(e, wake, { capture: true, passive: true }); });
  }
});
