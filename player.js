"use strict";
const assets = {"art":{"surge":"Assets/Resources/surge.png","aurora":"Assets/Resources/aurora.png","photosphere":"Assets/Resources/photosphere.png","corona":"Assets/Resources/corona.png","ionMist":"Assets/Resources/ionMist.png","arcA":"Assets/Resources/arcA.png","arcB":"Assets/Resources/arcB.png","arcC":"Assets/Resources/arcC.png","filament":"Assets/Resources/filament.png","cover":"cover.webp","crate":"Assets/Resources/crate.png","dock":"Assets/Resources/dock.png","dot":"Assets/Resources/dot.png","emblem":"Assets/Resources/emblem.png","flare":"Assets/Resources/flare.png","halo":"Assets/Resources/halo.png","key":"Assets/Resources/key.png","medal":"Assets/Resources/medal.png","debris0":"Assets/Resources/debris0.png","debris1":"Assets/Resources/debris1.png","debris2":"Assets/Resources/debris2.png","debris3":"Assets/Resources/debris3.png","rig1":"Assets/Resources/rig1.png","rig2":"Assets/Resources/rig2.png","rig3":"Assets/Resources/rig3.png","orbit":"Assets/Resources/orbit.png","panel":"Assets/Resources/panel.png","sky":"sky.webp","target":"Assets/Resources/target.png","tug":"Assets/Resources/tug.png","white":"Assets/Resources/white.png","warden":"Assets/Resources/warden.png","world0":"Assets/Resources/world0.png","world1":"Assets/Resources/world1.png","world2":"Assets/Resources/world2.png","world3":"Assets/Resources/world3.png"},"sfx":{"brake":"Assets/Resources/brake.wav?v=3","click":"Assets/Resources/click.wav?v=3","dock":"Assets/Resources/dock.wav?v=3","drop":"Assets/Resources/drop.wav?v=3","engine":"Assets/Resources/engine.wav?v=3","fail":"Assets/Resources/fail.wav?v=3","hit":"Assets/Resources/hit.wav?v=3","hook":"Assets/Resources/hook.wav?v=3","launch":"Assets/Resources/launch.wav?v=3","miss":"Assets/Resources/miss.wav?v=3","ready":"Assets/Resources/ready.wav?v=3","sling":"Assets/Resources/sling.wav?v=3","snap":"Assets/Resources/snap.wav?v=3","warning":"Assets/Resources/warning.wav?v=3","win":"Assets/Resources/win.wav?v=3"},"fonts":["Assets/Resources/SpaceGrotesk_700Bold.ttf","Assets/Resources/DMMono_400Regular.ttf","Assets/Resources/Montserrat_700Bold_Italic.ttf"],"music":"Assets/Resources/ion-drift.mp3"};
const canvas=document.querySelector("canvas"),ctx=canvas.getContext("2d",{alpha:false});
let game,down=new Set(),steeringPointer=null,brakePointer=null,px=-100,py=-100,previous=0;
function releaseControls(){
 down.clear();
 steeringPointer=brakePointer=null;
}
const palette=new Map(),art={},labels=[];
const faces=["Grotesk","DM","Headline"];
// Keep two live buses. A setting changes the sound already in progress, including the engine.
function createMixer(files,score){
 const Audio=window.AudioContext||window.webkitAudioContext;
 const tracks=new Map(),voices=new Set();
 let context,motor,engine,throttle,fx,music,loop,generation=0,away=false;
 const load=src=>fetch(src).then(r=>r.ok?r.arrayBuffer():null).catch(()=>null);
 const downloaded=Object.entries(files).map(([key,src])=>[key,load(src)]);
 const trackData=load(score);

 function bus(destination,level){
  const node=context.createGain();
  node.gain.value=level;
  node.connect(destination);
  return node;
 }
 function level(node,target,seconds=.025){
  if(!node||node.target===target)return;
  node.target=target;
  node.gain.cancelScheduledValues(context.currentTime);
  node.gain.setTargetAtTime(target,context.currentTime,seconds);
 }
 function balance(){
  if(!game||!context)return;
  const off=away||document.hidden;
  const scoreGain=off?0:game.MusicGain();
  level(music,scoreGain,scoreGain ? .055 : .006);
  level(fx,off?0:game.EffectsGain(),.008);
 }
 function repeat(buffer,destination){
  const source=context.createBufferSource();
  source.buffer=buffer;
  source.loop=true;
  source.connect(destination);
  source.start();
  return source;
 }
 function unlock(){
  away=false;
  if(!Audio)return;
  if(!context){
   try{context=new Audio()}catch{return}
   fx=bus(context.destination,game?game.EffectsGain():0);
   music=bus(context.destination,0);
   throttle=bus(fx,0);
   const decode=bytes=>bytes.then(b=>b?context.decodeAudioData(b):null).catch(()=>null);
   for(const [key,bytes] of downloaded){
    const decoded=decode(bytes);
    tracks.set(key,decoded);
    if(key==="engine")decoded.then(b=>{engine=b});
   }
   decode(trackData).then(buffer=>{
    if(!buffer||loop)return;
    loop=repeat(buffer,music);
    balance();
   });
  }
  if(context.state!=="running")context.resume().catch(()=>{});
  balance();
 }
 for(const event of ["pointerdown","keydown","touchend","click"])
  window.addEventListener(event,unlock,{capture:true,passive:true});
 function stopMotor(){
  if(motor){motor.stop();motor.disconnect();motor=null}
  if(throttle){
   throttle.gain.cancelScheduledValues(context.currentTime);
   throttle.target=throttle.gain.value=0;
  }
 }
 function stop(){
  generation++;
  for(const source of voices)source.stop();
  voices.clear();
  stopMotor();
 }
 function play(key){
  if(!context||!tracks.has(key)||document.hidden||away)return;
  if(key==="launch"||game.status.audioOpen||[0,2,5].includes(game.status.state))stop();
  const token=generation;
  const delay=key==="win" ? .38 : key==="fail" ? .25 : 0;
  const start=context.currentTime+delay;
  tracks.get(key).then(buffer=>{
   if(!buffer||token!==generation||!game.EffectsGain()||away||document.hidden||context.currentTime-start>.55)return;
   const source=context.createBufferSource();
   source.buffer=buffer;
   source.connect(fx);
   if(voices.size>=8){const first=voices.values().next().value;first.stop();voices.delete(first)}
   voices.add(source);
   source.onended=()=>{voices.delete(source);source.disconnect()};
   source.start(Math.max(start,context.currentTime));
  });
 }
 function update(){
  balance();
  if(!engine||document.hidden||away)return;
  const power=game.EngineLevel();
  if(!motor){
   if(power<=0)return;
   motor=repeat(engine,throttle);
  }
  level(throttle,power,.025);
  motor.playbackRate.setTargetAtTime(game.EnginePitch(),context.currentTime,.05);
  if(!power&&throttle.gain.value<.0002)stopMotor();
 }
 function background(){away=true;stop();balance()}
 window.addEventListener("focus",()=>{away=false;balance()});
 document.addEventListener("visibilitychange",()=>{if(!document.hidden&&document.hasFocus()){away=false;balance()}});
 return {play,stop,update,background,balance};
}
const mixer=createMixer(assets.sfx,assets.music);
let drawTarget=ctx;
// Sandboxed tabs and some file:// browsers deny persistent storage. Keep
// unsaved choices in this tab so Hangar selections survive the next launch.
const unsaved=new Map(),savePrefix="OrbitSalvage.v1.";
const io={
 Read(key){
  if(unsaved.has(key))return unsaved.get(key);
  try{
   const n=Number(localStorage.getItem(savePrefix+key));
   return Number.isSafeInteger(n)&&n>=0 ? n : 0;
  }catch{return 0}
 },
 Store(key,x){
  if(key==="mute" && x)mixer.stop();
  try{localStorage.setItem(savePrefix+key,x);unsaved.delete(key)}
  catch{unsaved.set(key,x)}
 },
 Sound:mixer.play,
 Draw(id,x,y,w,h,a,tint,opacity){
  let img=art[id];
  if(tint!=="FFFFFF" && (id==="surge"||id==="filament"||id==="white"||id==="key"||id==="panel"||id==="orbit"||id==="dot"||id==="halo"||id==="emblem"||id==="target"||id==="medal")){
   const code=id+tint;
   if(!palette.has(code)){
    let b=document.createElement("canvas");b.width=img.width;b.height=img.height;
    let g=b.getContext("2d");g.drawImage(img,0,0);g.globalCompositeOperation="source-in";g.fillStyle="#"+tint;g.fillRect(0,0,b.width,b.height);
    palette.set(code,b);
   }
   img=palette.get(code)
  }
  const ctx=drawTarget;
  ctx.save();ctx.globalAlpha=opacity;ctx.translate(x,y);ctx.rotate(a);ctx.drawImage(img,-w/2,-h/2,w,h);ctx.restore();
 },
 Label(...args){labels.push(args)}
};
function fit(){
 const q=Math.max(.6,Math.min(2,canvas.clientWidth*devicePixelRatio/1280));
 canvas.width=1280*q;canvas.height=720*q;ctx.setTransform(canvas.width/1280,0,0,canvas.height/720,0,0);
 ctx.imageSmoothingQuality="high";
}
let screenId=-1;
function render(){
 const st=game.status;
 if(screenId!==st.state){screenId=st.state;document.body.dataset.screen=String(screenId);fit();if(screenId!==1)releaseControls();}
 const button=byId("power");
 if(st.state===1){
  const caption=game.HasPower()?["Shield","Boost","Null","Stasis"][st.power]+(st.active>0?" ON":st.recharge>0?" "+Math.ceil(st.recharge)+"s":""):"Locked";
  if(button.textContent!==caption)button.textContent=caption;
  const ready=game.HasPower()&&!st.active&&!st.recharge?"yes":"no";
  if(button.dataset.ready!==ready)button.dataset.ready=ready;
 }
 const link=st.hook?'Release':'Tether';
 if(document.getElementById('magnet').textContent!==link)document.getElementById('magnet').textContent=link;
 labels.length=0;game.Render(true);renderTip(st);
 for(let [text,x,y,size,font,color,align] of labels){
  ctx.fillStyle="#"+color;ctx.font=size+"px "+faces[font];
  ctx.textAlign=["left","center","right"][align];ctx.textBaseline="middle";
  ctx.fillText(text,x,y+(font===1?1:0));
 }
 canvas.style.cursor=game.status.hover?"pointer":game.status.state===1?"crosshair":"default";
}
function move(e){let r=canvas.getBoundingClientRect();px=(e.clientX-r.left)*1280/r.width;py=(e.clientY-r.top)*720/r.height;game.MovePointer(px,py)}
const byId=id=>document.getElementById(id);
const panel=byId("mix");
// Keep tutorial controls native for keyboard, touch and screen readers. The
// simulation supplies the same copy, equipment and animated demo as Unity.
const tip=byId("tip"),demo=tip.querySelector("canvas"),demoCtx=demo.getContext("2d");
const reduceMotion=matchMedia("(prefers-reduced-motion: reduce)");
let shownLesson=-1,shownShip=-1;
function renderTip(st){
 if(st.state!==8){
  if(tip.open){tip.close();canvas.focus({preventScroll:true})}
  shownLesson=-1;
  return;
 }
 const opening=!tip.open||shownLesson!==st.sector;
 if(opening){
  releaseControls();
  shownLesson=st.sector;shownShip=-1;
  byId("sectorName").textContent="SECTOR "+String(st.sector+1).padStart(2,"0")+"  /  "+st.title;
  byId("tipHeading").textContent=st.tipTitle;
  byId("tipCopy").replaceChildren(...st.tipLines.map(text=>{
   const span=document.createElement("span");span.textContent=text+" ";return span;
  }));
  byId("tipGear").hidden=st.sector<12;
  byId("tipBack").textContent=st.reviewing?"Back":"Sector map";
  byId("tipGo").textContent=st.reviewing?"Done":"Start level";
  byId("swapShip").hidden=!game.CanSwap();
  if(!tip.open)tip.showModal();
  tip.scrollTop=0;
 }
 const swapped=shownShip!==st.rig;
 if(swapped){
  shownShip=st.rig;
  if(st.sector>=12)byId("rigName").textContent=game.GearLine();
 }
 byId("hideTip").checked=st.hideTip;
 if(panel.open||(!opening&&!swapped&&reduceMotion.matches))return;
 demoCtx.setTransform(2,0,0,2,0,0);
 demoCtx.clearRect(0,0,360,148);
 drawTarget=demoCtx;
 try{game.TipArt(180,74)}finally{drawTarget=ctx}
}
function tipCommand(cmd){
 if(game.status.state!==8||panel.open)return;
 game.Action(cmd);
 render();
}
function bindTip(){
 byId("tipGo").onclick=()=>tipCommand("go");
 byId("tipBack").onclick=()=>tipCommand("back");
 byId("hideTip").onchange=e=>{if(e.target.checked!==game.status.hideTip)tipCommand("hideTip")};
 byId("swapShip").onclick=()=>tipCommand("swap");
 tip.oncancel=e=>{e.preventDefault();tipCommand("back")};
}
function refreshPanel(){
 const {muted,musicLevel,sfxLevel}=game.status;
 panel.dataset.muted=String(muted);
 panel.dataset.quiet=String(muted||!musicLevel);
 byId("master").textContent=muted?"Unmute":"Mute all";
 byId("testFX").disabled=muted||!sfxLevel;
 for(const [id,level] of [["music",musicLevel],["sfx",sfxLevel]]){
  const range=byId(id);
  range.value=level;
  range.style.setProperty("--pct",level+"%");
  range.setAttribute("aria-valuetext",level+" percent");
  byId(id+"Pct").textContent=level+"%";
 }
}
function displayPanel(){
 if(!game.status.audioOpen||panel.open)return;
 releaseControls();
 refreshPanel();
 panel.showModal();
}
function togglePanel(){
 if(panel.open){
  game.Action("audio");
  panel.close();
  (tip.open?byId("tipGo"):canvas).focus({preventScroll:true});
 }else{
  game.Action("audio");
  displayPanel();
 }
 mixer.balance();
}
function muteAll(){
 game.Action("mute");
 mixer.balance();refreshPanel();
}
function bindMixer(){
 byId("openMix").hidden=false;
 byId("openMix").onclick=togglePanel;
 byId("master").onclick=muteAll;
 byId("closeMix").onclick=togglePanel;
 byId("testFX").onclick=()=>game.Cue("hook");
 panel.oncancel=e=>{e.preventDefault();togglePanel()};
 panel.onclick=e=>{
  if(e.target!==panel)return;
  const r=panel.getBoundingClientRect();
  if(e.clientX<r.left||e.clientX>r.right||e.clientY<r.top||e.clientY>r.bottom)togglePanel();
 };
 for(const id of ["music","sfx"]){
  const control=byId(id);
  control.oninput=()=>{
   game.SetVolume(id,control.valueAsNumber);
   mixer.balance();refreshPanel();
  };
  control.onchange=()=>game.SaveVolumes();
 }
}
function binding(){
 bindMixer();bindTip();
 const brakeBtn=document.getElementById("brake");
 brakeBtn.onpointerdown=e=>{
  if(e.button!==0||brakePointer!==null)return;
  brakeBtn.setPointerCapture(e.pointerId);brakePointer=e.pointerId;
 };
 brakeBtn.onlostpointercapture=brakeBtn.onpointerup=brakeBtn.onpointercancel=e=>{
  if(e.pointerId===brakePointer)brakePointer=null;
 };
 // A second finger produces pointer events but may never produce a click.
 // Handle that tap once, keeping native clicks for keyboard and primary input.
 function flightButton(id,action){
  const button=byId(id);
  let secondary=null;
  button.onpointerdown=e=>{
   secondary=null;
   if(e.pointerType==="touch"&&!e.isPrimary){
    e.preventDefault();secondary=e.pointerId;
    action();
   }
  };
  button.onclick=e=>{
   if(e.detail!==0&&secondary!==null&&
      (e.pointerId===secondary||e.pointerId===undefined))return;
   action();
  };
 }
 flightButton("power",()=>game.Action("power"));
 flightButton("magnet",()=>game.Toggle());
 flightButton("pause",()=>game.Action("back"));

 window.addEventListener("resize",fit);
 window.addEventListener("keydown",e=>{
  if(e.metaKey||e.ctrlKey||e.altKey)return;
  if(e.code==="KeyV"||e.code==="KeyM"){
   e.preventDefault();
   if(!e.repeat){if(e.code==="KeyV")togglePanel();else muteAll()}
   return;
  }
  if(panel.open)return;
  if(game.status.state===8){
   const cmd={KeyT:"hideTip",ArrowLeft:"left",ArrowRight:"right",KeyP:"back"}[e.code];
   if(cmd){e.preventDefault();if(!e.repeat)tipCommand(cmd)}
   else if(e.code==="Enter"||e.code==="NumpadEnter"||e.code==="Space"){
    // Keep Space on the checkbox and normal keyboard navigation on buttons.
    if(e.repeat){e.preventDefault();return}
    if(e.target.tagName!=="BUTTON"&&!(e.target===byId("hideTip")&&e.code==="Space")){
     e.preventDefault();tipCommand("go");
    }
   }
   return;
  }
  if((e.target.tagName==="A" || e.target.tagName==="BUTTON") && (e.key==="Enter"||e.key===" "))return;
  const key=e.code;
  if(["ArrowLeft","ArrowRight","ArrowUp","ArrowDown","Space","Enter","ShiftLeft","ShiftRight"].includes(key))e.preventDefault();
  if(e.repeat)return;
  // A chapter or guide navigation key must not become thrust on launch.
  if(game.status.state===1)down.add(key);
  if(game.status.state===7 && /^Digit[1-8]$/.test(key)){game.Equip(Number(key.at(-1))-1);return}
  if(game.status.state===6 && (key==="ArrowRight"||key==="ArrowLeft")){
   game.Action(key==="ArrowRight"?"next":"prev");return;
  }
  let cmd={KeyT:"lesson",KeyE:"power",KeyH:"hangar",KeyF:"guide",KeyR:"restart",KeyP:"back",Escape:"back",Space:"go",Enter:"go",NumpadEnter:"go"}[key];
  if(cmd)game.Action(cmd);
  if(game.status.state===8 && (key==="ArrowLeft"||key==="ArrowRight"))game.Action(key==="ArrowRight"?"right":"left");
  if(game.status.state===5||game.status.state===0){
   if(key==="ArrowLeft"||key==="ArrowRight")game.Action(key==="ArrowRight"?"right":"left");
   if(/^Digit[1-6]$/.test(key))game.Start((game.status.state===5?game.status.mapFirst:0)+Number(key.at(-1))-1);
  }
 });
 window.addEventListener("keyup",e=>down.delete(e.code));
 function background(){releaseControls();if(panel.open)game.SaveVolumes();game.blur();mixer.background()}
 window.addEventListener("blur",background);
 window.addEventListener("pagehide",background);
 document.addEventListener("visibilitychange",()=>{if(document.hidden)background()});
 canvas.addEventListener("contextmenu",e=>e.preventDefault());
 // Keep steering attached to the finger that started it. Other fingers
 // can use the flight buttons without taking over or cancelling the drag.
 canvas.addEventListener("pointermove",e=>{
  if(steeringPointer===null||e.pointerId===steeringPointer)move(e);
 });
 canvas.addEventListener("pointerdown",e=>{
  e.preventDefault();
  if(e.button===2&&game.status.state===1){game.Toggle();return}
  if(e.button!==0||steeringPointer!==null)return;
  if(document.activeElement?.blur)document.activeElement.blur();
  move(e);render();
  canvas.setPointerCapture(e.pointerId);
  if(game.Click()){displayPanel();return}
  if(game.status.state!==1)return;
  if(py>=630){game.Toggle();return}
  if(py>=84)steeringPointer=e.pointerId;
 });
 for(const name of ["pointerup","pointercancel","lostpointercapture"])canvas.addEventListener(name,e=>{
  if(e.pointerId===steeringPointer)steeringPointer=null;
 });
}
function frame(now){
 let s=game.status;
 let a=Number(down.has("ArrowRight")||down.has("KeyD"))-Number(down.has("ArrowLeft")||down.has("KeyA"));
 let b=Number(down.has("ArrowDown")||down.has("KeyS"))-Number(down.has("ArrowUp")||down.has("KeyW"));
 let brake=brakePointer!==null||down.has("ShiftLeft")||down.has("ShiftRight");
 if(s.state!==1||s.audioOpen)steeringPointer=null;
 if(steeringPointer!==null){let dx=px-s.tug.x,dy=py-s.tug.y;a=(dx*4-s.tug.vx)/155;b=(dy*4-s.tug.vy)/155;if(Math.hypot(dx,dy)<15)brake=true}
 game.Advance(Math.min(.1,(now-previous)*.001),a,b,brake);previous=now;
 mixer.update();render();requestAnimationFrame(frame);
}
async function init(){
 const loading=[];
 for (const [id,src] of Object.entries(assets.art)){
  const img=art[id]=new Image();
  loading.push(new Promise((resolve,reject)=>{img.onload=resolve;img.onerror=()=>reject(new Error("Failed to load "+id));img.src=src;}));
 }
 if (window.FontFace && document.fonts) assets.fonts.forEach((src,i)=>{let f=new FontFace(faces[i],"url("+src+")");document.fonts.add(f);loading.push(f.load().catch(()=>{faces[i]="sans-serif"}))});
 await Promise.all(loading);game=Flight(io);fit();binding();document.getElementById('wait').remove();requestAnimationFrame(frame);
}
init().catch(e=>{document.querySelector('#wait p').textContent='The game could not finish loading.';let btn=document.createElement('button');btn.textContent='Try again';btn.onclick=()=>location.reload();document.getElementById('wait').append(btn);console.error(e)});
