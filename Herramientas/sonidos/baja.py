import json,glob,re,os,urllib.request,urllib.parse,concurrent.futures as cf,sys
os.makedirs('raw',exist_ok=True)
L=[]
for f in sorted(glob.glob('m_s*.json')):
    it=f[2:-5]
    for x in json.load(open(f))['files']:
        if x['name'].lower().endswith('.wav'): L.append((it,x['name'],int(x['size'])))
todo=[];sel=open('sel.tsv','w',encoding='utf8')
for l in open('lista.txt',encoding='utf8'):
    k,q=l.rstrip('\n').split('|')[:2]
    q=q if '\\' in q else re.escape(q)
    m=[x for x in L if re.search(q,x[1],re.I)]
    if not m: print('NO ESTA',k,q); continue
    m.sort(key=lambda x:x[2]); it,n,s=m[0]
    if len(m)>1: print(k,len(m),'->',n[-60:])
    sel.write(f'{k}\t{it}\t{n}\t{s}\n'); todo.append((k,it,n,s))
sel.close()
CAP=30<<20
def get(t):
    k,it,n,s=t; o=f'raw/{k}.wav'
    want=min(s,CAP)
    if os.path.exists(o) and os.path.getsize(o)>=want*0.99: return
    u='https://archive.org/download/'+it+'/'+urllib.parse.quote(n)
    for a in range(5):
        try:
            r=urllib.request.Request(u,headers={'User-Agent':'sound-fetch/1.0','Range':f'bytes=0-{want-1}'})
            d=urllib.request.urlopen(r,timeout=180).read()
            if d[:4] not in (b'RIFF',b'RF64'): raise Exception('no wav '+str(d[:20]))
            open(o,'wb').write(d); return print('ok',k,len(d)>>10,flush=True)
        except Exception as e: err=e
    print('FALLA',k,err,flush=True)
with cf.ThreadPoolExecutor(4) as p: list(p.map(get,todo))
print('FIN')
