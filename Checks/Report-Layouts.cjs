// Run from the repository root after Checks/Measure-Layouts.csx.
const fs = require('node:fs');
const assert = require('node:assert/strict');
const read = p => fs.readFileSync(p,'utf8');
const out = 'Docs/Baseline/';
const lines = read('LocalArchive~/layout-scan.tsv').trimEnd().split(/\r?\n/);
const [,step,radius,height,speed] = lines.shift().split('\t').map(Number);
const rooms = [];
let room;
const id = (x,z) => x*1000+z;
const dist = (a,b) => Math.hypot(a[0]-b[0],a[1]-b[1]);
const round = x => +x.toFixed(3);
const directions = [[1,0],[0,1],[1,1],[-1,1]];
for(const line of lines){
    const [type,n,a,b,c,d,e] = line.split('\t');
    switch(type){
        case 'room':
            room = {name:['Diner','Bistro','Banquet'][+n-1], gap:radius+(+a), nodes:new Map(),
                boxes:[], guests:{}, spawns:{}, goals:{}, reach:{}, overlaps:{}};
            assert.equal(b,'False');
            rooms.push(room); break;
        case 'cell':
            room.nodes.set(id(+n,+a),{pos:[n*step,a*step],mask:+b,edges:[]}); break;
        case 'box': room.boxes.push([n,...[a,b,c,d].map(x=>round(+x))]); break;
        case 'guest': room.guests[n]=[+a,+b]; break;
        case 'spawn': room.spawns[n]=[+a,+b]; if(c)room.overlaps[n]=c; break;
        case 'target': room.goals[n]=[+a,+c]; room.reach[n]=[]; break;
        case 'reach': room.reach[n].push({key:id(+a,+b),own:+c,margin:d-c,rival:e}); break;
        default: throw Error(line);
    }
}
assert.equal(rooms.length,3);
function segmentDistance(a,b,p){
    const x=b[0]-a[0],z=b[1]-a[1];
    const u=Math.max(0,Math.min(1,((p[0]-a[0])*x+(p[1]-a[1])*z)/(x*x+z*z||1)));
    return dist(p,[a[0]+x*u,a[1]+z*u]);
}
const stats=['Room\tRole\tFrom\tTo\tCondition\tDirectUnits\tWalkUnits\tWalkSeconds\tTurns\tStartXZ\tEndXZ'];
const atlas=[];
for(const room of rooms){
    const {name,nodes,guests,goals,spawns,reach,gap,boxes,overlaps}=room;
    const data={name,guests,goals,boxes,spawns,overlaps,routes:[],anchors:[]};
    atlas.push(data);
    const crowd=Object.values(guests);
    const queue=Object.entries(guests).filter(([k])=>k.startsWith('Q')).map(([,g])=>g);
    for(const [k,node] of nodes){
        node.busy=crowd.some(g=>dist(g,node.pos)<gap);
        directions.forEach(([x,z],i)=>{
            const other=nodes.get(k+id(x,z));
            if(!other || !(node.mask & (1<<i)))return;
            const crosses=g=>segmentDistance(node.pos,other.pos,g)<gap;
            const blocked=queue.some(crosses)?1:crowd.some(crosses)?2:3;
            const length=dist(node.pos,other.pos);
            node.edges.push([other,length,blocked]);
            other.edges.push([node,length,blocked]);
        });
    }
    const tables=Object.keys(goals).filter(k=>/^T\d/.test(k));
    const hobs=Object.keys(goals).filter(k=>/^H\d/.test(k));
    const stock=Object.keys(goals).filter(k=>!tables.includes(k)&&!hobs.includes(k)&&
        !['Pass','Window','Restock','Board','Pot','Trash','EmptyPlate'].includes(k));
    const list=[];
    function leg(role,from,to){list.push([role,from,to]);}
    leg('Waiter','Blind','Window');
    leg('Waiter','Window','Pass');
    for(const table of tables){
        leg('Waiter','Pass',table);
        leg('Waiter',table,'Pass');
        leg('Waiter',table,'Window');
        for(const next of tables)if(table!==next)leg('Waiter',table,next);
    }
    leg('Manager','Mute','Restock');
    leg('Manager','Mute','Window');
    leg('Manager','Mute','Pass');
    leg('Chef','Deaf','PassKitchen');
    leg('Chef','Deaf','Restock');
    leg('Chef','PassKitchen','Trash');
    leg('Chef','EmptyPlate','PassKitchen');
    for(const food of stock){
        leg('Chef','Deaf',food);
        leg('Chef','Restock',food);
        if(['BeefStrips','GroundMeat','PorkSlices'].includes(food)){
            for(const hob of hobs)leg('Chef',food,hob);
        }else{
            leg('Chef',food,'Board');
            leg('Chef',food,'Pot');
        }
    }
    for(const h of hobs.concat(['Pot'])){
        leg('Chef',h,'EmptyPlate');
        leg('Chef',h,'PassKitchen');
    }
    leg('Chef','Board','Pot');
    for(const mode of [0,1,2]){
        const full=['Empty','Queue','Seated'][mode];
        const usable=n=>!n.busy;
        const nearest=p=>[...nodes.values()].filter(usable).sort((a,b)=>dist(p,a.pos)-dist(p,b.pos))[0];
        const ends={};
        for(const [key,p] of Object.entries(spawns))ends[key]=nearest(p);
        // Same work point for every trip to a station. Stand on the expected side,
        // then move as little as possible to avoid collisions and selection ties.
        for(const [key,goal] of Object.entries({...goals,PassKitchen:goals.Pass})){
            const target=key==='PassKitchen'?'Pass':key;
            let dx=0,dz=1.125;
            if(key==='Pass'||goal[1]>6.8)dz=-1.125;
            if(key==='Restock'||goal[0]<-6.4&&!hobs.includes(key)){
                dx=goal[0]<0?1.125:-1.125;dz=0;
            }
            const nominal=[goal[0]+dx,goal[1]+dz];
            let score=Infinity;
            for(const hit of reach[target]){
                const n=nodes.get(hit.key);
                if(!usable(n)||hit.margin<.05)continue;
                if((key==='Pass' && n.pos[1]>=goal[1]) || (key==='PassKitchen'&&n.pos[1]<=goal[1]))continue;
                if(crowd.some(g=>dist(g,n.pos)<hit.own+.05))continue;
                const loss=dist(n.pos,nominal);
                if(loss<score){ends[key]=n;score=loss;}
            }
            if(!ends[key])console.log(name,key,full,'no valid approach');
        }
        if(!mode)data.anchors=Object.fromEntries(Object.entries(ends).map(([key,v])=>[key,v.pos]));
        let root;
        for(const [role,from,to] of list){
            const source=ends[from],dest=ends[to];
            if(source && root!==source){
                root=source;
                for(const n of nodes.values()){n.cost=Infinity;n.prev=null;n.queued=false;}
                const q=[source];source.cost=0;
                for(let j=0;j<q.length;j++){
                    const n=q[j]; n.queued=false;
                    for(const [other,len,blocked] of n.edges){
                        if(mode>=blocked)continue;
                        if(n.cost+len<other.cost-1e-7){
                            other.cost=n.cost+len;other.prev=n;
                            if(!other.queued){q.push(other);other.queued=true;}
                        }
                    }
                }
            }
            const path=[];
            if(source && dest && isFinite(dest.cost)){
                for(let p=dest;p;p=p.prev)path.unshift(p.pos);
                assert.equal(path[0],source.pos);
                for(let i=path.length-2;i>0;i--){
                    const a=path[i-1],b=path[i],c=path[i+1];
                    if((b[0]-a[0])*(c[1]-b[1])===(b[1]-a[1])*(c[0]-b[0]))path.splice(i,1);
                }
            }
            const direct=source&&dest?round(dist(source.pos,dest.pos)):null;
            const seconds=path.length?round(dest.cost/speed):null;
            const length=path.length?round(dest.cost):null;
            if(!path.length)console.log('BLOCKED',name,from,to,full);
            const turns=Math.max(0,path.length-2);
            data.routes.push({role,from,to,full,path,seconds,length,direct,turns});
            stats.push([name,role,from,to,full,direct,length,seconds??'blocked',turns,
                source?.pos,dest?.pos].join('\t'));
        }
    }
    for(const [i,r] of data.routes.entries()){
        if(i>=list.length && r.seconds!==null)assert(r.seconds>=data.routes[i-list.length].seconds);
    }
    console.log(name,overlaps,data.routes.length,'legs');
}
fs.writeFileSync(out+'Route-Times.tsv',stats.join('\n')+'\n');
fs.writeFileSync('LocalArchive~/routes.json',JSON.stringify(atlas));

