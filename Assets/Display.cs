using System;

namespace OrbitSalvage
{
    // The same draw list drives the Unity stage and the offline playtest.
    public sealed partial class Flight
    {
        public const string White="F4F8FF", Aqua="63F5EC", Gold="FFBE37", Red="FF677F", Violet="D3A1FF", Blue="61CAFF";
        public const string Ink="040D23", Soft="A6BCD3", Slate="152941", Dim="2D455F";
        public string hover="";
        public int focus=-1, selection=-1;
        public double jx=0, jy=0;
        public string Digit(int n) { return (n<10 ? "0" : "") + n; }
        public string TimeText(double n)
        {
            int ticks=Centiseconds(n);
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
            if (selection>=0) Equip(selection);
            else if (focus>=0) { sector=focus; Start(sector); }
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
            bool bay=Over(210,660,266,48);
            if (bay) hover="hangar";
            Tile(210,660,268,50,bay ? White : "497484",1,"panel");
            Tile(210,660,265,47,bay ? "22506A" : "102F42",1,"panel");
            Txt("H   HANGAR",99,660,18,Aqua,1);
            Pic("medal",239,660,20,20,0,Gold);
            Txt(TotalStars()+"/54",257,660,17,Gold,1);
            bool rift=Over(451,660,179,48);
            if (rift) hover="rift";
            Tile(451,660,181,50,rift ? White : "DA7E55",1,"panel");
            Tile(451,660,178,47,rift ? "783C3E" : "402337",1,"panel");
            Pic("warden",392,660,43,43,age*.3);
            Txt("THE RIFT",420,660,18,"FFCF89",1);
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
            Mini("H   HANGAR","hangar",993,49,190);
            bool rim=mapFirst==PageSize, rift=mapFirst==Rift;
            string accent=rift ? Gold : (rim ? Violet : Aqua);
            Txt("Sector map",74,143,55);
            Chapter("01-06   CORE","core",556,mapFirst==0,Aqua);
            Chapter("07-12   OUTER RIM","outer",820,rim,Violet);
            Chapter("13-18   THE RIFT","rift",1084,rift,Gold);
            Txt(rift ? "The Rift   /   Choose a ship, master each power and defeat the Warden." : (rim ? "Outer Rim   /   Scan cargo, ride solar currents and time your approach." :
                "Core   /   Learn to tow cargo, swing past planets and dodge drifting debris."),77,208,20,Soft);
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

        public string PowerColor(int i) { return i==0 ? Aqua : (i==1 ? Gold : (i==2 ? Violet : Blue)); }
        public string ShipColor(int i) { return i==0 ? Gold : (i==1 ? Aqua : (i==2 ? Violet : "FFA542")); }
        public void ShipArt(int i,double x,double y,double size,double angle,double alpha=1)
        {
            double aspect=i==0 ? .8 : (i==2 ? .65 : .51);
            Pic(i==0 ? "tug" : "rig"+i,x,y,size,size*aspect,angle,"FFFFFF",alpha);
        }
        public void PowerIcon(int kind,double x,double y,double r)
        {
            string c=PowerColor(kind);
            Pic("halo",x,y,r*4.5,r*4.5,0,c,.52);
            Pic("target",x,y,2.6*r,2.6*r,age*.39,c,.6);
            if (kind==0) {
                for (int s=-1;s<=1;s+=2) {
                    Beam(x,y-r,x+s*r*.83,y-r*.66,r*.145,c,1);
                    Beam(x+s*r*.83,y-r*.68,x+s*r*.68,y+r*.33,r*.145,c,1);
                    Beam(x+s*r*.69,y+r*.32,x,y+r,r*.145,c,1);
                }
                Beam(x,y-r*.64,x,y+r*.61,r*.15,White,1);
            } else if (kind==1) {
                for (int j=-1;j<=1;j+=2) {
                    double u=x+j*r*.37;
                    Beam(u-r*.33,y-r*.74,u+r*.25,y,r*.24,c,1);
                    Beam(u-r*.33,y+r*.74,u+r*.25,y,r*.24,c,1);
                }
            } else if (kind==2) {
                Pic("emblem",x,y,r*2.05,r*2.05,-age*.25,c);
                Beam(x-r*.76,y+r*.8,x+r*.76,y-r*.8,r*.15,White,1);
            } else {
                for (int j=-1;j<=1;j+=2) {
                    Tile(x,y+j*r*.82,r*1.44,r*.15,c);
                    Beam(x-r*.62,y+j*r*.8,x+r*.62,y-j*r*.8,r*.16,c,1);
                }
                Tile(x,y+r*.53,r*.56,r*.12,White);
            }
        }
        public void HazardArt(int kind,double x,double y,double size,double angle,bool close)
        {
            string tint=kind==0 ? "FF9F49" : (kind==1 ? Blue : (kind==2 ? Gold : Violet));
            Pic("halo",x,y,size*1.72,size*1.72,0,tint,.5);
            Pic("debris"+kind,x,y,size,size,angle,"FFFFFF");
            if (close) {
                double p=1.22+.07*Math.Cos(age*12);
                Pic("target",x,y,size*p,size*p,age*.45,Gold);
            }
        }
        public void HangarPage()
        {
            Brand();
            Mini("F  HOW TO FLY","guide",953,49,177);
            Mini("DONE","back",1150,49,134);
            int score=TotalStars();
            Txt("Hangar",68,126,50);
            Pic("medal",942,116,33,33,0,Gold);
            Txt(score+" / 54 STARS",975,116,24,Gold,1);
            Txt("Pick one ship and one power. Equipping gear costs no stars.",288,130,20,Soft);
            Txt("01   /   SHIP",71,184,16,Aqua,1);
            Txt("02   /   POWER",71,422,16,Aqua,1);
            Txt("E  OR  TAP   /   "+Cooldown()+"s RECHARGE",1205,422,16,Soft,1,2);
            Txt(NextReward(),1205,184,17,Gold,0,2);
            for (int slot=0;slot<8;slot++) {
                bool rig=slot<4;
                int i=slot%4, need=rig ? shipCost[i] : powerCost[i];
                double x=203+291*i, y=rig ? 301 : 539;
                bool locked=need>score, installed=!locked && (rig ? ship==i : power==i);
                bool over=Over(x,y,272,188);
                if (over) { hover="equip"; selection=slot; }
                string accent=rig ? ShipColor(i) : PowerColor(i);
                Tile(x,y,276,193,over ? White : (installed ? accent : Dim),1,"panel");
                Tile(x,y,272,189,installed ? "112D41" : (over ? "152745" : "09182D"),1,"panel");
                Txt(""+(slot+1),x-112,y-66,17,Soft,1);
                if (locked) {
                    Pic("medal",x+65,y-66,18,18,0,Gold);
                    Txt(""+need,x+109,y-66,17,Gold,1,2);
                } else Txt(installed ? "FITTED" : "EQUIP",x+111,y-66,15,installed ? accent : Soft,1,2);
                if (rig) {
                    Pic("halo",x,y-39,196,112,0,accent,.45);
                    ShipArt(i,x,y-39+(over ? Math.Sin(age*3)*2 : 0),i==0 ? 85 : (i==2 ? 106 : 124),-.10);
                } else PowerIcon(i,x,y-39,29);
                string first=rig ? (i==0 ? "Balanced handling." : (i==1 ? "Extend tether reach" : (i==2 ? "Fly 18% faster with" : "Armor absorbs the"))) :
                    (i==0 ? "Block impacts and pass" : (i==1 ? "65% more thrust and" : (i==2 ? "Cancel wind and gravity" : "Slow debris and keep")));
                string second=rig ? (i==0 ? "Your original tug." : (i==1 ? "by 35%." : (i==2 ? "stronger brakes." : "first hit each flight."))) :
                    (i==0 ? "through debris for 3s." : (i==1 ? "45% more speed for 3s." : (i==2 ? "for 5s. Avoid impacts." : "the dock open for 4s.")));
                Txt(rig ? ships[i] : powers[i],x,y+13,24,installed ? accent : White,0,1);
                Txt(first,x,y+44,18,Soft,0,1);
                Txt(second,x,y+68,18,Soft,0,1);
            }
            string foot="30 STARS   7s recharge     /     36 STARS   Prism trail";
            if (selection>=0) {
                int required=selection<4 ? shipCost[selection] : powerCost[selection-4];
                if (required>score) foot= "Earn "+(required-score)+((required-score)==1 ? " more star" : " more stars")+" to unlock "+(selection<4 ? ships[selection] : powers[selection-4])+".";
            }
            Txt(foot,640,679,17,Soft,1,1);
        }

        public void GuideCard(int n,string title,string first,string second,string third)
        {
            double x=n%2==0 ? 349 : 931, y=n<2 ? 300 : 485;
            Tile(x,y,563,166,Dim,1,"panel");
            Tile(x,y,560,163,"091A30",1,"panel");
            double a=x-201, b=x-125;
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
                    Pic("dot",a+61*Math.Cos(age),y+61*Math.Sin(age),9,9,0,Gold);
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
                    Tile(a,y+Math.Sin(age*2)*26,74,2,Violet);
                    Txt("SCAN",a,y,16,Violet,1,1);
                }
                if (n==2) {
                    Pic("halo",a,y,136,185,0,Blue,.43);
                    for (int k=-1;k<=1;k+=2)
                        Pic("filament",a+k*37,y+7*Math.Cos(age*2+k),174,46,Math.PI*k*.5,Blue,1);
                    for (int k=0;k<3;k++) {
                        double yy=y-42+(k*28+age*36)%84;
                        Beam(a-21,yy,a,yy+12,4,Blue,.85);
                        Beam(a+21,yy,a,yy+12,4,Blue,.85);
                    }
                }
                if (n==3) {
                    double cy=y+Math.Sin(age*1.3)*19;
                    Pic("dock",a,cy,116,116,-age*.25);
                    Txt("OPEN",a,cy,14,Aqua,1,1);
                }
            } else {
                if (n==0) {
                    for (int j=-1;j<=1;j++) Pic("medal",a+j*37,y+Math.Abs(j)*12,39,39,0,Gold);
                } else if (n==1) ShipArt(1,a,y,120,-.4);
                else if (n==2) PowerIcon(power,a,y,39);
                else {
                    for (int j=0;j<3;j++) Tile(a-35+j*35,y,29,16,j==2 ? Dim : Aqua,1,"key");
                    Txt("HULL",a,y-28,15,Soft,1,1);
                }
            }
            Txt(title,b,y-49,24,guidePage==1 ? Violet : Aqua);
            Txt(first,b,y-11,19,White);
            Txt(second,b,y+17,19,White);
            Txt(third,b,y+45,19,Soft);
        }
        public void GuidePage()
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

