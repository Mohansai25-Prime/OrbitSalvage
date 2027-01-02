using System;
using System.Collections.Generic;
using OrbitSalvage;

// Standalone tests. Does not require Unity, a video display, or a sound device.
class FlightTests : IBridge
{
    static Flight f;
    static FlightTests backend = new FlightTests();
    public Dictionary<string,int> records=new Dictionary<string,int>();
    public int Read(string k) {return records.ContainsKey(k) ? records[k] : 0;}
    public void Store(string k,int v) {records[k]=v;}
    readonly List<string> cues = new List<string>();
    public void Sound(string s) { cues.Add(s); }
    static void ExpectSounds(string ids)
    {
        string actual=string.Join(",",backend.cues.ToArray());
        Check(actual==ids,"Expected "+ids+" but heard "+actual);
        backend.cues.Clear();
    }
    static void MixerChecks()
    {
        f=new Flight();f.Init(backend);StartFlight(3);f.Advance(.1,1,0,false);
        f.Action("audio");double now=f.clock;
        f.Advance(.1,1,0,false);f.Toggle();
        Check(f.clock==now && f.audioOpen && f.EngineLevel()==0,"audio must freeze flight");
        ExpectSounds("launch,click");
        f.SetVolume("music",0);f.SetVolume("sfx",100);
        Check(f.MusicGain()==0 && f.EffectsGain()==1,"music isolated");
        f.SetVolume("music",65);f.SetVolume("sfx",0);f.Cue("click");
        Check(f.MusicGain()>.64 && f.EffectsGain()==0,"effects isolated");
        f.Action("mute");Check(f.MusicGain()==0,"master muted");
        f.Action("mute");f.Action("audio");ExpectSounds("");
        f=new Flight();f.Init(backend);
        Check(f.musicLevel==65 && f.sfxLevel==0,"persist volume including zero");
        f.SetVolume("sfx",110);Check(f.sfxLevel==100,"volume clamp");
        StartFlight(3);f.tug.x=f.hazards[0].x-100;f.tug.y=f.DebrisY(0);
        f.Tick(.1,0,false);f.Tick(.1,0,false);ExpectSounds("launch,warning");
        backend.records.Clear();
    }
    static void AudioChecks()
    {
        f=new Flight();f.Init(backend);StartFlight(0);
        Check(f.EngineLevel()==0,"idle engine");
        double idlePitch=f.EnginePitch();
        f.Advance(.1,1,0,false);
        Check(f.EngineLevel()>0 && f.EnginePitch()>idlePitch,"accelerating engine");
        f.Advance(.1,0,0,true);f.Advance(.1,0,0,true);
        ExpectSounds("launch,brake");
        f.Toggle();
        f.tug.x=820;f.tug.y=310;f.tug.vx=f.tug.vy=0;
        f.Advance(.1,0,0,false);f.Advance(.1,0,0,false);
        ExpectSounds("miss,ready");
        double unloaded=f.EnginePitch();
        f.Toggle();Check(f.EnginePitch()<unloaded,"towing pitch");f.Toggle();
        f.Advance(.1,0,0,false);ExpectSounds("hook,drop");
        f.Toggle();f.tug.x=300;f.Tick(0,0,false);
        ExpectSounds("hook,snap");
        f.Action("mute");StartFlight(0);f.Advance(.1,1,0,false);f.Toggle();
        Check(f.EngineLevel()==0,"muted engine");ExpectSounds("");
        f.Action("mute");f.Action("back");
        Check(f.EngineLevel()==0,"paused engine");ExpectSounds("click,click");
        f.Action("go");f.Bank(f.cargo[0]);
        Check(f.EngineLevel()==0,"won engine");ExpectSounds("click,dock,win");
        StartFlight(0);f.cargo[0].thrown=true;f.Bank(f.cargo[0]);
        ExpectSounds("launch,sling,win");
        StartFlight(0);f.lives=1;f.Hit();
        ExpectSounds("launch,hit,fail");
        backend.records.Clear();
        Console.WriteLine("Audio checks passed.");
    }
    int currentLayers=0;
    double channelMax=0;
    int waveDots=0, crests=0;
    double surgeX=0, surgeY=0, brightest=0;
    void ResetSurges() { brightest=0;crests=0;waveDots=0; }
    public void Draw(string s,double x,double y,double w,double h,double a,string t,double opacity){
        if (s=="surge" && t=="FFF7CC") {
            crests++;
            if (opacity>brightest) { brightest=opacity; surgeX=x; surgeY=y; }
        }
        if (s=="aurora") currentLayers|=1;
        if (s=="corona") currentLayers|=2;
        if (s=="arcA" || s=="arcB" || s=="arcC") {
            currentLayers|=4;
            channelMax=Math.Max(channelMax,opacity);
        }
        if (s=="dot" && w==2.2) waveDots++;

        Check(!double.IsNaN(x+y+w+h+a+opacity) && w>0 && h>0 && opacity<=1, "finite draw");
    }
    public void Label(string t,double x,double y,int s,int font,string col,int align){}
    static void Check(bool ok,string s) {if(!ok) throw new Exception(s);}
    static void SurgeChecks()
    {
        f=Pilot(0);
        for (int level=0;level<Flight.Count;level++) {
            StartFlight(level);
            Body crate=f.cargo[0];
            double peak=f.GraceTime()-.08;
            f.tug.x=640; f.tug.y=350;
            crate.x=400; crate.y=126; crate.exposure=peak;
            backend.ResetSurges(); f.SolarFlow();
            Check(backend.crests==0,"parked cargo");
            crate.free=true; crate.banked=true;
            backend.ResetSurges(); f.SolarFlow();
            Check(backend.crests==0,"delivered cargo");
            crate.banked=false;
            for (int edge=0;edge<4;edge++) {
                double along=214;
                crate.x=f.RimX(edge,along,43); crate.y=f.RimY(edge,along,43);
                crate.exposure=peak-.4;
                backend.ResetSurges(); f.SolarFlow();
                Check(backend.crests==0,"no premature flash");
                crate.exposure=peak;
                backend.ResetSurges(); f.SolarFlow();
                Check(backend.crests==(level<2 ? 0 : 1),"single crate surge");
                if (level<2) continue;
                Check(backend.waveDots==0 && backend.brightest>.7,"surge precedes push");
                Check(edge%2==0 ? backend.surgeX==crate.x : backend.surgeY==crate.y,"local crest position");
                Check(crate.exposure==peak && f.tug.exposure==0,"render cannot change timers");
                crate.exposure=f.GraceTime()+.30;
                backend.ResetSurges(); f.SolarFlow();
                Check(backend.crests==0 && backend.waveDots>0,"surge gives way to push");
                crate.exposure=peak;
                crate.x=f.RimX(edge,along,60); crate.y=f.RimY(edge,along,60);
                backend.ResetSurges(); f.SolarFlow();
                Check(backend.crests==0,"no residual surge outside the strip");
            }
            if (level<2) continue;
            crate.x=532; crate.y=124; f.hook=crate;
            f.tug.y=130; f.tug.exposure=peak-.4;
            backend.ResetSurges(); f.SolarFlow();
            Check(backend.crests==1 && backend.surgeX==crate.x,"independent tethered cargo timer");
            f.tug.exposure=peak;
            backend.ResetSurges(); f.SolarFlow();
            Check(backend.crests==2,"simultaneous surges on one edge");
            f.hook=null; crate.x=45;
            backend.ResetSurges(); f.SolarFlow();
            Check(backend.crests==3,"both sides of a corner plus ship");
        }
        backend.records.Clear();backend.cues.Clear();
        Console.WriteLine("Local surge timing, direction and cargo independence passed.");
    }

