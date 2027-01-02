// All positions use virtual screen pixels with +Y down. Velocities are pixels/second.
// No dependency on Unity in this file. FlightTests.cs can run it headless.
using System;
namespace OrbitSalvage
{
    public interface IBridge
    {
        void Draw(string id, double x, double y, double width, double height, double angle, string tint, double opacity);
        void Label(string text, double x, double y, int size, int font, string color, int align);
        void Sound(string id);
        int Read(string key);
        void Store(string key, int value);
    }

    public sealed class Body
    {
        public double x, y, vx, vy, radius, sweep, spin, phase, exposure;
        public int skin;
        public bool free, banked, thrown, scanned;
        public Body(double x, double y, double radius = 17, int skin = 0)
        {
            this.x = x;
            this.y = y;
            this.radius = radius;
            this.skin = skin;
        }
    }

    public sealed partial class Flight
    {
        public const int Home = 0, Playing = 1, Paused = 2, Won = 3, Lost = 4, Map = 5, Guide = 6, Hangar = 7, Briefing = 8;
        public const int PageSize = 6, Rift = 12, Boss = 17, Count = 18;
        public int[] fleet = { 1, 2, 1, 3, 2, 3 };
        public int[] modules = { 0, 1, 2, 3, 0, 0 };
        public int rig = 1;
        public double bossMotion = 0, nextVolley = 0, fireAt = 0, aim = 0, damageFlash = 0;
        public int rays = 0;
        public int mapFirst = 0;
        public Body scanner = null;
        public double trackY = 0, travel = 0, rate = 0;
        public double windX = 0, wind = 0, openFor = 0, closedFor = 0, nextAdvice = 0;
        public const double WindRadius = 90;
        public const int FirstCurrent = 2;
        // Fixed playfield coordinates, shared with the rim artwork. Keep the trigger
        // stable as the glow flickers. Measure from each ship or crate center.
        public const double ArenaWidth=1280, ArenaTop=84, ArenaBottom=630;
        public const double CurrentMargin=60;
        public double GravityScale() { return sector<PageSize ? .70 : (sector<Rift ? .80 : .85); }
        public bool HasCurrent() { return sector>=FirstCurrent; }
        public double GraceTime() { return sector<PageSize ? 1.0 : (sector<Rift ? .85 : .75); }
        public const double Step = 1.0 / 120, Reach = 163, Gate = 69;
        public IBridge io;
        public int state = Home, sector = 0, lives = 3, total = 0, paid = 0, shots = 0;
        public int planets = 0, debrisCount = 0, par = 0, rating = 0;
        public double clock = 0, age = 0, facing = 0, boost = 0, shield = 0, delay = 0;
        public double pointerX = -100, pointerY = -100, brake = 0;
        public double noticeTime = 0, pulse = 0, pulseX = 0, pulseY = 0, shake = 0;
        public string notice = "", flashColor = "FFFFFF";
        public bool muted = false, underway = false;
        public bool inRange = false, audioOpen = false, nearDebris = false;
        public int musicLevel = 42, sfxLevel = 80;
        public double nextWarning = 0;
        public double nextPing = 0, nextBrake = 0;
        public Body tug = new Body(0, 0), dock = new Body(0, 0), hook = null;
        public Body[] cargo = new Body[4], worlds = new Body[4], hazards = new Body[5];
        public int[] best = new int[Count], stars = new int[Count];
        public string[] titles = { "First light", "The long arc", "Twin wells", "Debris belt", "Split current", "Last orbit",
            "Relay run", "Drift port", "Ion tide", "Pulse lock", "Crossfire", "Event horizon",
            "Periapsis", "Burn window", "Ion shear", "Time lock", "Eclipse", "The Warden" };
        public int[] times = { 15, 22, 33, 41, 50, 62, 52, 51, 50, 54, 55, 69, 36, 39, 46, 45, 55, 49 };
        public string[] hints = {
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
        };

