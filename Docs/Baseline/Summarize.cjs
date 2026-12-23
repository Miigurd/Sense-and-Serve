// Run from the project root after the Unity inventory export. Compare summary/ against this folder.
const fs=require("node:fs"), path=require('node:path');
const get=f=>fs.readFileSync(f,'utf8'),dir='LocalArchive~/Baseline/summary/';
fs.mkdirSync(dir,{recursive:true});
function read(file) {
 const [h,...rows]=get('LocalArchive~/Baseline/'+file+'.tsv').trimEnd().split(/\r?\n/);const cols=h.split('\t')
 return rows.map(r=>Object.fromEntries(r.split('\t').map((v,i)=>[cols[i],v])))
}
const v=read('visuals'),d=read('dependencies'),u=a=>[...new Set(a)].sort(), contexts=u(v.map(x=>x.context))
const table=(file,rows)=>fs.writeFileSync(dir+file+'.tsv',rows.map(r=>r.map(x=>x===''?'-':x).join('\t')).join('\n')+'\n')
const rows=[['Context','Mesh renderers','Skinned renderers','Particles','Animators','UI graphics','Built-in meshes','Distinct material refs','Mesh triangles (all variants)']]
for(const c of contexts) {
 const a=v.filter(x=>x.context==c),n=p=>a.filter(x=>x.component==p).length
 rows.push([c,n('MeshRenderer'),n('SkinnedMeshRenderer'),n('ParticleSystemRenderer'),n('Animator'),a.filter(x=>!x.component.endsWith('Renderer')&&x.component!='Animator').length,a.filter(x=>x.asset.startsWith('Library/')).length,u(a.flatMap(x=>x.materials.split('|')).filter(Boolean)).length,a.reduce((s,x)=>s+Number(x.triangles),0)])
}
table('VisualCounts',rows)
console.log(rows.filter(x=>!x[0].startsWith('Assets/')||x[0].includes('Characters')).map(x=>x.join(' ')).join('\n'))
const names=u(['Sprites','Resources'].flatMap(p=>fs.readdirSync('Assets/'+p+'/CustomUI').filter(x=>x.endsWith('.png'))))
const scripts=fs.readdirSync('Assets/Scripts',{recursive:true}).filter(x=>x.endsWith('.cs')).map(x=>[path.basename(x),get('Assets/Scripts/'+x)])
const pairs=[['PNG','Sprite GUID','Resource GUID','Sprite scenes','Resource scenes','Resource path literals','Importer differences']]
for (const name of names){
 const [s,r]=['Sprites','Resources'].map(p=>'Assets/'+p+'/CustomUI/'+name)
 if(!fs.existsSync(s)||!fs.existsSync(r)||!fs.readFileSync(s).equals(fs.readFileSync(r))) continue
 const [a,b]=[s,r].map(x=>get(x+'.meta').replaceAll('\r',''))
 const [x,y]=[a,b].map(x=>x.match(/^guid: (\w+)/m)[1])
 const scenes=id=>u(d.filter(r=>r.guid===id).map(r=>r.context)).join(',')
 const clean=t=>t.split('\n').filter(l=>!l.startsWith('guid:')).join('\n')
 const diff=clean(a)===clean(b)?'none except GUID':u(clean(a).split('\n').filter((l,i)=>l!=clean(b).split('\n')[i]).map(l=>l.trim().split(':')[0])).join(',')||'see meta'
 pairs.push([name,x,y,scenes(x),scenes(y),scripts.filter(([f,t])=>t.includes('CustomUI/'+name.slice(0,-4))).map(([f])=>f).join(','),diff])
}
table('UIPairs',pairs)
console.log('pairs',pairs.length-1,...[3,4,5,6].map(i=>pairs.slice(1).filter(r=>r[i]&&!r[i].startsWith('none')).length))
table('Stations',[['Scene','Type','Path','X','Y','Z','Setting'],...read('stations').filter(x=>!x.scene.includes('/')).map(x=>[x.scene,x.type,x.object,...[x.x,x.y,x.z].map(y=>+Number(y).toFixed(3)),x.type=='CuttingBoard'?'item dependent':x.settings])])
const used=u(v.flatMap(x=>[x.asset,...x.materials.split('|')]).filter(x=>x)).map(x=>[x,...['MainMenu','Lobby','Level1','Level2','Level3','prefab'].map(k=>v.filter(y=>(k=='prefab'?y.context.includes('/'):y.context==k)&&(x==y.asset||y.materials.split('|').includes(x))).length)])
table('VisualUsage',[['Mesh, material, controller, font or sprite','MainMenu','Lobby','Level1','Level2','Level3','Prefab components'],...used])
console.log('visuals',v.length,used.length,'dependencies',d.length)
const resources=u(fs.readdirSync('Assets/Resources',{recursive:true})
    .map(x=>'Assets/Resources/'+x.replaceAll('\\','/')).filter(x=>/\.(png|jpg|fbx|mat|controller|anim|prefab)$/i.test(x)))
const files=u([...resources,...d.map(r=>r.path).filter(x=>/\.(png|jpg|ttf|otf|fbx|obj|blend|mat|controller|anim|prefab|shader|vfx)$/i.test(x))])
table('Dependencies',[['Asset','Scene dependency sets','Exact Resources paths in scripts'],...files.map(file=>{
    const id=file.replace(/^Assets\/Resources\//,'').replace(/\.[^.]+$/,'')
    const calls=resources.includes(file)?scripts.filter(([,s])=>s.includes('"'+id+'"')).map(([f])=>f):[]
    return [file,u(d.filter(r=>r.path===file).map(r=>r.context)).join(','),calls.sort().join(',')]
})])
const generated=[]
for(const [file,src] of scripts)src.split(/\r?\n/).forEach((line,i)=>{
    if(!line.trim().startsWith('//') && /Resources\.Load.*(Sprite|Texture|Material|Font|GameObject)|new Material\(|GameObject\.CreatePrimitive|typeof\((Image|TextMeshProUGUI|RawImage|ParticleSystem|SpriteRenderer)\)|AddComponent<(Image|TextMeshProUGUI|RawImage|LineRenderer|ParticleSystem|SpriteRenderer)>/.test(line))
        generated.push([file,i+1,line.trim().replaceAll('\t',' ')])
})
table('RuntimeUI',[['Script','Line','Construction or load site'],...generated])