    static void CurrentChecks()
    {
        f=Pilot(0);
        const double dt=Flight.Step;
        for(int level=2;level<Flight.Count;level++) {
            StartFlight(level);
            double grace=level<6 ? 1 : (level<12 ? .85 : .75);
            double peak=level<6 ? 2350 : 2800;
            Check(f.GraceTime()==grace,"original grace period");
            for(int edge=0;edge<4;edge++) {
                double along=edge%2==0 ? 640 : 273;
                int nx=edge==3 ? 1 : (edge==1 ? -1 : 0);
                int ny=edge==0 ? 1 : (edge==2 ? -1 : 0);
                foreach (Body body in new Body[]{f.tug,f.cargo[0]}) {
                    body.exposure=0;body.vx=body.vy=0;
                    body.x=f.RimX(edge,along,60);body.y=f.RimY(edge,along,60);
                    for(int n=0;n<200;n++) f.ReturnCurrent(body,dt);
                    Check(body.exposure==0 && body.vx==0 && body.vy==0,"no charge at 60 pixels");
                    body.x-=nx;body.y-=ny;
                    f.ReturnCurrent(body,dt);
                    Check(body.exposure==dt && body.vx==0 && body.vy==0,"safe skim at 59 pixels");
                    foreach(double t in new double[]{.125,.25,.5}) {
                        body.exposure=grace+t-dt;
                        body.vx=60;body.vy=-20;
                        f.ReturnCurrent(body,dt);
                        double brake=1-t*2*dt*7, push=peak*dt*t*2;
                        Check(Math.Abs(body.vx-(60*brake+nx*push))<1e-8 &&
                              Math.Abs(body.vy-(-20*brake+ny*push))<1e-8,"original force ramp and drag");
                    }
                    body.x+=nx*32;body.y+=ny*32;
                    double vx=body.vx,vy=body.vy,charge=body.exposure;
                    f.ReturnCurrent(body,dt);
                    Check(body.vx==vx && body.vy==vy && body.exposure<charge,"release outside glow");
                }
                backend.waveDots=0;f.SolarFlow();
                Check(backend.waveDots==0,"no wave in old trigger zone");
            }
            // At a corner only the nearby edge should contribute a push.
            f.tug.x=89;f.tug.y=130;f.tug.vx=f.tug.vy=0;
            f.tug.exposure=grace+.5;f.ReturnCurrent(f.tug,dt);
            Check(f.tug.vx==0 && f.tug.vy>0,"no sideways push away from side rim");
            f.tug.x=49;f.ReturnCurrent(f.tug,dt);
            Check(f.tug.vx>0 && f.tug.vy>0,"corner uses both inward directions");
        }
        StartFlight(2);
        f.planets=0;
        Body crate=f.cargo[0];
        crate.free=true;crate.x=640;crate.y=132;
        f.tug.x=640;f.tug.y=178;f.underway=true;
        for(int i=0;i<148;i++) f.Tick(.001,0,false);
        Check(crate.vy>0 && f.tug.exposure==0,"a nearby crate alone cannot charge the tug");
        backend.records.Clear();backend.cues.Clear();
        Console.WriteLine("Current boundaries, independent timers and force checks passed.");
    }