        // Milestones come from the best star rating in each sector. Never spend a record.
        public int[] shipCost = { 0, 3, 10, 18 };
        public int[] powerCost = { 1, 6, 14, 24 };
        public string[] ships = { "Scout", "Harpoon", "Kestrel", "Titan" };
        public string[] powers = { "Shield", "Overdrive", "Null field", "Stasis" };
        public int ship = 0, power = 0, armor = 0, guidePage = 0;
        public int hangarFrom = Home, guideFrom = Home, gained = 0;
        public double active = 0, recharge = 0, debrisClock = 0;
        public string unlocked = "";

        public int TotalStars()
        {
            int sum=0;
            for (int i=0;i<Count;i++) sum+=stars[i];
            return sum;
        }
        public void LoadEquipment()
        {
            int pick=io.Read("ship"), ability=io.Read("power"), score=TotalStars();
            ship=pick>=0 && pick<4 && shipCost[pick]<=score ? pick : 0;
            power=ability>=0 && ability<4 && powerCost[ability]<=score ? ability : 0;
        }
        public void Equip(int slot)
        {
            if (state!=Hangar || audioOpen || slot<0 || slot>=8) return;
            int i=slot%4;
            if (TotalStars()<(slot<4 ? shipCost[i] : powerCost[i])) { Cue("miss");return; }
            if (slot<4) { ship=i; io.Store("ship",ship); }
            else { power=i; io.Store("power",power); }
            Cue("hook");
        }
        public double LinkRange() { return ship==1 ? 220 : Reach; }
        public bool Running(int i) { return active>0 && power==i; }
        public bool HasPower() { return sector>=Rift && (state==Playing || state==Paused) || TotalStars()>=powerCost[power]; }
        public double Duration() { return power<2 ? 3 : (power==2 ? 5 : 4); }
        public double Cooldown() { return TotalStars()>=30 ? 7 : 10; }
        public string PowerStatus()
        {
            if (!HasPower()) return "LOCKED";
            if (active<=0 && recharge<=0) return "READY";
            int seconds=Math.Max(1,(int)Math.Floor((active>0 ? active : recharge)+.99999));
            return (active>0 ? "ON " : "WAIT ")+seconds+"s";
        }
        public void Activate()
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
        public string Reward(int score)
        {
            if (score==30) return "Fast recharge";
            if (score==36) return "Prism trail";
            for (int i=0;i<4;i++) {
                if (score==powerCost[i]) return powers[i];
                if (score==shipCost[i]) return ships[i];
            }
            return "";
        }
        public string NextReward()
        {
            int have=TotalStars();
            for (int i=have+1;i<=36;i++) {
                string item=Reward(i);
                if (item!="") return item+" at "+i+(i==1 ? " star" : " stars");
            }
            return "All rewards unlocked";
        }

        public void Init(IBridge bridge)
        {
            io = bridge;
            muted = io.Read("mute") == 1;
            // Store 1..101 so zero (no saved value) differs from a silent channel.
            int music = io.Read("musicVolume");
            int effects = io.Read("sfxVolume");
            if (music>0) musicLevel=Math.Min(100,music-1);
            if (effects>0) sfxLevel=Math.Min(100,effects-1);
            for (int i = 0; i < Count; i++) {
                if (lessons[i]!="") hiddenTips[i]=io.Read(TipKey(i))==1 ? 1 : 0;
                best[i] = io.Read("time" + i);
                stars[i] = Math.Max(0,Math.Min(3,io.Read("stars" + i)));
            }
            LoadEquipment();
        }

        public double Dist(double x, double y) { return Math.Sqrt(x*x + y*y); }
        public double Gap(Body a, Body b) { return Dist(a.x-b.x, a.y-b.y); }
        public double Limit(double x, double low, double high) { return Math.Max(low, Math.Min(high, x)); }
        public void Cue(string id) { if (!muted && sfxLevel>0) io.Sound(id); }

        public void SetVolume(string channel, int value)
        {
            int level = Math.Max(0,Math.Min(100,value));
            if (channel=="music") musicLevel=level;
            else if (channel=="sfx") sfxLevel=level;
        }
        public void SaveVolumes()
        {
            io.Store("musicVolume",musicLevel+1);
            io.Store("sfxVolume",sfxLevel+1);
        }
        public double MusicGain()
        {
            if (muted) return 0;
            double mix = audioOpen ? 1 : (state==Paused ? .42 : (state==Won || state==Lost ? .58 : 1));
            return musicLevel*.01*mix;
        }
        public double EffectsGain() { return muted ? 0 : sfxLevel*.01; }

