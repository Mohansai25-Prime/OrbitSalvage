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
        f.Start(3);f.tug.x=f.hazards[0].x-100;f.tug.y=f.MineY(0);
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
    static void Main()
    {
        MixerChecks();
        AudioChecks();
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
        for(int i=0;i<Flight.Count;i++) {try {Fly(i);} catch(Exception e){Console.WriteLine(e.Message);errors++;}}
        Check(errors==0,"route failure");
        f.Action("mute");f=new Flight();f.Init(backend); Check(f.muted && f.best[5]!=0,"save");
        Console.WriteLine("All flight checks passed.");
    }
}