const drives=[];
for(const room of atlas){
    for(const r of room.routes.filter(x=>x.full==='Empty' && x.path.length>1)){
        if((r.from==='Pass'&&/^T\d$/.test(r.to)) || (r.from==='T1'&&r.to==='Pass') ||
           (r.from==='Window'&&r.to==='Pass') || (r.from==='Board'&&r.to==='Pot') ||
           (r.from==='Mute'&&r.to==='Restock') || (r.from==='Pot'&&r.to==='PassKitchen'))
            drives.push([atlas.indexOf(room)+1,r.role,r.from,r.to,r.seconds,...r.path.map(p=>p.join(','))].join('\t'));
    }
}
fs.writeFileSync('LocalArchive~/route-drives.tsv',drives.join('\n')+'\n');

// Publish a completed controller run, or use the last checked-in run when it
// matches the static route plan. Do not mix an unfinished session into the atlas.
const measured=out+'Route-Play.tsv';
const pending='LocalArchive~/route-play.tsv';
const rows=p=>read(p).trimEnd().split(/\r?\n/).slice(1).map(row=>row.split('\t'));
if(process.argv.includes('--publish')){
    const trials=rows(pending);
    assert.equal(trials.length,drives.length*3,'Run three trials of every selected route');
    for(const d of drives){
        const prefix=d.split('\t').slice(0,4).join('\t');
        const matches=trials.filter(t=>t.slice(0,4).join('\t')===prefix);
        assert.deepEqual(matches.map(t=>+t[4]),[1,2,3]);
        assert(matches.every(t=>t[5]===d.split('\t')[4]&&+t[6]>=0&&['Reached','Stalled'].includes(t[7])));
    }
    fs.writeFileSync(measured,read(pending).replaceAll('\r\n','\n'));
}
for(const [i,a] of atlas.entries()){
    a.measured={};
    if(!fs.existsSync(measured))continue;
    for(const r of a.routes.filter(r=>r.full==='Empty')){
        const samples=rows(measured).filter(t=>+t[0]===i+1&&t[2]===r.from&&t[3]===r.to&&+t[5]===r.seconds);
        if(!samples.length)continue;
        const times=samples.filter(t=>t[7]==='Reached').map(t=>+t[6]).sort((a,b)=>a-b);
        a.measured[r.from+'-'+r.to]='Empty room · '+times.length+' of '+samples.length+' controller runs reached the target. '+
            (times.length===3?'Median '+times[1].toFixed(2)+' s. Slowest '+times[2].toFixed(2)+' s.':
            times.length?'Successful times in seconds · '+times.join(', '):'Review the approach.');
    }
}
const file=out+'Route-Atlas.html';
const html=read(file);
const data=JSON.stringify(atlas).replaceAll('<','\\u003c');
const marker=/(<script id="survey" type="application\/json">).*?(<\/script>)/s;
assert(marker.test(html));
fs.writeFileSync(file,html.replace(marker,(_,open,close)=>open+data+close));