        public string[] trials = { "RANGE LOCK", "BOOST SCAN", "ION CURRENT", "STASIS DOCK", "LASER WALL", "BOSS FIGHT" };
        public string[] tipTitle = {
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
        };
        public string[] tipLine1 = {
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
        };
        public string[] tipLine2 = {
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
        };
        public string[] tipLine3 = {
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
        };
        // A small animated demonstration shared by the web dialog and Unity.
        public void TipArt(double x,double y)
        {
            double wave=Math.Sin(age*1.8), t=(age*.32)%1;
            double v=36*wave;
            Pic("halo",x,y,320,138,0,Blue,.21);
            if (sector==0 || sector==12) {
                double reach=sector==0 ? 91 : 164;
                double u=x-reach*.5+12*wave;
                Pic("target",u+reach,y,71,71,age*.5,Aqua);
                Beam(u,y,u+reach,y,7,Gold,.23);
                Beam(u,y,u+reach,y,2,Gold,1);
                for (int i=0;i<4;i++) Pic("dot",u+reach*((age*.6+i*.25)%1),y,5,5,0,White);
                Pic("crate",u+reach,y,43,43,.13*wave);
                ShipArt(sector==12 ? 1 : ship,u,y,89,Math.PI);
            } else if (sector==1 || sector==4) {
                double a=age*1.3;
                for (int i=0;i<36;i++) {
                    double p=i*Math.PI/18;
                    Pic("dot",x+104*Math.Cos(p),y+46*Math.Sin(p),3,3,0,sector==1 ? Aqua : Gold,.8);
                }
                if (Math.Sin(a)<0) Flyby(x,y,a);
                Pic("world"+(sector==1 ? 1 : 2),x,y,109,109);
                if (Math.Sin(a)>=0) Flyby(x,y,a);
            } else if (sector==2) {
                Pic("aurora",x+12*wave,y-45,317,55,0,"FFFFFF",.94);
                double elapsed=(age+.68)%2.3;
                double warning=Limit(elapsed-.3,0,1.55);
                double shipY=y+27-31*SmoothRise(elapsed/.55)+31*SmoothRise((elapsed-1.3)/.57);
                Surge(0,x,y-58-ArenaTop,warning,1,1-SmoothRise((elapsed-1.6)/.28));
                ShipArt(ship,x,shipY,72,-.12-.18*wave);
                for (int i=0;i<20;i++) {
                    double p=i*Math.PI/10;
                    Pic("white",x+41*Math.Sin(p),shipY-41*Math.Cos(p),8,3,p,Gold,
                        (i<20*warning ? 1 : .18)*(1-SmoothRise((warning-1)/.4)));
                }
            } else if (sector==3) {
                for (int i=-10;i<=10;i++) Pic("dot",x+i*11,y-i*3,3,3,0,Gold,.87);
                HazardArt(0,x+103*wave,y-30*wave,67,age*.46,false);
                HazardArt(2,x-87*wave,y+34*wave,48,-age*.43,false);
            } else if (sector==6 || sector==13) {
                Pic("halo",x,y,200,137,0,Violet,.51);
                Pic("orbit",x,y,112,112,age*.4,Violet);
                Pic("target",x,y,95,95,-age*.6,Violet);
                Tile(x,y+31*wave,76,2,Violet);
                Pic("crate",x+84*wave,y,42,42,.15*wave);
                if (sector==13) PowerIcon(1,x-127,y,18);
                if (Math.Abs(wave)<.47) Pic("orbit",x+84*wave,y,71,71,age,Aqua);
            } else if (sector==7 || sector==9 || sector==15) {
                double cy=sector==7 ? y+.62*v : y;
                if (sector==7) {
                    for (int i=-6;i<=6;i++) Pic("dot",x,y+9*i,4,4,0,Aqua);
                }
                bool open=sector!=9 || wave>-.24;
                Pic("dock",x,cy,sector==7 ? 116 : 145,sector==7 ? 116 : 145,-age*.22,White,open ? 1 : .4);
                Pic("target",x,cy,86,86,age*.4,open ? Aqua : Gold);
                if (sector==15) PowerIcon(3,x,cy,19);
                else if (!open) Tile(x,cy,41,4,Gold);
                else Pic("crate",x-90+54*wave,cy,38,38);
            } else if (sector==8 || sector==10 || sector==14) {
                double dir=sector==8 ? 1 : -1;
                for (int i=-1;i<=1;i+=2)
                    Pic("filament",x+i*48,y+i*wave*7,154,55,Math.PI*i*.5,Aqua,.9);
                for (int k=0;k<4;k++) {
                    double z=(t*3+k*.25)%1, yy=y+dir*(z-.5)*100;
                    for (int i=-1;i<=1;i+=2) Beam(x+i*16,yy-dir*9,x,yy,3,Blue,Math.Sin(z*Math.PI));
                }
                if (sector==14) PowerIcon(2,x-100,y,25);
                else Pic("crate",x+77*wave,y+dir*32*wave,39,39,.17*wave);
            } else if (sector==16) {
                Tile(x,y,20,110,Red,.18);Tile(x,y,4,112,Red);
                Pic("halo",x+v*2,y,139,133,0,Aqua,.63);
                Pic("orbit",x+v*2,y,93,93,age,Aqua);
                ShipArt(rig,x+v*2,y,75,0);
            } else if (sector==Boss) {
                double dy=26*wave;
                for (int i=0;i<12;i++) Tile(x-128+i*15,y,10,2,Red);
                Pic("halo",x+65,y,176,141,0,Red,.65);
                Pic("warden",x+65,y,119,119,age*.3);
                Pic("crate",x-113+134*t,y+dy,36,36,age);
                Pic("orbit",x-113+134*t,y+dy,53,53,age,Gold);
            }
        }
        public void Flyby(double x,double y,double a)
        {
            double u=x+104*Math.Cos(a),v=y+46*Math.Sin(a);
            if (sector==4) HazardArt(0,u,v,45,age*.6,false);
            else ShipArt(ship,u,v,53,Math.Atan2(46*Math.Cos(a),-104*Math.Sin(a)));
        }

