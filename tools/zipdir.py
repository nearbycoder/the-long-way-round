#!/usr/bin/env python3
"""zipdir.py <out.zip> <folder>: a zip that keeps Unix permissions and symbolic links (Mac apps need both). Neither machine is sure to have the zip command."""
import os, stat, sys, time, zipfile
out, top = sys.argv[1], sys.argv[2].rstrip('/'); base = os.path.dirname(top); now = time.localtime()[:6]
with zipfile.ZipFile(out, 'w', zipfile.ZIP_DEFLATED, compresslevel=9) as z:
    for root, dirs, files in os.walk(top):
        dirs.sort()
        for n in sorted(files) + [d for d in dirs if os.path.islink(os.path.join(root, d))]:
            p = os.path.join(root, n); i = zipfile.ZipInfo(os.path.relpath(p, base), now); i.create_system = 3; st = os.lstat(p)
            if stat.S_ISLNK(st.st_mode): i.external_attr = (stat.S_IFLNK | 0o777) << 16; z.writestr(i, os.readlink(p)); continue
            i.external_attr = (stat.S_IFREG | (0o755 if st.st_mode & 0o111 else 0o644)) << 16; i.compress_type = zipfile.ZIP_DEFLATED; i.file_size = st.st_size
            with open(p, 'rb') as f, z.open(i, 'w') as o:
                while b := f.read(1 << 20): o.write(b)
