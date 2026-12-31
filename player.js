"use strict";
const assets = {"art":{"cover":"cover.webp","crate":"Assets/Resources/crate.png","dock":"Assets/Resources/dock.png","dot":"Assets/Resources/dot.png","emblem":"Assets/Resources/emblem.png","flare":"Assets/Resources/flare.png","halo":"Assets/Resources/halo.png","key":"Assets/Resources/key.png","medal":"Assets/Resources/medal.png","mine":"Assets/Resources/mine.png","orbit":"Assets/Resources/orbit.png","panel":"Assets/Resources/panel.png","sky":"sky.webp","target":"Assets/Resources/target.png","tug":"Assets/Resources/tug.png","white":"Assets/Resources/white.png","world0":"Assets/Resources/world0.png","world1":"Assets/Resources/world1.png","world2":"Assets/Resources/world2.png","world3":"Assets/Resources/world3.png"},"sfx":{"brake":"Assets/Resources/brake.wav?v=2","click":"Assets/Resources/click.wav?v=2","dock":"Assets/Resources/dock.wav?v=2","drop":"Assets/Resources/drop.wav?v=2","engine":"Assets/Resources/engine.wav?v=2","fail":"Assets/Resources/fail.wav?v=2","hit":"Assets/Resources/hit.wav?v=2","hook":"Assets/Resources/hook.wav?v=2","launch":"Assets/Resources/launch.wav?v=2","miss":"Assets/Resources/miss.wav?v=2","ready":"Assets/Resources/ready.wav?v=2","sling":"Assets/Resources/sling.wav?v=2","snap":"Assets/Resources/snap.wav?v=2","win":"Assets/Resources/win.wav?v=2"},"fonts":["Assets/Resources/SpaceGrotesk_700Bold.ttf","Assets/Resources/DMMono_400Regular.ttf","Assets/Resources/Montserrat_700Bold_Italic.ttf"]};
const canvas=document.querySelector("canvas"),ctx=canvas.getContext("2d",{alpha:false});
let game,down=new Set(),braking=false,drag=false,px=-100,py=-100,previous=0;
const palette=new Map(),art={},labels=[];
const faces=["Grotesk","DM","Headline"];
// Decode once per clip. A user gesture unlocks playback on mobile and in the portfolio.
function createMixer(files){
 const Context=window.AudioContext||window.webkitAudioContext;
 const tracks=new Map(),voices=new Set();
 let context,engineClip,motor,volume,generation=0;
 const urls=Object.entries(files);
 const bytes=urls.map(([,src])=>fetch(src).then(r=>r.ok?r.arrayBuffer():null).catch(()=>null));
 function unlock(){
  if(!Context)return;
  if(!context){
   try{context=new Context()}catch{return}
   urls.forEach(([key],index)=>{
    const decoded=bytes[index].then(b=>b?context.decodeAudioData(b):null).catch(()=>null);
    tracks.set(key,decoded);
    if(key==="engine")decoded.then(buffer=>{
     if(!buffer)return;
     engineClip=buffer;
     volume=context.createGain();
     volume.gain.value=0;
     volume.connect(context.destination);
    });
   });
  }
  if(context.state!=="running")context.resume().catch(()=>{});
 }
 for(const event of ["pointerdown","keydown","touchend","click"])
  window.addEventListener(event,unlock,{capture:true,passive:true});

 function stop(){
  generation++;
  for(const source of voices)source.stop();
  voices.clear();
  if(motor){motor.stop();motor.disconnect();motor=null}
  if(volume){volume.gain.cancelScheduledValues(context.currentTime);volume.gain.value=0}
 }
 function play(key){
  if(!context||!tracks.has(key)||document.hidden)return;
  if(key==="launch"||[0,2,5].includes(game.status.state))stop();
  const token=generation;
  const delay=key==="win" ? .26 : key==="fail" ? .19 : 0;
  const start=context.currentTime+delay;
  tracks.get(key).then(buffer=>{
   if(!buffer||token!==generation||game.status.muted||document.hidden||context.currentTime-start>.55)return;
   const source=context.createBufferSource(), gain=context.createGain();
   gain.gain.value=.8;
   source.buffer=buffer;
   source.connect(gain).connect(context.destination);
   if(voices.size>=8){const first=voices.values().next().value;first.stop();voices.delete(first)}
   voices.add(source);
   source.onended=()=>{voices.delete(source);source.disconnect();gain.disconnect()};
   source.start(Math.max(start,context.currentTime));
  });
 }
 function update(){
  if(!volume||document.hidden)return;
  const level=.8*game.EngineLevel();
  if(!motor){
   if(level<=0)return;
   // The engine is decoded before its gain node is initialized.
   motor=context.createBufferSource();
   motor.buffer=engineClip;
   motor.loop=true;
   motor.connect(volume);motor.start();
  }
  const t=context.currentTime;
  volume.gain.setTargetAtTime(level,t,.028);
  motor.playbackRate.setTargetAtTime(game.EnginePitch(),t,.055);
  if(!level && volume.gain.value<.0002){
   motor.stop();motor.disconnect();motor=null;
  }
 }
 return {play,stop,update};
}
const mixer=createMixer(assets.sfx);
const io={
 Read(key){try{return Number(localStorage.getItem("OrbitSalvage.v1."+key))||0}catch{return 0}},
 Store(key,x){if(key==="mute" && x)mixer.stop();try{localStorage.setItem("OrbitSalvage.v1."+key,x)}catch{}},
 Sound:mixer.play,
 Draw(id,x,y,w,h,a,tint,opacity){
  let img=art[id];
  if(tint!=="FFFFFF" && (id==="white"||id==="key"||id==="panel"||id==="orbit"||id==="dot"||id==="halo"||id==="emblem"||id==="target"||id==="medal")){
   const code=id+tint;
   if(!palette.has(code)){
    let b=document.createElement("canvas");b.width=img.width;b.height=img.height;
    let g=b.getContext("2d");g.drawImage(img,0,0);g.globalCompositeOperation="source-in";g.fillStyle="#"+tint;g.fillRect(0,0,b.width,b.height);
    palette.set(code,b);
   }
   img=palette.get(code)
  }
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
 if(screenId!==st.state){screenId=st.state;document.body.dataset.screen=String(screenId);if(screenId!==1)braking=false;}
 const link=st.hook?'Release':'Tether';
 if(document.getElementById('magnet').textContent!==link)document.getElementById('magnet').textContent=link;
 labels.length=0;game.Render();
 for(let [text,x,y,size,font,color,align] of labels){
  ctx.fillStyle="#"+color;ctx.font=size+"px "+faces[font];
  ctx.textAlign=["left","center","right"][align];ctx.textBaseline="middle";
  ctx.fillText(text,x,y+(font===1?1:0));
 }
 canvas.style.cursor=game.status.hover?"pointer":game.status.state===1?"crosshair":"default";
}
function move(e){let r=canvas.getBoundingClientRect();px=(e.clientX-r.left)*1280/r.width;py=(e.clientY-r.top)*720/r.height;game.MovePointer(px,py)}
function binding(){
 const brakeBtn=document.getElementById("brake");
 brakeBtn.onpointerdown=e=>{brakeBtn.setPointerCapture(e.pointerId);braking=true};
 brakeBtn.onlostpointercapture=brakeBtn.onpointerup=brakeBtn.onpointercancel=()=>{braking=false};
 document.getElementById("magnet").onclick=()=>game.Toggle();
 document.getElementById("pause").onclick=()=>game.Action("back");

 window.addEventListener("resize",fit);
 window.addEventListener("keydown",e=>{
  if((e.target.tagName==="A" || e.target.tagName==="BUTTON") && (e.key==="Enter"||e.key===" "))return;
  if(e.metaKey||e.ctrlKey||e.altKey)return;
  const key=e.code;
  if(["ArrowLeft","ArrowRight","ArrowUp","ArrowDown","Space","Enter","ShiftLeft","ShiftRight"].includes(key))e.preventDefault();
  down.add(key);
  if(e.repeat)return;
  let cmd={KeyR:"restart",KeyP:"back",Escape:"back",KeyM:"mute",Space:"go",Enter:"go",NumpadEnter:"go"}[key];
  if(cmd)game.Action(cmd);
  if((game.status.state===5||game.status.state===0)&&/^Digit[1-6]$/.test(key))game.Start(Number(key.at(-1))-1);
 });
 window.addEventListener("keyup",e=>down.delete(e.code));
 function background(){down.clear();braking=false;drag=false;game.blur();mixer.stop()}
 window.addEventListener("blur",background);
 window.addEventListener("pagehide",background);
 document.addEventListener("visibilitychange",()=>{if(document.hidden)background()});
 canvas.addEventListener("contextmenu",e=>e.preventDefault());
 canvas.addEventListener("pointermove",move);
 canvas.addEventListener("pointerdown",e=>{
  e.preventDefault();if(document.activeElement?.blur)document.activeElement.blur();move(e);render();
  if(e.button===2&&game.status.state===1){game.Toggle();return}
  if(e.button!==0)return;
  canvas.setPointerCapture(e.pointerId);
  if(game.Click())return;
  if(game.status.state!==1)return;
  if(py>=630){game.Toggle();return}
  drag=py>=84;
 });
 for(let name of ["pointerup","pointercancel","lostpointercapture"])canvas.addEventListener(name,()=>{drag=false});
}
function frame(now){
 let s=game.status;
 let a=Number(down.has("ArrowRight")||down.has("KeyD"))-Number(down.has("ArrowLeft")||down.has("KeyA"));
 let b=Number(down.has("ArrowDown")||down.has("KeyS"))-Number(down.has("ArrowUp")||down.has("KeyW"));
 let brake=braking||down.has("ShiftLeft")||down.has("ShiftRight");
 if(s.state!==1)drag=false;
 if(drag){let dx=px-s.tug.x,dy=py-s.tug.y;a=(dx*4-s.tug.vx)/155;b=(dy*4-s.tug.vy)/155;if(Math.hypot(dx,dy)<15)brake=true}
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
