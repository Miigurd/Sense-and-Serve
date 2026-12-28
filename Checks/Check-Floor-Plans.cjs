// Run from the repository root with node Checks/Check-Floor-Plans.cjs
const fs=require('node:fs'),vm=require('node:vm'),assert=require('node:assert/strict');
const html=fs.readFileSync('Docs/Restaurant-Plans.html','utf8');
const plan=vm.runInNewContext(html.split('<script>')[1].split('render();')[0]+'\nplan');
for(let i=0;i<6;i++){
 const {w,d,solids,points,seats,tables,line,starts,paths,s}=plan(i);
 assert(!/undefined|NaN/.test(s));
 assert.equal(tables.length,3+(i>>1));
 assert.equal(line.length,4);
 function clear(x,y,queue=line,occupied=seats){
  return x>=.5&&x<=w-.5&&y>=.5&&y<=d-.5&&
   solids.every(([a,b,u,v])=>Math.max(0,a-x,x-a-u)**2+Math.max(0,b-y,y-b-v)**2>=.25-1e-8)&&
   [...queue,...occupied].every(([a,b])=>(x-a)**2+(y-b)**2>=1-1e-8);
 }
 // Flood from the pass on a 10 cm grid. No diagonal corner cutting.
 const seen=new Set(),open=[],key=(x,y)=>x*1000+y;
 function add(x,y){
  const id=key(x,y);
  if(!seen.has(id)&&clear(x/10,y/10)){seen.add(id);open.push([x,y])}
 }
 add(starts[0][0]*10,78);
 for(let j=0;j<open.length;j++){
  const [x,y]=open[j];add(x+1,y);add(x-1,y);add(x,y+1);add(x,y-1)
 }
 // Repeat on the dining floor alone. A detour through the kitchen cannot rescue a blocked bay.
 const publicFloor=new Set(),guests=[[w*5,78]];
 for(let n=0;n<guests.length;n++){
  const [x,y]=guests[n];
  for(const [u,v] of [[x+1,y],[x-1,y],[x,y+1],[x,y-1]]){
   const id=key(u,v);
   if(v>=75&&seen.has(id)&&!publicFloor.has(id)){publicFloor.add(id);guests.push([u,v])}
  }
 }
 const errors=[];
 for(const [x,y] of [...tables,[1.1,d-.7],[w-.7,d-1.4],...line.map(([,y])=>[2.4,y])]){
  assert(publicFloor.has(key(Math.round(x*10),Math.round(y*10))),'public route '+x+','+y)
 }
 if(i<2)for(let y=8;y<14;y+=.05)assert(clear(6.95,y),'Diner central return');
 for(const [x,y] of line)assert(clear(x,y,line.filter(a=>a[1]!==y)));
 for(const [j,[x,y]] of seats.entries()){
  // A seated guest replaces the marked chair. Test their actual approach separately.
  const remaining=seats.filter((_,k)=>k!==j);
  const chair=solids.findIndex(([a,b])=>Math.abs(a+.29-x)<.001&&Math.abs(b+.29-y)<.001);
  assert(chair>=0);
  const [removed]=solids.splice(chair,1);
  const delta=i<2&&j===1?1.35:-1.6;
  for(let n=0;n<=32;n++){
   if(!clear(x,y+delta*n/32,line,remaining)){errors.push('seat '+(j+1));break}
  }
  if(!publicFloor.has(key(Math.round(x*10),Math.round((y+delta)*10))))errors.push('seat approach '+(j+1));
  solids.splice(chair,0,removed);
 }
 for(const [x,y,v] of [...starts,...points,...tables,[1.1,d-.7,'entry'],[w-.7,d-1.4,'exit']]){
  if(!clear(x,y)||!seen.has(key(Math.round(x*10),Math.round(y*10))))errors.push(v)
 }
 // Follow the illustrated strokes. Arrival vacates its own spot and T1 seat.
 for(const [k,path] of paths){
  outer:for(let j=1;j<path.length;j++){
   const [x,y]=path[j-1],[a,b]=path[j],n=Math.max(1,Math.ceil(Math.hypot(x-a,y-b)*25));
   for(let t=0;t<=n;t++){
    const u=x+(a-x)*t/n,v=y+(b-y)*t/n;
    if(!clear(u,Math.min(d-.5,v),k?line:line.slice(1,3),k?seats:seats.slice(1))){
     errors.push('path '+k+' at '+u+','+v);break outer
    }
   }
  }
 }
 console.log(i+1,points.length,'work positions,',tables.length,'tables',errors);
 if(errors.length)process.exitCode=1;
}
