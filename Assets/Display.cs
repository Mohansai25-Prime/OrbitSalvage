using System;

namespace OrbitSalvage
{
    // The same draw list drives the Unity stage and the offline playtest.
    public sealed partial class Flight
    {
        public const string White="F4F8FF", Aqua="63F5EC", Gold="FFBE37", Red="FF677F";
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
            Txt("01 — 06    /    ORBITAL CONTRACTS",78,673,15,Soft,1);
        }

        public void MapPage()
        {
            Brand(); Mini("BACK","home",1178,49,106);
            Txt("Sector map",74,143,55);
            Txt("Pick a contract or press 1 to 6. Earn stars for delivery, speed and a clean hull.",77,201,21,Soft);
            for (int i=0; i<Count; i++) {
                double x=253+(i%3)*387, y=336+196*Math.Floor(i/3.0);
                bool highlight=Over(x,y,358,167);
                if (highlight) { hover="select"; focus=i; }
                Tile(x,y,362,170,highlight ? Gold : Dim,1,"panel");
                Tile(x,y,359,167,highlight ? "1C3450" : "0A1931",1,"panel");
                Pic("world"+(i%4),x+108,y-16,110,110);
                Txt("0"+(i+1)+"    /    "+times[i]+"s",x-146,y-48,16,Aqua,1);
                Txt(titles[i],x-146,y-9,28);
                for (int j=0;j<3;j++) Pic("medal",x-135+28*j,y+46,22,22,0,stars[i]>j ? Gold : Dim);
                Txt(best[i]>0 ? TimeText(best[i]*.01) : "UNFLOWN",x+144,y+47,16,Soft,1,2);
            }
            Txt("1 STAR   Deliver all cargo       +1   Beat par       +1   Take no damage",640,666,16,Soft,1,1);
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
            string title=success ? (sector==5 ? "Last orbit cleared" : "Cargo secured") : (paused ? "Flight paused" : "Hull breached");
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
            Button(paused ? "Resume" : (success ? (sector==Count-1 ? "Sector map" : "Next sector") : "Retry"),"go",640,544,285,true);
            Button(success ? "Fly again" : "Sector map",success ? "restart" : "map",511,621,232);
            Button("Main menu","home",769,621,232);
        }
        public void Arena()
        {
            double beat=.5+.5*Math.Sin(age*4);
            jx=shake*Math.Sin(age*81)*26; jy=shake*Math.Cos(age*94)*19;
            for (int i=0;i<planets;i++) {
                Body w=worlds[i];
                double width=w.radius*(584.0/222);
                Pic("orbit",w.x,w.y,w.radius*3.24,w.radius*3.24,age*.032,Soft,.4);
                Pic("world"+w.skin,w.x,w.y,width,width,0,"FFFFFF");
            }
            Pic("halo",dock.x,dock.y,256,256,0,Aqua,.26+beat*.1);
            Pic("dock",dock.x,dock.y,214,214,-age*.17);
            Pic("target",dock.x,dock.y,126,126,age*.55,Aqua,.78);
            if (Gap(tug,dock)>65) Txt("DOCK",dock.x,dock.y,17,Aqua,1,1);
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
                string col=hook==b || target ? Aqua : Gold;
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
            Txt("SECTOR  "+Digit(sector+1)+" / 06",91,26,14,Aqua,1);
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
            if (hook==null && Nearest()!=null) instruction="Crate in range. Press SPACE to lock your magnetic tether.";
            Txt(noticeTime>0 ? notice : instruction,640,656,21,noticeTime>0 ? flashColor : White,0,1);
            Txt("WASD / ARROWS   thrust",63,694,16,Soft,1);
            Txt("SHIFT   brake",397,694,16,Soft,1);
            Txt(hook!=null ? "SPACE   release" : "SPACE   tether",652,694,16,Gold,1);
            Txt(hook==null ? "MAGNET   /   READY" : "MAGNET   /   LINKED",1217,694,16,Aqua,1,2);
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