        // The two players share throttle, braking and load response. The bridge smooths changes.
        public double EngineLevel()
        {
            if (muted || sfxLevel==0 || audioOpen || state!=Playing) return 0;
            return .29*boost*(1-.78*brake);
        }
        public double EnginePitch()
        {
            return .78+.53*Limit(Dist(tug.vx,tug.vy)/372,0,1)-(hook==null ? 0 : .09);
        }

        public void SetDock(double x, double y)
        {
            dock = new Body(x, y);
            tug = new Body(x + (x < 640 ? 96 : -96), y, 18);
            facing = x < 640 ? 0 : Math.PI;
        }
        public void Box(double x, double y) { cargo[total++] = new Body(x,y,18); }
        public void Well(double x, double y, double radius, int type) { worlds[planets++] = new Body(x,y,radius,type); }
        public void Debris(double x, double y, double range) { hazards[debrisCount++] = new Body(x,y,range); }
        // A signed angular velocity chooses the direction. Patrols use a line instead.
        public void Orbit(int planet, double radius, double spin, double phase)
        {
            Body center=worlds[planet];
            Body m=new Body(center.x,center.y,radius);
            m.spin=spin; m.phase=phase;
            hazards[debrisCount++]=m;
        }
        public void Patrol(double x, double y, double dx, double dy)
        {
            Debris(x,y,dy);
            hazards[debrisCount-1].sweep=dx;
        }
        // Keys name the mechanic, so changing the sector order won't reset preferences.
        // Sectors 6 and 12 combine skills already taught in the previous missions.
        public string[] lessons = {
            "tether", "gravity", "aurora", "debris", "orbit", "",
            "scanner", "rail", "downdraft", "timed", "updraft", "",
            "harpoon", "boostScan", "shear", "stasis", "laser", "warden"
        };
        public int[] hiddenTips = new int[Count];
        public bool hideTip = false, reviewing = false;
        public int rigBeforeTip = 0;
        public bool HasLesson() { return lessons[sector]!=""; }
        public string TipKey(int i) { return "tutorial."+lessons[i]; }
        public bool CanSwap() { return sector>Rift && !underway; }
        public bool Loan() { return sector>=Rift && TotalStars()<Math.Max(shipCost[rig],powerCost[power]); }
        public void ShowTip(bool review)
        {
            reviewing=review;
            rigBeforeTip=rig;
            hideTip=hiddenTips[sector]==1;
            state=Briefing;
        }
        public void TipAction(string cmd)
        {
            if (cmd=="hideTip") {
                hideTip=!hideTip;
            } else if (cmd=="go") {
                int choice=hideTip ? 1 : 0;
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
                int pick=rig;
                do { pick=(pick+(cmd=="left" ? 3 : 1))%4; } while (pick!=fleet[sector-Rift] && shipCost[pick]>TotalStars());
                ship=rig=pick;
                armor=ship==3 ? 1 : 0;
            } else return;
            Cue("click");
        }

        public int MapStart()
        {
            return sector>=mapFirst && sector<mapFirst+PageSize ? sector : mapFirst;
        }
        public void Start(int index)
        {
            if (index<0 || index>=Count) return;
            sector=index; mapFirst=index-index%PageSize;
            if (index>=Rift) rig=fleet[index-Rift];
            Launch(true);
        }
        public void Launch(bool introduce=false)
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
        public void Action(string cmd)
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

        public void Message(string text, string tint, double seconds = 1.4)
        {
            notice = text; flashColor = tint; noticeTime = seconds;
        }
        public void Burst(double x, double y) { pulseX=x; pulseY=y; pulse=.57; }