    static void RiftChecks()
    {
        f=Pilot(0);
        f.Action("right");f.Action("right");f.Render();
        Check(f.mapFirst==12,"Rift page");
        f.Action("go");Check(f.state==Flight.Briefing,"flight plan");f.Action("go");
        Check(f.ship==1 && f.HasPower(),"loaner equipment");
        Body b=f.cargo[0];
        f.tug.x=b.x-141;f.tug.y=b.y;Check(f.Nearest()==null,"too close");
        f.tug.x=b.x-201;Check(f.Nearest()==b,"ranged lock");
        double x=f.DebrisX(0),y=f.DebrisY(0);
        f.debrisClock=1;
        Check(x!=f.DebrisX(0) && y!=f.DebrisY(0) && f.hazards[0].spin*f.hazards[1].spin<0,"opposing orbits");
        StartFlight(13);
        b=f.cargo[0];b.x=f.scanner.x;b.y=f.scanner.y;
        f.CheckDelivery(b);Check(!b.scanned,"boost required");
        f.Action("power");f.CheckDelivery(b);Check(b.scanned,"boost scanned");
        StartFlight(14);b=f.cargo[0];f.hook=b;
        b.x=f.windX+80;f.CheckDelivery(b);
        Check(b.x>f.windX+90 && f.hook==null,"ion current releases link");
        StartFlight(15);Check(!f.DockOpen(),"locked dock");
        f.Activate();Check(f.DockOpen(),"stasis entry");
        StartFlight(16);f.tug.x=720;f.tug.y=130;f.Tick(.2,0,false);
        Check(f.lives==2,"laser damages hull");
        StartFlight(17);f.underway=true;
        for (int n=0;n<3;n++) {
            f.clock=f.nextVolley;f.Attack();f.Render();
            Check(f.rays==n+1 && !f.Firing(),"attack telegraph");
            f.Action("back");double t=f.clock;f.Advance(.1,1,0,false);
            Check(f.clock==t,"pause attack");f.Action("go");
            f.clock=f.fireAt;f.Attack();f.Render();
            Check(f.Firing() && f.armor==0,"beam fires");
            b=f.cargo[n];b.x=f.dock.x;b.y=f.dock.y;
            f.CheckDelivery(b);Check(f.paid==n,"unarmed cargo");
            b.thrown=true;f.CheckDelivery(b);f.CheckDelivery(b);
            Check(f.paid==n+1 && f.rays==0,"one plate per core");
        }
        Check(f.state==Flight.Won && f.shots==3,"boss destroyed");
        f.Action("go");Check(f.ship==0 && f.TotalStars()==3,"return loaner");
        for (int i=0;i<Flight.Count;i++) {
            StartFlight(i);
            int expected=i<2 ? 0 : (i<6 ? 1 : (i<12 ? 2 : (i<17 ? 4 : 7)));
            backend.currentLayers=0;
            backend.channelMax=0;
            f.Render();
            Check(backend.currentLayers==expected,"ambient layers in sector "+(i+1));
            if (i==17) {
                double idle=backend.channelMax;
                backend.channelMax=0;
                f.rays=1;f.SolarFlow();f.rays=0;
                Check(backend.channelMax>0 && backend.channelMax<idle,"keep targeting beams legible");
            }
            // The renderer reads the same exposure as the simulation on each side.
            for (int edge=0;edge<4;edge++) {
                double along=edge%2==0 ? 640 : 273;
                double edgeX=f.RimX(edge,along,48), edgeY=f.RimY(edge,along,48);
                f.tug.x=edgeX; f.tug.y=edgeY;
                f.tug.exposure=f.GraceTime()-.01;
                backend.waveDots=0;f.SolarFlow();
                Check(backend.waveDots==0,"no early push cue");
                f.tug.exposure=f.GraceTime()+.24;
                backend.currentLayers=0;f.SolarFlow();
                Check(backend.currentLayers==expected && (backend.waveDots>0)==(i>=2),"push on edge "+edge);
                Check(f.tug.x==edgeX && f.tug.y==edgeY && f.tug.exposure==f.GraceTime()+.24 && f.clock==0,"render leaves flight intact");
            }
            Body atEdge=new Body(640,126);
            for (int k=0;k<240;k++) f.ReturnCurrent(atEdge,Flight.Step);
            if (i<2) Check(atEdge.exposure==0 && atEdge.vy==0,"no current in training");
            else Check(atEdge.vy>0,"inward current after training");
            // Isolate the same gravity well and measure acceleration in each chapter.
            f.planets=0;f.wind=0;f.Well(640,356,80,0);
            b=new Body(800,356);
            f.Move(b,Flight.Step,0,372);
            double scale=i<6 ? .7 : (i<12 ? .8 : .85);
            Check(Math.Abs(b.vx+510*scale/4.08*Flight.Step)<1e-7,"chapter gravity");
        }
        StartFlight(2);
        for(int i=0;i<4;i++) {
            int dx=i==0 ? 1 : (i==1 ? -1 : 0), dy=i==2 ? 1 : (i==3 ? -1 : 0);
            b=new Body(640+585*dx,361+228*dy);
            f.ReturnCurrent(b,.1);Check(b.vx==0 && b.vy==0,"safe skim");
            for (int k=0;k<130;k++) f.ReturnCurrent(b,Flight.Step);
            Check(b.vx*dx+b.vy*dy<0,"flow turns inward");
        }
        f.tug.x=365;f.tug.y=120;
        bool pushedClear=false;
        for (int i=0;i<200;i++) {
            f.Tick(1,-1,false);
            if (f.tug.y>Flight.ArenaTop+Flight.CurrentMargin && f.tug.vy>0) pushedClear=true;
        }
        Check(pushedClear && f.lives==3,"current clears the rim against continued thrust without impact");
        backend.records.Clear();backend.cues.Clear();
        Console.WriteLine("Rift missions, Warden, chapter gravity and solar current checks passed.");
    }

