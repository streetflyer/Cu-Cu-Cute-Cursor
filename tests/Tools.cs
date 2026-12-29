using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace MeowCursor
{
    /// <summary>Tools.exe icon OUT.ico | frames DIR | coats OUT.png | window DIR | toys DIR  - pictures drawn the way the app draws them</summary>
    static class Tools
    {
        [STAThread]
        static int Main(string[] a)
        {
            if (a[0]=="cast-ui")
            {
                var app=new System.Windows.Application();
                var options=new Settings {Character="usagiGreen",Thai=true};
                int cues=0,step=0;
                var w=new MainWindow(options,Body.LoadCast(),delegate{},delegate(string n){if(n=="preview-iyada") cues++;});
                w.Window.ShowActivated=false;
                w.Window.Show();
                var toggle=(System.Windows.Controls.CheckBox)w.Window.FindName("DarkLink");
                toggle.IsChecked=true;
                var timer=new System.Windows.Threading.DispatcherTimer { Interval=TimeSpan.FromSeconds(1.4) };
                timer.Tick+=delegate {
                    w.SaveShot(a[1]+step+".png");
                    if(step==0){
                        if(!options.DarkLink || !toggle.IsVisible) throw new Exception("Dark Link switch");
                        options.Character="momonga"; w.Sync(); w.Open("TabPose"); w.Preview("iyada");
                    } else if(step==1){
                        Console.WriteLine("Preview voice cues: "+cues);
                        options.Character="shin"; w.Sync(); w.Preview("hipdance");
                    } else if(step==2){
                        options.Character="pikachu"; w.Sync(); w.Preview("pokeball");
                    } else if(step==3){
                        w.Preview("pikadance");
                    } else {timer.Stop();app.Shutdown();}
                    step++;
                };
                timer.Start(); app.Run();
                return cues==1?0:1;
            }
            if(a[0]=="pika-wiggle")
            {
                var pika=Body.LoadCast()["pikachu"];
                var coat=CharacterInfo.Find("pikachu").FixedCoat;
                using(var studio=new Studio(pika))
                using(var sheet=new Bitmap(960,330))
                using(var g=Graphics.FromImage(sheet))
                for(int f=0;f<100;f++){
                    g.Clear(Color.FromArgb(224,237,239));
                    for(int i=0;i<3;i++){
                        var m=Still(pika,i==2?"stalk":"sleep",i==2?(f%25)/25.0*12/11:f/100.0,i==0?-.785:i==1?0:0);
                        var pic=studio.Draw(m,coat,210,0,0);
                        g.DrawImageUnscaled(pic,160+i*320-studio.AX,232-studio.AY);
                    }
                    sheet.Save(a[1]+f.ToString("D3")+".png",ImageFormat.Png);
                }
                return 0;
            }
            if(a[0]=="pika-rest")
            {
                var pika=Body.LoadCast()["pikachu"];
                using(var studio=new Studio(pika))
                using(var sheet=new Bitmap(1080,570))
                using(var g=Graphics.FromImage(sheet)){
                    g.Clear(Color.FromArgb(224,237,239));
                    for(int i=0;i<8;i++){
                        var m=Still(pika,"sleep",.25,(i-1)*Math.PI/4);
                        var pic=studio.Draw(m,CharacterInfo.Find("pikachu").FixedCoat,164,0,0);
                        g.DrawImageUnscaled(pic,135+i%4*270-studio.AX,189+i/4*285-studio.AY);
                    }
                    sheet.Save(a[1],ImageFormat.Png);
                }
                return 0;
            }
            if(a[0]=="pika")
            {
                var cast=Body.LoadCast(); var opts=new Settings();
                var pika=cast["pikachu"]; var shin=cast["shin"];
                var actor=new Brain(shin.Clips,8);
                var wheel=new Senses {X=800,Y=500,Left=0,Top=0,Right=1920,Bottom=1080};
                var rolling=new Motion(shin);
                for(int i=0;i<110;i++){
                    wheel.X+=i<25?6:i%2==0?1:-1;
                    actor.Step(.02,wheel);
                    rolling.Preview(.02,actor.Name,actor.T,1.57,0);
                }
                using(var studio=new Studio(pika))
                using(var sheet=new Bitmap(1120,640))
                using(var g=Graphics.FromImage(sheet))
                for(int frame=0;frame<int.Parse(a[2]);frame++){
                    double sec=frame/50.0;
                    wheel.Wheel=frame<116 && frame%6==0?-120:0;
                    actor.Step(.02,wheel);
                    rolling.Preview(.02,actor.Name,actor.T,1.57,0);
                    g.Clear(Color.FromArgb(224,237,239));
                    var poses=new[]{Still(pika,"idle",sec/4,0),Still(pika,"sit_loop",sec/4,-.09),
                        Still(pika,"sleep",sec/4,0),Still(pika,"run",sec*2%1,1.1),
                        Still(pika,"pikadance",(.334+sec/3)%1,0),Still(pika,"pokeball",(.09+sec/4)%1,0),
                        Still(pika,"idle",sec/4,Math.PI+sec*Math.PI/2),rolling};
                    for(int i=0;i<8;i++){
                        var pic=studio.Draw(poses[i],opts.CoatFor(poses[i].Body.Id),158,0,0);
                        g.DrawImageUnscaled(pic,140+i%4*280-studio.AX,212+i/4*352-studio.AY);
                    }
                    sheet.Save(a[1]+frame.ToString("D3")+".png",ImageFormat.Png);
                }
                return 0;
            }
            if(a[0]=="cast4")
            {
                var cast=Body.LoadCast(); var opts=new Settings{ DarkLink=true };
                var shin=cast["shin"]; var mo=cast["momonga"]; var link=cast["usagiGreen"];
                using(var studio=new Studio(shin))
                using(var sheet=new Bitmap(1440,360))
                using(var g=Graphics.FromImage(sheet))
                for(int frame=0; frame<int.Parse(a[2]); frame++)
                {
                    double sec=frame/50.0;
                    g.Clear(Color.FromArgb(224,237,239));
                    var poses=new[]{Still(link,"idle",sec/2,-.32+.32*Math.Cos(sec*2)),
                        Still(shin,"roll",(sec/shin.Clips["roll"].Seconds)%1,1.57),
                        Still(shin,"hipdance",Math.Min(1,sec/4),Math.PI),
                        Still(mo,"iyada",Math.Min(1,sec/3),0)};
                    for(int i=0;i<4;i++){
                        var pic=studio.Draw(poses[i],opts.CoatFor(poses[i].Body.Id),i==1?193:211,0,0);
                        g.DrawImageUnscaled(pic,180+i*360-studio.AX,303-studio.AY);
                    }
                    sheet.Save(a[1]+frame.ToString("D3")+".png",ImageFormat.Png);
                }
                return 0;
            }
            if (a[0]=="cast3")
            {
                var cast=Body.LoadCast(); var opts=new Settings { DarkLink=true };
                var shin=cast["shin"]; var mo=cast["momonga"]; var link=cast["usagiGreen"];
                var dancer=new Motion(shin);
                double angle=0, velocity=0;
                using(var studio=new Studio(shin))
                using(var sheet=new Bitmap(1280,390))
                using(var g=Graphics.FromImage(sheet))
                for(int frame=0;frame<int.Parse(a[2]);frame++)
                {
                    double sec=frame/50.0;
                    Motion.Spring(ref angle, ref velocity,sec<4.8?-Math.PI:0,9,.02);
                    dancer.Preview(.02,"hipdance",Math.Max(0,Math.Min(1,(sec-.8)/4))*(shin.Clips["hipdance"].Frames-1),angle,velocity);
                    g.Clear(Color.FromArgb(224,237,239));
                    for(int i=0;i<3;i++)
                    {
                        string n=sec<3?"iyada":"cry";
                        double phase=sec<3?sec/3:Math.Min(1,(sec-3)/mo.Clips[n].Seconds);
                        var pose=i==0?Still(mo,n,phase,0):i==1?dancer:Still(link,"idle",sec%2/2,-.38+.38*Math.Cos(sec*2));
                        var pic=studio.Draw(pose,opts.CoatFor(pose.Body.Id),i==1?236:213,0,0);
                        g.DrawImageUnscaled(pic,(i==0?206:i==1?671:1065)-studio.AX,337-studio.AY);
                    }
                    sheet.Save(a[1]+frame.ToString("D3")+".png",ImageFormat.Png);
                }
                return 0;
            }
            if (a[0]=="momo-demo")
            {
                var model=Body.LoadCast()["momonga"];
                using(var studio=new Studio(model))
                using(var sheet=new Bitmap(640,540))
                using(var g=Graphics.FromImage(sheet))
                for(int frame=0;frame<550;frame++)
                {
                    double sec=frame/50.0;
                    string n=sec<2?"run":sec<5?"iyada":sec<6.3?"startle":sec<8.3?"please":"cry";
                    double start=n=="run"?0:n=="iyada"?2:n=="startle"?5:n=="please"?6.3:8.3;
                    double angle=n=="run"?Math.PI*(1-sec/2):0;
                    double t=(sec-start)/model.Clips[n].Seconds;
                    g.Clear(Color.FromArgb(224,237,239));
                    var pic=studio.Draw(Still(model,n,n=="run"?t%1:Math.Min(1,t),angle),CharacterInfo.Find("momonga").FixedCoat,334,0,0);
                    g.DrawImageUnscaled(pic,320-studio.AX,467-studio.AY);
                    sheet.Save(a[1]+frame.ToString("D3")+".png",ImageFormat.Png);
                }
                return 0;
            }
            if (a[0]=="momo" || a[0]=="momo-views")
            {
                var model=Body.LoadCast()["momonga"];
                bool views=a[0]=="momo-views";
                string[] names={"idle","walk","run","please","iyada","startle","sleep","cry"};
                using(var studio=new Studio(model))
                using(var sheet=new Bitmap(1440,680))
                using(var g=Graphics.FromImage(sheet))
                for(int frame=0;frame<int.Parse(a[2]);frame++)
                {
                    g.Clear(Color.FromArgb(224,237,239));
                    for(int i=0;i<8;i++)
                    {
                        string n=views ? "idle" : names[i];
                        double angle=views ? i*Math.PI/4 : new[]{0,-.94,1.52,0,0,0,-.47,0}[i];
                        double phase=views ? 0 : (frame/50.0/model.Clips[n].Seconds)%1;
                        var pic=studio.Draw(Still(model,n,phase,angle),CharacterInfo.Find("momonga").FixedCoat,202,0,0);
                        g.DrawImageUnscaled(pic,180+i%4*360-studio.AX,292+i/4*340-studio.AY);
                    }
                    sheet.Save(a[1]+frame.ToString("D3")+".png",ImageFormat.Png);
                }
                return 0;
            }
            if (a[0]=="shin-ui") { Window(a[1], true); return 0; }
            bool profile=a[0]=="shin-profile";
            bool faces=a[0]=="shin-faces";
            bool transitions=a[0]=="shin-transitions";
            bool resting=a[0]=="shin-rest" || transitions;
            if (profile || faces || a[0]=="shin" || a[0]=="rest" || resting)
            {
                var model=Body.LoadCast()["shin"];
                var coat=CharacterInfo.Find("shin").FixedCoat;
                string[] names={"idle","walk","run","run","wave","victory","hero","groove"};
                double[] views={0,.95,1.57,-.55,-.32,0,.48,-.10};
                if (a[0]=="rest") names=new[]{"sit_loop","sleep","stretch","yawn","leap","belly","tap_l","stare"};
                if (resting)
                {
                    names=new[]{"sit_loop","sit_loop","idle","idle","sleep","sleep","sleep","sleep"};
                    views=new[]{-.66,0,1.57,2.40,-.68,.68,0,1.49};
                }
                if (profile)
                {
                    names=new[]{"idle","idle","idle","idle","walk","run","dizzy","sleep"};
                    views=new[]{-Math.PI/2,-Math.PI/4,Math.PI/4,Math.PI/2,-1.45,1.45,0,-.65};
                }
                if (faces)
                {
                    names=new[]{"idle","walk","dizzy","dizzy","sit_loop","lie","sleep","wake"};
                    views=new[]{0,.78,0,-.45,-.6,-.45,-.65,0};
                }
                if (transitions)
                {
                    names=new[]{"sit","sit_loop","lie","lie_loop","sleep_in","sleep","wake","wake"};
                    views=new[]{0,-.85,0,-.45,-.68,.68,0,1.49};
                }
                using(var studio=new Studio(model))
                using(var sheet=new Bitmap(1200,640))
                using(var g=Graphics.FromImage(sheet))
                for(int frame=0;frame<((profile || resting) && a.Length>2 ? int.Parse(a[2]) : 300);frame++)
                {
                    g.Clear(Color.FromArgb(191,225,228));
                    for(int i=0;i<8;i++)
                    {
                        var clip=model.Clips[names[i]];
                        double phase=(frame/50.0/clip.Seconds)%1;
                        if (transitions || (faces && (i==5 || i==7))) phase=frame/299.0;
                        double view=views[i];
                        if(profile && i<4) { phase=0; view*=Math.Cos(frame*Math.PI/150); }
                        var pose=Still(model,names[i],phase,view+(resting && !transitions ? .62*Math.Sin(frame*Math.PI/150) : 0));
                        var pic=studio.Draw(pose,coat,(profile && i==7) || (faces && i>=5) || (resting && (i>=4 || (transitions && i>=2))) ? 166 : 202,0,0,false);
                        g.DrawImageUnscaled(pic,150+(i%4)*300-studio.AX,276+(i/4)*320-studio.AY);
                    }
                    sheet.Save(a[1]+frame.ToString("D3")+".png",ImageFormat.Png);
                }
                return 0;
            }
            if (a[0] == "green" || a[0] == "slash")
            {
                var cast = Body.LoadCast();
                using (var preview = new Studio(cast["cat"]))
                using (var b = new Bitmap(a[0]=="slash" ? 1440 : 960, a[0]=="slash" ? 640 : 480))
                using (var g = Graphics.FromImage(b))
                for (int frame=0; frame<(a[0]=="slash" ? 300 : 150); frame++)
                {
                    g.Clear(Color.FromArgb(202,222,219));
                    for(int i=0;i<8;i++)
                    {
                        string id = "usagiGreen";
                        int j=i%4;
                        string clip = new[]{"idle","walk","walk","dance","run","run","run","walk"}[i];
                        double angle = new[]{0,.75,-1.35,-.45,.3,1.48,-1.05,2.65}[i];
                        if(a[0]=="slash")
                        {
                            clip=i<4 ? "slash" : new[]{"idle","walk","run","slash"}[j];
                            angle=new[]{0,.84,-1.18,1.54,Math.PI,2.55,-2.45,-.52}[i];
                        }
                        double cycle = (a[0]=="slash" ? 50 : 25) * cast[id].Clips[clip].Seconds;
                        var mo = Still(cast[id],clip, clip=="slash" ? Math.Min(1,(frame%60)/cycle) : (frame % cycle) / cycle,angle);
                        var pic=preview.Draw(mo,CharacterInfo.Find(id).FixedCoat,a[0]=="slash" ? 144 : 154,0,0,false);
                        int cell=a[0]=="slash" ? 360 : 240;
                        int height=a[0]=="slash" ? 320 : 240;
                        g.DrawImageUnscaled(pic,cell/2+j*cell-preview.AX,214+i/4*height-preview.AY);
                    }
                    b.Save(a[1]+frame.ToString("D3")+".png",System.Drawing.Imaging.ImageFormat.Png);
                }
                return 0;
            }
            if (a[0] == "toys") { ToySheet(a[1]); return 0; }
            if (a[0] == "cast") { CastSheet(a[1]); return 0; }
            if (a[0] == "pokemon") { PokemonSheet(a[1]); return 0; }
            if (a[0] == "ditto10") { Ditto10Sheet(a[1]); return 0; }
            if (a[0] == "shading-compare") { ShadingCompareSheet(a[1]); return 0; }
            if (a[0] == "ui-verify") { UiVerifyShots(a[1]); return 0; }
            if (a[0] == "public-ui") { PublicUiShot(a[1]); return 0; }
            if (a[0] == "web-assets") { WebAssets(a[1]); return 0; }
            if (a[0] == "fix_check") { FixCheckSheet(a[1]); return 0; }
            if (a[0] == "ditto_ui") { DittoUiShot(a[1]); return 0; }
            if (a[0] == "dance") { DanceSheet(a[1]); return 0; }
            var body = Body.FromResource(); var sp = new Studio(body);
            if (a[0] == "icon") Icon(a[1], a.Length > 2 ? a[2] : null); else if (a[0] == "frames") Frames(body, sp, a[1]); else if (a[0] == "window") Window(a[1]); else Coats(body, sp, a[1]);
            return 0;
        }
        /// <summary>Close-up live OpenGL check of Nyaoha sitting collar + Rowlet beak, smooth wing unfold, sleep, stretch, glare, and 180-deg stare.</summary>
        static void FixCheckSheet(string path)
        {
            var cast = Body.LoadCast();
            using (var sp = new Studio(cast["cat"]))
            using (var b = new Bitmap(1680, 1260))
            using (var g = Graphics.FromImage(b))
            {
                g.Clear(Color.FromArgb(217, 226, 220));
                Action<string, int, int, Motion, double> putM = delegate(string id, int cx, int cy, Motion mo, double ang)
                {
                    mo.Angle = ang;
                    var pic = sp.Draw(mo, CharacterInfo.Find(id).FixedCoat, 195, 0, 0, false);
                    g.DrawImageUnscaled(pic, cx - sp.AX, cy - sp.AY);
                };
                Func<Body, float, Motion> blendWalkRun = delegate(Body cb, float k)
                {
                    var mo = new Motion(cb); var tmp = new float[cb.PoseSize];
                    cb.Sample("walk", 0.25, mo.Pose); cb.Sample("run", 0.25, tmp); cb.Mix(mo.Pose, tmp, 0, k);
                    return mo;
                };

                // Row 1: Nyaoha capelet collar from ALL critical angles: Sit 3/4, Sit front, Stand SIDE (the beard test!), Walk 3/4
                var ny = cast["nyaoha"];
                putM("nyaoha", 220,  310, Still(ny, "sit_loop", 0.0, -0.55), -0.55);
                putM("nyaoha", 640,  310, Still(ny, "sit_loop", 0.0,  0.00),  0.00);
                putM("nyaoha", 1060, 310, Still(ny, "idle",     0.0,  1.25),  1.25);
                putM("nyaoha", 1460, 310, Still(ny, "walk",     0.25, 0.85),  0.85);

                // Row 2: Rowlet 1-piece egg beak from ALL angles (Front, 3/4, Steep 3/4, Side) + Wing unfold!
                var rw = cast["rowlet"];
                putM("rowlet", 220,  720, Still(rw, "idle", 0.0,  0.00),  0.00);
                putM("rowlet", 640,  720, Still(rw, "idle", 0.0, -0.65), -0.65);
                putM("rowlet", 1060, 720, Still(rw, "idle", 0.0, -1.15), -1.15);
                putM("rowlet", 1460, 720, Still(rw, "run",  0.25, -0.35), -0.35);

                // Row 3: Rowlet unfold mid-blend (45%), sleep, stretch, stalk/glare!
                putM("rowlet", 220,  1130, blendWalkRun(rw, 0.45f), -0.35);
                putM("rowlet", 640,  1130, Still(rw, "sleep",   0.25, -0.55), -0.55);
                putM("rowlet", 1060, 1130, Still(rw, "stretch", 0.50, -0.50), -0.50);
                putM("rowlet", 1460, 1130, Still(rw, "stalk",   0.25, -0.45), -0.45);

                b.Save(path, ImageFormat.Png);
            }
        }
        /// <summary>Live OpenGL proof sheet for Nyaoha, Rowlet, Ditto, and ALL 6 Ditto Transform disguises!</summary>
        static void PokemonSheet(string path)
        {
            var cast = Body.LoadCast();
            using (var sp = new Studio(cast["cat"]))
            using (var b = new Bitmap(1920, 1440))
            using (var g = Graphics.FromImage(b))
            {
                g.Clear(Color.FromArgb(217, 226, 220));
                Action<string, int, int, string, double, double, bool, Coat> put = delegate(string id, int cx, int cy, string clip, double part, double ang, bool ditto, Coat coatOverride)
                {
                    var cb = cast[id]; var mo = Still(cb, clip, part, ang);
                    var coat = coatOverride ?? CharacterInfo.Find(id).FixedCoat ?? Coat.Presets[1];
                    var pic = sp.Draw(mo, coat, 165, 0, 0, ditto);
                    g.DrawImageUnscaled(pic, cx - sp.AX, cy - sp.AY);
                };

                // Row 1: Nyaoha (Idle, Run, Happy/Purr, Sleep, Back 3/4)
                put("nyaoha", 200,  280, "idle", 0.0,  0.22, false, null);
                put("nyaoha", 560,  280, "run",  0.30, 0.45, false, null);
                put("nyaoha", 920,  280, "purr", 0.30,-0.18, false, null);
                put("nyaoha", 1280, 280, "meow", 0.55, 0.14, false, null);
                put("nyaoha", 1640, 280, "idle", 0.0,  2.55, false, null);

                // Row 2: Rowlet (Idle Orb, Flying Run w/ emerald wings, 180-deg Head-Turn Stare, Sleepy Orb, Back 3/4)
                put("rowlet", 200,  640, "idle",  0.0,  0.20, false, null);
                put("rowlet", 560,  640, "run",   0.25,-0.18, false, null);
                put("rowlet", 920,  640, "stare", 0.45, 3.05, false, null);
                put("rowlet", 1280, 640, "sleep", 0.25,-0.12, false, null);
                put("rowlet", 1640, 640, "idle",  0.0,  2.65, false, null);

                // Row 3: Ditto Pokopia Blob (Idle, Pokopia Coral Smile, Bouncy Run, Melted Puddle Sleep, Startle Stretch)
                put("ditto", 200,  1000, "idle",    0.0,  0.10, false, null);
                put("ditto", 560,  1000, "meow",    0.55,-0.10, false, null);
                put("ditto", 920,  1000, "run",     0.25, 0.22, false, null);
                put("ditto", 1280, 1000, "sleep",   0.25, 0.10, false, null);
                put("ditto", 1640, 1000, "startle", 0.20,-0.08, false, null);

                // Row 4: ALL 6 Ditto Transform Disguises ('• ‿ •' face on Cat, Chiikawa, Hachiware, Usagi, Nyaoha, Rowlet!)
                put("cat",       175, 1360, "sit_loop", 0.0,  0.22, true, Coat.Presets[1]);
                put("chiikawa",  485, 1360, "idle",     0.0,  0.18, true, null);
                put("hachiware", 795, 1360, "idle",     0.0, -0.18, true, null);
                put("usagi",    1105, 1360, "idle",     0.0,  0.16, true, null);
                put("nyaoha",   1415, 1360, "idle",     0.0, -0.18, true, null);
                put("rowlet",   1725, 1360, "idle",     0.0,  0.18, true, null);

                b.Save(path, ImageFormat.Png);
            }
        }
        /// <summary>Captures Settings window with Ditto selected showing all 7 characters and the 6 transform checkboxes.</summary>
        static void DittoUiShot(string path)
        {
            var app = new System.Windows.Application();
            var s = new Settings { Thai = false, Character = "ditto" };
            var w = new MainWindow(s, Body.LoadCast(), delegate { }, delegate { });
            w.Window.ShowActivated = false; w.Window.Show();
            var t = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(.8) };
            t.Tick += delegate { w.SaveShot(path); app.Shutdown(); };
            t.Start(); app.Run();
        }
        /// <summary>6-frame live OpenGL strip of Usagi's u-una-na-ya-ha dance.</summary>
        static void DanceSheet(string path)
        {
            var us = Body.LoadCast()["usagi"]; var coat = CharacterInfo.Find("usagi").FixedCoat;
            using (var sp = new Studio(us))
            using (var b = new Bitmap(1620, 360))
            using (var g = Graphics.FromImage(b))
            {
                g.Clear(Color.FromArgb(217, 226, 220));
                double[] pts = { 0.08, 0.24, 0.42, 0.56, 0.72, 0.85 };
                for (int i = 0; i < pts.Length; i++)
                {
                    var pic = sp.Draw(Still(us, "dance", pts[i], 0.0), coat, 160, 0, 0);
                    g.DrawImageUnscaled(pic, 145 + i * 265 - sp.AX, 265 - sp.AY);
                }
                b.Save(path, ImageFormat.Png);
            }
        }
        /// <summary>Live OpenGL proof sheet testing mid-run transitions, Hachiware front/back/tail, Usagi moving mouth, and both Chiikawa crying faces.</summary>
        static void CastSheet(string path)
        {
            var cast = Body.LoadCast();
            using (var sp = new Studio(cast["cat"]))
            using (var b = new Bitmap(1650, 1060))
            using (var g = Graphics.FromImage(b))
            {
                g.Clear(Color.FromArgb(217, 226, 220));
                Action<string, int, int, Motion, double> put = delegate(string id, int cx, int cy, Motion mo, double ang)
                {
                    mo.Angle = ang;
                    var pic = sp.Draw(mo, CharacterInfo.Find(id).FixedCoat, 170, 0, 0);
                    g.DrawImageUnscaled(pic, cx - sp.AX, cy - sp.AY);
                };
                Func<Body, float, Motion> blendWalkRun = delegate(Body cb, float k)
                {
                    var mo = new Motion(cb); var tmp = new float[cb.PoseSize];
                    cb.Sample("walk", 0.25, mo.Pose); cb.Sample("run", 0.25, tmp); cb.Mix(mo.Pose, tmp, 0, k);
                    return mo;
                };

                // Row 1: Chiikawa — Idle | Walk->Run 50% blend | Full Run (front-ish) | Crying Ref #1 (startle) | Crying Ref #2 (teary front)
                var ch = cast["chiikawa"];
                put("chiikawa", 180,  260, Still(ch, "idle", 0.0, 0.0), 0.0);
                put("chiikawa", 500,  260, blendWalkRun(ch, 0.5f), 0.28);
                put("chiikawa", 820,  260, Still(ch, "run", 0.25, 0.35), 0.35);
                put("chiikawa", 1140, 260, Still(ch, "startle", 0.45, 0.0), 0.0);
                put("chiikawa", 1460, 260, Still(ch, "run", 0.25, 0.0), 0.0);

                // Row 2: Hachiware — Front | Back (clean hairline & tail!) | Side | Walk->Run 50% blend | Full Run
                var ha = cast["hachiware"];
                put("hachiware", 180,  600, Still(ha, "idle", 0.0, 0.0), 0.0);
                put("hachiware", 500,  600, Still(ha, "idle", 0.0, Math.PI), Math.PI);
                put("hachiware", 820,  600, Still(ha, "idle", 0.0, Math.PI * 0.55), Math.PI * 0.55);
                put("hachiware", 1140, 600, blendWalkRun(ha, 0.5f), 0.25);
                put("hachiware", 1460, 600, Still(ha, "run", 0.25, 0.25), 0.25);

                // Row 3: Usagi — Idle (pout) | Walk moving | Walk->Run 50% blend | Full Run ("YAHA!") | Teary shout
                var us = cast["usagi"];
                put("usagi", 180,  940, Still(us, "idle", 0.0, 0.0), 0.0);
                put("usagi", 500,  940, Still(us, "walk", 0.25, 0.22), 0.22);
                put("usagi", 820,  940, blendWalkRun(us, 0.5f), 0.22);
                put("usagi", 1140, 940, Still(us, "run", 0.45, 0.28), 0.28);
                put("usagi", 1460, 940, Still(us, "yawn", 0.50, 0.0), 0.0);

                b.Save(path, ImageFormat.Png);
            }
        }
        /// <summary>Every toy on its own see-through picture, back and front halves apart.</summary>
        static void ToySheet(string dir)
        {
            Directory.CreateDirectory(dir);
            foreach (Toy t in Enum.GetValues(typeof(Toy))) for (int f = 0; f < 2; f++)
                using (var b = new Bitmap(640, 640, PixelFormat.Format32bppArgb)) using (var g = Graphics.FromImage(b)) { Toys.Draw(g, t, 320, 416, 256, .1, f == 1); b.Save(Path.Combine(dir, t + (f == 1 ? "_front" : "") + ".png"), ImageFormat.Png); }
        }
        static Motion Still(Body body, string clip, double part, double angle) { var m = new Motion(body); for (int i = 0; i < 20; i++) m.Preview(.05, clip, part * (body.Clips[clip].Frames - 1), angle, 0); return m; }
        /// <summary>Captures the Public build Settings window with its fan-made credit.</summary>
        static void PublicUiShot(string path)
        {
            var app = new System.Windows.Application();
            var s = new Settings { Thai = false, Character = Settings.DefaultCharacter, Shading = true };
            var w = new MainWindow(s, Body.LoadCast(), delegate { }, delegate { });
            w.Window.ShowActivated = false; w.Window.Show();
            var t = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(1.4) };
            t.Tick += delegate { w.SaveShot(path); t.Stop(); app.Shutdown(); };
            t.Start(); app.Run();
        }
        /// <summary>Exports crisp transparent character thumbnails + Usagi • Link icon PNG for the single-page website.</summary>
        static void WebAssets(string dir)
        {
            string thumbs = Path.Combine(dir, "thumbs");
            Directory.CreateDirectory(thumbs);
            var cast = Body.LoadCast();
            using (var sp = new Studio(cast[Settings.DefaultCharacter]))
            {
                foreach (var info in CharacterInfo.All)
                {
                    if (info.Id == "cat" || !cast.ContainsKey(info.Id)) continue;
                    var cb = cast[info.Id];
                    var mo = Still(cb, "idle", 0.0, 0.0);
                    var coat = info.FixedCoat ?? Coat.Presets[1];
                    using (var bmp = new Bitmap(200, 200, PixelFormat.Format32bppPArgb))
                    using (var g = Graphics.FromImage(bmp))
                    {
                        float u = info.Id == "rera" ? 104 : info.Id == "nyaoha" ? 132 : info.Id == "pikachu" ? 124 : info.Id == "momonga" ? 112 : info.Id == "shin" ? 118 : info.Id.StartsWith("usagi") ? 128 : info.Id == "rowlet" ? 148 : 144;
                        int yOff = info.Id == "rera" ? 176 : info.Id == "nyaoha" ? 168 : info.Id == "shin" ? 174 : info.Id.StartsWith("usagi") ? 168 : 158;
                        var pic = sp.Draw(mo, coat, u, 0, 0, false, true);
                        g.DrawImageUnscaled(pic, 100 - sp.AX, yOff - sp.AY);
                        bmp.Save(Path.Combine(thumbs, info.Id + ".png"), ImageFormat.Png);
                    }
                }
                // High-res Usagi • Link face icon for website header + favicon
                var link = cast["usagiGreen"];
                var lcoat = CharacterInfo.Find("usagiGreen").FixedCoat;
                using (var ico = new Bitmap(256, 256, PixelFormat.Format32bppPArgb))
                using (var g = Graphics.FromImage(ico))
                {
                    double k = 256 / 112.0;
                    var pic = sp.Draw(Still(link, "idle", 0, 0.0), lcoat, (float)(112 * k), 0, 0, false, true);
                    g.DrawImageUnscaled(pic, 128 - sp.AX, (int)Math.Round(132 * k) - sp.AY);
                    ico.Save(Path.Combine(dir, "icon.png"), ImageFormat.Png);
                }
            }
        }
        /// <summary>Live OpenGL proof sheet of ALL 10 Ditto Transforms ('• ‿ •' face on every available character).</summary>
        static void Ditto10Sheet(string path)
        {
            var cast = Body.LoadCast();
            using (var sp = new Studio(cast[Settings.DefaultCharacter]))
            using (var b = new Bitmap(1650, 740))
            using (var g = Graphics.FromImage(b))
            using (var font = new Font("Segoe UI", 13f, FontStyle.Bold))
            using (var brush = new SolidBrush(Color.FromArgb(47, 42, 37)))
            {
                g.Clear(Color.FromArgb(224, 234, 228));
                string[] ids = CharacterInfo.DittoTargets;
                for (int i = 0; i < ids.Length; i++)
                {
                    string id = ids[i];
                    var cb = cast[id];
                    string clip = id == "cat" ? "sit_loop" : "idle";
                    var mo = Still(cb, clip, 0.0, (i % 2 == 0 ? 1 : -1) * 0.14);
                    var coat = CharacterInfo.Find(id).FixedCoat ?? Coat.Presets[1];
                    float unit = id == "shin" ? 132f : 152f;
                    var pic = sp.Draw(mo, coat, unit, 0, 0, true, true);
                    int cx = 165 + (i % 5) * 330, cy = 285 + (i / 5) * 355;
                    g.DrawImageUnscaled(pic, cx - sp.AX, cy - sp.AY);
                    g.DrawString("Ditto -> " + CharacterInfo.Find(id).En, font, brush, cx - 105, cy + 28);
                }
                b.Save(path, ImageFormat.Png);
            }
        }
        /// <summary>Side-by-side comparison of Shading ON (top) vs Shading OFF / Low-Lag Mode (bottom).</summary>
        static void ShadingCompareSheet(string path)
        {
            var cast = Body.LoadCast();
            string[] ids = { "cat", "usagiGreen", "nyaoha", "shin" };
            using (var sp = new Studio(cast["cat"]))
            using (var b = new Bitmap(1320, 700))
            using (var g = Graphics.FromImage(b))
            using (var font = new Font("Segoe UI", 13f, FontStyle.Bold))
            using (var brush = new SolidBrush(Color.FromArgb(47, 42, 37)))
            {
                g.Clear(Color.FromArgb(220, 231, 226));
                for (int row = 0; row < 2; row++)
                {
                    bool sh = row == 0;
                    g.DrawString(sh ? "Shading ON (Default)" : "Shading OFF (Low-Lag Mode)", font, brush, 24, 16 + row * 345);
                    for (int i = 0; i < ids.Length; i++)
                    {
                        string id = ids[i];
                        var cb = cast[id];
                        var mo = Still(cb, id == "cat" ? "sit_loop" : "idle", 0.0, -0.22);
                        var coat = CharacterInfo.Find(id).FixedCoat ?? Coat.Presets[0];
                        var pic = sp.Draw(mo, coat, id == "shin" ? 138f : 158f, 0, 0, false, sh);
                        int cx = 180 + i * 320, cy = 285 + row * 345;
                        g.DrawImageUnscaled(pic, cx - sp.AX, cy - sp.AY);
                    }
                }
                b.Save(path, ImageFormat.Png);
            }
        }
        /// <summary>Captures Settings UI verification shots: TabCat (Ditto w/ all 10 checkboxes) & TabHow (Shading toggle).</summary>
        static void UiVerifyShots(string dir)
        {
            Directory.CreateDirectory(dir);
            var app = new System.Windows.Application();
            var s = new Settings { Thai = false, Character = "ditto", Shading = true };
            var w = new MainWindow(s, Body.LoadCast(), delegate { }, delegate { });
            w.Window.ShowActivated = false; w.Window.Show();
            Action scrollBottom = delegate
            {
                var stack = new Stack<System.Windows.DependencyObject>();
                stack.Push(w.Window);
                while (stack.Count > 0)
                {
                    var cur = stack.Pop();
                    var sv = cur as System.Windows.Controls.ScrollViewer;
                    if (sv != null) sv.ScrollToEnd();
                    int n = System.Windows.Media.VisualTreeHelper.GetChildrenCount(cur);
                    for (int i = 0; i < n; i++) stack.Push(System.Windows.Media.VisualTreeHelper.GetChild(cur, i));
                }
            };
            int step = 0;
            var t = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(.7) };
            t.Tick += delegate
            {
                if (step == 0) { scrollBottom(); }
                else if (step == 1) { w.SaveShot(Path.Combine(dir, "ui_ditto_10boxes.png")); w.Open("TabHow"); }
                else if (step == 2) { scrollBottom(); }
                else if (step == 3) { w.SaveShot(Path.Combine(dir, "ui_shading_en.png")); s.Thai = true; w.Sync(); scrollBottom(); }
                else { w.SaveShot(Path.Combine(dir, "ui_shading_th.png")); t.Stop(); app.Shutdown(); return; }
                step++;
            };
            t.Start(); app.Run();
        }
        /// <summary>Generates assets/app.ico from Usagi • Link's face (and optional preview PNG).</summary>
        static void Icon(string path, string previewPath)
        {
            var cast = Body.LoadCast();
            var link = cast["usagiGreen"];
            var coat = CharacterInfo.Find("usagiGreen").FixedCoat;
            using (var sp = new Studio(link))
            {
                var png = new List<byte[]>(); int[] sizes = { 16, 20, 24, 32, 40, 48, 64, 128, 256 };
                var bitmaps = new Dictionary<int, Bitmap>();
                foreach (int n in sizes)
                {
                    var b = new Bitmap(n, n, PixelFormat.Format32bppPArgb);
                    using (var g = Graphics.FromImage(b))
                    {
                        double k = n / 112.0;
                        // Bold front portrait of Usagi • Link's face + green Link cap + bunny ears (crisp down to 16px)
                        var pic = sp.Draw(Still(link, "idle", 0, 0.0), coat, (float)(112 * k), 0, 0, false, true);
                        g.DrawImageUnscaled(pic, n / 2 - sp.AX, (int)Math.Round(132 * k) - sp.AY);
                        using (var m = new MemoryStream()) { b.Save(m, ImageFormat.Png); png.Add(m.ToArray()); }
                    }
                    if (previewPath != null && (n == 256 || n == 64 || n == 32 || n == 16)) bitmaps[n] = b;
                    else b.Dispose();
                }
                using (var w = new BinaryWriter(File.Create(path)))
                {
                    w.Write((short)0); w.Write((short)1); w.Write((short)sizes.Length); int off = 6 + 16 * sizes.Length;
                    for (int i = 0; i < sizes.Length; i++) { w.Write((byte)sizes[i]); w.Write((byte)sizes[i]); w.Write((short)0); w.Write((short)1); w.Write((short)32); w.Write(png[i].Length); w.Write(off); off += png[i].Length; }
                    foreach (var b in png) w.Write(b);
                }
                if (previewPath != null)
                {
                    using (var p = new Bitmap(560, 380))
                    using (var g = Graphics.FromImage(p))
                    {
                        g.Clear(Color.FromArgb(240, 243, 245));
                        using (var dk = new SolidBrush(Color.FromArgb(30, 34, 42))) g.FillRectangle(dk, 280, 0, 280, 380);
                        g.DrawImageUnscaled(bitmaps[256], 12, 16);
                        g.DrawImageUnscaled(bitmaps[256], 292, 16);
                        g.DrawImageUnscaled(bitmaps[64], 24, 294);
                        g.DrawImageUnscaled(bitmaps[32], 110, 310);
                        g.DrawImageUnscaled(bitmaps[16], 164, 318);
                        g.DrawImageUnscaled(bitmaps[64], 304, 294);
                        g.DrawImageUnscaled(bitmaps[32], 390, 310);
                        g.DrawImageUnscaled(bitmaps[16], 444, 318);
                        p.Save(previewPath, ImageFormat.Png);
                    }
                    foreach (var bm in bitmaps.Values) bm.Dispose();
                }
            }
        }
        /// <summary>Pictures of the three settings pages, without starting the cat.</summary>
        static void Window(string dir, bool shin=false)
        {
            Directory.CreateDirectory(dir); var app = new System.Windows.Application(); var s = new Settings { Thai = true, Character=shin ? "shin" : "cat" }; var w = new MainWindow(s, Body.LoadCast(), delegate { }, delegate { });
            w.Window.ShowActivated = false; w.Window.Show(); int step = 0; string[] tabs = { "TabCat", "TabHow", "TabPose" };
            var t = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(.7) }; w.Open(tabs[0]);
            t.Tick += delegate { w.SaveShot(Path.Combine(dir, tabs[step] + ".png")); if (++step == 3) { app.Shutdown(); return; } if (step == 1) { s.Coat = Coat.Presets[4].Clone(); s.Thai = shin; w.Sync(); } w.Open(tabs[step]); if (step == 2) w.Preview(shin ? "victory" : "belly"); };
            t.Start(); app.Run();
        }
        static void Coats(Body body, Studio sp, string path)
        {
            using (var b = new Bitmap(1500, 640)) using (var g = Graphics.FromImage(b))
            {
                g.Clear(Color.FromArgb(217, 226, 220)); string[] pose = { "sit_loop", "walk", "idle", "sit_loop", "purr", "sit_loop", "run", "tap_l", "lie_loop", "sleep" };
                for (int i = 0; i < 10; i++) { int x = 145 + i % 5 * 300, y = 265 + i / 5 * 310; var pic = sp.Draw(Still(body, pose[i], .33, (i % 5 < 3 ? 1 : -1) * Math.PI / 4), Coat.Presets[i], 173, 0, 0); g.DrawImageUnscaled(pic, x - sp.AX, y - sp.AY); }
                b.Save(path, ImageFormat.Png);
            }
        }
        /// <summary>A short scripted tour at 20 fps for the README animation.</summary>
        static void Frames(Body body, Studio sp, string dir)
        {
            Directory.CreateDirectory(dir); var brain = new Brain(body.Clips, 11); var m = new Motion(body); float u = (float)(96 / Body.Standing); var s = new Senses { X = -60, Y = 200, Height = 96, Left = 0, Top = 0, Right = 760, Bottom = 400, Toys = false }; int n = 0, act = 0; string[] acts = { "Yarn", "Butterfly", "Box" }; int[] coat = { 0, 1, 4 }; int from = 0; bool had = false;
            using (var dot = Pointer.Draw(32, false)) using (var b = new Bitmap(760, 400, PixelFormat.Format32bppPArgb)) using (var g = Graphics.FromImage(b))
                for (int i = 0; i < 60 * 60 && act < 3; i++)
                {
                    double c = i / 60.0; if (c < 1.4) s.X += 6.4; s.Typing = c > 2.2 && i % 30 == 0;
                    if (c > 2.6 && brain.Toy == null && !had) { brain.Ask(acts[act]); had = true; from = i; }
                    if (had && (brain.Toy != null && brain.Toy.Leaving && brain.Toy.Pop < .05 || i - from > 60 * 14)) { had = false; act++; if (act == 3) break; if (brain.Toy != null) brain.Toy.Leaving = true; }
                    brain.Step(1 / 60.0, s); m.Step(1 / 60.0, brain, u); if (i % 2 != 0) continue;
                    g.Clear(Color.FromArgb(217, 226, 220));
                    if (brain.Toy != null) Scene.Toy(g, brain.Toy, (float)brain.Toy.X, (float)brain.Toy.Y, u);
                    Scene.Cat(g, sp, m, Coat.Presets[coat[act]], brain, brain.X, brain.Y, u); g.DrawImage(dot, (int)s.X - 16, (int)s.Y - 16);
                    b.Save(Path.Combine(dir, (n++).ToString("0000") + ".png"), ImageFormat.Png);
                }
        }
    }
}