        // A magnetic cable cannot pass through a planet. Project each centre onto the segment.
        public bool Clear(Body a, Body b)
        {
            double dx = b.x-a.x, dy = b.y-a.y;
            for (int i=0; i<planets; i++) {
                Body p=worlds[i];
                double u=Limit(((p.x-a.x)*dx+(p.y-a.y)*dy)/(dx*dx+dy*dy+.00001),0,1);
                if (Dist(a.x+u*dx-p.x,a.y+u*dy-p.y) < p.radius+2) return false;
            }
            return true;
        }
        public Body Nearest()
        {
            Body chosen = null;
            double range=LinkRange();
            for (int i=0; i<total; i++) {
                Body b=cargo[i];
                double d=Gap(tug,b);
                if (sector==Rift && !b.free && d<166) continue;
                if (!b.banked && d<=range && Clear(tug,b)) { chosen=b; range=d; }
            }
            return chosen;
        }

        public void Toggle()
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

        public double Drift(int i) { return Math.Sin(debrisClock*(1.16+.13*i)+i*2.4); }
        public double DebrisX(int i)
        {
            Body m=hazards[i];
            return m.x+(m.spin==0 ? m.sweep*Drift(i) : m.radius*Math.Cos(debrisClock*m.spin+m.phase));
        }
        public double DebrisY(int i)
        {
            Body m=hazards[i];
            return m.y+m.radius*(m.spin==0 ? Drift(i) : Math.Sin(debrisClock*m.spin+m.phase));
        }

        // Lock an angle before firing. Hold the Warden still throughout the telegraph
        // and pulse so the visible lines and collision test share one origin.
        public bool Firing() { return rays>0 && clock>=fireAt; }
        public double RayAngle(int i) { return aim+(i==0 ? 0 : (i==1 ? .235 : -.235)); }
        public void Attack()
        {
            damageFlash=Math.Max(0,damageFlash-Step);
            if (rays==0) {
                dock.y=356+128*Math.Sin(bossMotion*.83);
                if (clock>=nextVolley) {
                    aim=Math.Atan2(tug.y-dock.y,tug.x-dock.x);
                    rays=1+paid; fireAt=clock+1.23-.12*paid; Cue("warning");
                }
            } else if (clock>=fireAt+.38) {
                rays=0; nextVolley=clock+2.45-.42*paid;
            } else if (Firing()) {
                if (clock-Step<fireAt) Cue("snap");
                double x=tug.x-dock.x,y=tug.y-dock.y;
                for (int i=0;i<rays;i++) {
                    double a=RayAngle(i);
                    if (x*Math.Cos(a)+y*Math.Sin(a)>0 && Math.Abs(y*Math.Cos(a)-x*Math.Sin(a))<24) Hit();
                }
            }
            if (Gap(tug,dock)<91) Hit();
        }