    static void RimChecks()
    {
        backend.records["time5"]=3815;
        backend.records["stars5"]=2;
        f=new Flight();f.Init(backend);
        f.Action("outer");f.Render();f.Action("go");Ready();
        Check(f.sector==6 && f.best[5]==3815 && f.stars[5]==2,"old records and new chapter");
        Body crate=f.cargo[0];
        crate.free=true;
        crate.x=f.dock.x;crate.y=f.dock.y;
        f.CheckDelivery(crate);
        Check(!crate.banked && f.paid==0,"scanner required");
        crate.x=f.scanner.x;crate.y=f.scanner.y;
        f.CheckDelivery(crate);
        Check(crate.scanned && !f.cargo[1].scanned,"individual scans");
        crate.x=f.dock.x;crate.y=f.dock.y;
        f.CheckDelivery(crate);
        Check(f.paid==1 && crate.banked,"scan survives transit");
        f.Action("restart");
        Check(f.paid==0 && !f.cargo[0].scanned,"fresh manifest");
        StartFlight(7);double y=f.dock.y;
        f.Advance(.1,0,0,false);Check(f.dock.y==y,"clock waits for input");
        f.Advance(.1,1,0,false);Check(f.dock.y>y,"dock follows its rail");
        y=f.dock.y;
        f.Action("back");f.Advance(.1,1,0,false);Check(f.dock.y==y,"rail paused");
        StartFlight(8);
        Body a=new Body(f.windX,340),b=new Body(f.windX,340);
        f.Move(a,Flight.Step,1,372);
        f.wind=0;f.Move(b,Flight.Step,1,372);
        Check(a.vy>b.vy+2,"solar wind bends path");
        StartFlight(11);
        Check(f.total==4 && f.DockOpen() && f.WindowLeft()==2.5,"final challenge");
        f.clock=f.openFor;
        crate=f.cargo[1];crate.free=true;crate.scanned=true;
        crate.x=f.dock.x;crate.y=f.dock.y;
        f.CheckDelivery(crate);f.Render();
        Check(!f.DockOpen() && !crate.banked && f.paid==0,"closed dock");
        f.clock=f.openFor+f.closedFor;
        f.CheckDelivery(crate);
        Check(f.paid==1 && f.DockOpen(),"dock reopens");
        StartFlight(0);
        Check(f.scanner==null && f.wind==0 && f.travel==0 && f.closedFor==0 && f.mapFirst==0,"reset hazards");
        backend.records.Clear();
        Console.WriteLine("Outer Rim rules passed.");
    }

