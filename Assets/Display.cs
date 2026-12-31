using System;

namespace OrbitSalvage
{
    // The same draw list drives the Unity stage and the offline playtest.
    public sealed partial class Flight
    {
        public const string White="F4F8FF", Aqua="63F5EC", Gold="FFBE37", Red="FF677F", Violet="D3A1FF", Blue="61CAFF";
        public const string Ink="040D23", Soft="A6BCD3", Slate="152941", Dim="2D455F";
        public string hover="";
        public int focus=-1;
        public double jx=0, jy=0;
        public string Digit(int n) { return (n<10 ? "0" : "") + n; }
        public string TimeText(double n)
        {
            int ticks=(int)Math.Floor(n*100+.5);
            return Digit((int)Math.Floor(ticks/100.0))+"."+Digit(ticks%100)+"s";
        }
        public void Pic(string key, double x, double y, double w, double h, double rot=0, string color=White, double alpha=1)
        {
            if (alpha>.004 && w>0 && h>0) io.Draw(key,x+jx,y+jy,w,h,rot,color,Math.Min(1,alpha));
        }
        public void Tile(double x, double y, double w, double h, string color, double alpha=1, string id="white")
        {
            Pic(id,x,y,w,h,0,color,alpha);
        }
        public void Txt(string text, double x, double y, int size, string color=White, int font=0, int align=0)
        {
            io.Label(text,x,y,size,font,color,align);
        }
        public void Beam(double x, double y, double x2, double y2, double width, string tint, double alpha)
        {
            Pic("white",(x+x2)/2,(y+y2)/2,Dist(x2-x,y2-y),width,Math.Atan2(y2-y,x2-x),tint,alpha);
        }
        public bool Over(double x, double y, double w, double h)
        {
            return Math.Abs(pointerX-x)<w*.5 && Math.Abs(pointerY-y)<h*.5;
        }
        public bool Click()
        {
            if (hover=="") return false;
            if (focus>=0) { sector=focus; Start(sector); }
            else Action(hover);
            return true;
        }
        public void Button(string text, string command, double x, double y, double w, bool primary=false)
        {
            bool over=Over(x,y,w,57);
            if (over) hover=command;
            string bg=primary ? (over ? "FFDB79" : Gold) : (over ? "254161" : Slate);
            Tile(x,y,w+2,59,primary ? "FFE095" : (over ? Aqua : Dim),1,"panel");
            Tile(x,y,w,57,bg,1,"panel");
            Txt(text,x,y-1,21,primary ? Ink : White,0,1);
        }
        public void Mini(string text,string action,double x,double y,double w)
        {
            bool over=Over(x,y,w,38);
            if (over) hover=action;
            Tile(x,y,w+2,38,over ? Aqua : Dim,1,"key");
            Tile(x,y,w,36,Slate,1,"key");
            Txt(text,x,y,15,over ? Aqua : White,1,1);
        }
        public void Brand()
        {
            Pic("emblem",62,49,41,41,age*.11,Aqua);
            Txt("ORBIT",94,48,26,White,2); Txt("SALVAGE",190,48,26,Gold,2);
        }
        public void Menu()
        {
            Pic("cover",640,360,1280,720,0,"FFFFFF");
            for (int i=0; i<18; i++) {
                double u=2+Math.Cos(i+age*2);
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

        public void Chapter(string label, string cmd, double x, bool selected, string tint)
        {
            bool over=Over(x,146,243,52);
            if (over) hover=cmd;
            Tile(x,146,244,54,over ? White : (selected ? tint : Dim),1,"panel");
            Tile(x,146,241,51,selected ? tint : Slate,1,"panel");
            Txt(label,x,146,18,selected ? Ink : White,1,1);
        }

        public void MapPage()
        {
            Brand(); Mini("BACK","home",1178,49,106);
            bool rim=mapFirst>0;
            string accent=rim ? Violet : Aqua;
            Txt("Sector map",74,143,55);
            Chapter("01-06   CORE","core",820,!rim,Aqua);
            Chapter("07-12   OUTER RIM","outer",1084,rim,Violet);
            Txt(rim ? "Outer Rim   /   Scan cargo, ride solar currents and time your approach." :
                "Core   /   Learn to tow cargo, swing past planets and dodge patrol mines.",77,208,20,Soft);
            int earned=0;
            for (int slot=0;slot<PageSize;slot++) {
                int i=mapFirst+slot;
                earned+=stars[i];
                double x=253+(slot%3)*387, y=336+196*Math.Floor(slot/3.0);
                bool highlight=Over(x,y,358,167);
                if (highlight) { hover="select"; focus=i; }
                Tile(x,y,362,170,highlight ? Gold : Dim,1,"panel");
                Tile(x,y,359,167,highlight ? "1C3450" : "0A1931",1,"panel");
                if (rim) Pic("orbit",x+110,y-16,118,118,age*.27,Violet,.65);
                Pic("world"+(i%4),x+110,y-16,102,102);
                Txt(Digit(i+1)+"    /    PAR "+times[i]+"s",x-146,y-51,16,accent,1);
                Txt(titles[i],x-146,y-16,28);
                if (rim) {
                    string mechanic=slot==0 ? "CARGO SCAN" : (slot==1 ? "MOBILE DOCK" : (slot==2 ? "SOLAR WIND" :
                        (slot==3 ? "TIMED DOCK" : (slot==4 ? "UPDRAFT" : "FOUR CRATES"))));
                    Txt(mechanic,x-146,y+14,14,Soft,1);
                }
                for (int j=0;j<3;j++) Pic("medal",x-135+28*j,y+51,22,22,0,stars[i]>j ? Gold : Dim);
                Txt(best[i]>0 ? TimeText(best[i]*.01) : "UNFLOWN",x+144,y+51,16,Soft,1,2);
            }
            Txt(earned+" / 18 STARS",1204,209,17,Gold,1,2);
            Txt("LEFT / RIGHT   switch chapter      1-6   launch a card      STARS   deliver  /  beat par  /  keep full hull",640,666,16,Soft,1,1);
        }

        public void GuidePage()
        {
            Brand(); Mini("BACK","home",1178,49,106);
            Txt("Flight manual",86,145,56);
            Txt("Recover every gold crate and bring it into the cyan docking ring.",89,207,24,Soft);
            for (int i=0; i<4; i++) {
                int x=174+i*300;
                string art=i==0 ? "tug" : (i==1 ? "crate" : (i==2 ? "world0" : "dock"));
                int s=i==0 ? 111 : (i==1 ? 68 : 144);
                Pic(art,x+12,327,s,i==0 ? 88 : s,i==0 ? -.45 : 0);
                string head=i==0 ? "01    THRUST" : (i==1 ? "02    LINK" : (i==2 ? "03    SWING" : "04    DELIVER"));
                Txt(head,x+12,426,20,Gold,1,1);
                string first=i==0 ? "WASD or arrow keys" : (i==1 ? "Press Space in range." : (i==2 ? "Planets pull on you." : "Tow into the ring or"));
                string second=i==0 ? "Hold Shift to brake." : (i==1 ? "Press again to release." : (i==2 ? "Avoid impacts and mines." : "sling the crate inside."));
                Txt(first,x+12,468,20,White,0,1); Txt(second,x+12,497,20,Soft,0,1);
            }
            Button("Start flying", "go",640,591,245,true);
            Txt("Mouse   /   Hold left to steer     Right click to link     P pause     R restart     V audio     M mute",640,673,16,Soft,1,1);
        }

        public void ResultPage()
        {
            Brand(); Mini(muted ? "AUDIO  OFF" : "AUDIO  MIX","audio",1162,49,144);
            bool success=state==Won, paused=state==Paused;
            Txt("SECTOR "+Digit(sector+1)+"    /    "+titles[sector],640,142,21,Aqua,1,1);
            string title=success ? (sector==Count-1 ? "Outer Rim cleared" : "Cargo secured") : (paused ? "Flight paused" : "Hull breached");
            Txt(title,640,219,72,success ? Gold : (paused ? White : Red),2,1);
            if (success) {
                for (int i=0; i<3; i++) Pic("medal",565+i*75,322+(i==1 ? -9 : 0),62,62,0,i<rating ? Gold : Dim);
                Txt("Delivered "+paid+"/"+total+"     •     Hull "+lives+"/3     •     Slingshots "+shots,640,405,23,White,0,1);
                Txt(TimeText(clock)+"    /    PAR "+par+"s    /    BEST "+TimeText(best[sector]*.01),640,451,18,Soft,1,1);
            } else {
                Pic("tug",640,328+6*Math.Sin(age*2),142,114,-.22);
                Txt(paused ? "Take a breather. Your flight is on hold." : "Brake before impact. A wide arc keeps the cable clear.",640,415,22,Soft,0,1);
                Txt("CARGO "+paid+" / "+total+"      HULL "+lives+" / 3      TIME "+TimeText(clock),640,460,17,Aqua,1,1);
            }
            Button(paused ? "Resume" : (success ? (sector==Count-1 ? "Sector map" : (sector==PageSize-1 ? "Enter Outer Rim" : "Next sector")) : "Retry"),"go",640,544,285,true);
            Button(success ? "Fly again" : "Sector map",success ? "restart" : "map",511,621,232);
            Button("Main menu","home",769,621,232);
        }
        public void DrawCurrent()
        {
            double dir=wind>0 ? 1 : -1;
            Tile(windX,357,WindRadius*2,545,Blue,.085);
            for (int i=-1;i<=1;i+=2) Tile(windX+i*WindRadius,357,2,545,Blue,.35);
            for (int i=0;i<22;i++) {
                double x=windX-77+(i*79)%154;
                double y=357+dir*((clock*(105+(i%5)*37)+i*197)%494-247);
                Tile(x,y,2,12+(i%4)*10,Blue,.34);
            }
            for (int i=0;i<5;i++) {
                double y=357+dir*((clock*93+i*96)%480-240);
                double alpha=.65*(1-Math.Abs(y-357)/275);
                for (int j=-1;j<=1;j+=2) {
                    Beam(windX+j*26,y-13*dir,windX,y,4,Blue,alpha);
                    Beam(windX+j*26,y,windX,y+13*dir,4,Blue,alpha*.55);
                }
            }
            Txt(wind>0 ? "DOWNDRAFT" : "UPDRAFT",windX,wind>0 ? 105 : 609,15,Blue,1,1);
        }

        public void DrawScanner(double beat)
        {
            double x=scanner.x, y=scanner.y, r=scanner.radius;
            bool ready=hook!=null && hook.scanned;
            string tint=ready ? Aqua : Violet;
            Pic("halo",x,y,r*3.6,r*3.6,0,tint,.5+beat*.2);
            Pic("orbit",x,y,r*2.18,r*2.18,-age*.32,tint,.95);
            Pic("target",x,y,r*1.88,r*1.88,age*.38,tint,1);
            for (int i=0;i<12;i++) {
                double a=age*.32+i*Math.PI/6;
                double px=x+Math.Cos(a)*r, py=y+Math.Sin(a)*r;
                Pic("white",px,py,i%3==0 ? 14 : 7,i%3==0 ? 6 : 3,a+.785,tint,.95);
            }
            double dy=Math.Sin(age*2.4)*r*.62;
            double dx=Math.Sqrt(r*r*.55-dy*dy);
            Tile(x,y+dy,dx*2,7,tint,.16);
            Tile(x,y+dy,dx*2,1,tint,.9);
            if (Gap(tug,scanner)>45 && (hook==null || Gap(hook,scanner)>40))
                Txt(ready ? "DONE" : "SCAN",x,y,18,tint,1,1);
        }

        public void DrawDock(double beat)
        {
            bool open=DockOpen();
            string tint=open ? Aqua : Gold;
            if (travel>0) {
                for (int j=0;j<=24;j++) {
                    double y=trackY+travel*(j/12.0-1);
                    Pic("dot",dock.x,y,4,4,0,Aqua,.6);
                }
                Tile(dock.x,trackY-travel,22,3,Aqua,.8);
                Tile(dock.x,trackY+travel,22,3,Aqua,.8);
                double arrow=Math.Cos(clock*rate)>0 ? 1 : -1;
                for (int i=-1;i<=1;i+=2)
                    Beam(dock.x+i*9,dock.y+arrow*35,dock.x,dock.y+arrow*44,3,tint,1);
            }
            Pic("halo",dock.x,dock.y,256,256,0,tint,.26+beat*.1);
            Pic("dock",dock.x,dock.y,214,214,-age*.17,White,open ? 1 : .4);
            Pic("target",dock.x,dock.y,126,126,age*.55,tint,.78);
            if (closedFor>0) {
                double left=WindowLeft()/(open ? openFor : closedFor);
                for (int i=0;i<32;i++) {
                    double a=i*Math.PI/16-Math.PI*.5;
                    Pic("white",dock.x+Math.Cos(a)*92,dock.y+Math.Sin(a)*92,8,4,a,tint,i<32*left ? 1 : .18);
                }
                if (!open) {
                    Tile(dock.x,dock.y-18,69,3,Gold);
                    Tile(dock.x,dock.y+18,69,3,Gold);
                }
            }
            if (Gap(tug,dock)>50) Txt(closedFor==0 ? "DOCK" : (open ? "OPEN" : "CLOSED"),dock.x,dock.y,16,tint,1,1);
        }

        public void Arena()
        {
            double beat=.5+.5*Math.Sin(age*4);
            jx=shake*Math.Sin(age*81)*26; jy=shake*Math.Cos(age*94)*19;
            if (wind!=0) DrawCurrent();
            if (scanner!=null) DrawScanner(beat);
            for (int i=0;i<planets;i++) {
                Body w=worlds[i];
                double width=w.radius*(584.0/222);
                Pic("orbit",w.x,w.y,w.radius*3.24,w.radius*3.24,age*.032,Soft,.4);
                Pic("world"+w.skin,w.x,w.y,width,width,0,"FFFFFF");
            }
            DrawDock(beat);
            for (int i=0;i<mines;i++) {
                Body m=hazards[i];
                for (int j=0;j<18;j++) Pic("dot",m.x,m.y+m.radius*(j/8.5-1),3,3,0,Red,.6);
                Pic("mine",m.x,MineY(i),80,80,age*.63);
            }
            Body near=Nearest();
            if (hook!=null) {
                double d=Gap(hook,tug);
                string beam=d<129 ? Gold : Red;
                Beam(tug.x,tug.y,hook.x,hook.y,10,beam,.20);
                Beam(tug.x,tug.y,hook.x,hook.y,3,beam,.95);
                for(int k=0;k<4;k++){
                    double f=(age*1.33+.25*k)%1;
                    Pic("dot",hook.x+(tug.x-hook.x)*f,hook.y+(tug.y-hook.y)*f,5,5,0,White);
                }
            } else if (near!=null) {
                Pic("orbit",tug.x,tug.y,Reach*2,Reach*2,age*.1,Aqua,.45);
                Beam(tug.x,tug.y,near.x,near.y,1,Aqua,.66);
            }
            for (int i=0;i<total;i++) {
                Body b=cargo[i];
                if (b.banked) continue;
                bool target=near==b && hook==null;
                string col=b.scanned ? Aqua : (scanner!=null ? Violet : (hook==b || target ? Aqua : Gold));
                if (b.scanned) {
                    Pic("orbit",b.x,b.y,101,101,-age*.9,Aqua,.85);
                    Beam(b.x-9,b.y+31,b.x-3,b.y+37,4,Aqua,1);
                    Beam(b.x-4,b.y+37,b.x+10,b.y+24,4,Aqua,1);
                }
                double radius=76+6*beat;
                Pic("halo",b.x,b.y,109,109,0,col,.28+.16*beat);
                Pic("target",b.x,b.y,radius,radius,0,col,target ? 1 : .75);
                Pic("crate",b.x,b.y,44,44,b.free ? age*.94 : .15*Math.Sin(age+i));
                if (target && Gap(b,tug)>36) {
                    double yy=b.y<165 ? b.y+59 : b.y-59;
                    double xx=Limit(b.x,88,1192);
                    Tile(xx,yy,136,28,Ink,.95,"panel");
                    Txt("SPACE  LINK",xx,yy,16,Aqua,1,1);
                }
            }
            for (int i=1; i<=8; i++) {
                double back=.021*i;
                Pic("dot",tug.x-tug.vx*back,tug.y-tug.vy*back,10-i,10-i,0,Aqua,.45-.05*i);
            }
            double exhaust=12+boost*(45+beat*9);
            double tail=29+exhaust*.5;
            for (int i=-1;i<=1;i+=2) {
                double x=tug.x-tail*Math.Cos(facing)-i*10*Math.Sin(facing);
                double y=tug.y-tail*Math.Sin(facing)+i*10*Math.Cos(facing);
                Pic("flare",x,y,exhaust,10+boost*6,facing,White,.45+boost);
            }
            if (brake>0) Pic("target",tug.x,tug.y,94,94,-age*2,Aqua,brake);
            Pic("tug",tug.x,tug.y,73,58.4,facing,"FFFFFF",shield>0 ? .71+.29*Math.Cos(age*27) : 1);
            if (shield>0) Pic("orbit",tug.x,tug.y,88,88,age,Red);
            if (pulse>0) {
                for (int i=0;i<19;i++) {
                    double a=i*2.4, r=(1-pulse/.57)*(75+(i%3)*24);
                    Pic("dot",pulseX+Math.Cos(a)*r,pulseY+Math.Sin(a)*r,7,7,0,flashColor,pulse*2);
                }
            }
            jx=jy=0;
        }

        public void HUD()
        {
            Tile(640,42,1280,84,Ink,.93); Tile(640,84,1280,1,Dim);
            Pic("emblem",50,42,45,45,age*.14,Aqua);
            Txt("SECTOR  "+Digit(sector+1)+" / "+Count,91,26,14,Aqua,1);
            Txt(titles[sector],90,55,25);
            Txt("CARGO",350,27,14,Soft,1); Txt(paid+" / "+total,349,54,23,Gold);
            Txt("HULL",493,27,14,Soft,1);
            for (int i=0;i<3;i++) Tile(506+33*i,55,27,12,i<lives ? Aqua : Dim,1,"key");
            Txt("TIME   /   PAR "+par+"s",670,27,14,Soft,1);
            Txt(TimeText(clock),669,54,23,clock<=par ? White : Gold);
            Mini(muted ? "MUTED" : "AUDIO","audio",946,42,108);
            Mini("R  RETRY","restart",1072,42,110);
            Mini("P  PAUSE","back",1197,42,114);
            Tile(640,675,1280,90,Ink,.95); Tile(640,630,1280,1,Dim);
            string instruction=hook!=null ? "Fly through the cyan dock or release the crate into the ring." : hints[sector];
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
                int tenths=Math.Max(1,(int)Math.Floor(WindowLeft()*10+.999999));
                string wait=(DockOpen() ? "CLOSES IN " : "OPENS IN ")+(int)Math.Floor(tenths/10.0)+"."+(tenths%10)+"s";
                Txt(wait,1217,694,17,DockOpen() ? Aqua : Gold,1,2);
            } else if (scanner!=null && hook!=null) Txt(hook.scanned ? "SCAN   /   READY" : "SCAN   /   REQUIRED",1217,694,16,hook.scanned ? Aqua : Violet,1,2);
            else Txt(hook==null ? "MAGNET   /   READY" : "MAGNET   /   LINKED",1217,694,16,Aqua,1,2);
        }
        public void Render()
        {
            hover=""; focus=-1;
            if (state==Home) { Menu(); return; }
            Pic("sky",640,360,1280,720,0,"FFFFFF");
            for (int i=0; i<38; i++) {
                double u=2+1.25*Math.Sin(i*8.2+age*1.7);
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
    }
}
