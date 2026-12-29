#!/bin/bash
# Looks for private things before anything is published:   tools/privacy.sh <repo, build, zip/apk or site folder>...
#   ALLOW='regex'  lines or paths that are fine       VERBOSE=1  list every hit, not just the first five of each kind
# Finds home-folder paths, email addresses, tokens and keys, keystores, .env files. Looks inside binaries (UTF-8 and UTF-16) and into zip, apk, gz and br files.
# In a git repo it also checks every commit's author and committer address and the whole history of file contents. Exit 1 if anything was found.
. "$(dirname "$0")/os.sh"
set -uo pipefail; [ $# -gt 0 ] || { sed -n '2,5p' "$0"; exit 2; }
exec python3 -I - "$@" <<'P'
import sys,os,re,subprocess,zipfile,gzip,io
allow=os.environ.get('ALLOW'); allow=re.compile(allow.encode()) if allow else None; every=os.environ.get('VERBOSE')=='1'
user=os.environ.get('USER','') or os.path.basename(os.path.expanduser('~')); host=os.uname().nodename
def git(*a,d='.'):
    r=subprocess.run(['git','-C',d,*a],capture_output=True); return r.stdout if r.returncode==0 else b''
mails={m for m in [git('config','--global','user.email').strip()] if m and b'noreply' not in m}
OK_MAIL=re.compile(rb'(?i)noreply|example\.(com|org|net)|@(2x|3x|4x)|\.(png|jpe?g|webp|svg|dll|so|js|css|asset)$|@(sentry|types|unity3d?|mono|xamarin|microsoft|gnu|openssl|lists|bugs|gmail\.comx)|^git@|^xiaokang\.qian@arm\.com$|^vrpn@cs\.unc\.edu$|(^|[^a-z])(name|user|you|someone|email|test|foo)@')
RULES=[('home path',re.compile(rb'(?:/home/|/Users/)(?!runner/|someFolder/|other/bar|user/|name/|you/|build(?:er|slave)?/|dev/|<|\$|bokken/|unity|vsts|shared/|jenkins|root/|circleci|travis|web_user)[A-Za-z0-9._-]{2,40}/[A-Za-z0-9._ -]{1,60}')),
('Windows home path',re.compile(rb'(?i)[a-z]:\\{1,2}users\\{1,2}(?!builduser|other\\|bokken|public|vssadmin|runneradmin|containeradmin|default|name|you|<|user\\|unity|build|jenkins|cloudtest)[a-z0-9._ -]{2,40}\\')),
('email',re.compile(rb'(?<![A-Za-z0-9._%+-])[A-Za-z0-9][A-Za-z0-9._%+-]{1,40}@[A-Za-z0-9][A-Za-z0-9-]{1,40}(?:\.[A-Za-z0-9-]{2,20}){0,3}\.(?:com|org|net|io|dev|co|me|us|uk|de|app|xyz|ai|edu|gov)(?![A-Za-z0-9])')),
('token',re.compile(rb'gh[pousr]_[A-Za-z0-9]{36}|github_pat_[A-Za-z0-9_]{50,}|sk-(?!sksl-sism)(?:ant-|proj-)?[A-Za-z0-9_-]{32,}|AKIA[0-9A-Z]{16}(?![0-9A-Za-z])|xox[abprs]-[A-Za-z0-9-]{20,}|AIza[0-9A-Za-z_-]{35}|glpat-[A-Za-z0-9_-]{20}|npm_[A-Za-z0-9]{36}|tskey-[a-z]+-[A-Za-z0-9]{10,}|eyJhbGciOi[A-Za-z0-9_-]{20,}\.eyJ[A-Za-z0-9_-]{10,}')),
('private key',re.compile(rb'-----BEGIN (?:RSA |EC |OPENSSH |DSA |ENCRYPTED )?PRIVATE KEY-----\s*[A-Za-z0-9+/=]{20}')),
('password in text',re.compile(rb'(?i)(?:keystorePass|keyaliasPass|storePassword|keyPassword|KEYPASS|KIT_KEYPASS)["\']?\s*[:=]\s*["\'](?!\$|\(|null|string|value|pass|Environment|env|own)[A-Za-z0-9!@#%^&*_-]{6,}'))]
if user and len(user)>3: RULES.append(('this machine\'s user or host in a path',re.compile(rb'(?:file://|/run/user/|/var/home/|@)'+re.escape(host.encode())+rb'\b')))
BADNAME=re.compile(r'(?i)\.(keystore|jks|p12|pfx|p8|mobileprovision)$|(^|/)(\.env(\..+)?|id_(rsa|ed25519|ecdsa)|\.netrc|credentials(\.json)?|\.npmrc|user\.keystore)$'); hits={}; seen=0
def hit(k,where,what):
    w=what.decode('utf-8','replace') if isinstance(what,bytes) else what
    if allow and (allow.search(what if isinstance(what,bytes) else what.encode()) or allow.search(where.encode())): return
    hits.setdefault(k,{}).setdefault(w,[]).append(where)
def mail(b,r):
    i=b.find(b'@')   # looking round each @ is far quicker than trying every letter of a large build
    while i>=0:
        a=max(0,i-45); m=r.search(b[a:i+90])
        if m: yield m
        i=b.find(b'@',i+1)
def look(b,where,wide=True):
    for k,r in RULES:
        for m in (r.finditer(b) if k!='email' else mail(b,r)):
            s=m.group(0)
            if k=='email' and (OK_MAIL.search(s)) and s not in mails: continue
            if k in('token','password in text','private key'): s=s[:12]+b'... (%d characters)'%len(s)
            hit(k,where,s)
    for m in mails:
        if m in b: hit('the private git address',where,'(hidden)')
    if wide and b'\0' in b:
        # UTF-16 text (.NET strings): only where every other byte is zero, so nothing is made up out of noise
        t=b'\n'.join(m.group(0)[::2] for m in re.finditer(rb'(?:[\x20-\x7e]\0){8,}',b))
        if t: look(t,where+' (UTF-16)',False)
def data(b,where,depth=0):
    global seen; seen+=1
    if BADNAME.search(where): hit('secret file',where,os.path.basename(where))
    look(b,where)
    if depth>2: return
    try:
        if b[:4]==b'PK\3\4':
            z=zipfile.ZipFile(io.BytesIO(b))
            for i in z.infolist():
                if not i.is_dir(): data(z.read(i),where+'!'+i.filename,depth+1)
        elif b[:2]==b'\x1f\x8b': data(gzip.decompress(b),where+'!gz',depth+1)
        elif where.endswith('.br'):
            r=subprocess.run(['node','-e','process.stdin.pipe(require("zlib").createBrotliDecompress()).pipe(process.stdout)'],input=b,capture_output=True); 
            if r.returncode==0: data(r.stdout,where+'!br',depth+1)
    except Exception as e: print('  could not open',where,e)
SKIP={'.git','Library','Temp','Logs','obj','node_modules','UserSettings','target'}
for p in sys.argv[1:]:
    p=os.path.abspath(p); root=p if os.path.isdir(p) else os.path.dirname(p)
    if not os.path.exists(p): print('nothing at',p); sys.exit(2)
    repo=os.path.exists(os.path.join(p,'.git'))
    if os.path.isfile(p): files=[p]
    elif repo: files=[os.path.join(p,f) for f in git('ls-files','-z','--cached','--others','--exclude-standard',d=p).decode('utf-8','replace').split('\0') if f]
    else: files=[os.path.join(d,f) for d,ds,fs in os.walk(p) if not ds.__setitem__(slice(None),[x for x in ds if x not in SKIP]) for f in fs]
    for f in files:
        if os.path.isfile(f):
            if os.path.islink(f): look(os.readlink(f).encode(),os.path.relpath(f,root)+' (link)')
            else: data(open(f,'rb').read(),os.path.relpath(f,root))
    if repo:
        for l in set(git('log','--all','--format=%ae%n%ce',d=p).split()):
            if b'noreply' not in l: hit('commit address','git history','(an address that is not a noreply one)' if l in mails else l)
        look(git('log','--all','--format=%B',d=p),'commit messages'); h=git('log','--all','-p','--no-textconv','--text','--format=',d=p) if int((git('count-objects','-v',d=p).split(b'size-pack: ')+[b'0'])[1].split()[0])<400000 else b''; look(h,'git history (file contents)',False)
        for f in set(git('log','--all','--name-only','--format=',d=p).decode('utf-8','replace').split('\n')):
            if BADNAME.search(f): hit('secret file','git history',f)
print(f'PRIVACY looked at {seen} files in {", ".join(os.path.basename(os.path.abspath(p)) for p in sys.argv[1:])}')
for k,v in hits.items():
    print(f'{k}: {len(v)} different'); 
    for w,at in list(v.items())[:None if every else 5]: print(f'  {w}   in {at[0]}'+(f' and {len(set(at))-1} more' if len(set(at))>1 else ''))
print('PRIVACY '+('FOUND SOMETHING' if hits else 'clean')); sys.exit(1 if hits else 0)
P