    // Waypoints use the same steering and auto-brake as pointer input.
    // Negative commands track dynamic targets or hold position for a patrol to pass.
    const int Link=-1, Scan=-2, Dock=-3, Hold=-4, Power=-5, Recharge=-6, Release=-7;
    static void Fly(int sector)
    {
        int[][] routes={
            // 1
            new int[]{Link,0, Dock,0},
            // 2
            new int[]{671,554, Link,0, 935,345, 675,560, Dock,0},
            // 3
            new int[]{758,340, 550,374, Link,0, 521,379, 746,332, Dock,0, 769,350, 477,388,
                      Link,1, 521,395, 753,340, Dock,0},
            // 4
            new int[]{589,184, Link,0, 623,185, Dock,0, 268,497, 577,550, Hold,146, Link,1,
                      Hold,69, 490,595, 252,492, Dock,0},
            // 5
            new int[]{1025,522, 945,220, Link,2, 948,205, 814,300, Dock,0, 901,231, 676,320,
                      454,460, 406,589, Link,0, 251,411, 500,481, Hold,127, 731,305, 1065,196,
                      Dock,0, 830,128, 999,143, 660,347, 439,473, Link,1, 457,474, 567,591,
                      Hold,165, 732,311, 939,278, Dock,0},
            // 6
            new int[]{Link,2, Dock,0, 666,352, 862,190, Hold,45, Link,0, 857,171, 620,343,
                      Hold,79, Dock,0, 657,435, 887,546, Link,1, 873,541, 652,347, Dock,0},
            // 7
            new int[]{Link,2, Scan,0, Hold,116, Dock,0, 625,383, 960,375, 1027,434, Link,0,
                      953,365, Scan,0, Hold,18, Dock,0, 596,370, Link,1, Hold,22, Hold,115,
                      652,436, Scan,0, Dock,0},
            // 8
            new int[]{833,439, Link,2, 733,427, Hold,149, Hold,160, Dock,0, 852,486, 499,547,
                      Link,1, Hold,136, 350,595, 500,559, 590,277, 767,595, Dock,0, 928,135,
                      Hold,186, 1032,516, 559,162, Link,0, 737,125, 857,165, 813,420, 899,148,
                      Dock,0},
            // 9
            new int[]{465,184, 738,226, Link,2, 545,322, 424,210, Dock,0, 313,256, 711,173,
                      706,125, 703,125, 795,173, Hold,39, Hold,113, Hold,164, Hold,116, Hold,114,
                      Hold,51, 947,128, Link,0, Hold,135, Hold,141, Hold,31, Hold,163, 869,477,
                      794,124, 591,229, 520,168, 352,222, Hold,156, Hold,89, Hold,128, Hold,14,
                      Dock,0, 247,567, 651,405, 555,574, Link,1, 549,505, 382,521, Hold,19,
                      Hold,55, 498,223, 502,578, 208,530, Dock,0},
            // 10
            new int[]{928,474, 649,260, Link,2, Scan,0, Dock,0, 638,502, 390,532, Link,1,
                      490,534, Hold,36, Hold,162, Scan,0, Hold,153, Dock,0, 698,392, Hold,80,
                      522,140, Hold,57, Link,0, 559,142, Scan,0, Dock,0},
            // 11
            new int[]{531,191, 677,413, Link,2, Scan,0, Hold,79, Hold,156, Dock,0, 486,340,
                      874,125, 863,137, Hold,20, Link,0, 1010,243, 865,128, 887,284, Scan,0,
                      365,285, Dock,0, Hold,165, 488,353, 799,595, Link,1, 958,465, 793,563,
                      Scan,0, Dock,0},
            // 12
            new int[]{836,352, Hold,80, Hold,53, Link,3, Scan,0, 885,350, Dock,0, 850,354,
                      675,348, Link,2, Scan,0, 896,354, Dock,0, 1126,391, 835,349, 438,190,
                      403,126, 406,125, Hold,37, Hold,65, Link,0, Hold,35, 210,195, 275,177,
                      Scan,0, 637,506, 896,352, Hold,113, Hold,95, Dock,0, Hold,118, 865,353,
                      650,347, 423,484, Link,1, Hold,70, 482,531, 766,591, Scan,0, Hold,70,
                      885,350, 975,200, Dock,0},
            // 13
            new int[]{370,484, Link,2, Power,0, 382,483, Dock,0, 367,140, 738,293, Link,0,
                      761,205, 378,128, 395,180, Dock,0, Hold,91, 356,423, Hold,122, 707,575,
                      Link,1, Power,0, 754,347, 712,593, 329,520, Dock,0},
            // 14
            new int[]{931,331, Link,2, Power,0, Hold,110, Hold,22, Scan,0, Dock,0, 775,360,
                      586,190, 452,121, Link,0, 307,185, 165,474, 474,585, 518,206, 617,252,
                      Hold,55, Power,0, Scan,0, Dock,0, 965,275, 743,357, 525,530, Link,1,
                      489,518, Power,0, Scan,0, Hold,73, Dock,0},
            // 15
            new int[]{456,125, Hold,92, Link,2, Power,0, 497,277, Hold,145, Dock,0, 277,128,
                      407,215, 668,125, 627,151, Hold,108, 812,566, 868,591, 906,532, Hold,31,
                      Hold,111, Link,0, 1083,125, Hold,163, Hold,129, Power,0, 910,498, 444,125,
                      337,125, Hold,20, Dock,0, 216,584, 184,595, 214,432, 309,318, 200,270,
                      727,212, 724,455, Hold,90, Link,1, 913,591, 757,422, Hold,15, Power,0,
                      381,589, Hold,13, Dock,0},
            // 16
            new int[]{778,362, Link,2, Scan,0, Power,0, 999,570, Dock,0, 1021,545, 742,360,
                      544,148, Hold,182, Link,0, 473,209, Scan,0, Power,0, Dock,0, 1100,508,
                      641,323, Hold,79, Hold,12, Hold,98, 600,595, 389,585, Link,1, Hold,114,
                      297,256, 273,595, 242,314, Scan,0, Power,0, Dock,0},
            // 17
            new int[]{501,369, Power,0, Link,2, Scan,0, Dock,0, 219,322, 564,352, 690,295,
                      Hold,137, Power,0, 916,302, Link,0, 733,271, Scan,0, Hold,57, 591,390,
                      Dock,0, 367,468, 409,591, 578,354, 676,356, Power,0, 896,355, Link,1,
                      Hold,21, 875,353, Scan,0, Dock,0},
            // 18
            new int[]{Link,0, 644,339, Power,0, Dock,0, 678,330, 348,354, Link,1, 391,360,
                      653,341, 893,362, Release,0, 897,419, Dock,0, 724,323, 424,444, Link,2,
                      446,375, Hold,86, 682,345, Power,0, Dock,0}
        };
        StartFlight(sector);
        int[] route=routes[sector];
        for (int j=0;j<route.Length && f.state==Flight.Playing;j+=2) {
            int x=route[j],y=route[j+1],before=f.paid;
            if (x==Power) { f.Action("power"); continue; }
            if (x==Release) { f.Toggle(); continue; }
            Body target=x==Link ? f.cargo[y] : x==Scan ? f.scanner : x==Dock ? f.dock :
                (x==Hold || x==Recharge) ? new Body(f.tug.x,f.tug.y) : new Body(x,y);
            for (int tick=0;tick<1440 && f.state==Flight.Playing;tick++) {
                if (x==Link && f.Nearest()==target) { f.Toggle();break; }
                if (x==Scan && f.hook!=null && f.hook.scanned) break;
                if (x==Dock && f.paid>before) break;
                if (x==Hold && tick>=y || x==Recharge && f.PowerStatus()=="READY") break;
                double dx=target.x-f.tug.x,dy=target.y-f.tug.y,d=f.Dist(dx,dy);
                if (x>=0 && d<30) break;
                f.Tick((4*dx-f.tug.vx)/155,(4*dy-f.tug.vy)/155,d<15);
                if (tick%24==0) f.Render();
                Check(f.lives==3 && tick<1439,"Sector "+(sector+1)+" blocked at waypoint "+j/2);
            }
        }
        f.Render();
        Console.WriteLine("Sector {0}: {1}/{2}, hull {3}, time {4}, stars {5}",sector+1,f.paid,f.total,f.lives,f.TimeText(f.clock),f.rating);
        Check(f.state==Flight.Won && f.rating==3 && f.best[sector]>0,"three-star route");
    }

