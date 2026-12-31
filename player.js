"use strict";
const assets = {"art":{"cover":"cover.webp","crate":"Assets/Resources/crate.png","dock":"Assets/Resources/dock.png","dot":"Assets/Resources/dot.png","emblem":"Assets/Resources/emblem.png","flare":"Assets/Resources/flare.png","halo":"Assets/Resources/halo.png","key":"Assets/Resources/key.png","medal":"Assets/Resources/medal.png","mine":"Assets/Resources/mine.png","orbit":"Assets/Resources/orbit.png","panel":"Assets/Resources/panel.png","sky":"sky.webp","target":"Assets/Resources/target.png","tug":"Assets/Resources/tug.png","white":"Assets/Resources/white.png","world0":"Assets/Resources/world0.png","world1":"Assets/Resources/world1.png","world2":"Assets/Resources/world2.png","world3":"Assets/Resources/world3.png"},"sfx":{"click":"Assets/Resources/click.wav","dock":"Assets/Resources/dock.wav","drop":"Assets/Resources/drop.wav","fail":"Assets/Resources/fail.wav","hit":"Assets/Resources/hit.wav","hook":"Assets/Resources/hook.wav","launch":"Assets/Resources/launch.wav","miss":"Assets/Resources/miss.wav","win":"Assets/Resources/win.wav"},"fonts":["Assets/Resources/SpaceGrotesk_700Bold.ttf","Assets/Resources/DMMono_400Regular.ttf","Assets/Resources/Montserrat_700Bold_Italic.ttf"]};
const canvas=document.querySelector("canvas"),ctx=canvas.getContext("2d",{alpha:false});
let game,down=new Set(),braking=false,drag=false,px=-100,py=-100,previous=0;
const palette=new Map(),art={},sounds={},labels=[];
const faces=["Grotesk","DM","Headline"];
const io={
 Read(key){try{return Number(localStorage.getItem("OrbitSalvage.v1."+key))||0}catch{return 0}},
 Store(key,x){try{localStorage.setItem("OrbitSalvage.v1."+key,x)}catch{}},
 Sound(key){const a=sounds[key];try{a.currentTime=0;a.play().catch(()=>{});}catch{}},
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
 window.addEventListener("blur",()=>{down.clear();braking=false;drag=false;game.blur()});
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
 render();requestAnimationFrame(frame);
}
async function init(){
 const loading=[];
 for (const [id,src] of Object.entries(assets.art)){
  const img=art[id]=new Image();
  loading.push(new Promise((resolve,reject)=>{img.onload=resolve;img.onerror=()=>reject(new Error("Failed to load "+id));img.src=src;}));
 }
 for (const [id,src] of Object.entries(assets.sfx)){
  const a=sounds[id]=new Audio(src);a.volume=.66;
 }
 if (window.FontFace && document.fonts) assets.fonts.forEach((src,i)=>{let f=new FontFace(faces[i],"url("+src+")");document.fonts.add(f);loading.push(f.load().catch(()=>{faces[i]="sans-serif"}))});
 await Promise.all(loading);game=Flight(io);fit();binding();document.getElementById('wait').remove();requestAnimationFrame(frame);
}
init().catch(e=>{document.querySelector('#wait p').textContent='The game could not finish loading.';let btn=document.createElement('button');btn.textContent='Try again';btn.onclick=()=>location.reload();document.getElementById('wait').append(btn);console.error(e)});
