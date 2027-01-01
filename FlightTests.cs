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
        f=new Flight();f.Init(backend);f.Start(3);f.Advance(.1,1,0,false);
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
        f.Start(3);f.tug.x=f.hazards[0].x-100;f.tug.y=f.DebrisY(0);
        f.Tick(.1,0,false);f.Tick(.1,0,false);ExpectSounds("launch,warning");
        backend.records.Clear();
    }
    static void AudioChecks()
    {
        f=new Flight();f.Init(backend);f.Start(0);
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
        f.Action("mute");f.Start(0);f.Advance(.1,1,0,false);f.Toggle();
        Check(f.EngineLevel()==0,"muted engine");ExpectSounds("");
        f.Action("mute");f.Action("back");
        Check(f.EngineLevel()==0,"paused engine");ExpectSounds("click,click");
        f.Action("go");f.Bank(f.cargo[0]);
        Check(f.EngineLevel()==0,"won engine");ExpectSounds("click,dock,win");
        f.Start(0);f.cargo[0].thrown=true;f.Bank(f.cargo[0]);
        ExpectSounds("launch,sling,win");
        f.Start(0);f.lives=1;f.Hit();
        ExpectSounds("launch,hit,fail");
        backend.records.Clear();
        Console.WriteLine("Audio checks passed.");
    }
    public void Draw(string s,double x,double y,double w,double h,double a,string t,double opacity){
        Check(!double.IsNaN(x+y+w+h+a+opacity) && w>0 && h>0 && opacity<=1, "finite draw");
    }
    public void Label(string t,double x,double y,int s,int font,string col,int align){}
    static void Check(bool ok,string s) {if(!ok) throw new Exception(s);}
    static void Steer(int x,int y,int distance=35,bool grab=false)
    {
        for (int i=0;i<1440 && f.state==Flight.Playing;i++) {
            if (grab && f.Nearest()!=null) {f.Toggle(); return;}
            double dx=x-f.tug.x,dy=y-f.tug.y;
            if (!grab && f.Dist(dx,dy)<distance) return;
            // Only normal thrust and brake inputs, no changes to object positions.
            double vx=dx*4-f.tug.vx,vy=dy*4-f.tug.vy;
            f.Tick(vx/155,vy/155,false);
            if(i%24==0)f.Render();
        }
    }
    static void Fly(int i)
    {
        f.Start(i);
        int[][] routes={
          new int[]{860,310, 145,342},
          new int[]{1030,512, 1080,245, 1010,527, 615,565, 143,465},
          new int[]{787,141, 328,134, 175,208, 325,135, 675,129, 1125,350, 975,565, 594,591, 182,516, 540,586, 930,566,1125,348},
          new int[]{645,135, 1020,210, 619,134, 150,224, 213,540, 548,566, 990,530, 574,566, 209,544, 151,222},
          new int[]{1092,155, 690,184, 944,148, 1125,454, 1087,145, 571,136, 165,184, 223,501, 612,579, 905,592, 1125,454, 794,593, 185,522, 646,584, 938,588, 1125,454},
          new int[]{648,350, 140,371, 666,352, 812,141, 1135,185, 797,135, 614,343, 140,371, 648,361, 812,583, 1130,538, 824,589, 652,347, 140,371}
        };
        int[] r=routes[i];
        for(int j=0;j<r.Length && f.state==Flight.Playing;j+=2) {
            bool grab=false;
            for(int k=0;k<f.total;k++) if(!f.cargo[k].banked && !f.cargo[k].free && f.cargo[k].x==r[j] && f.cargo[k].y==r[j+1]) grab=true;
            Steer(r[j],r[j+1],f.Dist(r[j]-f.dock.x,r[j+1]-f.dock.y)<20 ? 8 : 30, grab);
        }
        f.Render();
        Console.WriteLine("Sector {0}: {1}/{2}, hull {3}, time {4}, stars {5}",i+1,f.paid,f.total,f.lives,f.TimeText(f.clock),f.rating);
        Check(f.state==Flight.Won && f.paid==f.total && f.best[i]>0, "sector cannot be cleared");
    }
    static void RimChecks()
    {
        backend.records["time5"]=3815;
        backend.records["stars5"]=2;
        f=new Flight();f.Init(backend);
        f.Action("outer");f.Render();f.Action("go");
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
        f.Start(7);double y=f.dock.y;
        f.Advance(.1,0,0,false);Check(f.dock.y==y,"clock waits for input");
        f.Advance(.1,1,0,false);Check(f.dock.y>y,"dock follows its rail");
        y=f.dock.y;
        f.Action("back");f.Advance(.1,1,0,false);Check(f.dock.y==y,"rail paused");
        f.Start(8);
        Body a=new Body(f.windX,340),b=new Body(f.windX,340);
        f.Move(a,Flight.Step,1,372);
        f.wind=0;f.Move(b,Flight.Step,1,372);
        Check(a.vy>b.vy+2,"solar wind bends path");
        f.Start(11);
        Check(f.total==4 && f.DockOpen() && f.WindowLeft()==2.5,"final challenge");
        f.clock=f.openFor;
        crate=f.cargo[1];crate.free=true;crate.scanned=true;
        crate.x=f.dock.x;crate.y=f.dock.y;
        f.CheckDelivery(crate);f.Render();
        Check(!f.DockOpen() && !crate.banked && f.paid==0,"closed dock");
        f.clock=f.openFor+f.closedFor;
        f.CheckDelivery(crate);
        Check(f.paid==1 && f.DockOpen(),"dock reopens");
        f.Start(0);
        Check(f.scanner==null && f.wind==0 && f.travel==0 && f.closedFor==0 && f.mapFirst==0,"reset hazards");
        backend.records.Clear();
        Console.WriteLine("Outer Rim rules passed.");
    }

    // Waypoints use the same steering and auto-brake as pointer input.
    // Negative commands track dynamic targets or hold position for a patrol to pass.
    const int Link=-1, Scan=-2, Dock=-3, Hold=-4;
    static void FlyRim(int sector)
    {
        int[][] routes={
            new int[]{Link,2, Scan,0, Hold,116, Dock,0,
                      625,383, 960,375, 1027,434, Link,0, 953,365, Scan,0, Hold,18, Dock,0,
                      596,370, Link,1, Hold,22, Hold,115, 652,436, Scan,0, Dock,0},
            new int[]{833,439, Link,2, 733,427, Hold,149, Hold,160, Dock,0,
                      852,486, 499,547, Link,1, 227,591, 500,559, 767,595, Dock,0,
                      928,135, 683,127, Link,0, 675,129, 933,131, Dock,0},
            new int[]{465,184, 738,226, Link,2, 545,322, 424,210, Dock,0,
                      479,211, 711,173, 785,124, Link,0, Hold,141, 794,124, 520,168, 352,222, Hold,89, Dock,0,
                      247,567, 555,574, Link,1, 502,578, 236,558, Dock,0},
            new int[]{928,474, 649,260, Link,2, Scan,0, Dock,0,
                      638,502, 390,532, Link,1, 490,534, Hold,162, Scan,0, Dock,0,
                      698,392, Hold,80, 522,140, Link,0, 559,142, Scan,0, Dock,0},
            new int[]{531,191, 677,413, Link,2, Scan,0, Hold,79, Hold,156, Dock,0,
                      486,340, 767,148, 863,137, Link,0, 862,146, Scan,0, Dock,0,
                      Hold,165, 488,353, 711,507, Link,1, 793,563, Scan,0, Dock,0},
            new int[]{836,352, Hold,80, Hold,53, Link,3, Scan,0, 885,350, Dock,0,
                      850,354, 675,348, Link,2, Scan,0, 896,354, Dock,0,
                      1126,391, 835,349, 548,165, 403,126, 310,128, Link,0, 166,356, 363,366, Scan,0, 896,352, Dock,0,
                      865,353, 650,347, 454,543, Link,1, 482,531, Scan,0, 885,350, 975,200, Dock,0}
        };
        f.Start(sector);
        int[] route=routes[sector-Flight.PageSize];
        for (int j=0;j<route.Length && f.state==Flight.Playing;j+=2) {
            int x=route[j],y=route[j+1],before=f.paid;
            Body target=x==Link ? f.cargo[y] : x==Scan ? f.scanner : x==Dock ? f.dock :
                x==Hold ? new Body(f.tug.x,f.tug.y) : new Body(x,y);
            for (int tick=0;tick<1440 && f.state==Flight.Playing;tick++) {
                if (x==Link && f.Nearest()==target) { f.Toggle();break; }
                if (x==Scan && f.hook!=null && f.hook.scanned) break;
                if (x==Dock && f.paid>before) break;
                if (x==Hold && tick>=y) break;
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
        f.Action("back");f.Start(0);f.Action("power");
        Check(f.active==0 && !f.underway,"power locked");
        f.Bank(f.cargo[0]);
        Check(f.gained==3 && f.unlocked=="Shield + Harpoon","multi-unlock");
        f.Action("hangar");f.Equip(1);f.Equip(5);f.Action("back");
        Check(f.state==Flight.Won && f.ship==1 && f.power==0,"return to result");
        f.Action("restart");f.Bank(f.cargo[0]);
        Check(f.TotalStars()==3 && f.gained==0 && f.unlocked=="","no duplicate rewards");
        f=new Flight();f.Init(backend);f.Start(0);f.tug.x=657;f.tug.y=310;f.Toggle();
        Check(f.ship==1 && f.hook!=null && f.LinkRange()==220,"saved long range");
        f=Pilot(1);f.Start(3);f.Action("power");f.Hit();f.Tick(0,0,false);
        Check(f.active>0 && f.lives==3 && f.Running(0),"shield protects hull");
        f.Action("back");f.Action("guide");f.Action("prev");f.Render();
        double left=f.active;
        f.Advance(.1,1,0,false);f.Action("power");f.Action("restart");
        Check(f.active==left && f.guidePage==2 && f.state==Flight.Guide,"guide pause");
        f.Action("back");Check(f.state==Flight.Paused,"back to pause");f.Action("go");
        f.Action("audio");f.Advance(.1,1,0,false);f.Action("power");f.Action("audio");
        Check(f.active==left,"mixer freezes ability");
        f.Start(0);f.Action("power");
        for (int i=0;i<360;i++) f.Tick(0,0,true);
        Check(f.active==0 && f.recharge==10,"cooldown starts on expiry");
        f.Action("power");Check(f.active==0,"no stacking");
        f.Action("back");f.Advance(.1,0,0,false);f.Action("back");Check(f.recharge==10,"cooldown paused");
        for (int i=0;i<1200;i++) f.Tick(0,0,true);
        Check(f.PowerStatus()=="READY","power recharges");
        f.Action("power");f.Action("restart");Check(f.active==0 && f.recharge==0,"reset power");
        f=Pilot(10);f.Start(0);f.Tick(1,0,false);double baseSpeed=f.tug.vx;
        f.Action("home");f.Action("hangar");f.Equip(2);f.Equip(5);f.Start(0);f.Tick(1,0,false);
        Check(f.tug.vx>baseSpeed*1.15,"Kestrel throttle");
        f.Start(0);f.Action("power");f.Tick(1,0,false);Check(f.tug.vx>baseSpeed*1.85,"boost");
        f=Pilot(14);f.Action("hangar");f.Equip(6);f.Start(8);f.Action("power");
        Body b=new Body(f.windX,340);
        f.Move(b,Flight.Step,1,372);Check(b.vx==0 && b.vy==0,"null field");
        f=Pilot(18);f.Action("hangar");f.Equip(3);f.Start(4);
        Check(f.armor==1,"armed");f.Hit();Check(f.armor==0 && f.lives==3,"plate consumed");
        f.shield=0;f.Hit();Check(f.lives==2,"armor once per run");
        f=Pilot(24);f.Action("hangar");f.Equip(7);f.Start(11);
        f.clock=3;Check(!f.DockOpen(),"dock closed before stasis");
        f.Action("power");f.Tick(0,0,false);
        Check(f.DockOpen() && f.debrisClock<Flight.Step*.16,"stasis");
        f=new Flight();f.Init(backend);Check(f.power==3,"power saved");
        f=Pilot(30);Check(f.Cooldown()==7 && f.NextReward()=="Prism trail at 36 stars","faster recharge");
        f=Pilot(36);Check(f.NextReward()=="All rewards unlocked","full collection");
        f.Action("hangar");f.Render();f.Start(11);f.Render();
        backend.records.Clear();backend.cues.Clear();
        Console.WriteLine("Hangar, unlocks, equipment, pause and recharge checks passed.");
    }

    static void Main()
    {
        MixerChecks();
        AudioChecks();
        RimChecks();
        HangarChecks();
        f=new Flight();f.Init(backend);f.Render();
        f.Action("map");f.Render();f.Action("guide");f.Render();f.Action("go");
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
            if (i<Flight.PageSize) Fly(i); else FlyRim(i);
            if (i==Flight.PageSize-1) {
                f.Action("go");Check(f.sector==6 && f.state==Flight.Playing,"chapter transition");
            }
        } catch(Exception e){Console.WriteLine(e.Message);errors++;}}
        Check(errors==0,"route failure");
        f.Action("go");
        Check(f.state==Flight.Map && f.mapFirst==6,"return to outer map");
        f.Action("mute");f=new Flight();f.Init(backend); Check(f.muted && f.best[5]!=0 && f.stars[11]==3,"save");
        Console.WriteLine("All flight checks passed.");
    }
}