        // All environmental motion uses flight time, so pause and the audio panel freeze it.
        public bool DockOpen() { return sector==15 ? Running(3) : closedFor==0 || Running(3) || clock%(openFor+closedFor)<openFor; }
        public double WindowLeft()
        {
            if (Running(3)) return active;
            if (closedFor==0) return 0;
            return (DockOpen() ? openFor : openFor+closedFor)-clock%(openFor+closedFor);
        }
        public void CheckDelivery(Body b)
        {
            if (b.banked || state!=Playing) return;
            if (sector==Boss) {
                if (Gap(b,dock)<=106 && (b.thrown || (hook==b && Running(0)))) Bank(b);
                return;
            }
            if (sector==14 && Math.Abs(b.x-windX)<WindRadius && !Running(2)) {
                // Bounce the crate back to its entry side, including free shots.
                if (hook==b) hook=null;
                double side=b.x<windX ? -1 : 1;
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

        public void Hit()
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
        public double CurrentDepth(Body b,int edge)
        {
            double distance=edge==0 ? b.y-ArenaTop : (edge==1 ? ArenaWidth-b.x :
                (edge==2 ? ArenaBottom-b.y : b.x));
            return Math.Max(0,CurrentMargin-distance);
        }
        public double EdgeDepth(Body b)
        {
            return Math.Max(Math.Max(CurrentDepth(b,0),CurrentDepth(b,2)),
                            Math.Max(CurrentDepth(b,1),CurrentDepth(b,3)));
        }
        public void ReturnCurrent(Body b,double dt)
        {
            if (!HasCurrent()) return;
            double dx=CurrentDepth(b,3)-CurrentDepth(b,1);
            double dy=CurrentDepth(b,0)-CurrentDepth(b,2);
            double depth=Math.Max(Math.Abs(dx),Math.Abs(dy)), grace=GraceTime();
            b.exposure=Limit(b.exposure+(depth>0 ? 1 : -2)*dt,0,grace+.55);
            if (depth<=0 || b.exposure<=grace) return;
            double braking=1-Limit((b.exposure-grace)*2,0,1)*dt*7;
            b.vx*=braking; b.vy*=braking;
            double force=Limit((b.exposure-grace)/.5,0,1)*dt*(sector<PageSize ? 2350 : 2800);
            // The remaining strip was already at full spatial strength. Retain the
            // time ramp and push only on axes actually inside the current.
            if (dx!=0) b.vx+=dx>0 ? force : -force;
            if (dy!=0) b.vy+=dy>0 ? force : -force;
        }

        // Semi-implicit Euler. Cargo stays parked until first contact, then falls freely.
        public void Move(Body b, double dt, double drag, double maxSpeed)
        {
            // Null field cancels planetary pull and the wind lane. Edge currents still apply.
            for (int i=0; i<planets && !Running(2); i++) {
                Body p=worlds[i];
                double d=Math.Max(.01,Gap(b,p));
                double strength=510*GravityScale()*p.radius*p.radius/(d*d+.08*p.radius*p.radius);
                b.vx+=(p.x-b.x)/d*strength*dt;
                b.vy+=(p.y-b.y)/d*strength*dt;
            }
            if (wind!=0 && !Running(2)) {
                // Ease in over the outer 24 pixels of the visible current.
                double force=Limit((WindRadius-Math.Abs(b.x-windX))/24,0,1);
                b.vy+=wind*force*dt;
            }
            ReturnCurrent(b,dt);
            double scale=Math.Min(1/(1+drag*dt),maxSpeed/Math.Max(.001,Dist(b.vx,b.vy)));
            b.vx*=scale; b.vy*=scale;
            // Fade only outward motion into the last wisps. No wall or impact.
            if (b.vx*(b.x-640)>0) b.vx*=Limit((600-Math.Abs(b.x-640))/18,0,1);
            if (b.vy*(b.y-361)>0) b.vy*=Limit((242-Math.Abs(b.y-361))/18,0,1);
            b.x+=b.vx*dt; b.y+=b.vy*dt;
            for (int i=0; i<planets; i++) {
                Body p=worlds[i];
                double d=Math.Max(.001,Gap(b,p)), r=p.radius+b.radius;
                if (d>=r) continue;
                double nx=(b.x-p.x)/d, ny=(b.y-p.y)/d;
                b.x=p.x+r*nx; b.y=p.y+r*ny;
                double inward=Math.Min(0,b.vx*nx+b.vy*ny);
                b.vx-=inward*1.53*nx; b.vy-=inward*1.53*ny;
                if (b==tug && inward < -118) Hit();
            }
        }

        // Use the same centiseconds as the HUD and saved records. Summing the
        // 120 Hz time step can otherwise put an exact par finish just over par.
        public int Centiseconds(double seconds) { return (int)Math.Floor(seconds*100+.5); }
        public bool MeetsPar() { return Centiseconds(clock)<=par*100; }
        public void Bank(Body b)
        {
            if (state!=Playing || b.banked) return;
            bool freeShot = b.thrown && hook != b;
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
            int ticks=Math.Max(1,Centiseconds(clock));
            if (best[sector]==0 || ticks<best[sector]) best[sector]=ticks;
            int previous=TotalStars();
            stars[sector]=Math.Max(stars[sector],rating);
            gained=TotalStars()-previous;
            for (int i=previous+1;i<=previous+gained;i++) {
                string reward=Reward(i);
                if (reward!="") unlocked+=(unlocked=="" ? "" : " + ")+reward;
            }
            io.Store("time"+sector,best[sector]); io.Store("stars"+sector,stars[sector]);
            Cue("win");
        }

        public void Tick(double x, double y, bool stop)
        {
            if (state!=Playing || audioOpen) return;
            double dt=Step;
            double mag=Dist(x,y);
            if (mag>.02) underway=true;
            if (!underway) return;
            clock+=dt;
            if (active>0) {
                active=Math.Max(0,active-dt);
                if (active<.000001) { active=0; recharge=Cooldown(); }
            } else if (recharge>0) {
                recharge=Math.Max(0,recharge-dt);
                if (recharge<.000001) recharge=0;
            }
            debrisClock+=dt*(Running(3) ? .15 : 1);
            if (travel>0) dock.y=trackY+travel*Math.Sin(clock*rate);
            if (sector==Boss && rays==0) bossMotion+=dt;
            boost=Math.Max(0,boost-dt*6); brake=Math.Max(0,brake-dt*7);
            if (stop) {
                if (brake==0 && clock>=nextBrake && Dist(tug.vx,tug.vy)>60) {
                    Cue("brake");
                    nextBrake=clock+.55;
                }
                brake=1;
            }
            if (mag>.02) {
                boost=Math.Min(1,mag);
                double target=Math.Atan2(y,x);
                facing+=Math.Atan2(Math.Sin(target-facing),Math.Cos(target-facing))*.17;
                double thrust=(stop ? 555 : 846)*(ship==2 ? 1.18 : 1)*(Running(1) ? 1.65 : 1)*dt/Math.Max(1,mag);
                tug.vx+=x*thrust; tug.vy+=y*thrust;
            }
            shield=Math.Max(0,shield-dt); shake=Math.Max(0,shake-dt); pulse=Math.Max(0,pulse-dt);
            // Damped spring along the radial direction leaves transverse momentum for swings.
            if (hook!=null) {
                double d=Math.Max(.01,Gap(tug,hook)), nx=(hook.x-tug.x)/d, ny=(hook.y-tug.y)/d;
                if (d>(ship==1 ? 300 : 248) || !Clear(tug,hook)) {
                    hook=null; nextPing=clock+.65; Message("TETHER SNAPPED",Red); Cue("snap");
                } else {
                    double vel=(hook.vx-tug.vx)*nx+(hook.vy-tug.vy)*ny;
                    double impulse=Limit(54*(d-66)+10*vel,-1700,2800)*dt;
                    hook.vx-=nx*impulse; hook.vy-=ny*impulse;
                    tug.vx+=nx*impulse*.19; tug.vy+=ny*impulse*.19;
                }
            }
            double topSpeed=372*(ship==2 ? 1.18 : 1)*(Running(1) ? 1.45 : 1);
            Move(tug,dt,stop ? (ship==2 ? 14.7 : 9.8) : 1.22,topSpeed);
            double closest=10000;
            for (int i=0; i<debrisCount; i++) {
                double dx=tug.x-DebrisX(i), dy=tug.y-DebrisY(i), d=Dist(dx,dy);
                closest=Math.Min(d,closest);
                if (d<42 && shield<=0 && !Running(0)) { Hit(); tug.vx=245*dx/Math.Max(d,1); tug.vy=245*dy/Math.Max(d,1); }
            }
            if (state!=Playing) return;
            if (sector==16 && Math.Abs(tug.x-720)<25) Hit();
            if (sector==Boss) Attack();
            if (state!=Playing) return;
            // Use separate entry and exit radii to prevent chirps along the boundary.
            if (closest>155) nearDebris=false;
            if (!nearDebris && closest<122 && shield<=0 && !Running(0)) {
                nearDebris=true;
                if (clock>=nextWarning) { Cue("warning"); nextWarning=clock+1.8; }
            }
            for (int i=0; i<total; i++) {
                Body b=cargo[i];
                if (!b.free || b.banked) continue;
                Move(b,dt,hook==b ? .98 : .25,536);
                CheckDelivery(b);
            }
            // Signal only on entering unobstructed range. Do not ping repeatedly at the edge.
            bool available = state==Playing && hook==null && Nearest()!=null;
            if (available && !inRange && clock>=nextPing) {
                Cue("ready");
                nextPing=clock+1;
            }
            inRange=available;
        }

        public void Advance(double seconds, double x, double y, bool stop)
        {
            double delta=Limit(seconds,0,.1);
            age+=delta;
            if (audioOpen || state!=Playing) return;
            noticeTime=Math.Max(0,noticeTime-delta);
            delay+=delta;
            while (delay>=Step && state==Playing) { Tick(x,y,stop); delay-=Step; }
        }
    }
}
