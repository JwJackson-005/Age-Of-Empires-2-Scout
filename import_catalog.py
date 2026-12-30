"""Rebuild Scout's English catalog with Python 3.9+ and no extra packages."""
import hashlib, html, json, re, sys, urllib.request
from pathlib import Path

revision = 'e56728e76b7d08301fba7b18d5f16bc8554c109a'
base = f'https://raw.githubusercontent.com/SiegeEngineers/aoe2techtree/{revision}/data/'

def fetch(path, digest, arg):
    raw = Path(sys.argv[arg]).read_bytes() if len(sys.argv)>arg else urllib.request.urlopen(base+path, timeout=30).read()
    if hashlib.sha256(raw).hexdigest()!=digest:
        raise ValueError('Unexpected version of '+path)
    return json.loads(raw)

data = fetch('data.json','e21b3d22d5101257a62fc6298377314852f929c12b0c997a9e986919658fd460',1)
strings = fetch('locales/en/strings.json','94f3077c8011ef3e57a2012d9cc7158499257b4c2dc8e5382c77e007249618b3',2)
smith = [[67,68,75],[199,200,201],[74,76,77],[81,82,80],[211,212,219]]
extras = [435,437,377]
lines = {
    'Militia':[74,75,77,473,567], 'Spearman':[93,358,359], 'Archer':[4,24,492],
    'Skirmisher':[7,6], 'Cavalry archer':[39,474], 'Scout':[448,546,441],
    'Knight':[38,283,569], 'Camel':[329,330], 'Ram':[1258,422,548],
    'Mangonel':[280,550,588], 'Scorpion':[279,542]
}
# Use the strongest available variant for each slot. A regional alternative
# is identified by name, without claiming identical stats.
variants = {
    'Militia':[[1793],[2550,2588,2552,2554]], 'Skirmisher':[[1155]],
    'Cavalry archer':[[2700,2701],[873,875]], 'Scout':[[1707],[751,753,752]],
    'Knight':[[1813],[1944,1946]], 'Camel':[[207]],
    'Ram':[[1744,1746]], 'Mangonel':[[1904,1907]], 'Scorpion':[[1962]]
}
def unit(i):
    u=data['data']['Unit'][str(i)]
    return re.search(r'<b>(.*?)</b>',strings[str(u['LanguageNameId']+21000)]).group(1)

def tech(i):
    return data['data']['Tech'][str(i)]['internal_name'].replace('Iron casting','Iron Casting')

def card(c):
    text=html.unescape(strings[str(c['help_string_id'])]).replace('<br>','\n')
    parts=re.split(r'<b>(?:Unique Units?|Unique Techs|Team Bonus):</b>',text)
    intro,units,techs,team=['\n'.join(x.strip() for x in p.splitlines() if x.strip()) for p in parts]
    role,bonuses=intro.split('\n',1)
    assert all([role,bonuses,units,techs,team]) and '<' not in ''.join(parts)
    available=set(c['Unit'])
    known=set(c['Tech'])
    caps=[]; gaps=[]; absent=[]
    for name,ids in lines.items():
        path=next((p for p in variants.get(name,[]) if available.intersection(p)),ids)
        owned=[i for i in path if i in available]
        if not owned:
            caps.append('No line')
            absent.append(name)
        else:
            caps.append(unit(owned[-1]))
            gaps.extend(unit(i) for i in path[path.index(owned[-1])+1:])
    def missing(ids):
        return ', '.join(tech(i) for i in ids if i not in known) or 'None'
    return dict(Role=role,Bonuses=bonuses,Units=units,Unique=techs,Team=team,
        Smith=missing(sum(smith,[])),Armor=[missing(ids) for ids in smith],
        Other=missing(extras),Caps=caps,Gaps=', '.join(gaps) or 'None',
        Absent=', '.join(absent) or 'None',Regional=', '.join(unit(i) for i in
        [1134,1372,1903,2701,875,752,1707,1813,207,1155,1793,1946,1746,1907,2554] if i in available) or '—')

cards={name:card(c) for name,c in data['civs'].items()}
assert len(cards)==56
Path(__file__).with_name('catalog.json').write_text(json.dumps(
    dict(Revision=revision,Lines=list(lines),Cards=cards),ensure_ascii=False,indent=2)+'\n',encoding='utf8')
print(len(cards),'civilizations')
