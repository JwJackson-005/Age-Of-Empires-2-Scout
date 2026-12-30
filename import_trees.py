"""Generate the offline diagrams. Optional arguments: tree directory and strings file."""
from pathlib import Path
import json, re, sys, urllib.request, html
root=Path(__file__).parent
catalog=json.loads((root/'catalog.json').read_text(encoding='utf8'))
base='https://raw.githubusercontent.com/SiegeEngineers/aoe2techtree/'+catalog['Revision']+'/data/'
def load(path,local):
    return json.loads(Path(local).read_bytes() if local else urllib.request.urlopen(base+path,timeout=30).read())
strings=load('locales/en/strings.json',sys.argv[2] if len(sys.argv)>2 else None)
def name(n):
    return ' '.join(html.unescape(re.sub('<[^>]+>',' ',strings[str(n['name_string_id'])])).split())
def entry(n,x,y,parent=-1):
    return dict(Name=name(n),Kind=n['use_type'],Missing=n['node_status']=='NotAvailable',X=x,Y=y,Parent=parent)
def diagram(civ):
    path=civ.upper()+'.json'
    d=load('trees/'+path,Path(sys.argv[1])/path if len(sys.argv)>1 else None)
    index={n['id']:n for n in d['units_techs']}
    buildings={n['node_id']:n for n in d['buildings']}
    pages=[]
    allbuild=[]
    counts=[0]*4
    for b in d['buildings']:
        age=b['age_id']-1
        allbuild.append(entry(b,counts[age]//2,age*2+counts[age]%2))
        counts[age]+=1
        nodes=[]
        for y,row in enumerate(b['grid']):
            for x,key in enumerate(row):
                if not key:continue
                item=index[key]
                parent=-1
                for r in range(y-1,-1,-1):
                    above=b['grid'][r][x]
                    if above:
                        a=index[above]
                        if (item['link_id'],item['link_node_type'])==(a['node_id'],a['node_type']): parent=r
                        break
                assert item['age_id']==y//2+1
                nodes.append(entry(item,x,y,parent))
        if nodes:
            req=buildings.get(b['link_id'])
            pages.append(dict(Title=name(b),Age=age,Requires=name(req) if req else '',Missing=b['node_status']=='NotAvailable',Nodes=nodes))
    pages.append(dict(Title='All buildings',Age=-1,Nodes=allbuild))
    assert sum(len(p['Nodes']) for p in pages)==len(d['buildings'])+len(d['units_techs'])
    return pages
trees={c:diagram(c) for c in catalog['Cards']}
(root/'trees.json').write_text(json.dumps(trees,ensure_ascii=False,separators=(',',':')),encoding='utf8')
print(len(trees),'trees')
