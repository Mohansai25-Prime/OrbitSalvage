"use strict";
function Flight(ioBridge){
class Body {
  constructor(x,y,radius=17,skin=0) {
    Object.assign(this,{x,y,radius,skin,vx:0,vy:0,free:false,banked:false,thrown:false,scanned:false});
  }
}

        let Home = 0, Playing = 1, Paused = 2, Won = 3, Lost = 4, Map = 5, Guide = 6;
        let PageSize = 6, Count = 12;
        let mapFirst = 0;
        let scanner = null;
        let trackY = 0, travel = 0, rate = 0;
        let windX = 0, wind = 0, openFor = 0, closedFor = 0, nextAdvice = 0;
        let WindRadius = 90;
        let Step = 1.0 / 120, Reach = 163, Gate = 69;
        let io;
        let state = Home, sector = 0, lives = 3, total = 0, paid = 0, shots = 0;
        let planets = 0, mines = 0, par = 0, rating = 0;
        let clock = 0, age = 0, facing = 0, boost = 0, shield = 0, delay = 0;
        let pointerX = -100, pointerY = -100, brake = 0;
        let noticeTime = 0, pulse = 0, pulseX = 0, pulseY = 0, shake = 0;
        let notice = "", flashColor = "FFFFFF";
        let muted = false, underway = false;
        let inRange = false, audioOpen = false, nearMine = false;
        let musicLevel = 42, sfxLevel = 80;
        let nextWarning = 0;
        let nextPing = 0, nextBrake = 0;
        let tug = new Body(0, 0), dock = new Body(0, 0), hook = null;
        let cargo = Array(4).fill(0), worlds = Array(4).fill(0), hazards = Array(5).fill(0);
        let best = Array(Count).fill(0), stars = Array(Count).fill(0);
        let titles = [ "First light", "The long arc", "Twin wells", "Red line", "Split current", "Last orbit",
            "Relay run", "Drift port", "Ion tide", "Pulse lock", "Crossfire", "Event horizon" ];
        let times = [ 15, 22, 33, 41, 50, 62, 52, 51, 50, 54, 55, 69 ];
        let hints = [
            "Fly near a gold crate. Press SPACE to tow it to the blue dock.",
            "Swing wide. Planets pull harder when you get close.",
            "Two wells, two crates. Hold SHIFT to slow your approach.",
            "Avoid the red patrol mines. They break your magnetic link.",
            "Release cargo before the dock to score a free-flight delivery.",
            "Three crates. Three hull points. Use the gaps between planets.",
            "Tow each crate through the violet scanner before docking.",
            "The dock moves along its rail. Aim ahead of it.",
            "Solar wind pushes you and the cargo down. Enter high.",
            "Scan each crate. The dock only accepts cargo while OPEN.",
            "Fight the updraft, scan the cargo and intercept the moving dock.",
            "Scan all four crates. Ride the current and time each delivery."
        ];

        function Init(bridge)
        {
            io = bridge;
            muted = io.Read("mute") == 1;
            // Store 1..101 so zero (no saved value) differs from a silent channel.
            let music= io.Read("musicVolume");
            let effects= io.Read("sfxVolume");
            if (music>0) musicLevel=Math.min(100,music-1);
            if (effects>0) sfxLevel=Math.min(100,effects-1);
            for (let i= 0; i < Count; i++) {
                best[i] = io.Read("time" + i);
                stars[i] = io.Read("stars" + i);
            }
        }

        function Dist(x, y) { return Math.sqrt(x*x + y*y); }
        function Gap(a, b) { return Dist(a.x-b.x, a.y-b.y); }
        function Limit(x, low, high) { return Math.max(low, Math.min(high, x)); }
        function Cue(id) { if (!muted && sfxLevel>0) io.Sound(id); }

        function SetVolume(channel, value)
        {
            let level= Math.max(0,Math.min(100,value));
            if (channel=="music") musicLevel=level;
            else if (channel=="sfx") sfxLevel=level;
        }
        function SaveVolumes()
        {
            io.Store("musicVolume",musicLevel+1);
            io.Store("sfxVolume",sfxLevel+1);
        }
        function MusicGain()
        {
            if (muted) return 0;
            let mix= audioOpen ? 1 : (state==Paused ? .42 : (state==Won || state==Lost ? .58 : 1));
            return musicLevel*.01*mix;
        }
        function EffectsGain() { return muted ? 0 : sfxLevel*.01; }

        // The two players share throttle, braking and load response. The bridge smooths changes.
        function EngineLevel()
        {
            if (muted || sfxLevel==0 || audioOpen || state!=Playing) return 0;
            return .29*boost*(1-.78*brake);
        }
        function EnginePitch()
        {
            return .78+.53*Limit(Dist(tug.vx,tug.vy)/372,0,1)-(hook==null ? 0 : .09);
        }

        function SetDock(x, y)
        {
            dock = new Body(x, y);
            tug = new Body(x + (x < 640 ? 96 : -96), y, 18);
            facing = x < 640 ? 0 : Math.PI;
        }
        function Box(x, y) { cargo[total++] = new Body(x,y,18); }
        function Well(x, y, radius, type) { worlds[planets++] = new Body(x,y,radius,type); }
        function Mine(x, y, range) { hazards[mines++] = new Body(x,y,range); }
        function Start(index)
        {
            if (index<0 || index>=Count) return;
            sector = index;
            mapFirst = index<PageSize ? 0 : PageSize;
            scanner = null;
            travel = rate = windX = wind = openFor = closedFor = nextAdvice = 0;
            state = Playing;
            clock = delay = shield = noticeTime = shake = boost = brake = pulse = 0;
            hook = null;
            underway = inRange = false;
            nextPing = nextBrake = nextWarning = 0;
            nearMine = false;
            paid = shots = total = planets = mines = rating = 0;
            lives = 3;
            par = times[sector];
            switch (sector) {
                case 0:
                    SetDock(150,342); Box(860,310); Well(624,499,78,0); break;
                case 1:
                    SetDock(145,466); Box(1080,245); Well(645,356,111,1); break;
                case 2:
                    SetDock(1125,350); Box(175,208); Box(182,516);
                    Well(535,248,81,2); Well(755,471,79,0); break;
                case 3:
                    SetDock(150,224); Box(1020,210); Box(990,530);
                    Well(606,363,96,3); Mine(855,325,145); Mine(360,420,105); break;
                case 4:
                    SetDock(1125,454); Box(165,184); Box(185,522); Box(690,184);
                    Well(447,300,99,1); Well(824,467,81,2);
                    Mine(650,360,125); Mine(969,250,87); break;
                case 5:
                    SetDock(140,371); Box(1135,185); Box(1130,538); Box(648,350);
                    Well(440,197,72,2); Well(478,513,71,1); Well(903,355,88,0);
                    Mine(314,350,161); Mine(761,349,174); Mine(1030,354,119); break;
                case 6:
                    SetDock(137,355); Box(1120,179); Box(1112,528); Box(758,361);
                    scanner=new Body(496,357,88);
                    Well(862,218,68,2); Well(367,521,62,0);
                    Mine(648,350,139); Mine(971,376,144); break;
                case 7:
                    SetDock(1137,358); travel=157; rate=.65;
                    Box(153,162); Box(161,543); Box(522,350);
                    Well(378,357,91,1); Well(765,233,71,0);
                    Mine(614,409,132); Mine(902,341,157); Mine(235,413,96); break;
                case 8:
                    SetDock(144,360); travel=168; rate=.76;
                    windX=598; wind=275;
                    Box(1110,167); Box(1126,547); Box(820,395);
                    Well(386,425,77,3); Well(891,224,71,1);
                    Mine(707,289,136); Mine(1005,363,129); Mine(299,259,83); break;
                case 9:
                    SetDock(1136,358); travel=144; rate=.78;
                    openFor=3.6; closedFor=2.4; scanner=new Body(713,399,85);
                    Box(169,182); Box(152,534); Box(544,162);
                    Well(440,340,88,0); Well(843,222,75,2);
                    Mine(312,338,137); Mine(573,422,127); Mine(957,365,171); break;
                case 10:
                    SetDock(137,362); travel=173; rate=.84;
                    openFor=3.1; closedFor=2.6; scanner=new Body(495,345,83); windX=706; wind=-340;
                    Box(1116,158); Box(1136,551); Box(872,385);
                    Well(351,197,63,1); Well(377,511,64,2); Well(968,320,70,3);
                    Mine(320,356,81); Mine(827,309,146); Mine(595,415,139); break;
                case 11:
                    SetDock(1142,359); travel=181; rate=.94;
                    scanner=new Body(690,357,80); windX=478; wind=390;
                    openFor=2.5; closedFor=2.9;
                    Box(133,174); Box(156,545); Box(332,366); Box(686,546);
                    Well(329,221,67,2); Well(880,207,69,3); Well(888,498,74,0);
                    Mine(227,365,137); Mine(586,344,166); Mine(993,353,130); Mine(775,371,116); break;
            }
            trackY = dock.y;
            Cue("launch");
        }

        // Button commands come from both the Unity input adapter and pointer hit tests.
        function Action(cmd)
        {
            if (cmd == "mute") {
                muted = !muted;
                io.Store("mute", muted ? 1 : 0);
                Cue("click");
                return;
            }
            if (cmd=="audio") {
                audioOpen=!audioOpen;
                if (!audioOpen) SaveVolumes();
                Cue("click");
                return;
            }
            if (audioOpen) return;
            if (cmd == "go") {
                if (state == Map) Start(sector>=mapFirst && sector<mapFirst+PageSize ? sector : mapFirst);
                else if (state == Home || state == Guide) Start(sector);
                else if (state == Won) {
                    if (sector == Count-1) { state = Map; Cue("click"); }
                    else Start(sector+1);
                }
                else if (state == Lost) Start(sector);
                else if (state == Paused) { state = Playing; Cue("click"); }
                else Toggle();
                return;
            }
            if (cmd == "back") {
                if (state == Playing) state = Paused;
                else if (state == Paused) state = Playing;
                else state = Home;
            }
            if (cmd == "map") state = Map;
            if (cmd=="core" || cmd=="outer") {
                mapFirst=cmd=="outer" ? PageSize : 0;
                state=Map;
            }
            if (cmd == "home") state = Home;
            if (cmd == "guide") state = Guide;
            if (cmd == "restart" && state != Home && state != Guide && state != Map) { Start(sector); return; }
            Cue("click");
        }

        function Message(text, tint, seconds = 1.4)
        {
            notice = text; flashColor = tint; noticeTime = seconds;
        }
        function Burst(x, y) { pulseX=x; pulseY=y; pulse=.57; }

        // A magnetic cable cannot pass through a planet. Project each centre onto the segment.
        function Clear(a, b)
        {
            let dx= b.x-a.x, dy = b.y-a.y;
            for (let i=0; i<planets; i++) {
                let p=worlds[i];
                let u=Limit(((p.x-a.x)*dx+(p.y-a.y)*dy)/(dx*dx+dy*dy+.00001),0,1);
                if (Dist(a.x+u*dx-p.x,a.y+u*dy-p.y) < p.radius+2) return false;
            }
            return true;
        }
        function Nearest()
        {
            let chosen= null;
            let range=Reach;
            for (let i=0; i<total; i++) {
                let b=cargo[i];
                let d=Gap(tug,b);
                if (!b.banked && d<=range && Clear(tug,b)) { chosen=b; range=d; }
            }
            return chosen;
        }

        function Toggle()
        {
            if (state != Playing || audioOpen) return;
            if (hook != null) {
                hook.thrown=true;
                hook.vx+=tug.vx*.30; hook.vy+=tug.vy*.30;
                hook=null; nextPing=clock+.65; Cue("drop"); Message("CARGO RELEASED",Gold,.8);
            } else {
                hook=Nearest();
                if (hook==null) { Message("MOVE CLOSER TO A CRATE",Gold,1); Cue("miss"); return; }
                underway=true; hook.free=true; hook.thrown=false; Cue("hook"); Message("LINK SECURED",Aqua,1);
            }
        }

        function MineY(i) { return hazards[i].y+hazards[i].radius*Math.sin(clock*(1.16+.13*i)+i*2.4); }

        // All environmental motion uses flight time, so pause and the audio panel freeze it.
        function DockOpen() { return closedFor==0 || clock%(openFor+closedFor)<openFor; }
        function WindowLeft()
        {
            if (closedFor==0) return 0;
            return (DockOpen() ? openFor : openFor+closedFor)-clock%(openFor+closedFor);
        }
        function CheckDelivery(b)
        {
            if (scanner!=null && !b.scanned && Gap(b,scanner)<=scanner.radius) {
                b.scanned=true;
                Burst(b.x,b.y);
                Message("SCAN COMPLETE   /   HEAD TO THE DOCK",Violet,1.1);
                Cue("ready");
            }
            if (Gap(b,dock)>Gate && !(hook==b && Gap(tug,dock)<36 && Gap(b,dock)<113)) return;
            if (scanner!=null && !b.scanned) {
                if (clock>=nextAdvice) {
                    Message("SCAN THIS CRATE FIRST",Violet);
                    Cue("miss"); nextAdvice=clock+3;
                }
                return;
            }
            if (DockOpen()) Bank(b);
        }

        function Hit()
        {
            if (shield>0 || state!=Playing) return;
            lives--; nextPing=clock+.55; shield=1.6; shake=.22; hook=null; Burst(tug.x,tug.y);
            Message("IMPACT   /   HULL DAMAGED",Red); Cue("hit");
            if (lives<=0) { state=Lost; Cue("fail"); }
        }

        // Semi-implicit Euler. Cargo stays parked until first contact, then falls freely.
        function Move(b, dt, drag, maxSpeed)
        {
            for (let i=0; i<planets; i++) {
                let p=worlds[i];
                let d=Math.max(.01,Gap(b,p));
                let strength=510*p.radius*p.radius/(d*d+.08*p.radius*p.radius);
                b.vx+=(p.x-b.x)/d*strength*dt;
                b.vy+=(p.y-b.y)/d*strength*dt;
            }
            if (wind!=0) {
                // Ease in over the outer 24 pixels of the visible current.
                let force=Limit((WindRadius-Math.abs(b.x-windX))/24,0,1);
                b.vy+=wind*force*dt;
            }
            let scale=Math.min(1/(1+drag*dt),maxSpeed/Math.max(.001,Dist(b.vx,b.vy)));
            b.vx*=scale; b.vy*=scale;
            b.x+=b.vx*dt; b.y+=b.vy*dt;
            if (b.x<40 || b.x>1240) { b.x=Limit(b.x,40,1240); b.vx*=-.55; }
            if (b.y<119 || b.y>603) { b.y=Limit(b.y,119,603); b.vy*=-.55; }
            for (let i=0; i<planets; i++) {
                let p=worlds[i];
                let d=Math.max(.001,Gap(b,p)), r=p.radius+b.radius;
                if (d>=r) continue;
                let nx=(b.x-p.x)/d, ny=(b.y-p.y)/d;
                b.x=p.x+r*nx; b.y=p.y+r*ny;
                let inward=Math.min(0,b.vx*nx+b.vy*ny);
                b.vx-=inward*1.53*nx; b.vy-=inward*1.53*ny;
                if (b==tug && inward < -118) Hit();
            }
        }

        function Bank(b)
        {
            let freeShot= b.thrown && hook != b;
            if (hook==b) hook=null;
            if (freeShot) shots++;
            b.banked=true;
            paid++;
            Burst(dock.x,dock.y);
            Message(freeShot ? "SLINGSHOT DELIVERY!" : "CARGO DELIVERED",Aqua);
            Cue(freeShot ? "sling" : "dock");
            if (paid<total) return;
            state=Won;
            rating=1+(lives==3 ? 1 : 0)+(clock<=par ? 1 : 0);
            let ticks=Math.max(1,Math.floor(clock*100+.5));
            if (best[sector]==0 || ticks<best[sector]) best[sector]=ticks;
            stars[sector]=Math.max(stars[sector],rating);
            io.Store("time"+sector,best[sector]); io.Store("stars"+sector,stars[sector]);
            Cue("win");
        }

        function Tick(x, y, stop)
        {
            let dt=Step;
            let mag=Dist(x,y);
            if (mag>.02) underway=true;
            if (!underway) return;
            clock+=dt;
            if (travel>0) dock.y=trackY+travel*Math.sin(clock*rate);
            boost=Math.max(0,boost-dt*6); brake=Math.max(0,brake-dt*7);
            if (stop) {
                if (brake==0 && clock>=nextBrake && Dist(tug.vx,tug.vy)>60) {
                    Cue("brake");
                    nextBrake=clock+.55;
                }
                brake=1;
            }
            if (mag>.02) {
                boost=Math.min(1,mag);
                let target=Math.atan2(y,x);
                facing+=Math.atan2(Math.sin(target-facing),Math.cos(target-facing))*.17;
                let thrust=(stop ? 555 : 846)*dt/Math.max(1,mag);
                tug.vx+=x*thrust; tug.vy+=y*thrust;
            }
            shield=Math.max(0,shield-dt); shake=Math.max(0,shake-dt); pulse=Math.max(0,pulse-dt);
            // Damped spring along the radial direction leaves transverse momentum for swings.
            if (hook!=null) {
                let d=Math.max(.01,Gap(tug,hook)), nx=(hook.x-tug.x)/d, ny=(hook.y-tug.y)/d;
                if (d>248 || !Clear(tug,hook)) {
                    hook=null; nextPing=clock+.65; Message("TETHER SNAPPED",Red); Cue("snap");
                } else {
                    let vel=(hook.vx-tug.vx)*nx+(hook.vy-tug.vy)*ny;
                    let impulse=Limit(54*(d-66)+10*vel,-1700,2800)*dt;
                    hook.vx-=nx*impulse; hook.vy-=ny*impulse;
                    tug.vx+=nx*impulse*.19; tug.vy+=ny*impulse*.19;
                }
            }
            Move(tug,dt,stop ? 9.8 : 1.22,372);
            let closest=10000;
            for (let i=0; i<mines; i++) {
                let dx=tug.x-hazards[i].x, dy=tug.y-MineY(i), d=Dist(dx,dy);
                closest=Math.min(d,closest);
                if (d<42 && shield<=0) { Hit(); tug.vx=245*dx/Math.max(d,1); tug.vy=245*dy/Math.max(d,1); }
            }
            if (state!=Playing) return;
            // Use separate entry and exit radii to prevent chirps along the boundary.
            if (closest>155) nearMine=false;
            if (!nearMine && closest<122 && shield<=0) {
                nearMine=true;
                if (clock>=nextWarning) { Cue("warning"); nextWarning=clock+1.8; }
            }
            for (let i=0; i<total; i++) {
                let b=cargo[i];
                if (!b.free || b.banked) continue;
                Move(b,dt,hook==b ? .98 : .25,536);
                CheckDelivery(b);
            }
            // Signal only on entering unobstructed range. Do not ping repeatedly at the edge.
            let available= state==Playing && hook==null && Nearest()!=null;
            if (available && !inRange && clock>=nextPing) {
                Cue("ready");
                nextPing=clock+1;
            }
            inRange=available;
        }

        function Advance(seconds, x, y, stop)
        {
            let delta=Limit(seconds,0,.1);
            age+=delta;
            if (audioOpen || state!=Playing) return;
            noticeTime=Math.max(0,noticeTime-delta);
            delay+=delta;
            while (delay>=Step && state==Playing) { Tick(x,y,stop); delay-=Step; }
        }
    
        let White="F4F8FF", Aqua="63F5EC", Gold="FFBE37", Red="FF677F", Violet="D3A1FF", Blue="61CAFF";
        let Ink="040D23", Soft="A6BCD3", Slate="152941", Dim="2D455F";
        let hover="";
        let focus=-1;
        let jx=0, jy=0;
        function Digit(n) { return (n<10 ? "0" : "") + n; }
        function TimeText(n)
        {
            let ticks=Math.floor(n*100+.5);
            return Digit(Math.floor(ticks/100.0))+"."+Digit(ticks%100)+"s";
        }
        function Pic(key, x, y, w, h, rot=0, color=White, alpha=1)
        {
            if (alpha>.004 && w>0 && h>0) io.Draw(key,x+jx,y+jy,w,h,rot,color,Math.min(1,alpha));
        }
        function Tile(x, y, w, h, color, alpha=1, id="white")
        {
            Pic(id,x,y,w,h,0,color,alpha);
        }
        function Txt(text, x, y, size, color=White, font=0, align=0)
        {
            io.Label(text,x,y,size,font,color,align);
        }
        function Beam(x, y, x2, y2, width, tint, alpha)
        {
            Pic("white",(x+x2)/2,(y+y2)/2,Dist(x2-x,y2-y),width,Math.atan2(y2-y,x2-x),tint,alpha);
        }
        function Over(x, y, w, h)
        {
            return Math.abs(pointerX-x)<w*.5 && Math.abs(pointerY-y)<h*.5;
        }
        function Click()
        {
            if (hover=="") return false;
            if (focus>=0) { sector=focus; Start(sector); }
            else Action(hover);
            return true;
        }
        function Button(text, command, x, y, w, primary=false)
        {
            let over=Over(x,y,w,57);
            if (over) hover=command;
            let bg=primary ? (over ? "FFDB79" : Gold) : (over ? "254161" : Slate);
            Tile(x,y,w+2,59,primary ? "FFE095" : (over ? Aqua : Dim),1,"panel");
            Tile(x,y,w,57,bg,1,"panel");
            Txt(text,x,y-1,21,primary ? Ink : White,0,1);
        }
        function Mini(text,action,x,y,w)
        {
            let over=Over(x,y,w,38);
            if (over) hover=action;
            Tile(x,y,w+2,38,over ? Aqua : Dim,1,"key");
            Tile(x,y,w,36,Slate,1,"key");
            Txt(text,x,y,15,over ? Aqua : White,1,1);
        }
        function Brand()
        {
            Pic("emblem",62,49,41,41,age*.11,Aqua);
            Txt("ORBIT",94,48,26,White,2); Txt("SALVAGE",190,48,26,Gold,2);
        }
        function Menu()
        {
            Pic("cover",640,360,1280,720,0,"FFFFFF");
            for (let i=0; i<18; i++) {
                let u=2+Math.cos(i+age*2);
                Pic("dot",36+(i*101)%1100,76+(i*251)%584,u,u,0,White,.55);
            }
            Pic("emblem",96,75,44,44,age*.14,Aqua);
            Txt("DEEP SPACE   /   SALVAGE DIVISION",132,75,16,Aqua,1);
            Txt("ORBIT",70,201,105,White,2);
            Txt("SALVAGE",70,294,105,Gold,2);
            Txt("Catch the cargo. Ride the gravity well.",80,391,25);
            Txt("Bring it home in one piece.",80,425,25,Soft);
            Button("Launch mission", "go",210,519,266,true);
            Button("Sector map", "map",451,519,179);
            Mini("HOW TO FLY", "guide",153,596,151);
            Mini(muted ? "AUDIO  OFF" : "AUDIO  MIX", "audio",320,596,148);
            Mini("OUTER RIM", "outer",475,596,132);
            Txt("12 SECTORS    /    36 STARS",78,673,15,Soft,1);
        }

        function Chapter(label, cmd, x, selected, tint)
        {
            let over=Over(x,146,243,52);
            if (over) hover=cmd;
            Tile(x,146,244,54,over ? White : (selected ? tint : Dim),1,"panel");
            Tile(x,146,241,51,selected ? tint : Slate,1,"panel");
            Txt(label,x,146,18,selected ? Ink : White,1,1);
        }

        function MapPage()
        {
            Brand(); Mini("BACK","home",1178,49,106);
            let rim=mapFirst>0;
            let accent=rim ? Violet : Aqua;
            Txt("Sector map",74,143,55);
            Chapter("01-06   CORE","core",820,!rim,Aqua);
            Chapter("07-12   OUTER RIM","outer",1084,rim,Violet);
            Txt(rim ? "Outer Rim   /   Scan cargo, ride solar currents and time your approach." :
                "Core   /   Learn to tow cargo, swing past planets and dodge patrol mines.",77,208,20,Soft);
            let earned=0;
            for (let slot=0;slot<PageSize;slot++) {
                let i=mapFirst+slot;
                earned+=stars[i];
                let x=253+(slot%3)*387, y=336+196*Math.floor(slot/3.0);
                let highlight=Over(x,y,358,167);
                if (highlight) { hover="select"; focus=i; }
                Tile(x,y,362,170,highlight ? Gold : Dim,1,"panel");
                Tile(x,y,359,167,highlight ? "1C3450" : "0A1931",1,"panel");
                if (rim) Pic("orbit",x+110,y-16,118,118,age*.27,Violet,.65);
                Pic("world"+(i%4),x+110,y-16,102,102);
                Txt(Digit(i+1)+"    /    PAR "+times[i]+"s",x-146,y-51,16,accent,1);
                Txt(titles[i],x-146,y-16,28);
                if (rim) {
                    let mechanic=slot==0 ? "CARGO SCAN" : (slot==1 ? "MOBILE DOCK" : (slot==2 ? "SOLAR WIND" :
                        (slot==3 ? "TIMED DOCK" : (slot==4 ? "UPDRAFT" : "FOUR CRATES"))));
                    Txt(mechanic,x-146,y+14,14,Soft,1);
                }
                for (let j=0;j<3;j++) Pic("medal",x-135+28*j,y+51,22,22,0,stars[i]>j ? Gold : Dim);
                Txt(best[i]>0 ? TimeText(best[i]*.01) : "UNFLOWN",x+144,y+51,16,Soft,1,2);
            }
            Txt(earned+" / 18 STARS",1204,209,17,Gold,1,2);
            Txt("LEFT / RIGHT   switch chapter      1-6   launch a card      STARS   deliver  /  beat par  /  keep full hull",640,666,16,Soft,1,1);
        }

        function GuidePage()
        {
            Brand(); Mini("BACK","home",1178,49,106);
            Txt("Flight manual",86,145,56);
            Txt("Recover every gold crate and bring it into the cyan docking ring.",89,207,24,Soft);
            for (let i=0; i<4; i++) {
                let x=174+i*300;
                let art=i==0 ? "tug" : (i==1 ? "crate" : (i==2 ? "world0" : "dock"));
                let s=i==0 ? 111 : (i==1 ? 68 : 144);
                Pic(art,x+12,327,s,i==0 ? 88 : s,i==0 ? -.45 : 0);
                let head=i==0 ? "01    THRUST" : (i==1 ? "02    LINK" : (i==2 ? "03    SWING" : "04    DELIVER"));
                Txt(head,x+12,426,20,Gold,1,1);
                let first=i==0 ? "WASD or arrow keys" : (i==1 ? "Press Space in range." : (i==2 ? "Planets pull on you." : "Tow into the ring or"));
                let second=i==0 ? "Hold Shift to brake." : (i==1 ? "Press again to release." : (i==2 ? "Avoid impacts and mines." : "sling the crate inside."));
                Txt(first,x+12,468,20,White,0,1); Txt(second,x+12,497,20,Soft,0,1);
            }
            Button("Start flying", "go",640,591,245,true);
            Txt("Mouse   /   Hold left to steer     Right click to link     P pause     R restart     V audio     M mute",640,673,16,Soft,1,1);
        }

        function ResultPage()
        {
            Brand(); Mini(muted ? "AUDIO  OFF" : "AUDIO  MIX","audio",1162,49,144);
            let success=state==Won, paused=state==Paused;
            Txt("SECTOR "+Digit(sector+1)+"    /    "+titles[sector],640,142,21,Aqua,1,1);
            let title=success ? (sector==Count-1 ? "Outer Rim cleared" : "Cargo secured") : (paused ? "Flight paused" : "Hull breached");
            Txt(title,640,219,72,success ? Gold : (paused ? White : Red),2,1);
            if (success) {
                for (let i=0; i<3; i++) Pic("medal",565+i*75,322+(i==1 ? -9 : 0),62,62,0,i<rating ? Gold : Dim);
                Txt("Delivered "+paid+"/"+total+"     •     Hull "+lives+"/3     •     Slingshots "+shots,640,405,23,White,0,1);
                Txt(TimeText(clock)+"    /    PAR "+par+"s    /    BEST "+TimeText(best[sector]*.01),640,451,18,Soft,1,1);
            } else {
                Pic("tug",640,328+6*Math.sin(age*2),142,114,-.22);
                Txt(paused ? "Take a breather. Your flight is on hold." : "Brake before impact. A wide arc keeps the cable clear.",640,415,22,Soft,0,1);
                Txt("CARGO "+paid+" / "+total+"      HULL "+lives+" / 3      TIME "+TimeText(clock),640,460,17,Aqua,1,1);
            }
            Button(paused ? "Resume" : (success ? (sector==Count-1 ? "Sector map" : (sector==PageSize-1 ? "Enter Outer Rim" : "Next sector")) : "Retry"),"go",640,544,285,true);
            Button(success ? "Fly again" : "Sector map",success ? "restart" : "map",511,621,232);
            Button("Main menu","home",769,621,232);
        }
        function DrawCurrent()
        {
            let dir=wind>0 ? 1 : -1;
            Tile(windX,357,WindRadius*2,545,Blue,.085);
            for (let i=-1;i<=1;i+=2) Tile(windX+i*WindRadius,357,2,545,Blue,.35);
            for (let i=0;i<22;i++) {
                let x=windX-77+(i*79)%154;
                let y=357+dir*((clock*(105+(i%5)*37)+i*197)%494-247);
                Tile(x,y,2,12+(i%4)*10,Blue,.34);
            }
            for (let i=0;i<5;i++) {
                let y=357+dir*((clock*93+i*96)%480-240);
                let alpha=.65*(1-Math.abs(y-357)/275);
                for (let j=-1;j<=1;j+=2) {
                    Beam(windX+j*26,y-13*dir,windX,y,4,Blue,alpha);
                    Beam(windX+j*26,y,windX,y+13*dir,4,Blue,alpha*.55);
                }
            }
            Txt(wind>0 ? "DOWNDRAFT" : "UPDRAFT",windX,wind>0 ? 105 : 609,15,Blue,1,1);
        }

        function DrawScanner(beat)
        {
            let x=scanner.x, y=scanner.y, r=scanner.radius;
            let ready=hook!=null && hook.scanned;
            let tint=ready ? Aqua : Violet;
            Pic("halo",x,y,r*3.6,r*3.6,0,tint,.5+beat*.2);
            Pic("orbit",x,y,r*2.18,r*2.18,-age*.32,tint,.95);
            Pic("target",x,y,r*1.88,r*1.88,age*.38,tint,1);
            for (let i=0;i<12;i++) {
                let a=age*.32+i*Math.PI/6;
                let px=x+Math.cos(a)*r, py=y+Math.sin(a)*r;
                Pic("white",px,py,i%3==0 ? 14 : 7,i%3==0 ? 6 : 3,a+.785,tint,.95);
            }
            let dy=Math.sin(age*2.4)*r*.62;
            let dx=Math.sqrt(r*r*.55-dy*dy);
            Tile(x,y+dy,dx*2,7,tint,.16);
            Tile(x,y+dy,dx*2,1,tint,.9);
            if (Gap(tug,scanner)>45 && (hook==null || Gap(hook,scanner)>40))
                Txt(ready ? "DONE" : "SCAN",x,y,18,tint,1,1);
        }

        function DrawDock(beat)
        {
            let open=DockOpen();
            let tint=open ? Aqua : Gold;
            if (travel>0) {
                for (let j=0;j<=24;j++) {
                    let y=trackY+travel*(j/12.0-1);
                    Pic("dot",dock.x,y,4,4,0,Aqua,.6);
                }
                Tile(dock.x,trackY-travel,22,3,Aqua,.8);
                Tile(dock.x,trackY+travel,22,3,Aqua,.8);
                let arrow=Math.cos(clock*rate)>0 ? 1 : -1;
                for (let i=-1;i<=1;i+=2)
                    Beam(dock.x+i*9,dock.y+arrow*35,dock.x,dock.y+arrow*44,3,tint,1);
            }
            Pic("halo",dock.x,dock.y,256,256,0,tint,.26+beat*.1);
            Pic("dock",dock.x,dock.y,214,214,-age*.17,White,open ? 1 : .4);
            Pic("target",dock.x,dock.y,126,126,age*.55,tint,.78);
            if (closedFor>0) {
                let left=WindowLeft()/(open ? openFor : closedFor);
                for (let i=0;i<32;i++) {
                    let a=i*Math.PI/16-Math.PI*.5;
                    Pic("white",dock.x+Math.cos(a)*92,dock.y+Math.sin(a)*92,8,4,a,tint,i<32*left ? 1 : .18);
                }
                if (!open) {
                    Tile(dock.x,dock.y-18,69,3,Gold);
                    Tile(dock.x,dock.y+18,69,3,Gold);
                }
            }
            if (Gap(tug,dock)>50) Txt(closedFor==0 ? "DOCK" : (open ? "OPEN" : "CLOSED"),dock.x,dock.y,16,tint,1,1);
        }

        function Arena()
        {
            let beat=.5+.5*Math.sin(age*4);
            jx=shake*Math.sin(age*81)*26; jy=shake*Math.cos(age*94)*19;
            if (wind!=0) DrawCurrent();
            if (scanner!=null) DrawScanner(beat);
            for (let i=0;i<planets;i++) {
                let w=worlds[i];
                let width=w.radius*(584.0/222);
                Pic("orbit",w.x,w.y,w.radius*3.24,w.radius*3.24,age*.032,Soft,.4);
                Pic("world"+w.skin,w.x,w.y,width,width,0,"FFFFFF");
            }
            DrawDock(beat);
            for (let i=0;i<mines;i++) {
                let m=hazards[i];
                for (let j=0;j<18;j++) Pic("dot",m.x,m.y+m.radius*(j/8.5-1),3,3,0,Red,.6);
                Pic("mine",m.x,MineY(i),80,80,age*.63);
            }
            let near=Nearest();
            if (hook!=null) {
                let d=Gap(hook,tug);
                let beam=d<129 ? Gold : Red;
                Beam(tug.x,tug.y,hook.x,hook.y,10,beam,.20);
                Beam(tug.x,tug.y,hook.x,hook.y,3,beam,.95);
                for(let k=0;k<4;k++){
                    let f=(age*1.33+.25*k)%1;
                    Pic("dot",hook.x+(tug.x-hook.x)*f,hook.y+(tug.y-hook.y)*f,5,5,0,White);
                }
            } else if (near!=null) {
                Pic("orbit",tug.x,tug.y,Reach*2,Reach*2,age*.1,Aqua,.45);
                Beam(tug.x,tug.y,near.x,near.y,1,Aqua,.66);
            }
            for (let i=0;i<total;i++) {
                let b=cargo[i];
                if (b.banked) continue;
                let target=near==b && hook==null;
                let col=b.scanned ? Aqua : (scanner!=null ? Violet : (hook==b || target ? Aqua : Gold));
                if (b.scanned) {
                    Pic("orbit",b.x,b.y,101,101,-age*.9,Aqua,.85);
                    Beam(b.x-9,b.y+31,b.x-3,b.y+37,4,Aqua,1);
                    Beam(b.x-4,b.y+37,b.x+10,b.y+24,4,Aqua,1);
                }
                let radius=76+6*beat;
                Pic("halo",b.x,b.y,109,109,0,col,.28+.16*beat);
                Pic("target",b.x,b.y,radius,radius,0,col,target ? 1 : .75);
                Pic("crate",b.x,b.y,44,44,b.free ? age*.94 : .15*Math.sin(age+i));
                if (target && Gap(b,tug)>36) {
                    let yy=b.y<165 ? b.y+59 : b.y-59;
                    let xx=Limit(b.x,88,1192);
                    Tile(xx,yy,136,28,Ink,.95,"panel");
                    Txt("SPACE  LINK",xx,yy,16,Aqua,1,1);
                }
            }
            for (let i=1; i<=8; i++) {
                let back=.021*i;
                Pic("dot",tug.x-tug.vx*back,tug.y-tug.vy*back,10-i,10-i,0,Aqua,.45-.05*i);
            }
            let exhaust=12+boost*(45+beat*9);
            let tail=29+exhaust*.5;
            for (let i=-1;i<=1;i+=2) {
                let x=tug.x-tail*Math.cos(facing)-i*10*Math.sin(facing);
                let y=tug.y-tail*Math.sin(facing)+i*10*Math.cos(facing);
                Pic("flare",x,y,exhaust,10+boost*6,facing,White,.45+boost);
            }
            if (brake>0) Pic("target",tug.x,tug.y,94,94,-age*2,Aqua,brake);
            Pic("tug",tug.x,tug.y,73,58.4,facing,"FFFFFF",shield>0 ? .71+.29*Math.cos(age*27) : 1);
            if (shield>0) Pic("orbit",tug.x,tug.y,88,88,age,Red);
            if (pulse>0) {
                for (let i=0;i<19;i++) {
                    let a=i*2.4, r=(1-pulse/.57)*(75+(i%3)*24);
                    Pic("dot",pulseX+Math.cos(a)*r,pulseY+Math.sin(a)*r,7,7,0,flashColor,pulse*2);
                }
            }
            jx=jy=0;
        }

        function HUD()
        {
            Tile(640,42,1280,84,Ink,.93); Tile(640,84,1280,1,Dim);
            Pic("emblem",50,42,45,45,age*.14,Aqua);
            Txt("SECTOR  "+Digit(sector+1)+" / "+Count,91,26,14,Aqua,1);
            Txt(titles[sector],90,55,25);
            Txt("CARGO",350,27,14,Soft,1); Txt(paid+" / "+total,349,54,23,Gold);
            Txt("HULL",493,27,14,Soft,1);
            for (let i=0;i<3;i++) Tile(506+33*i,55,27,12,i<lives ? Aqua : Dim,1,"key");
            Txt("TIME   /   PAR "+par+"s",670,27,14,Soft,1);
            Txt(TimeText(clock),669,54,23,clock<=par ? White : Gold);
            Mini(muted ? "MUTED" : "AUDIO","audio",946,42,108);
            Mini("R  RETRY","restart",1072,42,110);
            Mini("P  PAUSE","back",1197,42,114);
            Tile(640,675,1280,90,Ink,.95); Tile(640,630,1280,1,Dim);
            let instruction=hook!=null ? "Fly through the cyan dock or release the crate into the ring." : hints[sector];
            if (hook!=null) {
                if (scanner!=null && !hook.scanned) instruction="Take the crate through the violet SCAN ring first.";
                else if (closedFor>0) instruction=DockOpen() ? "Dock open. Bring the crate inside before the ring closes." : "Dock closed. Follow the ring until it opens.";
                else if (travel>0) instruction="Lead the moving dock or match its speed to deliver.";
            }
            if (hook==null && Nearest()!=null) instruction="Crate in range. Press SPACE to lock your magnetic tether.";
            Txt(noticeTime>0 ? notice : instruction,640,656,21,noticeTime>0 ? flashColor : White,0,1);
            Txt("WASD / ARROWS   thrust",63,694,16,Soft,1);
            Txt("SHIFT   brake",397,694,16,Soft,1);
            Txt(hook!=null ? "SPACE   release" : "SPACE   tether",652,694,16,Gold,1);
            if (closedFor>0) {
                let tenths=Math.max(1,Math.floor(WindowLeft()*10+.999999));
                let wait=(DockOpen() ? "CLOSES IN " : "OPENS IN ")+Math.floor(tenths/10.0)+"."+(tenths%10)+"s";
                Txt(wait,1217,694,17,DockOpen() ? Aqua : Gold,1,2);
            } else if (scanner!=null && hook!=null) Txt(hook.scanned ? "SCAN   /   READY" : "SCAN   /   REQUIRED",1217,694,16,hook.scanned ? Aqua : Violet,1,2);
            else Txt(hook==null ? "MAGNET   /   READY" : "MAGNET   /   LINKED",1217,694,16,Aqua,1,2);
        }
        function Render()
        {
            hover=""; focus=-1;
            if (state==Home) { Menu(); return; }
            Pic("sky",640,360,1280,720,0,"FFFFFF");
            for (let i=0; i<38; i++) {
                let u=2+1.25*Math.sin(i*8.2+age*1.7);
                Pic("dot",30+(157*i)%1219,108+(257*i)%504,u,u,0,Aqua,.68);
            }
            if (state==Playing) { Arena(); HUD(); }
            else {
                Tile(640,360,1280,720,Ink,.42);
                if (state==Map) MapPage();
                else if (state==Guide) GuidePage();
                else ResultPage();
            }
        }
    Init(ioBridge);
return { Advance, Render, Action, Click, Start, Toggle, EngineLevel, EnginePitch, MusicGain, EffectsGain, SetVolume, SaveVolumes, Cue, MovePointer(x,y){pointerX=x;pointerY=y}, 
  get status(){return {state,sector,mapFirst,lives,paid,shots,total,tug,hook,clock,underway,hover,muted,musicLevel,sfxLevel,audioOpen,stars,best,rating,focus,notice,shield}},
  blur(){if (state===Playing && underway) state=Paused}
}}
