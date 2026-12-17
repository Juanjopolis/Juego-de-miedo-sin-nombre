import json,re,os,urllib.request,urllib.parse,concurrent.futures as cf
t=[x for x in json.load(open('vsco.json'))['tree'] if x['type']=='blob' and x['path'].endswith('.wav')]
pat=[r'Strings/Violin Section/(Trem|susVib)/',r'Strings/Solo Violin/(Trem|Arco Vib|spic)/',r'Strings/Cello Section/(trem|susvib)/',r'Strings/Solo Contrabass/(SusNV|Trem|Pizz|Spic)/',r'Strings/Viola Section/trem/',r'Percussion/Timpani/Rolls',r'Miscellania Raw/Misc 1/(glass|metal|alien|cymb|vibra|ambience)',r'varMetal/Cymbals/susp',r'Keys/Upright Piano/',r'drums/bass/']
s=[x for x in t if any(re.search(p,x['path']) for p in pat)]
print(len(s),sum(x['size'] for x in s)>>20,'MB')
def g(x):
    o='vs/'+x['path'].replace('/','__')
    if os.path.exists(o) and os.path.getsize(o)==x['size']: return
    for a in range(4):
        try:
            d=urllib.request.urlopen('https://raw.githubusercontent.com/sgossner/VSCO-2-CE/master/'+urllib.parse.quote(x['path']),timeout=120).read(); open(o,'wb').write(d); return
        except Exception as e: err=e
    print('FALLA',x['path'],err)
with cf.ThreadPoolExecutor(6) as p: list(p.map(g,s))
print('FIN',len(os.listdir('vs')))
