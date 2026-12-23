// Usage: node Docs/Baseline/CompareShift.cjs <Checks directory> [day]
// Reads only gameplay traces and screenshot headers for controlled automated runs.
const fs=require('node:fs'),path=require('node:path');
const root=process.argv[2],day=Number(process.argv[3]||1);
if(!root) throw Error('Supply the Checks directory of a single automated baseline run');
const dir=i=>path.join(root,String(i));
const logs=[1,2,3].map(i=>fs.readFileSync(path.join(dir(i),'trace.tsv'),'utf8').trim().split(/\r?\n/)
    .map(line=>line.split('\t')).filter(([d])=>Number(d)===day)
    .map(([,at,k,v])=>({at:Number(at),k,v})));
const events=(i,k)=>logs[i-1].filter(e=>e.k===k);
const frames=[1,2,3].map(i=>events(i,'frame'));
const frameCounts=frames.map(a=>a.length);
const spread=[];
for(let sec=5;sec<=175;sec+=5){
    const key='day'+day+'-'+String(sec).padStart(3,'0');
    const set=frames.map(a=>a.filter(e=>e.v.startsWith(key+' ')));
    if(set.some(a=>a.length!==1)) continue;
    const times=set.map(([e])=>e.at);
    if(set.every((a,j)=>fs.existsSync(path.join(dir(j+1),key+'.png'))))
        spread.push(Math.max(...times)-Math.min(...times));
}
console.log('Frame events',frameCounts,'matched trios',spread.length,'max sampled shift-time spread',spread.length?Math.max(...spread).toFixed(2):'n/a');
for(const i of [1,2,3]){
    const s=events(i,'state'), note=events(i,'use');
    console.log('Client',i,'last observed score',s.at(-1)?.v.split(' / ')[0],
        'renderer signatures',events(i,'renderer').length,'interactions',note.length);
}
const host=events(3,'state'), arrivals=events(3,'arrival'), meals=new Map();
for(const {at,v} of host){
    for(const [,id,phase] of v.matchAll(/(\d+)=(\w+)@/g)){
        if(!meals.has(id)) meals.set(id,{});
        const m=meals.get(id);
        if(m[phase]===undefined)m[phase]=at;
    }
}
console.log('Arrivals',arrivals.map(e=>e.at+' '+e.v).join(' | '));
console.log('Calls and marks',events(3,'call').length,events(3,'signal').length,events(3,'mark').length);
console.table([...meals.values()].map(m=>({order:m.Ordering,waiting:m.WaitingForFood,eating:m.Eating,
    serviceSeconds:m.Eating&&m.Ordering?(m.Eating-m.Ordering).toFixed(2):'-'})));
console.log('Hob transitions',host.filter((e,i)=>i===0||host[i-1].v.split(' / ')[2]!==e.v.split(' / ')[2]).map(e=>e.at+' '+e.v.split(' / ')[2]).join(', '));
