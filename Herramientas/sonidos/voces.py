import json,urllib.request,urllib.parse,sys
for it in ['bible_rv1909_genesis_1311_librivox','bible_rva_01_genesis_v_2_1806_librivoxa','1reyes_1909_librivox','granada1_2011_librivox','fausto_1710_librivox','tropiquillos_1912_librivox','frankenstein_el_moderno_prometeo_1611_librivox','cantico_de_navidad_2112_librivox','latierradetodos_2411_librivox','gerona_1105_librivox','habitanteysuesperanza_2410_librivox','flordesantidad_2004_librivox','labarraca_2002_librivox','silasmarnerspanishver_2607_librivox']:
    try:
        m=json.load(urllib.request.urlopen('https://archive.org/metadata/'+it,timeout=60))
        fs=[f for f in m['files'] if f['name'].endswith('_64kb.mp3')] or [f for f in m['files'] if f['name'].endswith('.mp3')]
        fs.sort(key=lambda f:f['name']); f=fs[min(2,len(fs)-1)]
        r=urllib.request.Request('https://archive.org/download/'+it+'/'+urllib.parse.quote(f['name']),headers={'Range':'bytes=0-1500000'})
        open('voz/'+it+'.mp3','wb').write(urllib.request.urlopen(r,timeout=120).read()); print(it,f['name'],m['metadata'].get('licenseurl'))
    except Exception as e: print(it,'ERR',e)