    static Flight Pilot(int stars)
    {
        backend.records.Clear();
        for (int i=0;i<Flight.Count;i++) backend.records["stars"+i]=Math.Max(0,Math.Min(3,stars-3*i));
        var pilot=new Flight();pilot.Init(backend);
        Check(pilot.TotalStars()==stars,"career total");
        return pilot;
    }
    static void HangarChecks()
    {
        f=Pilot(0);f.Action("hangar");f.Equip(1);f.Equip(6);f.Render();
        Check(f.ship==0 && !f.HasPower(),"fresh profile and locked equipment");
        f.Action("back");StartFlight(0);f.Action("power");
        Check(f.active==0 && !f.underway,"power locked");
        f.Bank(f.cargo[0]);
        Check(f.gained==3 && f.unlocked=="Shield + Harpoon","multi-unlock");
        f.Action("hangar");f.Equip(1);f.Equip(5);f.Action("back");
        Check(f.state==Flight.Won && f.ship==1 && f.power==0,"return to result");
        f.Action("restart");f.Bank(f.cargo[0]);
        Check(f.TotalStars()==3 && f.gained==0 && f.unlocked=="","no duplicate rewards");
        f=new Flight();f.Init(backend);StartFlight(0);f.tug.x=657;f.tug.y=310;f.Toggle();
        Check(f.ship==1 && f.hook!=null && f.LinkRange()==220,"saved long range");
        f=Pilot(1);StartFlight(3);f.Action("power");f.Hit();f.Tick(0,0,false);
        Check(f.active>0 && f.lives==3 && f.Running(0),"shield protects hull");
        f.Action("back");f.Action("guide");f.Action("prev");f.Render();
        double left=f.active;
        f.Advance(.1,1,0,false);f.Action("power");f.Action("restart");
        Check(f.active==left && f.guidePage==2 && f.state==Flight.Guide,"guide pause");
        f.Action("back");Check(f.state==Flight.Paused,"back to pause");f.Action("go");
        f.Action("audio");f.Advance(.1,1,0,false);f.Action("power");f.Action("audio");
        Check(f.active==left,"mixer freezes ability");
        StartFlight(0);f.Action("power");
        for (int i=0;i<360;i++) f.Tick(0,0,true);
        Check(f.active==0 && f.recharge==10,"cooldown starts on expiry");
        f.Action("power");Check(f.active==0,"no stacking");
        f.Action("back");f.Advance(.1,0,0,false);f.Action("back");Check(f.recharge==10,"cooldown paused");
        for (int i=0;i<1200;i++) f.Tick(0,0,true);
        Check(f.PowerStatus()=="READY","power recharges");
        f.Action("power");f.Action("restart");Check(f.active==0 && f.recharge==0,"reset power");
        f=Pilot(10);StartFlight(0);f.Tick(1,0,false);double baseSpeed=f.tug.vx;
        f.Action("home");f.Action("hangar");f.Equip(2);f.Equip(5);StartFlight(0);f.Tick(1,0,false);
        Check(f.tug.vx>baseSpeed*1.15,"Kestrel throttle");
        StartFlight(0);f.Action("power");f.Tick(1,0,false);Check(f.tug.vx>baseSpeed*1.85,"boost");
        f=Pilot(14);f.Action("hangar");f.Equip(6);StartFlight(8);f.Action("power");
        Body b=new Body(f.windX,340);
        f.Move(b,Flight.Step,1,372);Check(b.vx==0 && b.vy==0,"null field");
        f=Pilot(18);f.Action("hangar");f.Equip(3);StartFlight(4);
        Check(f.armor==1,"armed");f.Hit();Check(f.armor==0 && f.lives==3,"plate consumed");
        f.shield=0;f.Hit();Check(f.lives==2,"armor once per run");
        f=Pilot(24);f.Action("hangar");f.Equip(7);StartFlight(11);
        f.clock=3;Check(!f.DockOpen(),"dock closed before stasis");
        f.Action("power");f.Tick(0,0,false);
        Check(f.DockOpen() && f.debrisClock<Flight.Step*.16,"stasis");
        f=new Flight();f.Init(backend);Check(f.power==3,"power saved");
        f=Pilot(30);Check(f.Cooldown()==7 && f.NextReward()=="Prism trail at 36 stars","faster recharge");
        f=Pilot(36);Check(f.NextReward()=="All rewards unlocked","full collection");
        f.Action("hangar");f.Render();StartFlight(11);f.Render();
        backend.records.Clear();backend.cues.Clear();
        Console.WriteLine("Hangar, unlocks, equipment, pause and recharge checks passed.");
    }

