// Run the exact embedded JS with a simulated DOM and virtual time, no browser or network.
const fs=require('node:fs'), assert=require('node:assert/strict');
const html=fs.readFileSync('docs/design/OreMonitor_Animation_Preview.html','utf8');
const dataset=html.match(/<script id="frames" type="application\/json">([^<]+)<\/script>/)[1];
assert.equal((html.match(/data:image\/png;base64,/g)||[]).length,6);
assert(!/\b(?:src|href)=["'](?:https?:|\/\/)|fetch\(|XMLHttpRequest|@import|url\(/.test(html));
const elements={};
function el(){
 return {style:{setProperty(n,v){this[n]=v}},children:[],dataset:{},checked:true,
  setAttribute(n,v){this[n]=String(v)},appendChild(v){this.children.push(v)},click(){this.onclick()}};
}
for(const [,id] of html.matchAll(/ id="([^"]+)"/g))elements[id]=el();
elements.frames.textContent=dataset;
elements.speed.value=1;
for(const [,m] of html.matchAll(/ data-mode="([^"]+)"/g)){
 const b=el();b.dataset.mode=m;elements.modes.appendChild(b);
}
const get=id=>elements[id],dom={getElementById:get,createElement:el,createElementNS:el,addEventListener(){}};
let clock=0,callback;
const scope=new Function('document','performance','requestAnimationFrame',html.match(/<script>\s*([\s\S]+)<\/script>/)[1]+';return {led,select,frames,draw,getTime:()=>t}');
const api=scope(dom,{now:()=>clock},f=>callback=f);
const next=n=>{clock+=n;callback(clock)};
for(const [index,[before,pivot,after,lit]] of [
 ['#FAFEFF',1000,'#171717',false],['#37FF00',1500,'#051700',true],['#FFD700',2500,'#1C1800',true],
 ['#FAFEFF',250,'#37FF00',true],['#FF0000',600,'#1C0000',true],['#FAFEFF',250,'#FF0000',true]].entries()){
 get('states').children[index].click();assert(get('lcd').src.startsWith('data:image/png;base64,'));
 assert.deepEqual(api.led(index,0),[before,true]);assert.deepEqual(api.led(index,pivot),[after,lit]);
 assert.deepEqual(api.led(index,pivot*2),[before,true]);
 assert.equal(get('clock').style.display==='',index===1||index===4);
 assert.equal(get('telemetry').style.display==='',![2,5].includes(index));
 console.log('PASS state',index,get('lcd').alt);
}
api.select(3);get('extraction').click();assert.equal(get('telemetry').style.display,'none');
get('extraction').click();assert.equal(get('telemetry').style.display,'');
api.select(1);next(1000);assert.equal(get('hand').transform,'rotate(45 667.5 555.5)');
assert.equal(get('ticks').children.length,9);assert.equal(get('ticks').children[4].fill,'#19D5C0');
get('play').click();next(9000);assert.equal(api.getTime(),1000);
get('step').click();assert.equal(api.getTime(),1050);get('restart').click();assert.equal(api.getTime(),0);
get('speed').value=2.5;get('speed').oninput();get('play').click();next(400);assert.equal(api.getTime(),1000);
get('normal').click();next(1000);assert.equal(api.getTime(),2000);
for(const b of get('modes').children){
 b.click();let m=b.dataset.mode;
 assert.equal(get('clock').style.display==='',m==='clock'||m==='both');
 assert.equal(get('telemetry').style.display==='',m==='telemetry'||m==='both');
}
console.log('PASS all 6 programmes, phase edges and colours, interruption, 9 ticks, clock, 4 modes, pause, resume, speed, restart and step');
