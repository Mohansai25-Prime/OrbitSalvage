"use strict";
function Flight(ioBridge){
class Body {
  constructor(x,y,radius=17,skin=0) {
    Object.assign(this,{x,y,radius,skin,sweep:0,spin:0,phase:0,exposure:0,vx:0,vy:0,free:false,banked:false,thrown:false,scanned:false});
  }
}

        let Home = 0, Playing = 1, Paused = 2, Won = 3, Lost = 4, Map = 5, Guide = 6, Hangar = 7, Briefing = 8;
        let PageSize = 6, Rift = 12, Boss = 17, Count = 18;
        let fleet = [ 1, 2, 1, 3, 2, 3 ];
        let modules = [ 0, 1, 2, 3, 0, 0 ];
        let rig = 1;
        let bossMotion = 0, nextVolley = 0, fireAt = 0, aim = 0, damageFlash = 0;
        let rays = 0;
        let mapFirst = 0;
        let scanner = null;
        let trackY = 0, travel = 0, rate = 0;
        let windX = 0, wind = 0, openFor = 0, closedFor = 0, nextAdvice = 0;
        let WindRadius = 90;
        let FirstCurrent = 2;
        // Fixed playfield coordinates, shared with the rim artwork. Keep the trigger
        // stable as the glow flickers. Measure from each ship or crate center.
        let ArenaWidth=1280, ArenaTop=84, ArenaBottom=630;
        let CurrentMargin=60;
        function GravityScale() { return sector<PageSize ? .70 : (sector<Rift ? .80 : .85); }
        function HasCurrent() { return sector>=FirstCurrent; }
        function GraceTime() { return sector<PageSize ? 1.0 : (sector<Rift ? .85 : .75); }
        let Step = 1.0 / 120, Reach = 163, Gate = 69;
        let io;
        let state = Home, sector = 0, lives = 3, total = 0, paid = 0, shots = 0;
        let planets = 0, debrisCount = 0, par = 0, rating = 0;
        let clock = 0, age = 0, facing = 0, boost = 0, shield = 0, delay = 0;
        let pointerX = -100, pointerY = -100, brake = 0;
        let noticeTime = 0, pulse = 0, pulseX = 0, pulseY = 0, shake = 0;
        let notice = "", flashColor = "FFFFFF";
        let muted = false, underway = false;
        let inRange = false, audioOpen = false, nearDebris = false;
        let musicLevel = 42, sfxLevel = 80;
        let nextWarning = 0;
        let nextPing = 0, nextBrake = 0;
        let tug = new Body(0, 0), dock = new Body(0, 0), hook = null;
        let cargo = Array(4).fill(0), worlds = Array(4).fill(0), hazards = Array(5).fill(0);
        let best = Array(Count).fill(0), stars = Array(Count).fill(0);
        let titles = [ "First light", "The long arc", "Twin wells", "Debris belt", "Split current", "Last orbit",
            "Relay run", "Drift port", "Ion tide", "Pulse lock", "Crossfire", "Event horizon",
            "Periapsis", "Burn window", "Ion shear", "Time lock", "Eclipse", "The Warden" ];
        let times = [ 15, 22, 33, 41, 50, 62, 52, 51, 50, 54, 55, 69, 36, 39, 46, 45, 55, 49 ];
        let hints = [
            "Fly near a gold crate. Press Space or tap Tether to tow it.",
            "Swing wide. Planets pull harder when you get close.",
            "Two crates. Skim the glowing edges briefly to avoid a push inward.",
            "Dodge drifting asteroids and wreckage along the dotted paths.",
            "Release cargo before the dock to score a free-flight delivery.",
            "Three crates. Three hull points. Use the gaps between planets.",
            "Tow each crate through the violet scanner before docking.",
            "The dock moves along its rail. Aim ahead of it.",
            "Solar wind pushes you and the cargo down. Enter high.",
            "Scan each crate. The dock only accepts cargo while OPEN.",
            "Fight the updraft, scan the cargo and intercept the moving dock.",
            "Scan all four crates. Ride the current and time each delivery.",
            "Use the Harpoon at long range. Back away if the lock turns red.",
            "Use Overdrive as the cargo enters the violet ring.",
            "Engage Null field before towing a crate across the blue current.",
            "Scan each crate. Only Stasis opens this dock.",
            "Shield before crossing the laser wall. Scan each crate on the way back.",
            "Grab a core. Dodge the targeting lines before they turn solid."
        ];

        // Milestones come from the best star rating in each sector. Never spend a record.
        let shipCost = [ 0, 3, 10, 18 ];
        let powerCost = [ 1, 6, 14, 24 ];
        let ships = [ "Scout", "Harpoon", "Kestrel", "Titan" ];
        let powers = [ "Shield", "Overdrive", "Null field", "Stasis" ];
        let ship = 0, power = 0, armor = 0, guidePage = 0;
        let hangarFrom = Home, guideFrom = Home, gained = 0;
        let active = 0, recharge = 0, debrisClock = 0;
        let unlocked = "";

        function TotalStars()
        {
            let sum=0;
            for (let i=0;i<Count;i++) sum+=stars[i];
            return sum;
        }
        function LoadEquipment()
        {
            let pick=io.Read("ship"), ability=io.Read("power"), score=TotalStars();
            ship=pick>=0 && pick<4 && shipCost[pick]<=score ? pick : 0;
            power=ability>=0 && ability<4 && powerCost[ability]<=score ? ability : 0;
        }
        function Equip(slot)
        {
            if (state!=Hangar || audioOpen || slot<0 || slot>=8) return;
            let i=slot%4;
            if (TotalStars()<(slot<4 ? shipCost[i] : powerCost[i])) { Cue("miss");return; }
            if (slot<4) { ship=i; io.Store("ship",ship); }
            else { power=i; io.Store("power",power); }
            Cue("hook");
        }
        function LinkRange() { return ship==1 ? 220 : Reach; }
        function Running(i) { return active>0 && power==i; }
        function HasPower() { return sector>=Rift && (state==Playing || state==Paused) || TotalStars()>=powerCost[power]; }
        function Duration() { return power<2 ? 3 : (power==2 ? 5 : 4); }
        function Cooldown() { return TotalStars()>=30 ? 7 : 10; }
        function PowerStatus()
        {
            if (!HasPower()) return "LOCKED";
            if (active<=0 && recharge<=0) return "READY";
            let seconds=Math.max(1,Math.floor((active>0 ? active : recharge)+.99999));
            return (active>0 ? "ON " : "WAIT ")+seconds+"s";
        }
        function Activate()
        {
            if (state!=Playing || audioOpen) return;
            if (!HasPower()) { Message("EARN ONE STAR TO UNLOCK SHIELD",Gold); return; }
            if (active>0 || recharge>0) return;
            underway=true;
            active=Duration();
            Message(powers[power]+" active",PowerColor(power),.9);
            Burst(tug.x,tug.y);
            Cue(power==1 ? "launch" : (power==0 ? "ready" : "sling"));
        }
        function Reward(score)
        {
            if (score==30) return "Fast recharge";
            if (score==36) return "Prism trail";
            for (let i=0;i<4;i++) {
                if (score==powerCost[i]) return powers[i];
                if (score==shipCost[i]) return ships[i];
            }
            return "";
        }
        function NextReward()
        {
            let have=TotalStars();
            for (let i=have+1;i<=36;i++) {
                let item=Reward(i);
                if (item!="") return item+" at "+i+(i==1 ? " star" : " stars");
            }
            return "All rewards unlocked";
        }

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
                if (lessons[i]!="") hiddenTips[i]=io.Read(TipKey(i))==1 ? 1 : 0;
                best[i] = io.Read("time" + i);
                stars[i] = Math.max(0,Math.min(3,io.Read("stars" + i)));
            }
            LoadEquipment();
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
        function Debris(x, y, range) { hazards[debrisCount++] = new Body(x,y,range); }
        // A signed angular velocity chooses the direction. Patrols use a line instead.
        function Orbit(planet, radius, spin, phase)
        {
            let center=worlds[planet];
            let m=new Body(center.x,center.y,radius);
            m.spin=spin; m.phase=phase;
            hazards[debrisCount++]=m;
        }
        function Patrol(x, y, dx, dy)
        {
            Debris(x,y,dy);
            hazards[debrisCount-1].sweep=dx;
        }
        // Keys name the mechanic, so changing the sector order won't reset preferences.
        // Sectors 6 and 12 combine skills already taught in the previous missions.
        let lessons = [
            "tether", "gravity", "aurora", "debris", "orbit", "",
            "scanner", "rail", "downdraft", "timed", "updraft", "",
            "harpoon", "boostScan", "shear", "stasis", "laser", "warden"
        ];
        let hiddenTips = Array(Count).fill(0);
        let hideTip = false, reviewing = false;
        let rigBeforeTip = 0;
        function HasLesson() { return lessons[sector]!=""; }
        function TipKey(i) { return "tutorial."+lessons[i]; }
        function CanSwap() { return sector>Rift && !underway; }
        function Loan() { return sector>=Rift && TotalStars()<Math.max(shipCost[rig],powerCost[power]); }
        function ShowTip(review)
        {
            reviewing=review;
            rigBeforeTip=rig;
            hideTip=hiddenTips[sector]==1;
            state=Briefing;
        }
        function TipAction(cmd)
        {
            if (cmd=="hideTip") {
                hideTip=!hideTip;
            } else if (cmd=="go") {
                let choice=hideTip ? 1 : 0;
                if (hiddenTips[sector]!=choice) {
                    hiddenTips[sector]=choice;
                    io.Store(TipKey(sector),choice);
                }
                state=reviewing ? Paused : Playing;
                if (!reviewing) { Cue("launch");return; }
            } else if (cmd=="map" || cmd=="back") {
                if (reviewing) {
                    // Back discards a preview. Only Done applies a different ship.
                    if (CanSwap() && rig!=rigBeforeTip) {
                        ship=rig=rigBeforeTip;
                        armor=ship==3 ? 1 : 0;
                    }
                    state=Paused;
                }
                else { state=Map;LoadEquipment(); }
            } else if ((cmd=="swap" || cmd=="left" || cmd=="right") && CanSwap()) {
                let pick=rig;
                do { pick=(pick+(cmd=="left" ? 3 : 1))%4; } while (pick!=fleet[sector-Rift] && shipCost[pick]>TotalStars());
                ship=rig=pick;
                armor=ship==3 ? 1 : 0;
            } else return;
            Cue("click");
        }

        function MapStart()
        {
            return sector>=mapFirst && sector<mapFirst+PageSize ? sector : mapFirst;
        }
        function Start(index)
        {
            if (index<0 || index>=Count) return;
            sector=index; mapFirst=index-index%PageSize;
            if (index>=Rift) rig=fleet[index-Rift];
            Launch(true);
        }
        function Launch(introduce=false)
        {
            reviewing=hideTip=false;
            // Mission gear is temporary. Only the Hangar writes saved equipment.
            if (sector>=Rift) { ship=rig; power=modules[sector-Rift]; }
            else LoadEquipment();
            bossMotion=0; nextVolley=1.8; fireAt=aim=damageFlash=0; rays=0;
            scanner = null;
            travel = rate = windX = wind = openFor = closedFor = nextAdvice = 0;
            state = Playing;
            armor=ship==3 ? 1 : 0;
            unlocked=""; gained=0;
            active=recharge=debrisClock=0;
            clock = delay = shield = noticeTime = shake = boost = brake = pulse = 0;
            hook = null;
            underway = inRange = false;
            nextPing = nextBrake = nextWarning = 0;
            nearDebris = false;
            paid = shots = total = planets = debrisCount = rating = 0;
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
                    Well(606,363,96,3); Debris(855,325,145); Patrol(360,420,48,105); break;
                case 4:
                    SetDock(1125,454); Box(165,184); Box(185,522); Box(690,184);
                    Well(447,300,99,1); Well(824,467,81,2);
                    Orbit(0,154,-1.04,.6); Debris(969,250,87); break;
                case 5:
                    SetDock(140,371); Box(1135,185); Box(1130,538); Box(648,350);
                    Well(440,197,72,2); Well(478,513,71,1); Well(903,355,88,0);
                    Debris(314,350,161); Debris(761,349,174); Debris(1030,354,119); break;
                case 6:
                    SetDock(137,355); Box(1120,179); Box(1112,528); Box(758,361);
                    scanner=new Body(496,357,88);
                    Well(862,218,68,2); Well(367,521,62,0);
                    Debris(648,350,139); Debris(971,376,144); break;
                case 7:
                    SetDock(1137,358); travel=157; rate=.65;
                    Box(153,162); Box(161,543); Box(522,350);
                    Well(378,357,91,1); Well(765,233,71,0);
                    Debris(614,409,132); Debris(902,341,157); Debris(235,413,96); break;
                case 8:
                    SetDock(144,360); travel=168; rate=.76;
                    windX=598; wind=275;
                    Box(1110,167); Box(1126,547); Box(820,395);
                    Well(386,425,77,3); Well(891,224,71,1);
                    Debris(707,289,136); Debris(1005,363,129); Debris(299,259,83); break;
                case 9:
                    SetDock(1136,358); travel=144; rate=.78;
                    openFor=3.6; closedFor=2.4; scanner=new Body(713,399,85);
                    Box(169,182); Box(152,534); Box(544,162);
                    Well(440,340,88,0); Well(843,222,75,2);
                    Debris(312,338,137); Debris(573,422,127); Debris(957,365,171); break;
                case 10:
                    SetDock(137,362); travel=173; rate=.84;
                    openFor=3.1; closedFor=2.6; scanner=new Body(495,345,83); windX=706; wind=-340;
                    Box(1116,158); Box(1136,551); Box(872,385);
                    Well(351,197,63,1); Well(377,511,64,2); Well(968,320,70,3);
                    Debris(320,356,81); Debris(827,309,146); Debris(595,415,139); break;
                case 11:
                    SetDock(1142,359); travel=181; rate=.94;
                    scanner=new Body(690,357,80); windX=478; wind=390;
                    openFor=2.5; closedFor=2.9;
                    Box(133,174); Box(156,545); Box(332,366); Box(686,546);
                    Well(329,221,67,2); Well(880,207,69,3); Well(888,498,74,0);
                    Debris(227,365,137); Debris(586,344,166); Debris(993,353,130); Debris(775,371,116); break;
                case 12:
                    SetDock(140,356); Box(1125,182); Box(1135,540); Box(798,357);
                    Well(468,275,73,1); Well(837,472,59,3);
                    Orbit(0,138,1.38,.3); Orbit(1,112,-1.77,2.4);
                    Patrol(656,451,-97,116); break;
                case 13:
                    SetDock(1144,360); travel=154; rate=.91;
                    Box(138,188); Box(148,521); Box(405,353);
                    Well(403,237,61,2); Well(846,472,61,0);
                    scanner=new Body(648,351,76);
                    Orbit(0,108,-1.9,1.1); Orbit(1,114,1.7,2.1);
                    Patrol(956,230,130,0); break;
                case 14:
                    SetDock(142,359); travel=165; rate=.82;
                    Box(1115,170); Box(1123,545); Box(888,359);
                    Well(405,443,82,3); Well(879,243,61,2);
                    windX=635; wind=-1100;
                    Orbit(0,143,1.45,.5); Orbit(1,112,-2,1.9);
                    Patrol(740,490,114,-72); Patrol(319,211,93,65); break;
                case 15:
                    SetDock(1145,357); travel=174; rate=1.08;
                    Box(146,191); Box(151,536); Box(399,358);
                    Well(385,478,62,1); Well(852,244,62,0);
                    scanner=new Body(630,357,78);
                    Orbit(0,108,1.93,2.8); Orbit(1,116,-1.89,.1);
                    Patrol(835,493,178,0); Patrol(559,237,-94,91); break;
                case 16:
                    SetDock(141,355); travel=178; rate=1.03;
                    openFor=2.1; closedFor=2.6;
                    Box(1135,168); Box(1135,546); Box(895,363);
                    Well(397,253,65,2); Well(917,472,61,3);
                    scanner=new Body(546,389,75);
                    Orbit(0,117,-1.84,2.1); Orbit(1,115,2.11,2.2);
                    Patrol(398,496,128,-82); Patrol(913,201,120,67);
                    Patrol(721,368,0,197); break;
                case Boss:
                    SetDock(1068,356); tug=new Body(136,354,18); facing=0;
                    Box(276,357); Box(171,164); Box(179,550);
                    Well(478,237,62,3); Well(707,479,64,1);
                    Orbit(0,110,1.53,1.3); Orbit(1,113,-1.64,2.8); break;
            }
            trackY = dock.y;
            if (introduce && HasLesson() && hiddenTips[sector]==0) ShowTip(false);
            else Cue("launch");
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
            if (state==Briefing) { TipAction(cmd);return; }
            if (cmd=="lesson" && state==Paused && HasLesson()) {
                ShowTip(true);Cue("click");return;
            }
            if (cmd=="power") { Activate(); return; }
            if (cmd=="hangar" && (state==Home || state==Map || state==Won || state==Lost)) {
                LoadEquipment(); hangarFrom=state;
                state=Hangar;
                Cue("click"); return;
            }
            if (cmd=="guide" && (state==Home || state==Map || state==Paused || state==Hangar)) {
                guideFrom=state; guidePage=0;
                state=Guide; Cue("click"); return;
            }
            if (state==Guide) {
                if (cmd=="back") state=guideFrom;
                else if (cmd=="prev") guidePage=(guidePage+2)%3;
                else if (cmd=="next") guidePage=(guidePage+1)%3;
                else if (cmd=="basics") guidePage=0;
                else if (cmd=="hazards") guidePage=1;
                else if (cmd=="gear") guidePage=2;
                else if (cmd=="go") {
                    if (guideFrom==Paused) state=Playing;
                    else if (guideFrom==Hangar) state=Hangar;
                    else { Start(guideFrom==Map ? MapStart() : sector); return; }
                }
                Cue("click"); return;
            }
            if (state==Hangar) {
                if (cmd=="back" || cmd=="go" || cmd=="hangar") state=hangarFrom;
                else if (cmd=="map") state=Map;
                Cue("click");return;
            }
            if (cmd == "go") {
                if (state == Map) Start(MapStart());
                else if (state == Home) Start(sector);
                else if (state == Won) {
                    if (sector == Count-1) { LoadEquipment(); state = Map; Cue("click"); }
                    else Start(sector+1);
                }
                else if (state == Lost) Launch();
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
            if (cmd=="left" || cmd=="right") {
                if (state==Home) mapFirst=cmd=="left" ? 0 : PageSize;
                else mapFirst=(mapFirst+Count+(cmd=="left" ? -PageSize : PageSize))%Count;
                state=Map;
            }
            if (cmd=="core" || cmd=="outer" || cmd=="rift") {
                mapFirst=cmd=="rift" ? Rift : (cmd=="outer" ? PageSize : 0);
                state=Map;
            }
            if (cmd == "home") state = Home;
            if (cmd == "restart" && (state==Playing || state==Lost || state==Won || state==Paused)) { Launch(); return; }
            if (state==Map || state==Home) LoadEquipment();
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
            let range=LinkRange();
            for (let i=0; i<total; i++) {
                let b=cargo[i];
                let d=Gap(tug,b);
                if (sector==Rift && !b.free && d<166) continue;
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
                if (hook==null) { Message(sector==Rift ? "LINK FROM THE OUTER BAND" : "MOVE CLOSER TO A CRATE",Gold,1); Cue("miss"); return; }
                underway=true; hook.free=true; hook.thrown=false; Cue("hook"); Message("LINK SECURED",Aqua,1);
            }
        }

        function Drift(i) { return Math.sin(debrisClock*(1.16+.13*i)+i*2.4); }
        function DebrisX(i)
        {
            let m=hazards[i];
            return m.x+(m.spin==0 ? m.sweep*Drift(i) : m.radius*Math.cos(debrisClock*m.spin+m.phase));
        }
        function DebrisY(i)
        {
            let m=hazards[i];
            return m.y+m.radius*(m.spin==0 ? Drift(i) : Math.sin(debrisClock*m.spin+m.phase));
        }

        // Lock an angle before firing. Hold the Warden still throughout the telegraph
        // and pulse so the visible lines and collision test share one origin.
        function Firing() { return rays>0 && clock>=fireAt; }
        function RayAngle(i) { return aim+(i==0 ? 0 : (i==1 ? .235 : -.235)); }
        function Attack()
        {
            damageFlash=Math.max(0,damageFlash-Step);
            if (rays==0) {
                dock.y=356+128*Math.sin(bossMotion*.83);
                if (clock>=nextVolley) {
                    aim=Math.atan2(tug.y-dock.y,tug.x-dock.x);
                    rays=1+paid; fireAt=clock+1.23-.12*paid; Cue("warning");
                }
            } else if (clock>=fireAt+.38) {
                rays=0; nextVolley=clock+2.45-.42*paid;
            } else if (Firing()) {
                if (clock-Step<fireAt) Cue("snap");
                let x=tug.x-dock.x,y=tug.y-dock.y;
                for (let i=0;i<rays;i++) {
                    let a=RayAngle(i);
                    if (x*Math.cos(a)+y*Math.sin(a)>0 && Math.abs(y*Math.cos(a)-x*Math.sin(a))<24) Hit();
                }
            }
            if (Gap(tug,dock)<91) Hit();
        }

        // All environmental motion uses flight time, so pause and the audio panel freeze it.
        function DockOpen() { return sector==15 ? Running(3) : closedFor==0 || Running(3) || clock%(openFor+closedFor)<openFor; }
        function WindowLeft()
        {
            if (Running(3)) return active;
            if (closedFor==0) return 0;
            return (DockOpen() ? openFor : openFor+closedFor)-clock%(openFor+closedFor);
        }
        function CheckDelivery(b)
        {
            if (b.banked || state!=Playing) return;
            if (sector==Boss) {
                if (Gap(b,dock)<=106 && (b.thrown || (hook==b && Running(0)))) Bank(b);
                return;
            }
            if (sector==14 && Math.abs(b.x-windX)<WindRadius && !Running(2)) {
                // Bounce the crate back to its entry side, including free shots.
                if (hook==b) hook=null;
                let side=b.x<windX ? -1 : 1;
                b.x=windX+side*(WindRadius+2); b.vx=side*172; b.thrown=false;
                if (clock>=nextAdvice) {
                    Message("ION SHEAR   /   TOW WITH NULL FIELD",Violet);
                    Cue("snap");nextAdvice=clock+1.5;
                }
            }
            if (scanner!=null && !b.scanned && Gap(b,scanner)<=scanner.radius) {
                if (sector==13 && !Running(1)) {
                    if (clock>=nextAdvice) {
                        Message("ACTIVATE OVERDRIVE TO SCAN",Gold); nextAdvice=clock+1.3;
                    }
                    return;
                }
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
            if (shield>0 || Running(0) || state!=Playing) return;
            if (armor>0) {
                armor=0; shield=1.6; shake=.12; Burst(tug.x,tug.y);
                Message("ARMOR ABSORBED THE IMPACT",Gold); Cue("brake"); return;
            }
            lives--; nextPing=clock+.55; shield=1.6; shake=.22; hook=null; Burst(tug.x,tug.y);
            Message("IMPACT   /   HULL DAMAGED",Red); Cue("hit");
            if (lives<=0) { state=Lost; Cue("fail"); }
        }

        // A short pass is safe. Lingering lets the solar return current catch the
        // ship and each loose crate independently, even with the engines at full burn.
        function CurrentDepth(b,edge)
        {
            let distance=edge==0 ? b.y-ArenaTop : (edge==1 ? ArenaWidth-b.x :
                (edge==2 ? ArenaBottom-b.y : b.x));
            return Math.max(0,CurrentMargin-distance);
        }
        function EdgeDepth(b)
        {
            return Math.max(Math.max(CurrentDepth(b,0),CurrentDepth(b,2)),
                            Math.max(CurrentDepth(b,1),CurrentDepth(b,3)));
        }
        function ReturnCurrent(b,dt)
        {
            if (!HasCurrent()) return;
            let dx=CurrentDepth(b,3)-CurrentDepth(b,1);
            let dy=CurrentDepth(b,0)-CurrentDepth(b,2);
            let depth=Math.max(Math.abs(dx),Math.abs(dy)), grace=GraceTime();
            b.exposure=Limit(b.exposure+(depth>0 ? 1 : -2)*dt,0,grace+.55);
            if (depth<=0 || b.exposure<=grace) return;
            let braking=1-Limit((b.exposure-grace)*2,0,1)*dt*7;
            b.vx*=braking; b.vy*=braking;
            let force=Limit((b.exposure-grace)/.5,0,1)*dt*(sector<PageSize ? 2350 : 2800);
            // The remaining strip was already at full spatial strength. Retain the
            // time ramp and push only on axes actually inside the current.
            if (dx!=0) b.vx+=dx>0 ? force : -force;
            if (dy!=0) b.vy+=dy>0 ? force : -force;
        }

        // Semi-implicit Euler. Cargo stays parked until first contact, then falls freely.
        function Move(b, dt, drag, maxSpeed)
        {
            // Null field cancels planetary pull and the wind lane. Edge currents still apply.
            for (let i=0; i<planets && !Running(2); i++) {
                let p=worlds[i];
                let d=Math.max(.01,Gap(b,p));
                let strength=510*GravityScale()*p.radius*p.radius/(d*d+.08*p.radius*p.radius);
                b.vx+=(p.x-b.x)/d*strength*dt;
                b.vy+=(p.y-b.y)/d*strength*dt;
            }
            if (wind!=0 && !Running(2)) {
                // Ease in over the outer 24 pixels of the visible current.
                let force=Limit((WindRadius-Math.abs(b.x-windX))/24,0,1);
                b.vy+=wind*force*dt;
            }
            ReturnCurrent(b,dt);
            let scale=Math.min(1/(1+drag*dt),maxSpeed/Math.max(.001,Dist(b.vx,b.vy)));
            b.vx*=scale; b.vy*=scale;
            // Fade only outward motion into the last wisps. No wall or impact.
            if (b.vx*(b.x-640)>0) b.vx*=Limit((600-Math.abs(b.x-640))/18,0,1);
            if (b.vy*(b.y-361)>0) b.vy*=Limit((242-Math.abs(b.y-361))/18,0,1);
            b.x+=b.vx*dt; b.y+=b.vy*dt;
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

        // Use the same centiseconds as the HUD and saved records. Summing the
        // 120 Hz time step can otherwise put an exact par finish just over par.
        function Centiseconds(seconds) { return Math.floor(seconds*100+.5); }
        function MeetsPar() { return Centiseconds(clock)<=par*100; }
        function Bank(b)
        {
            if (state!=Playing || b.banked) return;
            let freeShot= b.thrown && hook != b;
            if (hook==b) hook=null;
            if (freeShot) shots++;
            b.banked=true;
            paid++;
            if (sector>=13 && sector<=16) { active=0; recharge=0; }
            Burst(dock.x,dock.y);
            Message(freeShot ? "SLINGSHOT DELIVERY!" : "CARGO DELIVERED",Aqua);
            Cue(freeShot ? "sling" : "dock");
            if (sector==Boss) {
                rays=0; nextVolley=clock+1.55; damageFlash=.55; shake=.24;
                Message("PLATE BROKEN   /   "+(3-paid)+" LEFT",Gold,1.55);
                Cue("hit");
            }
            if (paid<total) return;
            state=Won;
            rating=1+(lives==3 ? 1 : 0)+(MeetsPar() ? 1 : 0);
            let ticks=Math.max(1,Centiseconds(clock));
            if (best[sector]==0 || ticks<best[sector]) best[sector]=ticks;
            let previous=TotalStars();
            stars[sector]=Math.max(stars[sector],rating);
            gained=TotalStars()-previous;
            for (let i=previous+1;i<=previous+gained;i++) {
                let reward=Reward(i);
                if (reward!="") unlocked+=(unlocked=="" ? "" : " + ")+reward;
            }
            io.Store("time"+sector,best[sector]); io.Store("stars"+sector,stars[sector]);
            Cue("win");
        }

        function Tick(x, y, stop)
        {
            if (state!=Playing || audioOpen) return;
            let dt=Step;
            let mag=Dist(x,y);
            if (mag>.02) underway=true;
            if (!underway) return;
            clock+=dt;
            if (active>0) {
                active=Math.max(0,active-dt);
                if (active<.000001) { active=0; recharge=Cooldown(); }
            } else if (recharge>0) {
                recharge=Math.max(0,recharge-dt);
                if (recharge<.000001) recharge=0;
            }
            debrisClock+=dt*(Running(3) ? .15 : 1);
            if (travel>0) dock.y=trackY+travel*Math.sin(clock*rate);
            if (sector==Boss && rays==0) bossMotion+=dt;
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
                let thrust=(stop ? 555 : 846)*(ship==2 ? 1.18 : 1)*(Running(1) ? 1.65 : 1)*dt/Math.max(1,mag);
                tug.vx+=x*thrust; tug.vy+=y*thrust;
            }
            shield=Math.max(0,shield-dt); shake=Math.max(0,shake-dt); pulse=Math.max(0,pulse-dt);
            // Damped spring along the radial direction leaves transverse momentum for swings.
            if (hook!=null) {
                let d=Math.max(.01,Gap(tug,hook)), nx=(hook.x-tug.x)/d, ny=(hook.y-tug.y)/d;
                if (d>(ship==1 ? 300 : 248) || !Clear(tug,hook)) {
                    hook=null; nextPing=clock+.65; Message("TETHER SNAPPED",Red); Cue("snap");
                } else {
                    let vel=(hook.vx-tug.vx)*nx+(hook.vy-tug.vy)*ny;
                    let impulse=Limit(54*(d-66)+10*vel,-1700,2800)*dt;
                    hook.vx-=nx*impulse; hook.vy-=ny*impulse;
                    tug.vx+=nx*impulse*.19; tug.vy+=ny*impulse*.19;
                }
            }
            let topSpeed=372*(ship==2 ? 1.18 : 1)*(Running(1) ? 1.45 : 1);
            Move(tug,dt,stop ? (ship==2 ? 14.7 : 9.8) : 1.22,topSpeed);
            let closest=10000;
            for (let i=0; i<debrisCount; i++) {
                let dx=tug.x-DebrisX(i), dy=tug.y-DebrisY(i), d=Dist(dx,dy);
                closest=Math.min(d,closest);
                if (d<42 && shield<=0 && !Running(0)) { Hit(); tug.vx=245*dx/Math.max(d,1); tug.vy=245*dy/Math.max(d,1); }
            }
            if (state!=Playing) return;
            if (sector==16 && Math.abs(tug.x-720)<25) Hit();
            if (sector==Boss) Attack();
            if (state!=Playing) return;
            // Use separate entry and exit radii to prevent chirps along the boundary.
            if (closest>155) nearDebris=false;
            if (!nearDebris && closest<122 && shield<=0 && !Running(0)) {
                nearDebris=true;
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
        let focus=-1, selection=-1;
        let jx=0, jy=0;
        function Digit(n) { return (n<10 ? "0" : "") + n; }
        function TimeText(n)
        {
            let ticks=Centiseconds(n);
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
            if (selection>=0) Equip(selection);
            else if (focus>=0) { sector=focus; Start(sector); }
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
            let bay=Over(210,660,266,48);
            if (bay) hover="hangar";
            Tile(210,660,268,50,bay ? White : "497484",1,"panel");
            Tile(210,660,265,47,bay ? "22506A" : "102F42",1,"panel");
            Txt("H   HANGAR",99,660,18,Aqua,1);
            Pic("medal",239,660,20,20,0,Gold);
            Txt(TotalStars()+"/54",257,660,17,Gold,1);
            let rift=Over(451,660,179,48);
            if (rift) hover="rift";
            Tile(451,660,181,50,rift ? White : "DA7E55",1,"panel");
            Tile(451,660,178,47,rift ? "783C3E" : "402337",1,"panel");
            Pic("warden",392,660,43,43,age*.3);
            Txt("THE RIFT",420,660,18,"FFCF89",1);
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
            Mini("H   HANGAR","hangar",993,49,190);
            let rim=mapFirst==PageSize, rift=mapFirst==Rift;
            let accent=rift ? Gold : (rim ? Violet : Aqua);
            Txt("Sector map",74,143,55);
            Chapter("01-06   CORE","core",556,mapFirst==0,Aqua);
            Chapter("07-12   OUTER RIM","outer",820,rim,Violet);
            Chapter("13-18   THE RIFT","rift",1084,rift,Gold);
            Txt(rift ? "The Rift   /   Choose a ship, master each power and defeat the Warden." : (rim ? "Outer Rim   /   Scan cargo, ride solar currents and time your approach." :
                "Core   /   Learn to tow cargo, swing past planets and dodge drifting debris."),77,208,20,Soft);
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
                if (i==Boss) {
                    Pic("halo",x+109,y-16,160,160,0,Red,.6);
                    Pic("warden",x+109,y-16,117,117,age*.19);
                } else if (rift) {
                    Pic("orbit",x+108,y-15,111,111,age*.35,Gold,.68);
                    ShipArt(fleet[slot],x+109,y-15,112,-.54);
                } else Pic("world"+(i%4),x+110,y-16,102,102);
                if (rift) Txt(trials[slot],x-146,y+14,14,i==Boss ? Red : Gold,1);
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

        function PowerColor(i) { return i==0 ? Aqua : (i==1 ? Gold : (i==2 ? Violet : Blue)); }
        function ShipColor(i) { return i==0 ? Gold : (i==1 ? Aqua : (i==2 ? Violet : "FFA542")); }
        function ShipArt(i,x,y,size,angle,alpha=1)
        {
            let aspect=i==0 ? .8 : (i==2 ? .65 : .51);
            Pic(i==0 ? "tug" : "rig"+i,x,y,size,size*aspect,angle,"FFFFFF",alpha);
        }
        function PowerIcon(kind,x,y,r)
        {
            let c=PowerColor(kind);
            Pic("halo",x,y,r*4.5,r*4.5,0,c,.52);
            Pic("target",x,y,2.6*r,2.6*r,age*.39,c,.6);
            if (kind==0) {
                for (let s=-1;s<=1;s+=2) {
                    Beam(x,y-r,x+s*r*.83,y-r*.66,r*.145,c,1);
                    Beam(x+s*r*.83,y-r*.68,x+s*r*.68,y+r*.33,r*.145,c,1);
                    Beam(x+s*r*.69,y+r*.32,x,y+r,r*.145,c,1);
                }
                Beam(x,y-r*.64,x,y+r*.61,r*.15,White,1);
            } else if (kind==1) {
                for (let j=-1;j<=1;j+=2) {
                    let u=x+j*r*.37;
                    Beam(u-r*.33,y-r*.74,u+r*.25,y,r*.24,c,1);
                    Beam(u-r*.33,y+r*.74,u+r*.25,y,r*.24,c,1);
                }
            } else if (kind==2) {
                Pic("emblem",x,y,r*2.05,r*2.05,-age*.25,c);
                Beam(x-r*.76,y+r*.8,x+r*.76,y-r*.8,r*.15,White,1);
            } else {
                for (let j=-1;j<=1;j+=2) {
                    Tile(x,y+j*r*.82,r*1.44,r*.15,c);
                    Beam(x-r*.62,y+j*r*.8,x+r*.62,y-j*r*.8,r*.16,c,1);
                }
                Tile(x,y+r*.53,r*.56,r*.12,White);
            }
        }
        function HazardArt(kind,x,y,size,angle,close)
        {
            let tint=kind==0 ? "FF9F49" : (kind==1 ? Blue : (kind==2 ? Gold : Violet));
            Pic("halo",x,y,size*1.72,size*1.72,0,tint,.5);
            Pic("debris"+kind,x,y,size,size,angle,"FFFFFF");
            if (close) {
                let p=1.22+.07*Math.cos(age*12);
                Pic("target",x,y,size*p,size*p,age*.45,Gold);
            }
        }
        function HangarPage()
        {
            Brand();
            Mini("F  HOW TO FLY","guide",953,49,177);
            Mini("DONE","back",1150,49,134);
            let score=TotalStars();
            Txt("Hangar",68,126,50);
            Pic("medal",942,116,33,33,0,Gold);
            Txt(score+" / 54 STARS",975,116,24,Gold,1);
            Txt("Pick one ship and one power. Equipping gear costs no stars.",288,130,20,Soft);
            Txt("01   /   SHIP",71,184,16,Aqua,1);
            Txt("02   /   POWER",71,422,16,Aqua,1);
            Txt("E  OR  TAP   /   "+Cooldown()+"s RECHARGE",1205,422,16,Soft,1,2);
            Txt(NextReward(),1205,184,17,Gold,0,2);
            for (let slot=0;slot<8;slot++) {
                let rig=slot<4;
                let i=slot%4, need=rig ? shipCost[i] : powerCost[i];
                let x=203+291*i, y=rig ? 301 : 539;
                let locked=need>score, installed=!locked && (rig ? ship==i : power==i);
                let over=Over(x,y,272,188);
                if (over) { hover="equip"; selection=slot; }
                let accent=rig ? ShipColor(i) : PowerColor(i);
                Tile(x,y,276,193,over ? White : (installed ? accent : Dim),1,"panel");
                Tile(x,y,272,189,installed ? "112D41" : (over ? "152745" : "09182D"),1,"panel");
                Txt(""+(slot+1),x-112,y-66,17,Soft,1);
                if (locked) {
                    Pic("medal",x+65,y-66,18,18,0,Gold);
                    Txt(""+need,x+109,y-66,17,Gold,1,2);
                } else Txt(installed ? "FITTED" : "EQUIP",x+111,y-66,15,installed ? accent : Soft,1,2);
                if (rig) {
                    Pic("halo",x,y-39,196,112,0,accent,.45);
                    ShipArt(i,x,y-39+(over ? Math.sin(age*3)*2 : 0),i==0 ? 85 : (i==2 ? 106 : 124),-.10);
                } else PowerIcon(i,x,y-39,29);
                let first=rig ? (i==0 ? "Balanced handling." : (i==1 ? "Extend tether reach" : (i==2 ? "Fly 18% faster with" : "Armor absorbs the"))) :
                    (i==0 ? "Block impacts and pass" : (i==1 ? "65% more thrust and" : (i==2 ? "Cancel wind and gravity" : "Slow debris and keep")));
                let second=rig ? (i==0 ? "Your original tug." : (i==1 ? "by 35%." : (i==2 ? "stronger brakes." : "first hit each flight."))) :
                    (i==0 ? "through debris for 3s." : (i==1 ? "45% more speed for 3s." : (i==2 ? "for 5s. Avoid impacts." : "the dock open for 4s.")));
                Txt(rig ? ships[i] : powers[i],x,y+13,24,installed ? accent : White,0,1);
                Txt(first,x,y+44,18,Soft,0,1);
                Txt(second,x,y+68,18,Soft,0,1);
            }
            let foot="30 STARS   7s recharge     /     36 STARS   Prism trail";
            if (selection>=0) {
                let required=selection<4 ? shipCost[selection] : powerCost[selection-4];
                if (required>score) foot= "Earn "+(required-score)+((required-score)==1 ? " more star" : " more stars")+" to unlock "+(selection<4 ? ships[selection] : powers[selection-4])+".";
            }
            Txt(foot,640,679,17,Soft,1,1);
        }

        function GuideCard(n,title,first,second,third)
        {
            let x=n%2==0 ? 349 : 931, y=n<2 ? 300 : 485;
            Tile(x,y,563,166,Dim,1,"panel");
            Tile(x,y,560,163,"091A30",1,"panel");
            let a=x-201, b=x-125;
            if (guidePage==0) {
                if (n==0) ShipArt(ship,a,y,108,-.3);
                if (n==1) {
                    Beam(a-55,y,a-16,y,3,Gold,1);
                    Pic("target",a,y,97,97,age*.4,Aqua);
                    Pic("crate",a,y,60,60,.12);
                }
                if (n==2) {
                    Pic("world0",a,y,121,121);
                    Pic("orbit",a,y,125,125,age*.2,Aqua);
                    Pic("dot",a+61*Math.cos(age),y+61*Math.sin(age),9,9,0,Gold);
                }
                if (n==3) Pic("dock",a,y,150,150,-age*.15);
            } else if (guidePage==1) {
                if (n==0) {
                    HazardArt(0,a-19,y-16,78,age*.32,false);
                    HazardArt(2,a+24,y+23,66,-age*.4,false);
                }
                if (n==1) {
                    Pic("halo",a,y,162,162,0,Violet,.65);
                    Pic("target",a,y,110,110,age*.39,Violet);
                    Pic("orbit",a,y,123,123,-age*.22,Violet);
                    Tile(a,y+Math.sin(age*2)*26,74,2,Violet);
                    Txt("SCAN",a,y,16,Violet,1,1);
                }
                if (n==2) {
                    Pic("halo",a,y,136,185,0,Blue,.43);
                    for (let k=-1;k<=1;k+=2)
                        Pic("filament",a+k*37,y+7*Math.cos(age*2+k),174,46,Math.PI*k*.5,Blue,1);
                    for (let k=0;k<3;k++) {
                        let yy=y-42+(k*28+age*36)%84;
                        Beam(a-21,yy,a,yy+12,4,Blue,.85);
                        Beam(a+21,yy,a,yy+12,4,Blue,.85);
                    }
                }
                if (n==3) {
                    let cy=y+Math.sin(age*1.3)*19;
                    Pic("dock",a,cy,116,116,-age*.25);
                    Txt("OPEN",a,cy,14,Aqua,1,1);
                }
            } else {
                if (n==0) {
                    for (let j=-1;j<=1;j++) Pic("medal",a+j*37,y+Math.abs(j)*12,39,39,0,Gold);
                } else if (n==1) ShipArt(1,a,y,120,-.4);
                else if (n==2) PowerIcon(power,a,y,39);
                else {
                    for (let j=0;j<3;j++) Tile(a-35+j*35,y,29,16,j==2 ? Dim : Aqua,1,"key");
                    Txt("HULL",a,y-28,15,Soft,1,1);
                }
            }
            Txt(title,b,y-49,24,guidePage==1 ? Violet : Aqua);
            Txt(first,b,y-11,19,White);
            Txt(second,b,y+17,19,White);
            Txt(third,b,y+45,19,Soft);
        }
        function GuidePage()
        {
            Brand(); Mini("BACK","back",1178,49,106);
            Txt("How to fly",68,145,50);
            Chapter("01   FLIGHT","basics",561,guidePage==0,Aqua);
            Chapter("02   FIELD GUIDE","hazards",823,guidePage==1,Violet);
            Chapter("03   UPGRADES","gear",1085,guidePage==2,Gold);
            if (guidePage==0) {
                GuideCard(0,"Pilot the tug","Steer with WASD or the arrow keys.","Or press and hold where you want to go.","Hold Shift or Brake to slow down.");
                GuideCard(1,"Attach a crate","Approach a gold crate. Press Space,","right-click or tap Tether to grab it.","Repeat to release it mid-swing.");
                GuideCard(2,"Use gravity","Planets pull you and the crate. Take","a wide turn to swing the load around.","A planet can cut through your cable.");
                GuideCard(3,"Deliver the cargo","Tow the crate into the cyan dock or","let it coast in after release.","Deliver every crate to clear the sector.");
            } else if (guidePage==1) {
                GuideCard(0,"Debris and currents","Orange dots trace paths and orbits.","Glowing edges start in sector 3. Turn","inward before the gold ring fills.");
                GuideCard(1,"Violet scanner","If you see this ring, pull each crate","through it before you head to the dock.","A cyan check means the scan is saved.");
                GuideCard(2,"Solar wind","The blue arrows push your ship and","cargo in the direction they point.","Enter high for a downward current.");
                GuideCard(3,"Timed dock","Follow the dock along its dotted rail.","Deliver while OPEN. The outer marks","count down to the next change.");
            } else {
                GuideCard(0,"Earn stars","Get one star for delivery, one for","meeting par and one for a full hull.","Only your best rating per sector counts.");
                GuideCard(1,"Choose a ship","Open Hangar between flights. Pick a","ship and a power you have unlocked.","You can switch gear for free.");
                GuideCard(2,"Use a power","Earn 1 star for Shield. Press E or tap","the power button to activate it.","Wait for READY before using it again.");
                GuideCard(3,"Protect your hull","Hard impacts cost one hull point.","Lose all three and the run ends.","Titan armor blocks the first hit.");
            }
            Button(guideFrom==Paused ? "Resume" : (guideFrom==Hangar ? "Back to hangar" : "Start flying"),"go",640,625,238,true);
            Mini("PREVIOUS","prev",399,625,168);
            Mini("NEXT PAGE","next",881,625,168);
            Txt("P   pause      R   retry      E   power      V   audio      M   mute      LEFT / RIGHT   turn page",640,688,16,Soft,1,1);
        }

        let trials = [ "RANGE LOCK", "BOOST SCAN", "ION CURRENT", "STASIS DOCK", "LASER WALL", "BOSS FIGHT" ];
        let tipTitle = [
            "Magnetic tether",
            "Planetary gravity",
            "Solar currents",
            "Drifting debris",
            "Orbiting debris",
            "",
            "Cargo scanner",
            "Moving dock",
            "Solar downdraft",
            "Timed dock",
            "Solar updraft",
            "",
            "Long-range tether",
            "Boost scanner",
            "Ion shear",
            "Stasis dock",
            "Laser wall",
            "Break the armor"
        ];
        let tipLine1 = [
            "Steer toward a gold crate with WASD or hold to fly.",
            "Planets pull your ship and cargo toward them.",
            "A bright surge warns of a push away from the edge.",
            "Orange dots trace the path of each moving obstacle.",
            "Some obstacles circle a planet along the dotted orbit.",
            "",
            "The dock only accepts scanned crates.",
            "The dock travels up and down the dotted rail.",
            "The blue lane pushes your ship and cargo downward.",
            "Scan your crate first. The dock opens in short bursts.",
            "This blue lane pushes your ship and cargo upward.",
            "",
            "The Harpoon can only catch parked crates from afar.",
            "This scanner only works during Overdrive.",
            "The blue current knocks cargo off your tether.",
            "Scan the crate and follow the moving dock.",
            "Shield blocks the laser for three seconds.",
            "Sling a core at the Warden or tow it in with Shield."
        ];
        let tipLine2 = [
            "When the link turns cyan, press Space or tap Tether.",
            "Swing wide to keep the tether clear of the planet.",
            "Your ship and cargo each have their own timer.",
            "A hit breaks your tether and costs a hull point.",
            "Watch the trail to see which way they move.",
            "",
            "Tow each crate through the violet ring.",
            "Aim just ahead of it so the crate catches up.",
            "Enter near the top and steer up as you cross.",
            "Watch the outer marks count down to the next change.",
            "Enter low and steer down until the crate clears it.",
            "",
            "Brake when the link turns cyan. Back up if it turns red.",
            "Activate it just before the crate enters the violet ring.",
            "Use Null field before the crate enters the lane.",
            "Activate Stasis nearby to slow debris and open the dock.",
            "Activate it near the wall, grab a crate and cross back.",
            "Dodge the dashed lines before the lasers fire."
        ];
        let tipLine3 = [
            "Tow the crate into the blue dock to deliver it.",
            "Hold Shift or Brake to slow down before a turn.",
            "Turn inward before the gold ring fills.",
            "Wait for debris to pass, then cross behind it.",
            "Follow behind them and swing your cargo clear.",
            "",
            "A cyan check means it’s ready for delivery.",
            "Brake near the ring to match its speed.",
            "Keep pulling until the crate clears the lane.",
            "Deliver while the ring is cyan and reads OPEN.",
            "Scan the crate before you meet the moving dock.",
            "",
            "Use Shield to pass through debris with your cargo.",
            "Brake after the scan. Delivery restores Overdrive.",
            "You have five seconds to cross. Deliver to recharge.",
            "Deliver within four seconds to recharge Stasis.",
            "Scan the crate and deliver while the dock is open.",
            "Each hit adds a beam. Break all three plates to win."
        ];
        // A small animated demonstration shared by the web dialog and Unity.
        function TipArt(x,y)
        {
            let wave=Math.sin(age*1.8), t=(age*.32)%1;
            let v=36*wave;
            Pic("halo",x,y,320,138,0,Blue,.21);
            if (sector==0 || sector==12) {
                let reach=sector==0 ? 91 : 164;
                let u=x-reach*.5+12*wave;
                Pic("target",u+reach,y,71,71,age*.5,Aqua);
                Beam(u,y,u+reach,y,7,Gold,.23);
                Beam(u,y,u+reach,y,2,Gold,1);
                for (let i=0;i<4;i++) Pic("dot",u+reach*((age*.6+i*.25)%1),y,5,5,0,White);
                Pic("crate",u+reach,y,43,43,.13*wave);
                ShipArt(sector==12 ? 1 : ship,u,y,89,Math.PI);
            } else if (sector==1 || sector==4) {
                let a=age*1.3;
                for (let i=0;i<36;i++) {
                    let p=i*Math.PI/18;
                    Pic("dot",x+104*Math.cos(p),y+46*Math.sin(p),3,3,0,sector==1 ? Aqua : Gold,.8);
                }
                if (Math.sin(a)<0) Flyby(x,y,a);
                Pic("world"+(sector==1 ? 1 : 2),x,y,109,109);
                if (Math.sin(a)>=0) Flyby(x,y,a);
            } else if (sector==2) {
                Pic("aurora",x+12*wave,y-45,317,55,0,"FFFFFF",.94);
                let elapsed=(age+.68)%2.3;
                let warning=Limit(elapsed-.3,0,1.55);
                let shipY=y+27-31*SmoothRise(elapsed/.55)+31*SmoothRise((elapsed-1.3)/.57);
                Surge(0,x,y-58-ArenaTop,warning,1,1-SmoothRise((elapsed-1.6)/.28));
                ShipArt(ship,x,shipY,72,-.12-.18*wave);
                for (let i=0;i<20;i++) {
                    let p=i*Math.PI/10;
                    Pic("white",x+41*Math.sin(p),shipY-41*Math.cos(p),8,3,p,Gold,
                        (i<20*warning ? 1 : .18)*(1-SmoothRise((warning-1)/.4)));
                }
            } else if (sector==3) {
                for (let i=-10;i<=10;i++) Pic("dot",x+i*11,y-i*3,3,3,0,Gold,.87);
                HazardArt(0,x+103*wave,y-30*wave,67,age*.46,false);
                HazardArt(2,x-87*wave,y+34*wave,48,-age*.43,false);
            } else if (sector==6 || sector==13) {
                Pic("halo",x,y,200,137,0,Violet,.51);
                Pic("orbit",x,y,112,112,age*.4,Violet);
                Pic("target",x,y,95,95,-age*.6,Violet);
                Tile(x,y+31*wave,76,2,Violet);
                Pic("crate",x+84*wave,y,42,42,.15*wave);
                if (sector==13) PowerIcon(1,x-127,y,18);
                if (Math.abs(wave)<.47) Pic("orbit",x+84*wave,y,71,71,age,Aqua);
            } else if (sector==7 || sector==9 || sector==15) {
                let cy=sector==7 ? y+.62*v : y;
                if (sector==7) {
                    for (let i=-6;i<=6;i++) Pic("dot",x,y+9*i,4,4,0,Aqua);
                }
                let open=sector!=9 || wave>-.24;
                Pic("dock",x,cy,sector==7 ? 116 : 145,sector==7 ? 116 : 145,-age*.22,White,open ? 1 : .4);
                Pic("target",x,cy,86,86,age*.4,open ? Aqua : Gold);
                if (sector==15) PowerIcon(3,x,cy,19);
                else if (!open) Tile(x,cy,41,4,Gold);
                else Pic("crate",x-90+54*wave,cy,38,38);
            } else if (sector==8 || sector==10 || sector==14) {
                let dir=sector==8 ? 1 : -1;
                for (let i=-1;i<=1;i+=2)
                    Pic("filament",x+i*48,y+i*wave*7,154,55,Math.PI*i*.5,Aqua,.9);
                for (let k=0;k<4;k++) {
                    let z=(t*3+k*.25)%1, yy=y+dir*(z-.5)*100;
                    for (let i=-1;i<=1;i+=2) Beam(x+i*16,yy-dir*9,x,yy,3,Blue,Math.sin(z*Math.PI));
                }
                if (sector==14) PowerIcon(2,x-100,y,25);
                else Pic("crate",x+77*wave,y+dir*32*wave,39,39,.17*wave);
            } else if (sector==16) {
                Tile(x,y,20,110,Red,.18);Tile(x,y,4,112,Red);
                Pic("halo",x+v*2,y,139,133,0,Aqua,.63);
                Pic("orbit",x+v*2,y,93,93,age,Aqua);
                ShipArt(rig,x+v*2,y,75,0);
            } else if (sector==Boss) {
                let dy=26*wave;
                for (let i=0;i<12;i++) Tile(x-128+i*15,y,10,2,Red);
                Pic("halo",x+65,y,176,141,0,Red,.65);
                Pic("warden",x+65,y,119,119,age*.3);
                Pic("crate",x-113+134*t,y+dy,36,36,age);
                Pic("orbit",x-113+134*t,y+dy,53,53,age,Gold);
            }
        }
        function Flyby(x,y,a)
        {
            let u=x+104*Math.cos(a),v=y+46*Math.sin(a);
            if (sector==4) HazardArt(0,u,v,45,age*.6,false);
            else ShipArt(ship,u,v,53,Math.atan2(46*Math.cos(a),-104*Math.sin(a)));
        }

        function BriefingPage()
        {
            let gear=sector>=Rift;
            let dy=gear ? -34 : 0;
            let h=gear ? 596 : 528;
            Tile(640,360,790,h+3,"365671",1,"panel");
            Tile(640,360,786,h,"09182D",1,"panel");
            Txt("SECTOR "+Digit(sector+1)+"    /    "+titles[sector],302,145+dy,18,Aqua,1);
            Mini(reviewing ? "BACK" : "MAP","back",925,145+dy,98);
            TipArt(640,241+dy);
            Txt(tipTitle[sector],640,339+dy,38,White,0,1);
            Txt(tipLine1[sector],640,397+dy,22,White,0,1);
            Txt(tipLine2[sector],640,428+dy,22,White,0,1);
            Txt(tipLine3[sector],640,459+dy,22,Soft,0,1);
            if (gear) {
                Txt(GearLine(),303,485,19,Aqua);
                if (CanSwap()) Mini("CHANGE SHIP","swap",888,485,175);
                Txt("Press E or tap your power to activate it.",640,525,17,Soft,0,1);
            }
            let row=gear ? 595 : 553;
            Tile(640,row-52,675,1,Dim);
            let over=Over(495,row,397,70);
            if (over) hover="hideTip";
            Tile(321,row,32,32,over || hideTip ? Aqua : Soft,1,"key");
            Tile(321,row,28,28,hideTip ? Aqua : Ink,1,"key");
            if (hideTip) {
                Beam(312,row,319,row+7,4,Ink,1);
                Beam(318,row+7,330,row-7,4,Ink,1);
            }
            Txt("Don't show this again",353,row,21,over ? Aqua : White);
            Button(reviewing ? "Done" : "Start level","go",856,row,238,true);
        }
        function GearLine()
        {
            return ships[rig]+"  +  "+powers[power]+(Loan() ? "   (on loan)" : "");
        }

        function ResultPage()
        {
            Brand(); Mini(muted ? "AUDIO  OFF" : "AUDIO  MIX","audio",1162,49,144);
            let success=state==Won, paused=state==Paused;
            if (paused && HasLesson()) Mini(sector>=Rift && !underway ? "T   SHIP & TIP" : "T   FLIGHT TIP","lesson",764,49,198);
            if (paused) Mini("F   HOW TO FLY","guide",972,49,176);
            else Mini("H   HANGAR","hangar",972,49,176);
            Txt("SECTOR "+Digit(sector+1)+"    /    "+titles[sector],640,142,21,Aqua,1,1);
            let title=success ? (sector==Boss ? "Warden defeated" : (sector==11 ? "Outer Rim cleared" : "Cargo secured")) : (paused ? "Flight paused" : "Hull breached");
            Txt(title,640,219,72,success ? Gold : (paused ? White : Red),2,1);
            if (success) {
                for (let i=0; i<3; i++) Pic("medal",565+i*75,322+(i==1 ? -9 : 0),62,62,0,i<rating ? Gold : Dim);
                let news=unlocked!="" ? "UNLOCKED   /   "+unlocked+"    •    HANGAR  [H]" : (gained>0 ? "+"+gained+"   /   "+TotalStars()+" STARS" : TotalStars()+" / 54 STARS");
                Txt(news,640,374,17,Gold,1,1);
                Txt((sector==Boss ? "Plates broken " : "Delivered ")+paid+"/"+total+"     •     Hull "+lives+"/3     •     Slingshots "+shots,640,405,23,White,0,1);
                Txt(TimeText(clock)+"    /    PAR "+par+"s    /    BEST "+TimeText(best[sector]*.01),640,451,18,Soft,1,1);
            } else {
                ShipArt(ship,640,328+6*Math.sin(age*2),142,-.22);
                Txt(paused ? "Take a breather. Your flight is on hold." : "Brake before impact. A wide arc keeps the cable clear.",640,415,22,Soft,0,1);
                Txt("CARGO "+paid+" / "+total+"      HULL "+lives+" / 3      TIME "+TimeText(clock),640,460,17,Aqua,1,1);
            }
            Button(paused ? "Resume" : (success ? (sector==Count-1 ? "Sector map" : (sector==PageSize-1 ? "Enter Outer Rim" : (sector==11 ? "Enter the Rift" : "Next sector"))) : "Retry"),"go",640,544,285,true);
            Button(success ? "Fly again" : "Sector map",success ? "restart" : "map",511,621,232);
            Button("Main menu","home",769,621,232);
        }
        function DrawCurrent()
        {
            let dir=wind>0 ? 1 : -1;
            Pic("halo",windX,357,WindRadius*3.7,973,0,Blue,.31);
            for (let j=-1;j<=1;j+=2) {
                let x=windX+j*(WindRadius-22);
                Pic("filament",x,357+dir*82*Math.sin(clock*1.4+j),899,121,Math.PI*j*.5,Blue,.69);
                Pic("filament",x+j*14,357+dir*74*Math.cos(clock*1.8+j),824,67,-Math.PI*j*.5,Aqua,.46);
            }
            for (let i=0;i<32;i++) {
                let q=((clock*(99+(i%5)*28)+i*197)%524)/524;
                let x=windX-69+(i*79)%138+8*Math.sin(7*q+i);
                let y=357+dir*(524*q-262);
                let a=.85*Math.sin(Math.PI*q);
                Pic("halo",x,y,6,34+(i%4)*11,0,Blue,a);
                Pic("dot",x,y+dir*9,3,5,0,Aqua,a);
            }
            for (let i=0;i<4;i++) {
                let y=357+dir*((clock*101+i*120)%480-240);
                let a=.85*(1-Math.abs(y-357)/270);
                for (let j=-1;j<=1;j+=2)
                    Beam(windX+j*19,y-10*dir,windX,y,3,Aqua,a);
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
                Txt(ready ? "DONE" : (sector==13 && !Running(1) ? "BOOST" : "SCAN"),x,y,18,tint,1,1);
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
            if (closedFor>0 || sector==15) {
                let left=sector==15 && !open ? 0 : WindowLeft()/(Running(3) ? Duration() : (open ? openFor : closedFor));
                for (let i=0;i<32;i++) {
                    let a=i*Math.PI/16-Math.PI*.5;
                    Pic("white",dock.x+Math.cos(a)*92,dock.y+Math.sin(a)*92,8,4,a,tint,i<32*left ? 1 : .18);
                }
                if (!open) {
                    Tile(dock.x,dock.y-18,69,3,Gold);
                    Tile(dock.x,dock.y+18,69,3,Gold);
                }
            }
            if (Gap(tug,dock)>50) Txt(sector==15 ? (open ? "OPEN" : "STASIS") : (closedFor==0 ? "DOCK" : (open ? "OPEN" : "CLOSED")),dock.x,dock.y,16,tint,1,1);
        }

        // Distances along an edge run clockwise. Depth always points into the arena.
        // These are purely drawing coordinates. The simulation owns exposure and force.
        function RimX(edge, along, depth)
        {
            return edge==0 ? along : (edge==1 ? ArenaWidth-depth : (edge==2 ? ArenaWidth-along : depth));
        }
        function RimY(edge, along, depth)
        {
            return edge==0 ? ArenaTop+depth : (edge==1 ? ArenaTop+along : (edge==2 ? ArenaBottom-depth : ArenaBottom-along));
        }
        function RimPic(edge,sprite,along,depth,w,h,strength,tilt=0,tint="FFFFFF")
        {
            Pic(sprite,RimX(edge,along,depth),RimY(edge,along,depth),w,h,edge*Math.PI*.5+tilt,tint,strength);
        }
        // Two moving copies of each periodic strip meet at the same texture coordinate.
        function DriftBand(edge,name,span,phase,height,offset,alpha)
        {
            let center=span*(phase-Math.floor(phase)-.5);
            RimPic(edge,name,center,offset,span+.6,height,alpha);
            RimPic(edge,name,center+span,offset,span+.6,height,alpha);
        }
        function AuroraVeil(e,span,t,light)
        {
            let u=t*.038+.012*Math.sin(t*.84);
            // The outer violet folds drift past the brighter green curtain.
            DriftBand(e,"aurora",span,.64-u*1.36,49+6*Math.sin(.91*t),10+4*Math.cos(t),.45*light);
            DriftBand(e,"aurora",span,u,63+6*Math.cos(t*.63),15+3*Math.sin(t*1.23),.91*light);
        }
        function CoronaLoops(e,span,t,light)
        {
            let boss=sector==Boss;
            DriftBand(e,"photosphere",span,t*.017,64,25,light*(boss ? .45 : .86));
            let count=e%2==0 ? (boss ? 4 : 7) : (boss ? 2 : 3);
            for (let i=0;i<count;i++) {
                // Rooted strands stretch slowly and collapse as hot knots travel along the arch.
                let phase=i*4.91+e*2.7, cycle=t*(.82+.16*Math.sin(phase))+phase;
                let peak=.5+.5*Math.sin(cycle);
                let x=span*(i+.46)/count+33*Math.cos(t*.56+phase);
                let w=135+53*Math.sin(phase+2.3)+23*peak;
                let h=(16+18*peak+7*Math.cos(phase))*(boss ? .97 : 1);
                let a=light*(.19+.66*peak);
                let lean=.063*Math.sin(cycle+.5);
                RimPic(e,"corona",x,2+h*.5,w,h,a,lean);
                if (i%2==0) {
                    // Offset smaller arches so the emission clusters into active regions.
                    RimPic(e,"corona",x+w*.26,3+h*.31,w*.62,h*.62,light*(.64-.42*peak),-lean);
                }
                if (peak>.34) RimPic(e,"corona",x+5,3+h*.41,w*.97,h*.82,(peak-.34)*.56*light,-lean);
                let q=(t*.36+i*.384)%1;
                let u=-.37*w*Math.cos(q*Math.PI), v=.70*h*Math.sin(q*Math.PI);
                let depth=5+v+u*lean;
                RimPic(e,"halo",x+u,depth,34,22,a*.87,0,"FF7526");
                RimPic(e,"dot",x+u,depth,3.4,2.7,a,0,"FFF4CD");
            }
        }
        function ArcName(i) { return i%3==0 ? "arcA" : (i%3==1 ? "arcB" : "arcC"); }
        function IonStorm(e,span,t,light)
        {
            DriftBand(e,"ionMist",span,.57+t*.025,55,20,.75*light);
            DriftBand(e,"ionMist",span,.23-t*.041,39,14,.48*light);
            let count=e%2==0 ? 5 : 2;
            for (let i=0;i<count;i++) {
                let seed=i*7.31+e*3.73;
                let x=(i+.5)*span/count+17*Math.sin(t*.67+seed);
                // Overlap fading channels instead of flashing an entire edge at once.
                let cycle=t*(.78+.14*Math.sin(seed))+seed;
                let channel=Math.floor(cycle);
                let q=cycle-channel;
                let v=7+4*Math.sin(t+seed);
                let glow=.5+.5*Math.sin(3*cycle);
                RimPic(e,"halo",x,v+5,113,42,light*(.15+.33*glow),0,"897AFF");
                let intensity=light*(.79+.20*Math.cos(seed+2.7*t));
                for (let j=0;j<2;j++) {
                    let envelope=j==0 ? 1-q : q;
                    let scale=50+6*Math.cos(t*1.7+seed+channel+j);
                    RimPic(e,ArcName(channel+j),x,v+scale*.24,span/count*1.25,scale,
                        intensity*envelope*(1.72-.72*envelope),.028*Math.sin(seed+channel+j));
                }
            }
        }
        function SmoothRise(u)
        {
            u=Limit(u,0,1);
            return u*u*(3-2*u);
        }

        // Draw in the local frame of one edge. The tutorial uses the same crest
        // with a different baseline. Only the simulation decides when to push.
        function Surge(e,along,baseline,exposure,scale,light)
        {
            let left=GraceTime()-exposure;
            let charge=Limit(exposure/GraceTime(),0,1);
            let gather=SmoothRise(charge);
            // Peak 80 ms before the impulse, then spread along the rim and cool.
            let flare=SmoothRise((.36-left)/.28)*(1-SmoothRise((.08-left)/.32));
            let release=SmoothRise(-left/.38);
            let power=light*(.76*gather+.24*SmoothRise(exposure/.14))*(1-.84*release);
            let boss=sector==Boss, veil=sector<PageSize || boss;
            let loops=(sector>=PageSize && sector<Rift) || boss, storm=sector>=Rift;
            let hue=veil ? Aqua : (loops ? "FF872F" : "B09AFF");
            let width=(240-64*gather+94*release)*scale;
            let height=(15+21*gather+25*flare-16*release)*scale;
            let baseY=baseline+6;
            RimPic(e,"halo",along,baseY+9,width*1.16,height*1.68,.69*power,0,hue);
            RimPic(e,"filament",along,baseY+6,width*1.2,28,.85*power,0,Gold);
            if (loops) RimPic(e,"corona",along,baseY+height*.49,width*.88,height*1.07,.89*power);
            if (storm) RimPic(e,ArcName(e+1),along,baseY+height*.51,width*1.08,height,.95*power);

            // A colored fold lifts first, then a much tighter white-hot ridge.
            let tilt=.044*Math.sin(9*exposure+e);
            RimPic(e,"surge",along,baseY+height*.5,width,height,power,tilt,hue);
            RimPic(e,"surge",along,baseY+height*.39,width*1.14,height*.78,flare*.94*light,-tilt,"FFF7CC");
            for (let s=-1;s<=1;s+=2) {
                let x=along+s*width*(.46-.23*gather);
                let y=baseY+height*(.15+.28*gather);
                let lean=-s*(.07+.42*gather);
                RimPic(e,"halo",x,y,84*scale,33,power*.78,lean,Gold);
                RimPic(e,"halo",x,y,71*scale,11,light*flare,lean,"FFF4C0");
                RimPic(e,"dot",x,y,9*scale,3.7,light*flare,lean,White);
                // Hot sparks peel off just outside the silhouette before the push.
                for (let j=0;j<3;j++) {
                    let u=Limit((.36-left)*3-.085*j,0,1);
                    let side=scale*(27+j*8+38*u);
                    let lift=scale*(15+(33-7*j)*u+8*Math.sin(u*Math.PI));
                    RimPic(e,"dot",along+s*side,baseY+lift,12-6*u,2.1,
                        light*Math.sin(u*Math.PI),s*(.96-.49*u-.17*j),j==1 ? Gold : White);
                }
                // Accelerating sparks converge on the two shoulders of the crest.
                for (let i=0;i<4;i++) {
                    let phase=(exposure*1.41+.61*gather+i*.27+s*.13+1)%1;
                    let dx=width*(.54-.39*phase), dy=height*(.11+.35*phase*phase);
                    RimPic(e,"dot",along+s*dx,baseY+dy,4+8*phase,2,
                        power*Math.sin(Math.PI*phase),-s*.51*phase*phase,i%2==0 ? White : Gold);
                }
            }
        }
        function EdgeResponse(e,b,light)
        {
            let depth=CurrentDepth(b,e);
            if (b.exposure<=0 || depth<=0) return;
            light*=.5+.5*SmoothRise(depth/5);
            let along=e==0 ? b.x : (e==1 ? b.y-ArenaTop : (e==2 ? ArenaWidth-b.x : ArenaBottom-b.y));
            let scale=b==tug ? 1 : .81;
            Surge(e,along,0,b.exposure,scale,light);
            let wave=(b.exposure-GraceTime())/.55;
            if (wave<=0 || wave>=1) return;
            let intensity=Math.sin(Math.PI*wave)*light;
            let width=(96+255*wave)*scale, y=15+67*wave;
            if (sector<PageSize || sector==Boss) RimPic(e,"filament",along,y,width*1.12,47,intensity*.82,0,Aqua);
            if ((sector>=PageSize && sector<Rift) || sector==Boss) RimPic(e,"corona",along,y-14,width,40,intensity*.8);
            if (sector>=Rift) RimPic(e,"orbit",along,-8,width,y*2.26,intensity*.76,0,"B5D9FF");
            for (let i=-7;i<=7;i++) {
                let u=i/7.0;
                let radius=wave*(64+18*Math.cos(9*i));
                let angle=1.07*u;
                RimPic(e,"dot",along+Math.sin(angle)*radius*scale,10+Math.cos(angle)*radius,2.2,9-6*wave,
                    intensity*.86,-angle,i%2==0 ? White : Gold);
            }
        }
        function SolarFlow()
        {
            if (!HasCurrent()) return;
            let boss=sector==Boss, veil=sector<PageSize || boss;
            let loops=(sector>=PageSize && sector<Rift) || boss, storm=sector>=Rift;
            let charge=Limit(tug.exposure/GraceTime(),0,1);
            let wave=Limit((tug.exposure-GraceTime())/.55,0,1);
            // Keep the Warden's red targeting beams dominant throughout every volley.
            let light=boss ? (rays>0 ? .59 : .81) : 1;
            for (let e=0;e<4;e++) {
                let side=e%2==1;
                let span=side ? ArenaBottom-ArenaTop : ArenaWidth;
                let t=clock+1.8+e*6.23+sector*1.17;
                if (storm) IonStorm(e,span,t,light);
                if (veil) AuroraVeil(e,span,t,light);
                if (loops) CoronaLoops(e,span,t,light);
                // Each moving object has its own countdown, including unhooked crates.
                for (let i=0;i<total;i++) {
                    let b=cargo[i];
                    if (b.free && !b.banked) EdgeResponse(e,b,light);
                }
                EdgeResponse(e,tug,light);
                let count=side ? 9 : 19;
                for (let i=0;i<count;i++) {
                    let u=(t*(.47+.09*(i%4))+i*.381)%1;
                    let along=span*((.91+i*.61803+.044*Math.sin(i*1.75+t*.58))%1);
                    let v=6+(27+8*Math.cos(i))*u;
                    let tint=(boss ? PowerColor(i%4) : (veil ? "84FFDD" : (loops ? "FFB163" : "BFC8FF")));
                    let lean=.69*Math.cos(i+t*.8);
                    let alpha=.46*Math.sin(u*Math.PI);
                    RimPic(e,"dot",along,v,2.3,3+4*u,alpha,lean,tint);
                }
            }
            if (charge>.17 && EdgeDepth(tug)>0) {
                for (let j=0;j<18;j++) {
                    let a=Math.atan2(361-tug.y,640-tug.x)+j*Math.PI/9;
                    Pic("white",tug.x+50*Math.cos(a),tug.y+50*Math.sin(a),4,11,a,Gold,j<charge*18 ? 1 : .23);
                }
                if (charge>=1) {
                    let radius=93+58*wave;
                    Pic("orbit",tug.x,tug.y,radius,radius,clock,Gold,.67);
                }
            }
        }
        function DrawHazard(i)
        {
            let m=hazards[i];
            let x=DebrisX(i), y=DebrisY(i);
            let close=Dist(tug.x-x,tug.y-y)<122;
            let c=Running(3) ? Blue : "FF9948";
            let count=m.spin==0 ? 17 : 38;
            for (let j=0;j<count;j++) {
                let a=j*2*Math.PI/count, u=j/8.0-1;
                let px=m.spin==0 ? m.x+m.sweep*u : m.x+m.radius*Math.cos(a);
                let py=m.spin==0 ? m.y+m.radius*u : m.y+m.radius*Math.sin(a);
                Pic("dot",px,py,3.6,3.6,0,c,close ? .95 : .62);
            }
            if (m.spin!=0) {
                let t=debrisClock*m.spin+m.phase;
                for (let j=0;j<5;j++) {
                    let a=t-(m.spin>0 ? 1 : -1)*(.23+j*.069);
                    Pic("dot",m.x+m.radius*Math.cos(a),m.y+m.radius*Math.sin(a),8-j,8-j,0,c,.83-.12*j);
                }
            }
            if (Running(3)) Pic("orbit",x,y,87,87,age,Blue);
            HazardArt((sector-3+i)%4,x,y,62,(i%2==0 ? 1 : -1)*debrisClock*.58+i,close);
        }

        function DrawWarden(beat)
        {
            let x=dock.x,y=dock.y;
            let pulseOn=Firing();
            for (let i=0;i<rays;i++) {
                let a=RayAngle(i), dx=Math.cos(a),dy=Math.sin(a);
                if (pulseOn) {
                    Beam(x,y,x+dx*1470,y+dy*1470,47,Red,.27);
                    Beam(x,y,x+dx*1470,y+dy*1470,17,"FF3945",.95);
                    Beam(x,y,x+dx*1470,y+dy*1470,7,"FFF4C1",1);
                } else {
                    Beam(x,y,x+dx*1470,y+dy*1470,3,Red,.32);
                    for (let j=0;j<48;j++) {
                        let d=110+27*j+(clock*84)%27;
                        Pic("white",x+dx*d,y+dy*d,15,3,a,Red,.98);
                    }
                }
            }
            let size=242+beat*6+damageFlash*53;
            Pic("halo",x,y,412,412,0,Red,rays>0 ? .9 : .55);
            Pic("target",x,y,269,269,-clock*.32,Red,.87);
            Pic("warden",x,y,size,size,clock*(.29+.13*paid),"FFFFFF");
            Pic("halo",x,y,167,167,0,Gold,rays>0 ? 1 : .17);
            if (rays>0) {
                let r=pulseOn ? 82 : 64+(fireAt-clock)*140;
                Pic("orbit",x,y,r,r,clock*1.8,Gold);
                Pic("dot",x,y,pulseOn ? 47 : 21,pulseOn ? 47 : 21,0,White,.93);
            }
            if (damageFlash>0) {
                let r=265+(1-damageFlash/.55)*230;
                Pic("orbit",x,y,r,r,clock,Gold,damageFlash*1.8);
            }
        }

        function Arena()
        {
            let beat=.5+.5*Math.sin(age*4);
            jx=shake*Math.sin(age*81)*26; jy=shake*Math.cos(age*94)*19;
            SolarFlow();
            if (wind!=0 && !Running(2)) DrawCurrent();
            if (sector==16) {
                let tint=Running(0) ? Aqua : Red;
                Tile(720,357,50,545,tint,.08);
                Tile(720,357,14,545,tint,.3);
                Tile(720,357,4,545,tint,.9);
                for (let i=0;i<10;i++) Pic("dot",720,94+(clock*175+i*53)%530,9,9,0,White);
                Txt(Running(0) ? "PASS" : "SHIELD",720,110,15,tint,1,1);
            }
            if (scanner!=null) DrawScanner(beat);
            for (let i=0;i<planets;i++) {
                let w=worlds[i];
                let width=w.radius*(584.0/222);
                Pic("orbit",w.x,w.y,w.radius*3.24,w.radius*3.24,age*.032,Soft,.4);
                Pic("world"+w.skin,w.x,w.y,width,width,0,"FFFFFF");
            }
            if (sector==Boss) DrawWarden(beat);
            else DrawDock(beat);
            for (let i=0;i<debrisCount;i++) DrawHazard(i);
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
                Pic("orbit",tug.x,tug.y,LinkRange()*2,LinkRange()*2,age*.1,Aqua,.45);
                Beam(tug.x,tug.y,near.x,near.y,1,Aqua,.66);
            }
            for (let i=0;i<total;i++) {
                let b=cargo[i];
                if (b.banked) continue;
                let target=near==b && hook==null;
                let col=b.scanned ? Aqua : (scanner!=null ? Violet : (hook==b || target ? Aqua : Gold));
                if (sector==Rift && !b.free && hook==null && Gap(b,tug)<306) {
                    let inside=Gap(b,tug)<166;
                    Pic("orbit",b.x,b.y,440,440,age*.1,Aqua,.62);
                    Pic("orbit",b.x,b.y,332,332,-age*.14,Red,.7);
                    if (inside) Txt("BACK AWAY",b.x,b.y+51,16,Red,1,1);
                }
                if (b.scanned) {
                    Pic("orbit",b.x,b.y,101,101,-age*.9,Aqua,.85);
                    Beam(b.x-9,b.y+31,b.x-3,b.y+37,4,Aqua,1);
                    Beam(b.x-4,b.y+37,b.x+10,b.y+24,4,Aqua,1);
                }
                let radius=76+6*beat;
                Pic("halo",b.x,b.y,109,109,0,col,.28+.16*beat);
                Pic("target",b.x,b.y,radius,radius,0,col,target ? 1 : .75);
                Pic("crate",b.x,b.y,44,44,b.free ? age*.94 : .15*Math.sin(age+i));
                if (sector==Boss) {
                    Pic("halo",b.x,b.y,74,74,0,Gold,.83);
                    Pic("dot",b.x,b.y,15,15,0,White);
                    Pic("orbit",b.x,b.y,65,65,age*1.8,Gold);
                }
                if (target && Gap(b,tug)>36) {
                    let yy=b.y<165 ? b.y+59 : b.y-59;
                    let xx=Limit(b.x,88,1192);
                    Tile(xx,yy,136,28,Ink,.95,"panel");
                    Txt("IN RANGE",xx,yy,16,Aqua,1,1);
                }
            }
            for (let i=1; i<=8; i++) {
                let back=.021*i;
                let trail=TotalStars()>=36 ? PowerColor(i%4) : (active>0 ? PowerColor(power) : Aqua);
                let size=TotalStars()>=36 || Running(1) ? 18-i : 10-i;
                Pic("dot",tug.x-tug.vx*back,tug.y-tug.vy*back,size,size,0,trail,.82-.085*i);
            }
            let exhaust=12+boost*(45+beat*9)*(Running(1) ? 1.65 : 1);
            let tail=29+exhaust*.5;
            for (let i=-1;i<=1;i+=2) {
                let x=tug.x-tail*Math.cos(facing)-i*10*Math.sin(facing);
                let y=tug.y-tail*Math.sin(facing)+i*10*Math.cos(facing);
                Pic("flare",x,y,exhaust,10+boost*6,facing,White,.45+boost);
            }
            if (brake>0) Pic("target",tug.x,tug.y,94,94,-age*2,Aqua,brake);
            if (active>0) {
                let radius=Running(0) ? 114 : (Running(2) ? 164 : 102);
                Pic("halo",tug.x,tug.y,radius*1.67,radius*1.67,0,PowerColor(power),.47+beat*.23);
                Pic("target",tug.x,tug.y,radius,radius,age*1.7,PowerColor(power));
                if (Running(0) || Running(2)) Pic("orbit",tug.x,tug.y,radius+6,radius+6,-age*2,PowerColor(power));
                if (Running(2) && hook!=null) Pic("orbit",hook.x,hook.y,89,89,-age,Violet);
            }
            ShipArt(ship,tug.x,tug.y,ship==0 ? 73 : 83,facing,shield>0 ? .71+.29*Math.cos(age*27) : 1);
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
            if (sector==Boss) {
                Txt("BOSS ARMOR",331,27,14,Red,1);
                for (let i=0;i<3;i++) Tile(345+36*i,55,31,13,i<3-paid ? Red : Dim,1,"key");
            } else { Txt("CARGO",350,27,14,Soft,1); Txt(paid+" / "+total,349,54,23,Gold); }
            Txt(armor>0 ? "HULL + ARMOR" : "HULL",493,27,14,armor>0 ? Gold : Soft,1);
            for (let i=0;i<3;i++) Tile(506+33*i,55,27,12,i<lives ? Aqua : Dim,1,"key");
            Txt("TIME   /   PAR "+par+"s",670,27,14,Soft,1);
            Txt(TimeText(clock),669,54,23,MeetsPar() ? White : Gold);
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
            if (hook==null && Nearest()!=null) instruction="Crate in range. Press Space or tap Tether to connect.";
            if (sector==13 && hook!=null && !hook.scanned && !Running(1)) instruction="Activate Overdrive while the crate is in the violet ring.";
            if (sector==14 && hook!=null && hook.x>windX && !Running(2)) instruction="Activate Null field before the crate enters the current.";
            if (sector==15 && hook!=null && hook.scanned && !Running(3)) instruction="Activate Stasis near the dock to open it for four seconds.";
            if (sector==Boss && hook!=null) instruction="Release the core toward the Warden or shield and tow it into the target.";
            if (sector==Boss && rays>0) instruction=Running(0) ? "Shield active. Steer clear before it expires." : "Dodge the red beams or activate Shield.";
            if (HasCurrent() && tug.exposure>.3 && EdgeDepth(tug)>0 && rays==0)
                instruction=tug.exposure<GraceTime() ? "Solar current building. Turn inward before the gold ring fills." : "Ride the current back toward the center.";
            Txt(noticeTime>0 ? notice : instruction,640,656,21,noticeTime>0 ? flashColor : White,0,1);
            Txt("WASD   thrust",39,693,16,Soft,1);
            Txt("SHIFT   brake",219,693,16,Soft,1);
            Txt(hook!=null ? "SPACE   release" : "SPACE   tether",400,693,16,Gold,1);
            let over=Over(795,692,321,44);
            if (over) hover="power";
            let powerTint=!HasPower() || recharge>0 ? Soft : PowerColor(power);
            Tile(795,692,321,42,over ? White : (active>0 ? powerTint : Dim),1,"key");
            Tile(795,692,317,39,Slate,1,"key");
            let fraction=active>0 ? active/Duration() : (HasPower() ? 1-recharge/Cooldown() : 0);
            Tile(646+149*fraction,709,298*fraction,3,powerTint);
            PowerIcon(power,662,692,11);
            Txt("E  "+powers[power],689,692,18,powerTint);
            Txt(PowerStatus(),930,692,15,powerTint,1,2);
            if (sector==Boss) Txt(rays==0 ? "PHASE 0"+(paid+1) : (Firing() ? "BEAM ACTIVE" : "TARGET LOCK"),1217,694,17,rays>0 ? Red : Gold,1,2);
            else if (sector==15 && !Running(3)) Txt("STASIS LOCK",1217,694,16,Gold,1,2);
            else if (closedFor>0 || sector==15) {
                let tenths=Math.max(1,Math.floor(WindowLeft()*10+.999999));
                let wait=(Running(3) ? "STASIS " : (DockOpen() ? "CLOSES IN " : "OPENS IN "))+Math.floor(tenths/10.0)+"."+(tenths%10)+"s";
                Txt(wait,1217,694,17,DockOpen() ? Aqua : Gold,1,2);
            } else if (scanner!=null && hook!=null) Txt(hook.scanned ? "SCAN   /   READY" : "SCAN   /   REQUIRED",1217,694,16,hook.scanned ? Aqua : Violet,1,2);
            else Txt(hook==null ? "MAGNET   /   READY" : "MAGNET   /   LINKED",1217,694,16,Aqua,1,2);
        }
        function Render(webDialog=false)
        {
            hover=""; focus=selection=-1;
            if (state==Home) { Menu(); return; }
            Pic("sky",640,360,1280,720,0,"FFFFFF");
            for (let i=0; i<38; i++) {
                let u=2+1.25*Math.sin(i*8.2+age*1.7);
                Pic("dot",30+(157*i)%1219,108+(257*i)%504,u,u,0,Aqua,.68);
            }
            if (state==Playing) { Arena(); HUD(); }
            else {
                Tile(640,360,1280,720,Ink,.42);
                if (state==Briefing) {
                    if (!webDialog) BriefingPage();
                }
                else if (state==Map) MapPage();
                else if (state==Guide) GuidePage();
                else if (state==Hangar) HangarPage();
                else ResultPage();
            }
        }
    Init(ioBridge);
return { Advance, TipArt, CanSwap, GearLine, Render, Action, Click, Start, Toggle, Equip, TotalStars, PowerStatus, HasPower, EngineLevel, EnginePitch, MusicGain, EffectsGain, SetVolume, SaveVolumes, Cue, MovePointer(x,y){pointerX=x;pointerY=y}, 
  get status(){return {state,sector,mapFirst,reviewing,hideTip,rig,title:titles[sector],tipTitle:tipTitle[sector],tipLines:[tipLine1[sector],tipLine2[sector],tipLine3[sector]],lives,ship,power,armor,active,recharge,guidePage,gained,unlocked,paid,shots,total,tug,hook,clock,underway,hover,muted,musicLevel,sfxLevel,audioOpen,stars,best,rating,focus,notice,shield}},
  blur(){if (state===Playing && underway) state=Paused}
}}