        public void BriefingPage()
        {
            bool gear=sector>=Rift;
            double dy=gear ? -34 : 0;
            double h=gear ? 596 : 528;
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
            double row=gear ? 595 : 553;
            Tile(640,row-52,675,1,Dim);
            bool over=Over(495,row,397,70);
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
        public string GearLine()
        {
            return ships[rig]+"  +  "+powers[power]+(Loan() ? "   (on loan)" : "");
        }

        public void ResultPage()
        {
            Brand(); Mini(muted ? "AUDIO  OFF" : "AUDIO  MIX","audio",1162,49,144);
            bool success=state==Won, paused=state==Paused;
            if (paused && HasLesson()) Mini(sector>=Rift && !underway ? "T   SHIP & TIP" : "T   FLIGHT TIP","lesson",764,49,198);
            if (paused) Mini("F   HOW TO FLY","guide",972,49,176);
            else Mini("H   HANGAR","hangar",972,49,176);
            Txt("SECTOR "+Digit(sector+1)+"    /    "+titles[sector],640,142,21,Aqua,1,1);
            string title=success ? (sector==Boss ? "Warden defeated" : (sector==11 ? "Outer Rim cleared" : "Cargo secured")) : (paused ? "Flight paused" : "Hull breached");
            Txt(title,640,219,72,success ? Gold : (paused ? White : Red),2,1);
            if (success) {
                for (int i=0; i<3; i++) Pic("medal",565+i*75,322+(i==1 ? -9 : 0),62,62,0,i<rating ? Gold : Dim);
                string news=unlocked!="" ? "UNLOCKED   /   "+unlocked+"    •    HANGAR  [H]" : (gained>0 ? "+"+gained+"   /   "+TotalStars()+" STARS" : TotalStars()+" / 54 STARS");
                Txt(news,640,374,17,Gold,1,1);
                Txt((sector==Boss ? "Plates broken " : "Delivered ")+paid+"/"+total+"     •     Hull "+lives+"/3     •     Slingshots "+shots,640,405,23,White,0,1);
                Txt(TimeText(clock)+"    /    PAR "+par+"s    /    BEST "+TimeText(best[sector]*.01),640,451,18,Soft,1,1);
            } else {
                ShipArt(ship,640,328+6*Math.Sin(age*2),142,-.22);
                Txt(paused ? "Take a breather. Your flight is on hold." : "Brake before impact. A wide arc keeps the cable clear.",640,415,22,Soft,0,1);
                Txt("CARGO "+paid+" / "+total+"      HULL "+lives+" / 3      TIME "+TimeText(clock),640,460,17,Aqua,1,1);
            }
            Button(paused ? "Resume" : (success ? (sector==Count-1 ? "Sector map" : (sector==PageSize-1 ? "Enter Outer Rim" : (sector==11 ? "Enter the Rift" : "Next sector"))) : "Retry"),"go",640,544,285,true);
            Button(success ? "Fly again" : "Sector map",success ? "restart" : "map",511,621,232);
            Button("Main menu","home",769,621,232);
        }
        public void DrawCurrent()
        {
            double dir=wind>0 ? 1 : -1;
            Pic("halo",windX,357,WindRadius*3.7,973,0,Blue,.31);
            for (int j=-1;j<=1;j+=2) {
                double x=windX+j*(WindRadius-22);
                Pic("filament",x,357+dir*82*Math.Sin(clock*1.4+j),899,121,Math.PI*j*.5,Blue,.69);
                Pic("filament",x+j*14,357+dir*74*Math.Cos(clock*1.8+j),824,67,-Math.PI*j*.5,Aqua,.46);
            }
            for (int i=0;i<32;i++) {
                double q=((clock*(99+(i%5)*28)+i*197)%524)/524;
                double x=windX-69+(i*79)%138+8*Math.Sin(7*q+i);
                double y=357+dir*(524*q-262);
                double a=.85*Math.Sin(Math.PI*q);
                Pic("halo",x,y,6,34+(i%4)*11,0,Blue,a);
                Pic("dot",x,y+dir*9,3,5,0,Aqua,a);
            }
            for (int i=0;i<4;i++) {
                double y=357+dir*((clock*101+i*120)%480-240);
                double a=.85*(1-Math.Abs(y-357)/270);
                for (int j=-1;j<=1;j+=2)
                    Beam(windX+j*19,y-10*dir,windX,y,3,Aqua,a);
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
                Txt(ready ? "DONE" : (sector==13 && !Running(1) ? "BOOST" : "SCAN"),x,y,18,tint,1,1);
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
            if (closedFor>0 || sector==15) {
                double left=sector==15 && !open ? 0 : WindowLeft()/(Running(3) ? Duration() : (open ? openFor : closedFor));
                for (int i=0;i<32;i++) {
                    double a=i*Math.PI/16-Math.PI*.5;
                    Pic("white",dock.x+Math.Cos(a)*92,dock.y+Math.Sin(a)*92,8,4,a,tint,i<32*left ? 1 : .18);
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
        public double RimX(int edge, double along, double depth)
        {
            return edge==0 ? along : (edge==1 ? ArenaWidth-depth : (edge==2 ? ArenaWidth-along : depth));
        }
        public double RimY(int edge, double along, double depth)
        {
            return edge==0 ? ArenaTop+depth : (edge==1 ? ArenaTop+along : (edge==2 ? ArenaBottom-depth : ArenaBottom-along));
        }
        public void RimPic(int edge,string sprite,double along,double depth,double w,double h,double strength,double tilt=0,string tint="FFFFFF")
        {
            Pic(sprite,RimX(edge,along,depth),RimY(edge,along,depth),w,h,edge*Math.PI*.5+tilt,tint,strength);
        }
        // Two moving copies of each periodic strip meet at the same texture coordinate.
        public void DriftBand(int edge,string name,double span,double phase,double height,double offset,double alpha)
        {
            double center=span*(phase-(int)Math.Floor(phase)-.5);
            RimPic(edge,name,center,offset,span+.6,height,alpha);
            RimPic(edge,name,center+span,offset,span+.6,height,alpha);
        }
        public void AuroraVeil(int e,double span,double t,double light)
        {
            double u=t*.038+.012*Math.Sin(t*.84);
            // The outer violet folds drift past the brighter green curtain.
            DriftBand(e,"aurora",span,.64-u*1.36,49+6*Math.Sin(.91*t),10+4*Math.Cos(t),.45*light);
            DriftBand(e,"aurora",span,u,63+6*Math.Cos(t*.63),15+3*Math.Sin(t*1.23),.91*light);
        }
        public void CoronaLoops(int e,double span,double t,double light)
        {
            bool boss=sector==Boss;
            DriftBand(e,"photosphere",span,t*.017,64,25,light*(boss ? .45 : .86));
            int count=e%2==0 ? (boss ? 4 : 7) : (boss ? 2 : 3);
            for (int i=0;i<count;i++) {
                // Rooted strands stretch slowly and collapse as hot knots travel along the arch.
                double phase=i*4.91+e*2.7, cycle=t*(.82+.16*Math.Sin(phase))+phase;
                double peak=.5+.5*Math.Sin(cycle);
                double x=span*(i+.46)/count+33*Math.Cos(t*.56+phase);
                double w=135+53*Math.Sin(phase+2.3)+23*peak;
                double h=(16+18*peak+7*Math.Cos(phase))*(boss ? .97 : 1);
                double a=light*(.19+.66*peak);
                double lean=.063*Math.Sin(cycle+.5);
                RimPic(e,"corona",x,2+h*.5,w,h,a,lean);
                if (i%2==0) {
                    // Offset smaller arches so the emission clusters into active regions.
                    RimPic(e,"corona",x+w*.26,3+h*.31,w*.62,h*.62,light*(.64-.42*peak),-lean);
                }
                if (peak>.34) RimPic(e,"corona",x+5,3+h*.41,w*.97,h*.82,(peak-.34)*.56*light,-lean);
                double q=(t*.36+i*.384)%1;
                double u=-.37*w*Math.Cos(q*Math.PI), v=.70*h*Math.Sin(q*Math.PI);
                double depth=5+v+u*lean;
                RimPic(e,"halo",x+u,depth,34,22,a*.87,0,"FF7526");
                RimPic(e,"dot",x+u,depth,3.4,2.7,a,0,"FFF4CD");
            }
        }
        public string ArcName(int i) { return i%3==0 ? "arcA" : (i%3==1 ? "arcB" : "arcC"); }
        public void IonStorm(int e,double span,double t,double light)
        {
            DriftBand(e,"ionMist",span,.57+t*.025,55,20,.75*light);
            DriftBand(e,"ionMist",span,.23-t*.041,39,14,.48*light);
            int count=e%2==0 ? 5 : 2;
            for (int i=0;i<count;i++) {
                double seed=i*7.31+e*3.73;
                double x=(i+.5)*span/count+17*Math.Sin(t*.67+seed);
                // Overlap fading channels instead of flashing an entire edge at once.
                double cycle=t*(.78+.14*Math.Sin(seed))+seed;
                int channel=(int)Math.Floor(cycle);
                double q=cycle-channel;
                double v=7+4*Math.Sin(t+seed);
                double glow=.5+.5*Math.Sin(3*cycle);
                RimPic(e,"halo",x,v+5,113,42,light*(.15+.33*glow),0,"897AFF");
                double intensity=light*(.79+.20*Math.Cos(seed+2.7*t));
                for (int j=0;j<2;j++) {
                    double envelope=j==0 ? 1-q : q;
                    double scale=50+6*Math.Cos(t*1.7+seed+channel+j);
                    RimPic(e,ArcName(channel+j),x,v+scale*.24,span/count*1.25,scale,
                        intensity*envelope*(1.72-.72*envelope),.028*Math.Sin(seed+channel+j));
                }
            }
        }
        public double SmoothRise(double u)
        {
            u=Limit(u,0,1);
            return u*u*(3-2*u);
        }

        // Draw in the local frame of one edge. The tutorial uses the same crest
        // with a different baseline. Only the simulation decides when to push.
        public void Surge(int e,double along,double baseline,double exposure,double scale,double light)
        {
            double left=GraceTime()-exposure;
            double charge=Limit(exposure/GraceTime(),0,1);
            double gather=SmoothRise(charge);
            // Peak 80 ms before the impulse, then spread along the rim and cool.
            double flare=SmoothRise((.36-left)/.28)*(1-SmoothRise((.08-left)/.32));
            double release=SmoothRise(-left/.38);
            double power=light*(.76*gather+.24*SmoothRise(exposure/.14))*(1-.84*release);
            bool boss=sector==Boss, veil=sector<PageSize || boss;
            bool loops=(sector>=PageSize && sector<Rift) || boss, storm=sector>=Rift;
            string hue=veil ? Aqua : (loops ? "FF872F" : "B09AFF");
            double width=(240-64*gather+94*release)*scale;
            double height=(15+21*gather+25*flare-16*release)*scale;
            double baseY=baseline+6;
            RimPic(e,"halo",along,baseY+9,width*1.16,height*1.68,.69*power,0,hue);
            RimPic(e,"filament",along,baseY+6,width*1.2,28,.85*power,0,Gold);
            if (loops) RimPic(e,"corona",along,baseY+height*.49,width*.88,height*1.07,.89*power);
            if (storm) RimPic(e,ArcName(e+1),along,baseY+height*.51,width*1.08,height,.95*power);

            // A colored fold lifts first, then a much tighter white-hot ridge.
            double tilt=.044*Math.Sin(9*exposure+e);
            RimPic(e,"surge",along,baseY+height*.5,width,height,power,tilt,hue);
            RimPic(e,"surge",along,baseY+height*.39,width*1.14,height*.78,flare*.94*light,-tilt,"FFF7CC");
            for (int s=-1;s<=1;s+=2) {
                double x=along+s*width*(.46-.23*gather);
                double y=baseY+height*(.15+.28*gather);
                double lean=-s*(.07+.42*gather);
                RimPic(e,"halo",x,y,84*scale,33,power*.78,lean,Gold);
                RimPic(e,"halo",x,y,71*scale,11,light*flare,lean,"FFF4C0");
                RimPic(e,"dot",x,y,9*scale,3.7,light*flare,lean,White);
                // Hot sparks peel off just outside the silhouette before the push.
                for (int j=0;j<3;j++) {
                    double u=Limit((.36-left)*3-.085*j,0,1);
                    double side=scale*(27+j*8+38*u);
                    double lift=scale*(15+(33-7*j)*u+8*Math.Sin(u*Math.PI));
                    RimPic(e,"dot",along+s*side,baseY+lift,12-6*u,2.1,
                        light*Math.Sin(u*Math.PI),s*(.96-.49*u-.17*j),j==1 ? Gold : White);
                }
                // Accelerating sparks converge on the two shoulders of the crest.
                for (int i=0;i<4;i++) {
                    double phase=(exposure*1.41+.61*gather+i*.27+s*.13+1)%1;
                    double dx=width*(.54-.39*phase), dy=height*(.11+.35*phase*phase);
                    RimPic(e,"dot",along+s*dx,baseY+dy,4+8*phase,2,
                        power*Math.Sin(Math.PI*phase),-s*.51*phase*phase,i%2==0 ? White : Gold);
                }
            }
        }
        public void EdgeResponse(int e,Body b,double light)
        {
            double depth=CurrentDepth(b,e);
            if (b.exposure<=0 || depth<=0) return;
            light*=.5+.5*SmoothRise(depth/5);
            double along=e==0 ? b.x : (e==1 ? b.y-ArenaTop : (e==2 ? ArenaWidth-b.x : ArenaBottom-b.y));
            double scale=b==tug ? 1 : .81;
            Surge(e,along,0,b.exposure,scale,light);
            double wave=(b.exposure-GraceTime())/.55;
            if (wave<=0 || wave>=1) return;
            double intensity=Math.Sin(Math.PI*wave)*light;
            double width=(96+255*wave)*scale, y=15+67*wave;
            if (sector<PageSize || sector==Boss) RimPic(e,"filament",along,y,width*1.12,47,intensity*.82,0,Aqua);
            if ((sector>=PageSize && sector<Rift) || sector==Boss) RimPic(e,"corona",along,y-14,width,40,intensity*.8);
            if (sector>=Rift) RimPic(e,"orbit",along,-8,width,y*2.26,intensity*.76,0,"B5D9FF");
            for (int i=-7;i<=7;i++) {
                double u=i/7.0;
                double radius=wave*(64+18*Math.Cos(9*i));
                double angle=1.07*u;
                RimPic(e,"dot",along+Math.Sin(angle)*radius*scale,10+Math.Cos(angle)*radius,2.2,9-6*wave,
                    intensity*.86,-angle,i%2==0 ? White : Gold);
            }
        }
        public void SolarFlow()
        {
            if (!HasCurrent()) return;
            bool boss=sector==Boss, veil=sector<PageSize || boss;
            bool loops=(sector>=PageSize && sector<Rift) || boss, storm=sector>=Rift;
            double charge=Limit(tug.exposure/GraceTime(),0,1);
            double wave=Limit((tug.exposure-GraceTime())/.55,0,1);
            // Keep the Warden's red targeting beams dominant throughout every volley.
            double light=boss ? (rays>0 ? .59 : .81) : 1;
            for (int e=0;e<4;e++) {
                bool side=e%2==1;
                double span=side ? ArenaBottom-ArenaTop : ArenaWidth;
                double t=clock+1.8+e*6.23+sector*1.17;
                if (storm) IonStorm(e,span,t,light);
                if (veil) AuroraVeil(e,span,t,light);
                if (loops) CoronaLoops(e,span,t,light);
                // Each moving object has its own countdown, including unhooked crates.
                for (int i=0;i<total;i++) {
                    Body b=cargo[i];
                    if (b.free && !b.banked) EdgeResponse(e,b,light);
                }
                EdgeResponse(e,tug,light);
                int count=side ? 9 : 19;
                for (int i=0;i<count;i++) {
                    double u=(t*(.47+.09*(i%4))+i*.381)%1;
                    double along=span*((.91+i*.61803+.044*Math.Sin(i*1.75+t*.58))%1);
                    double v=6+(27+8*Math.Cos(i))*u;
                    string tint=(boss ? PowerColor(i%4) : (veil ? "84FFDD" : (loops ? "FFB163" : "BFC8FF")));
                    double lean=.69*Math.Cos(i+t*.8);
                    double alpha=.46*Math.Sin(u*Math.PI);
                    RimPic(e,"dot",along,v,2.3,3+4*u,alpha,lean,tint);
                }
            }
            if (charge>.17 && EdgeDepth(tug)>0) {
                for (int j=0;j<18;j++) {
                    double a=Math.Atan2(361-tug.y,640-tug.x)+j*Math.PI/9;
                    Pic("white",tug.x+50*Math.Cos(a),tug.y+50*Math.Sin(a),4,11,a,Gold,j<charge*18 ? 1 : .23);
                }
                if (charge>=1) {
                    double radius=93+58*wave;
                    Pic("orbit",tug.x,tug.y,radius,radius,clock,Gold,.67);
                }
            }
        }
        public void DrawHazard(int i)
        {
            Body m=hazards[i];
            double x=DebrisX(i), y=DebrisY(i);
            bool close=Dist(tug.x-x,tug.y-y)<122;
            string c=Running(3) ? Blue : "FF9948";
            int count=m.spin==0 ? 17 : 38;
            for (int j=0;j<count;j++) {
                double a=j*2*Math.PI/count, u=j/8.0-1;
                double px=m.spin==0 ? m.x+m.sweep*u : m.x+m.radius*Math.Cos(a);
                double py=m.spin==0 ? m.y+m.radius*u : m.y+m.radius*Math.Sin(a);
                Pic("dot",px,py,3.6,3.6,0,c,close ? .95 : .62);
            }
            if (m.spin!=0) {
                double t=debrisClock*m.spin+m.phase;
                for (int j=0;j<5;j++) {
                    double a=t-(m.spin>0 ? 1 : -1)*(.23+j*.069);
                    Pic("dot",m.x+m.radius*Math.Cos(a),m.y+m.radius*Math.Sin(a),8-j,8-j,0,c,.83-.12*j);
                }
            }
            if (Running(3)) Pic("orbit",x,y,87,87,age,Blue);
            HazardArt((sector-3+i)%4,x,y,62,(i%2==0 ? 1 : -1)*debrisClock*.58+i,close);
        }

        public void DrawWarden(double beat)
        {
            double x=dock.x,y=dock.y;
            bool pulseOn=Firing();
            for (int i=0;i<rays;i++) {
                double a=RayAngle(i), dx=Math.Cos(a),dy=Math.Sin(a);
                if (pulseOn) {
                    Beam(x,y,x+dx*1470,y+dy*1470,47,Red,.27);
                    Beam(x,y,x+dx*1470,y+dy*1470,17,"FF3945",.95);
                    Beam(x,y,x+dx*1470,y+dy*1470,7,"FFF4C1",1);
                } else {
                    Beam(x,y,x+dx*1470,y+dy*1470,3,Red,.32);
                    for (int j=0;j<48;j++) {
                        double d=110+27*j+(clock*84)%27;
                        Pic("white",x+dx*d,y+dy*d,15,3,a,Red,.98);
                    }
                }
            }
            double size=242+beat*6+damageFlash*53;
            Pic("halo",x,y,412,412,0,Red,rays>0 ? .9 : .55);
            Pic("target",x,y,269,269,-clock*.32,Red,.87);
            Pic("warden",x,y,size,size,clock*(.29+.13*paid),"FFFFFF");
            Pic("halo",x,y,167,167,0,Gold,rays>0 ? 1 : .17);
            if (rays>0) {
                double r=pulseOn ? 82 : 64+(fireAt-clock)*140;
                Pic("orbit",x,y,r,r,clock*1.8,Gold);
                Pic("dot",x,y,pulseOn ? 47 : 21,pulseOn ? 47 : 21,0,White,.93);
            }
            if (damageFlash>0) {
                double r=265+(1-damageFlash/.55)*230;
                Pic("orbit",x,y,r,r,clock,Gold,damageFlash*1.8);
            }
        }

        public void Arena()
        {
            double beat=.5+.5*Math.Sin(age*4);
            jx=shake*Math.Sin(age*81)*26; jy=shake*Math.Cos(age*94)*19;
            SolarFlow();
            if (wind!=0 && !Running(2)) DrawCurrent();
            if (sector==16) {
                string tint=Running(0) ? Aqua : Red;
                Tile(720,357,50,545,tint,.08);
                Tile(720,357,14,545,tint,.3);
                Tile(720,357,4,545,tint,.9);
                for (int i=0;i<10;i++) Pic("dot",720,94+(clock*175+i*53)%530,9,9,0,White);
                Txt(Running(0) ? "PASS" : "SHIELD",720,110,15,tint,1,1);
            }
            if (scanner!=null) DrawScanner(beat);
            for (int i=0;i<planets;i++) {
                Body w=worlds[i];
                double width=w.radius*(584.0/222);
                Pic("orbit",w.x,w.y,w.radius*3.24,w.radius*3.24,age*.032,Soft,.4);
                Pic("world"+w.skin,w.x,w.y,width,width,0,"FFFFFF");
            }
            if (sector==Boss) DrawWarden(beat);
            else DrawDock(beat);
            for (int i=0;i<debrisCount;i++) DrawHazard(i);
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
                Pic("orbit",tug.x,tug.y,LinkRange()*2,LinkRange()*2,age*.1,Aqua,.45);
                Beam(tug.x,tug.y,near.x,near.y,1,Aqua,.66);
            }
            for (int i=0;i<total;i++) {
                Body b=cargo[i];
                if (b.banked) continue;
                bool target=near==b && hook==null;
                string col=b.scanned ? Aqua : (scanner!=null ? Violet : (hook==b || target ? Aqua : Gold));
                if (sector==Rift && !b.free && hook==null && Gap(b,tug)<306) {
                    bool inside=Gap(b,tug)<166;
                    Pic("orbit",b.x,b.y,440,440,age*.1,Aqua,.62);
                    Pic("orbit",b.x,b.y,332,332,-age*.14,Red,.7);
                    if (inside) Txt("BACK AWAY",b.x,b.y+51,16,Red,1,1);
                }
                if (b.scanned) {
                    Pic("orbit",b.x,b.y,101,101,-age*.9,Aqua,.85);
                    Beam(b.x-9,b.y+31,b.x-3,b.y+37,4,Aqua,1);
                    Beam(b.x-4,b.y+37,b.x+10,b.y+24,4,Aqua,1);
                }
                double radius=76+6*beat;
                Pic("halo",b.x,b.y,109,109,0,col,.28+.16*beat);
                Pic("target",b.x,b.y,radius,radius,0,col,target ? 1 : .75);
                Pic("crate",b.x,b.y,44,44,b.free ? age*.94 : .15*Math.Sin(age+i));
                if (sector==Boss) {
                    Pic("halo",b.x,b.y,74,74,0,Gold,.83);
                    Pic("dot",b.x,b.y,15,15,0,White);
                    Pic("orbit",b.x,b.y,65,65,age*1.8,Gold);
                }
                if (target && Gap(b,tug)>36) {
                    double yy=b.y<165 ? b.y+59 : b.y-59;
                    double xx=Limit(b.x,88,1192);
                    Tile(xx,yy,136,28,Ink,.95,"panel");
                    Txt("IN RANGE",xx,yy,16,Aqua,1,1);
                }
            }
            for (int i=1; i<=8; i++) {
                double back=.021*i;
                string trail=TotalStars()>=36 ? PowerColor(i%4) : (active>0 ? PowerColor(power) : Aqua);
                double size=TotalStars()>=36 || Running(1) ? 18-i : 10-i;
                Pic("dot",tug.x-tug.vx*back,tug.y-tug.vy*back,size,size,0,trail,.82-.085*i);
            }
            double exhaust=12+boost*(45+beat*9)*(Running(1) ? 1.65 : 1);
            double tail=29+exhaust*.5;
            for (int i=-1;i<=1;i+=2) {
                double x=tug.x-tail*Math.Cos(facing)-i*10*Math.Sin(facing);
                double y=tug.y-tail*Math.Sin(facing)+i*10*Math.Cos(facing);
                Pic("flare",x,y,exhaust,10+boost*6,facing,White,.45+boost);
            }
            if (brake>0) Pic("target",tug.x,tug.y,94,94,-age*2,Aqua,brake);
            if (active>0) {
                double radius=Running(0) ? 114 : (Running(2) ? 164 : 102);
                Pic("halo",tug.x,tug.y,radius*1.67,radius*1.67,0,PowerColor(power),.47+beat*.23);
                Pic("target",tug.x,tug.y,radius,radius,age*1.7,PowerColor(power));
                if (Running(0) || Running(2)) Pic("orbit",tug.x,tug.y,radius+6,radius+6,-age*2,PowerColor(power));
                if (Running(2) && hook!=null) Pic("orbit",hook.x,hook.y,89,89,-age,Violet);
            }
            ShipArt(ship,tug.x,tug.y,ship==0 ? 73 : 83,facing,shield>0 ? .71+.29*Math.Cos(age*27) : 1);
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
            if (sector==Boss) {
                Txt("BOSS ARMOR",331,27,14,Red,1);
                for (int i=0;i<3;i++) Tile(345+36*i,55,31,13,i<3-paid ? Red : Dim,1,"key");
            } else { Txt("CARGO",350,27,14,Soft,1); Txt(paid+" / "+total,349,54,23,Gold); }
            Txt(armor>0 ? "HULL + ARMOR" : "HULL",493,27,14,armor>0 ? Gold : Soft,1);
            for (int i=0;i<3;i++) Tile(506+33*i,55,27,12,i<lives ? Aqua : Dim,1,"key");
            Txt("TIME   /   PAR "+par+"s",670,27,14,Soft,1);
            Txt(TimeText(clock),669,54,23,MeetsPar() ? White : Gold);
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
            bool over=Over(795,692,321,44);
            if (over) hover="power";
            string powerTint=!HasPower() || recharge>0 ? Soft : PowerColor(power);
            Tile(795,692,321,42,over ? White : (active>0 ? powerTint : Dim),1,"key");
            Tile(795,692,317,39,Slate,1,"key");
            double fraction=active>0 ? active/Duration() : (HasPower() ? 1-recharge/Cooldown() : 0);
            Tile(646+149*fraction,709,298*fraction,3,powerTint);
            PowerIcon(power,662,692,11);
            Txt("E  "+powers[power],689,692,18,powerTint);
            Txt(PowerStatus(),930,692,15,powerTint,1,2);
            if (sector==Boss) Txt(rays==0 ? "PHASE 0"+(paid+1) : (Firing() ? "BEAM ACTIVE" : "TARGET LOCK"),1217,694,17,rays>0 ? Red : Gold,1,2);
            else if (sector==15 && !Running(3)) Txt("STASIS LOCK",1217,694,16,Gold,1,2);
            else if (closedFor>0 || sector==15) {
                int tenths=Math.Max(1,(int)Math.Floor(WindowLeft()*10+.999999));
                string wait=(Running(3) ? "STASIS " : (DockOpen() ? "CLOSES IN " : "OPENS IN "))+(int)Math.Floor(tenths/10.0)+"."+(tenths%10)+"s";
                Txt(wait,1217,694,17,DockOpen() ? Aqua : Gold,1,2);
            } else if (scanner!=null && hook!=null) Txt(hook.scanned ? "SCAN   /   READY" : "SCAN   /   REQUIRED",1217,694,16,hook.scanned ? Aqua : Violet,1,2);
            else Txt(hook==null ? "MAGNET   /   READY" : "MAGNET   /   LINKED",1217,694,16,Aqua,1,2);
        }
        public void Render(bool webDialog=false)
        {
            hover=""; focus=selection=-1;
            if (state==Home) { Menu(); return; }
            Pic("sky",640,360,1280,720,0,"FFFFFF");
            for (int i=0; i<38; i++) {
                double u=2+1.25*Math.Sin(i*8.2+age*1.7);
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
    }
}
