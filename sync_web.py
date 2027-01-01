"""Translate only the small arithmetic/drawing subset used by the portable flight class."""
from pathlib import Path
import re
root=Path(__file__).resolve().parent / 'Assets'
out='''function Flight(ioBridge){
class Body {
  constructor(x,y,radius=17,skin=0) {
    Object.assign(this,{x,y,radius,skin,sweep:0,spin:0,phase:0,exposure:0,vx:0,vy:0,free:false,banked:false,thrown:false,scanned:false});
  }
}
'''
for cs in ('Flight','Display'):
 s=(root/(cs+'.cs')).read_text().split('partial class Flight')[1].split('{',1)[1].rsplit('}',2)[0]
 # Typed declarations and arrays. All shared numbers are double except integer counters.
 s=re.sub(r'(public (?:int|string)\[\] \w+ = )\{(.*?)\};',r'\1[\2];',s,flags=re.S)
 s=re.sub(r'public (?:void|int|bool|Body|string|double) (\w+)\(',r'function \1(',s)
 s=re.sub(r'public (const )?(?:int|Body|double|string|bool|IBridge)(?:\[\])? ',r'let ',s)
 s=re.sub(r'new (?:Body|int)\[(\w+)\]',r'Array(\1).fill(0)',s)
 def args(m):return m[1]+re.sub(r'(?:int|Body|double|string|bool|IBridge) ','',m[2])+')'
 s=re.sub(r'(function \w+\()([^)]*)\)',args,s)
 s=s.replace('(int)Math.Floor','Math.floor')
 s=re.sub(r'\b(?:int|Body|double|string|bool|IBridge) (\w+)\s*=',r'let \1=',s)
 s=re.sub(r'Math\.(\w+)',lambda m:'Math.'+(m[1] if m[1]=='PI' else m[1].lower()),s)
 out+=s
out+='''Init(ioBridge);
return { Advance, TipArt, CanSwap, GearLine, Render, Action, Click, Start, Toggle, Equip, TotalStars, PowerStatus, HasPower, EngineLevel, EnginePitch, MusicGain, EffectsGain, SetVolume, SaveVolumes, Cue, MovePointer(x,y){pointerX=x;pointerY=y}, 
  get status(){return {state,sector,mapFirst,reviewing,hideTip,rig,title:titles[sector],tipTitle:tipTitle[sector],tipLines:[tipLine1[sector],tipLine2[sector],tipLine3[sector]],lives,ship,power,armor,active,recharge,guidePage,gained,unlocked,paid,shots,total,tug,hook,clock,underway,hover,muted,musicLevel,sfxLevel,audioOpen,stars,best,rating,focus,notice,shield}},
  blur(){if (state===Playing && underway) state=Paused}
}}
'''
(root.parent/'flight.js').write_text('"use strict";\n'+out,encoding='utf-8')