    static void Ready()
    {
        if (f.state==Flight.Briefing) { f.Render();f.Action("go"); }
        Check(f.state==Flight.Playing,"launch");
    }
    static void StartFlight(int sector) { f.Start(sector);Ready(); }
    static void TutorialChecks()
    {
        f=Pilot(0);
        var keys=new HashSet<string>();
        for (int i=0;i<Flight.Count;i++) {
            f.Start(i);
            if (i==5 || i==11) {
                Check(f.state==Flight.Playing && !f.HasLesson(),"combined skills");
                continue;
            }
            Check(f.state==Flight.Briefing && !f.hideTip && !f.reviewing,"show new mechanic");
            Check(keys.Add(f.TipKey(i)) && f.HasLesson() && f.tipTitle[i]!="" && f.tipLine3[i]!="","unique tutorial");
            double x=f.tug.x;
            f.Advance(.1,1,0,false);f.Tick(1,0,false);f.Action("restart");f.Action("power");f.Render();
            Check(f.clock==0 && f.tug.x==x && !f.underway && f.state==Flight.Briefing,"frozen while reading");
            Ready();f.Action("restart");
            Check(f.state==Flight.Playing,"retry skips tutorial");
            f.Start(i);Check(f.state==Flight.Briefing,"show again on a new visit");
        }
        f.Start(0);f.pointerX=386;f.pointerY=553;f.Render();
        Check(f.Click() && f.hideTip,"toggle with pointer");
        f.Action("back");
        Check(f.state==Flight.Map && !backend.records.ContainsKey(f.TipKey(0)),"cancel without saving");
        f.Start(0);Check(!f.hideTip,"discard pending change");
        f.Action("hideTip");f.Action("go");
        f=new Flight();f.Init(backend);f.Start(0);
        Check(f.state==Flight.Playing,"remember hidden tutorial");
        f.Advance(.1,1,0,false);double time=f.clock;
        f.Action("back");f.Action("lesson");
        Check(f.state==Flight.Briefing && f.reviewing && f.hideTip,"review from pause");
        f.Action("hideTip");f.Action("go");
        Check(f.state==Flight.Paused && f.clock==time,"review returns to pause");
        f=new Flight();f.Init(backend);f.Start(0);
        Check(f.state==Flight.Briefing && !f.hideTip,"show again after restoring");
        f.Action("hideTip");f.Action("go");f.Start(1);
        Check(f.state==Flight.Briefing && !f.hideTip,"independent preferences");
        f.Start(14);f.Action("hideTip");f.Action("go");f.Start(14);
        Check(f.state==Flight.Playing,"hidden Rift tutorial");
        f.Action("back");f.Action("lesson");Check(f.CanSwap(),"change ship before moving");
        f.Action("swap");f.Action("go");f.Action("go");f.Advance(.1,1,0,false);
        f.Action("back");f.Action("lesson");Check(!f.CanSwap(),"equipment locked during flight");
        backend.records.Clear();backend.cues.Clear();
        Console.WriteLine("Tutorial timing, choices and replay passed.");
    }

