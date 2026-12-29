#!/usr/bin/env python3
"""tools/webscrub.py <web build>   Takes the name of the home folder out of a packed web build (Unity's IL2CPP leaves one source path in the code).
Same length, so nothing moves. The piece is packed again and gets the name that belongs to its new contents."""
import sys, os, gzip, glob, hashlib, io
d = sys.argv[1]; h = (os.path.expanduser('~') + '/').encode(); r = (b'/' + b'x' * len(h))[:len(h) - 1] + b'/'; page = os.path.join(d, 'index.html'); html = open(page, encoding='utf-8').read(); n = 0
for f in sorted(glob.glob(os.path.join(d, 'Build', '*.gzp'))):
    old = open(f, 'rb').read(); b = gzip.decompress(old); k = b.count(h)
    if not k: continue
    m = io.BytesIO(); z = gzip.GzipFile(fileobj=m, mode='wb', compresslevel=9, mtime=0, filename=''); z.write(b.replace(h, r)); z.close(); new = m.getvalue(); a = os.path.basename(f); c = hashlib.sha256(new).hexdigest()[:16] + '.gzp'
    s = '["%s",%d,' % (a, len(old)); assert html.count(s) == 1, 'piece not listed in the page: ' + a
    html = html.replace(s, '["%s",%d,' % (c, len(new))); open(os.path.join(d, 'Build', c), 'wb').write(new); os.remove(f); n += k
if n: open(page, 'w', encoding='utf-8').write(html)
print('web build: %d folder names removed' % n)