    static void ReleaseChecks()
    {
        f=Pilot(0);
        foreach (string chapter in new string[]{"outer","rift","core"}) {
            f.Action(chapter);
            int expected=f.mapFirst;
            f.Action("guide");f.Action("go");Ready();
            Check(f.sector==expected,"manual launches the selected chapter");
            f.Action("back");f.Action("map");
        }
        StartFlight(9);f.Action("back");f.Action("map");f.Action("guide");f.Action("go");Ready();
        Check(f.sector==9,"manual preserves current sector in chapter");

        StartFlight(17);
        f.Action("back");f.Action("lesson");f.Action("swap");
        Check(f.ship==0,"preview Scout");
        f.Action("back");
        Check(f.state==Flight.Paused && f.ship==3 && f.rig==3 && f.armor==1,"cancel restores Titan and armor");
        f.Action("lesson");f.Action("swap");f.Action("go");
        Check(f.ship==0 && f.armor==0,"Done applies ship");
        f.Action("go");f.Action("restart");
        Check(f.ship==0 && f.armor==0,"retry keeps chosen ship");

        // Accumulate real fixed steps, including the sector 12 tie at 69 seconds.
        for (int level=0;level<Flight.Count;level++) {
            StartFlight(level);
            for (int i=0;i<f.par*120;i++) f.clock+=Flight.Step;
            Check(f.MeetsPar(),"par tie");
            f.clock+=Flight.Step;
            Check(!f.MeetsPar(),"one tick over par");
            if (level!=11) continue;
            f.clock-=Flight.Step;
            for (int i=0;i<f.total;i++) f.Bank(f.cargo[i]);
            Check(f.rating==3 && f.best[11]==6900,"69.00s gets the par star");
            f.Bank(f.cargo[0]);
            Check(f.paid==f.total,"ignore repeated delivery after win");
        }
        backend.records.Clear();backend.cues.Clear();
        Console.WriteLine("Chapter navigation, ship previews and exact par checks passed.");
    }

    static void Main()
    {
        TutorialChecks();
        MixerChecks();
        AudioChecks();
        RimChecks();
        HangarChecks();
        ReleaseChecks();
        CurrentChecks();
        SurgeChecks();
        RiftChecks();
        f=new Flight();f.Init(backend);f.Render();
        f.Action("map");f.Render();f.Action("guide");f.Render();f.Action("go");Ready();
        f.Toggle(); Check(f.hook==null,"out of range");f.Advance(.1,1,0,false);
        f.Action("back");f.Render(); double x=f.tug.x; f.Advance(.1,-1,1,false);
        Check(f.tug.x==x && f.state==Flight.Paused,"pause");f.Action("back");
        f.Hit();f.Hit();Check(f.lives==2,"protection");f.shield=0;f.Hit();f.shield=0;f.Hit();f.Render();
        Check(f.state==Flight.Lost,"death"); f.Action("restart");
        Check(f.lives==3 && f.clock==0 && f.hook==null && f.paid==0,"retry");
        Check(!f.Clear(new Body(500,499),new Body(751,499)),"planet blocks link");
        f.tug.x=817;f.tug.y=298;f.Toggle(); Check(f.hook==f.cargo[0],"grab"); f.Toggle();
        Check(f.hook==null && f.cargo[0].free,"release");
        f.cargo[0].x=250;f.cargo[0].y=341;f.cargo[0].vx=-195;
        f.Advance(.1,0,0,false);f.Advance(.1,0,0,false);
        Check(f.shots==1 && f.state==Flight.Won,"free delivery");backend.records.Clear();
        f=new Flight();f.Init(backend);
        int errors=0;
        for(int i=0;i<Flight.Count;i++) {try {
            Fly(i);
            if (i==11) {
                f.Action("go");Check(f.sector==12 && f.state==Flight.Briefing,"enter the Rift");
            }
            if (i==Flight.PageSize-1) {
                f.Action("go");Check(f.state==Flight.Briefing,"scanner tutorial");Ready();Check(f.sector==6 && f.state==Flight.Playing,"chapter transition");
            }
        } catch(Exception e){Console.WriteLine(e.Message);errors++;}}
        Check(errors==0,"route failure");
        f.Action("go");
        Check(f.state==Flight.Map && f.mapFirst==12 && f.TotalStars()==54,"Rift map and full career");
        f.Action("mute");f=new Flight();f.Init(backend); Check(f.muted && f.best[5]!=0 && f.stars[11]==3 && f.stars[17]==3,"save");
        Console.WriteLine("All flight checks passed.");
    }
}
