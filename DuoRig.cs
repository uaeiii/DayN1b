using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

partial class DayN1b {
    static bool HasPetLoop(Skin style){return SoloRig.Active(style)||DuoRig.Active(style);}
    static class DuoRig {
        public const int Seconds=12;
        const double Full=3*Seconds,Tau=Math.PI*2;
        static readonly System.Diagnostics.Stopwatch edge=new System.Diagnostics.Stopwatch(),memo=new System.Diagnostics.Stopwatch();
        public static bool Active(Skin s){return s!=null&&s.PairInk!=null;}
        public static double Phase(bool panel){return (panel?memo:edge).Elapsed.TotalSeconds%Full/Full;}
        public static DoubleAnimation Loop(bool panel){
            var watch=panel?memo:edge;
            if(!watch.IsRunning)watch.Start();
            var loop=new DoubleAnimation(0,1,TimeSpan.FromSeconds(Full)){
                BeginTime=TimeSpan.FromSeconds(-Phase(panel)*Full),RepeatBehavior=RepeatBehavior.Forever};
            Timeline.SetDesiredFrameRate(loop,24);loop.Freeze();return loop;
        }
        // Work in inward-facing coordinates so both actors can share joints without duplicating either pose.
        public static ImageBrush[] Textures(ImageSource source){
            var layers=new ImageBrush[2];
            for(int k=0;k<2;k++){
                var ink=new ImageBrush(source){ViewportUnits=BrushMappingMode.Absolute,Viewport=new Rect(0,0,1416,1111)};
                if(k==1)ink.Transform=new MatrixTransform(-1,0,0,1,1416,0);
                ink.Freeze();layers[k]=ink;
            }
            return layers;
        }
        static Geometry G(string data){var g=Geometry.Parse(data);g.Freeze();return g;}
        static Pen Stroke(Brush b,double w){
            var p=new Pen(b,w){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round};p.Freeze();return p;
        }
        static Brush Shade(string a,string b){
            var g=new RadialGradientBrush(((SolidColorBrush)ColorOf(a)).Color,((SolidColorBrush)ColorOf(b)).Color){
                GradientOrigin=new Point(.56,.34),RadiusX=.62,RadiusY=.67};
            g.Freeze();return g;
        }
        static Brush Patch(){
            var b=new RadialGradientBrush{Center=new Point(.5,.5),GradientOrigin=new Point(.5,.5)};
            b.GradientStops.Add(new GradientStop(Color.FromRgb(251,210,172),0));
            b.GradientStops.Add(new GradientStop(Color.FromRgb(237,188,145),.54));
            b.GradientStops.Add(new GradientStop(Color.FromArgb(0,222,154,95),1));
            b.Freeze();return b;
        }
        static readonly Geometry
            hand=G("M284 543 Q394 492 368 549 L341 563 L395 575 Q432 586 397 601 Q431 623 393 633 Q412 659 372 655 Q371 687 329 659 L267 625Z"),
            smirk=G("M-46 2 Q0 9 42 -7"),
            head=G("M303 166 Q301 106 269 0 H696 V227 L564 254 Q526 301 447 300 Q311 264 303 166Z"),
            trunk=G("M0 378 L213 248 Q313 164 409 174 Q524 194 578 287 L620 331 Q684 457 692 531 L692 622 Q681 851 500 873 Q334 902 210 864 L0 873Z"),
            near=G("M175 885 C109 714 348 697 365 858 Q378 903 382 945 L390 1111 H120Z"),
            far=G("M400 890 Q488 900 586 840 L628 995 L652 1111 H388 L413 909Z"),
            armA=G("M170 499 C168 418 247 388 327 498 Q420 600 431 614 L486 604 Q531 604 493 642 Q569 667 518 689 Q545 712 508 715 Q513 742 485 735 Q473 770 438 729 L382 691 Q190 621 170 514Z"),
            armB=G("M93 492 C113 407 184 420 235 485 L302 546 Q416 492 367 552 L346 563 L397 575 Q435 586 398 600 Q430 624 395 632 Q410 659 372 655 Q373 692 328 659 L268 625 Q106 601 93 509Z"),
            grin=G("M-54 -17 Q-7 -5 51 -17 C47 49 -27 41 -54 -17Z"),
            teeth=G("M-50 -16 Q-8 -5 48 -16 L41 -3 Q0 8 -42 -4Z"),
            blink=G("M-29 3 Q0 -26 28 3"),
            glasses=G("M-137 -28 H-18 L-5 -19 L10 -28 H96 Q91 64 26 38 L-5 -6 L-28 35 Q-109 72 -137 -28Z"),
            sheen=G("M-105 12 L-76 -16 M-76 18 L-44 -12 M36 11 L60 -14"),
            burst=G("M0 -1 L.24 -.33 .92 -.56 .45 0 .95 .62 .18 .36 0 1 -.23 .39 -.98 .6 -.44 0 -.9 -.58 -.23 -.37Z"),
            droplet=G("M0 -1 C1.45 .4 .34 1.24 -.33 .9 Q-1 .42 0 -1Z"),
            note=G("M0 0 V-1 L.76 -1.2 V-.85 L.18 -.68 V0 C.2 .65 -.83 .52 -.59 .12 Q-.42 -.11 0 0Z"),
            zed=G("M-.6 -.46 H.56 L-.55 .53 H.6"),
            stripe=G("M-1 0 Q-.83 -.56 0 0 Q-.61 .37 -.7 .71 A1 1 0 0 1 -1 0 M0 -1 Q.4 -.57 0 0 Q.88 -.44 .79 -.61 A1 1 0 0 0 0 -1 M1 0 Q.71 .39 0 0 Q.44 .78 .15 .98 A1 1 0 0 0 1 0");
        static readonly Brush lipPatch=Shade("#E9A12F","#BC6710"),iris=Shade("#ABDC82","#35632D"),shadow=ColorOf("#40854810"),brown=ColorOf("#562609"),
            pink=ColorOf("#FF7465"),dark=ColorOf("#331B16"),aqua=ColorOf("#159FE4"),red=ColorOf("#FF613C"),
            sun=ColorOf("#FFDA38"),navy=ColorOf("#191931"),blue=ColorOf("#3C79E3"),
            eyelid=Shade("#FFE46D","#D58A09"),belly=Patch(),knee=Shade("#E19118","#AB5A0C"),bubble=ColorOf("#6095E9FF");
        static readonly Brush sleeve=Shade("#FFD74A","#CA700B");
        static readonly Pen eyeLine=Stroke(brown,16),glint=Stroke(Brushes.White,11),
            flare=Stroke(red,.115),sleepPen=Stroke(blue,.23),rim=Stroke(brown,.066),soap=Stroke(aqua,16);
        static double E(double p){p=Clamp(p,0,1);return p*p*(3-2*p);}
        static double Sin(double p){return Math.Sin(Tau*p);}
        static double Hill(double p){return .5-.5*Math.Cos(Tau*p);}
        static double Gate(double v,double a,double b,double fade){return E((v-a)/fade)*E((b-v)/fade);}
        static double Arc(double p){p=Clamp(p,0,1);return 4*p*(1-p);}
        static void Oval(DrawingContext d,Brush b,double x,double y,double w,double h){
            d.DrawEllipse(b,null,new Point(x,y),w,h);
        }
        static void Badge(DrawingContext d,Geometry g,Brush b,Pen p,double x,double y,double r,double angle){
            if(r<.001)return;
            d.PushTransform(new MatrixTransform(r,0,0,r,x,y));
            d.PushTransform(new RotateTransform(angle));d.DrawGeometry(b,p,g);d.Pop();d.Pop();
        }
        struct Pose {
            public double X,Jump,Lean,Nod,Squash,Arm,Kick,Step,Shut,Laugh,Shades,Stare,Reach;
        }
        static void Actor(DrawingContext d,ImageBrush ink,int i,Pose p,double size){
            int dir=i==0?1:-1;
            double cx=dir*(-356+p.X),baseY=532-p.Jump;
            Oval(d,shadow,cx,531,(277-p.Jump*.57)*size,33*size);
            d.PushTransform(new MatrixTransform(dir*size,0,0,size,cx,baseY));
            d.PushTransform(new RotateTransform(p.Lean,0,-500));
            d.PushTransform(new ScaleTransform(1+p.Squash*.38,1-p.Squash));
            d.PushTransform(new TranslateTransform(-352,-1097));
            // The far foot swings behind the belly. The near knee covers the hip joint.
            d.PushTransform(new RotateTransform(p.Step,497,834));
            Oval(d,knee,500,855,82,83);
            d.DrawGeometry(ink,null,far);d.Pop();
            d.PushTransform(new RotateTransform(p.Kick,268,808));d.DrawGeometry(ink,null,near);d.Pop();
            d.DrawGeometry(ink,null,trunk);
            if(Math.Abs(p.Arm)>.2||p.Reach>0){
                d.PushOpacity(Math.Min(1,Math.Abs(p.Arm)*.16+4*p.Reach));
                Oval(d,belly,i==0?456:346,i==0?667:586,i==0?157:165,160);d.Pop();
            }
            d.PushTransform(new RotateTransform(p.Arm,i==0?248:166,488));
            if(p.Reach>.001){
                double w=p.Reach;
                // The elbow leads, the wrist snaps forward and the fingers make contact last.
                double ex1=168+178*w,ey1=525+61*Sin(w*.53)+31*w;
                double wx=298+406*w,wy=586-71*w-53*Sin(w*.52);
                var reach=new StreamGeometry();
                using(var g=reach.Open()){
                    g.BeginFigure(new Point(105,466),true,true);
                    g.BezierTo(new Point(138,332),new Point(ex1-32,ey1-73),new Point(ex1+5,ey1-75),true,false);
                    g.QuadraticBezierTo(new Point((ex1+wx)*.5,wy-101),new Point(wx-4,wy-60),true,false);
                    g.LineTo(new Point(wx,wy+61),true,false);
                    g.QuadraticBezierTo(new Point(ex1+18,ey1+121),new Point(ex1-63,ey1+78),true,false);
                    g.QuadraticBezierTo(new Point(71,515),new Point(105,466),true,false);
                }
                reach.Freeze();d.DrawGeometry(sleeve,null,reach);
                d.PushTransform(new TranslateTransform(wx-298,wy-586));
                d.PushTransform(new RotateTransform(-12*Sin(w*.5),300,586));
                d.DrawGeometry(ink,null,hand);d.Pop();d.Pop();
            }else d.DrawGeometry(ink,null,i==0?armA:armB);
            d.Pop();
            d.PushTransform(new RotateTransform(p.Nod,441,253));
            d.DrawGeometry(ink,null,head);
            double ex=i==0?583:498,ey=i==0?124:110,fx=i==0?667:619;
            if(p.Shut>.45){
                for(int k=0;k<2;k++){
                    d.PushTransform(new TranslateTransform(k==0?ex:fx,ey));
                    Oval(d,eyelid,0,0,k==0?40:26,42);
                    d.DrawGeometry(null,eyeLine,blink);d.Pop();
                }
            }
            if(p.Stare>.04){
                d.PushOpacity(Clamp(p.Stare,0,1));
                Oval(d,iris,ex,ey,49,54);
                Oval(d,Brushes.Black,ex+14,ey+4,24,32);
                Oval(d,Brushes.White,ex+22,ey-10,9,12);
                d.PushTransform(new TranslateTransform(i==0?622:551,i==0?202:191));
                Oval(d,lipPatch,0,0,57,35);d.DrawGeometry(null,eyeLine,smirk);d.Pop();d.Pop();
            }
            if(p.Laugh>.03){
                d.PushTransform(new TranslateTransform(i==0?624:550,i==0?203:190));
                d.PushTransform(new RotateTransform(i==0?9:11));
                d.PushTransform(new ScaleTransform(i==0?.92:1.08,1+.79*p.Laugh));
                d.DrawGeometry(dark,null,grin);d.DrawGeometry(Brushes.White,null,teeth);
                Oval(d,pink,6,18,21,6);d.Pop();d.Pop();d.Pop();
            }
            if(p.Shades>.001){
                d.PushTransform(new TranslateTransform((ex+fx)*.5,ey-72*(1-p.Shades)));
                d.PushOpacity(p.Shades);d.PushTransform(new ScaleTransform(1.22,1.41));
                d.DrawGeometry(navy,null,glasses);d.DrawGeometry(null,glint,sheen);
                d.Pop();d.Pop();d.Pop();
            }
            d.Pop();d.Pop();d.Pop();d.Pop();d.Pop();
        }
        // Each reaction has its own timing. A fast attack with a slower settle reads at icon size.
        static double Cue(double t,double start,double peak,double release,double end){
            return E((t-start)/(peak-start))*E((end-t)/(end-release));
        }
        static void CrackUp(ref Pose p,double t,double amount){
            double laugh=Hill(t*2.93+.18*Sin(t*1.9)),rock=Hill(t*.74+.055*Sin(t));
            p.Nod+=amount*(18-42*rock-8*laugh);
            p.Lean-=amount*(4+21*rock+6*laugh);
            p.Squash+=amount*(.19*(1-rock)+.12*laugh-.08);
            p.Arm-=amount*(5+22*laugh);
            p.Step-=amount*rock*27;p.Kick+=amount*14*laugh;
            p.Shut+=amount*(.36+.69*rock+.25*laugh);p.Laugh+=amount*(.55+.65*laugh);
        }
        static double Taps(double s){
            return Cue(s,.84,1.29,1.45,1.77)+Cue(s,2.19,2.37,2.43,2.66)+Cue(s,2.68,2.83,2.92,3.35);
        }
        static Pose Act(double s,int scene,int i,double a){
            double t=s-.31*i,beat=Sin(t/2);
            var p=new Pose{Nod=beat*4,Squash=.024*Sin(s/3+i*.15),Shut=Arc((t%3.3-2.55)/.22)};
            switch(scene){
                case 0: { // Three pokes. One keeps a straight face until the other cracks up.
                    double tap=Taps(s),watch=Gate(s,0,3.7,.48);
                    if(i==1){
                        p.Reach=tap;p.Nod+=watch*19-tap*11;p.X=51*tap;
                        p.Lean=-6*watch;p.Squash+=tap*.13;
                        p.Stare=Gate(s,.24,3.17,.34);
                        CrackUp(ref p,s,Gate(s,3,6.18,.41));
                        p.Nod+=Gate(s,6.16,7.3,.32)*16;
                        p.Stare+=Gate(s,6.22,7.4,.22);
                    }else{
                        p.Stare=Gate(s,.23,5.1,.55);
                        double recoil=Arc((s-1.26)/.61)+.56*Arc((s-2.36)/.42)+1.15*Arc((s-2.81)/.72);
                        p.X=-74*recoil;p.Lean=-17*recoil;p.Arm=-37*recoil;
                        p.Nod+=14*watch-32*recoil;p.Jump=85*recoil;
                        p.Squash+=.11*recoil+.2*Gate(s,4.61,5.53,.38);
                        p.Shut+=Arc((s-4.85)/.42);
                        CrackUp(ref p,t+.47,Gate(s,5.24,7.48,.29));
                    }
                    double finale=Gate(t,7.24,11.51,.57);
                    CrackUp(ref p,t*1.18,finale);
                    p.Jump+=finale*Hill(t*1.57)*91;
                    break;
                }
                case 1: { // A hesitant bump, a running start, then one gets bowled over.
                    double bump=Gate(s,.65,1.68,.32),back=Cue(s,1.32,1.71,1.92,2.44);
                    double charge=Cue(s,2.55+i*.46,3.81+i*.23,4.53,5.09);
                    double hit=Cue(s,4.64,5.12,5.27,5.6);
                    double wind=charge*(.68+.32*Hill(t*3.2));
                    double rebound=Arc((s-5.22)/(i==1?.76:1.16));
                    p.X=78*bump-84*back-145*charge+101*hit-113*rebound;
                    p.Lean=-13*bump-11*back-8*wind-22*hit-(i==0?35:18)*rebound;
                    p.Squash+=.12*bump+.24*wind+.14*hit-.06*rebound;
                    p.Nod+=16*wind-24*hit-16*rebound+20*back;
                    p.Jump=135*back+(i==0?206:96)*rebound;
                    p.Arm=-31*wind-44*rebound;p.Kick=-51*rebound+30*charge*Sin(t*3.2);
                    p.Step=28*back-p.Kick*.48;p.Shut+=hit;p.Laugh=rebound;
                    if(i==0){
                        double fallen=Cue(s,5.88,6.52,8.89,9.78);
                        p.Lean-=fallen*(86+7*Sin(s*1.6));p.X+=fallen*71;
                        p.Jump-=fallen*105;p.Kick-=fallen*(34+27*Sin(s*2.2));
                        p.Step-=fallen*(32-31*Sin(s*2.2));p.Stare=fallen;
                        p.Jump+=139*Arc((s-8.89)/.99);
                    }else{
                        p.Nod+=29*Gate(s,6.13,7.72,.36);p.Stare=Gate(s,6.1,7.4,.3);
                        CrackUp(ref p,s,Gate(s,7.29,9.76,.22));
                    }
                    CrackUp(ref p,t,Gate(t,9.73,11.68,.4));break;
                }
                case 2: { // Show-off, spectator, imitation, faceplant and recovery.
                    double v=i==0?s:s-4.51;
                    double flex=Gate(v,.18,1.34,.44),kick=Arc((v-1.04)/.84);
                    double prep=Gate(v,1.81,2.52,.26);
                    double turn=E((v-2.38)/1.12),leap=Arc((v-2.38)/1.12);
                    double fail=i==0?0:Cue(v,3.06,3.56,5.23,5.99);
                    double land=Arc((v-3.44)/.52);
                    p.X=-47*kick+34*Sin(turn)-38*leap+67*fail;
                    p.Lean=-20*kick-360*turn+88*fail+7*fail*Sin(v*2.1);
                    p.Squash+=.13*flex+.24*prep+.19*land;
                    p.Nod+=18*prep-17*kick-21*leap;
                    p.Jump=63*kick+236*leap-101*fail+118*Arc((v-5.2)/.84)*(i==0?0:1);
                    p.Step=-68*kick-47*leap+fail*(16+24*Sin(v*2));
                    p.Kick=-38*leap+fail*(14-24*Sin(v*2));
                    p.Arm=-51*flex-38*kick-29*leap-36*fail;p.Shut+=fail;p.Laugh=kick+leap;
                    if(i==1){
                        p.Nod+=13*Gate(s,.31,2.39,.56)-27*Gate(s,2.33,3.57,.48);
                        p.Stare=Gate(s,1.53,4.24,.4);p.Jump+=88*Arc((s-3.53)/.6);
                    }else{
                        p.Nod+=19*Gate(s,4.9,6.87,.51)-27*Gate(s,6.91,8.04,.51)+20*Gate(s,8,8.62,.2);
                        p.Stare=Gate(s,7.67,8.7,.25);
                        CrackUp(ref p,s,Gate(s,8.58,11.65,.27));
                    }
                    break;
                }
                case 3: { // A solo, a reply, then a duet that knocks a pair of shades loose.
                    double solo=i==0?Gate(s,.55,3.87,.48):Gate(s,3.26,6.84,.48);
                    double duet=Gate(t,6.28,10.48,.61),dance=solo+duet;
                    double step=Sin(t/1.34+.08*Sin(t)),bounce=Hill(t/.67);
                    p.Shades=i==0?Cue(s,.18,.71,9.36,9.62):Cue(s,3,3.47,10.87,11.31);
                    p.Stare=Gate(s,.28,6.69,.32)*(1-solo);
                    p.X=dance*(i==0?1:-1)*step*78;
                    p.Lean=dance*(16*step-9);
                    p.Squash+=dance*(.16*Hill(t/.67+.43)-.04);
                    p.Nod+=dance*(17*Sin(t/.67)-7)+13*p.Stare;
                    p.Jump=dance*bounce*123;
                    p.Arm=-dance*(33+29*step);p.Kick=46*dance*step;p.Step=-44*dance*step;
                    p.Laugh=bounce*dance;
                    if(i==0)p.Stare+=Gate(s,9.63,11.43,.34);
                    else CrackUp(ref p,t,Gate(s,10.38,11.62,.3));
                    break;
                }

                case 4: { // Both follow the ball. Take turns heading it across the gap.
                    double play=1-E((s-9.43)/.18);
                    a*=play;
                    double b=(s+3.2-1.6*i)%3.2;
                    double hit=Arc((b-1.2)/.79),dip=Arc((b-.58)/.71);
                    p.Nod-=a*(17+11*hit-22*dip);
                    p.Squash+=a*(.18*dip+.043*hit+.13*Arc((b-1.91)/.45));
                    p.X=a*(16*hit-53*dip);
                    p.Jump=hit*57*a;p.Lean=-a*(10+10*dip-12*hit);
                    p.Kick=a*(13*dip-39*hit);p.Step=-a*hit*33;
                    p.Arm=-a*(10+35*hit);p.Shut+=hit*play;p.Laugh=hit*a;
                    if(i==1){
                        double bonk=Arc((s-9.53)/.89);
                        p.Stare=Gate(s,9,11.72,.33);p.Nod-=bonk*29;p.Lean-=bonk*23;
                        p.Squash+=.29*bonk;p.Arm-=51*bonk;
                    }else CrackUp(ref p,s,Gate(s,9.58,11.7,.32));
                    break;
                }
                case 5: { // Nodding off, one giant bubble, then a startled jump.
                    double doze=Gate(s,1+i*.42,8.49,1.25),breath=Hill(t/2.1);
                    double jump=Arc((t-8.02)/1.24),settle=Arc((t-9.25)/.51);
                    p.Squash+=doze*(.29+.13*breath)+.24*settle;
                    p.Nod+=doze*(17+11*breath)-jump*25+settle*13;
                    p.Lean=-doze*14-jump*24;
                    p.Shut+=doze;p.Jump=258*jump;
                    p.Kick=33*jump;p.Step=-45*jump;p.Arm=-56*jump;
                    p.Laugh=jump+Gate(t,9.5,11.46,.47)*Hill(t/.45);
                    p.Nod-=17*p.Laugh;p.Squash+=.14*p.Laugh;break;
                }
            }
            return p;
        }
        static void Props(DrawingContext d,int scene,double s,double a){
            if(scene==0){
                for(int i=0;i<2;i++){
                    double q=(s-(i==0?5.34:3.25))%1.24/1.24;
                    if(q<0)continue;
                    Badge(d,droplet,aqua,null,(i==0?-1:1)*(342+369*q),-348-183*Arc(q)+155*q,77*Arc(q)*a,i==0?61:-61);
                }
            }else if(scene==1){
                double q=s<3?(s-.92)/.58:(s-5.03)/.77;
                Badge(d,burst,sun,flare,0,67-135*q,148*Arc(q),49*q);
            }else if(scene==2){
                for(int j=0;j<3;j++){
                    double q=(s+j*.1-(s<6?3.36:7.89))/1.05;
                    Badge(d,burst,sun,flare,(s<6?-335:335)-192+193*j,407-108*Arc(q),61*Arc(q)*a,q*81);
                }
            }else if(scene==3){
                double slip=(s-9.35)/1.36;
                if(slip>0&&slip<1){
                    double r=1.18*Gate(slip,0,1,.18);
                    d.PushTransform(new MatrixTransform(r,0,0,r,-234+162*slip,-312+786*slip*slip-141*Arc(slip)));
                    d.PushTransform(new RotateTransform(530*slip));d.DrawGeometry(navy,null,glasses);
                    d.DrawGeometry(null,glint,sheen);d.Pop();d.Pop();
                }
                for(int j=0;j<3;j++){
                    double q=(s+j*.6)%1.87/1.87;
                    Badge(d,note,j==1?red:blue,null,(j-1)*537+63*Sin(q),-141-q*369,91*Arc(q)*a,21*Sin(q));
                }
            }else if(scene==4){
                double b=s%1.6/1.6,arc=Arc(b),x=(((int)(s/1.6)%2)==0?1:-1)*(1-2*b)*264;
                double r=119*Gate(s,.33,11.2,.56);
                if(r>0){
                    d.PushTransform(new MatrixTransform(r,0,0,r,s<9.6?x:264-592*E((s-9.6)/1.64),s<9.6?-393-144*arc:-393+858*E((s-9.6)/1.56)-214*Arc((s-10.51)/.83)));
                    d.PushTransform(new RotateTransform(290*s));
                    Oval(d,Brushes.White,0,0,1,1);d.DrawGeometry(red,null,stripe);
                    Oval(d,aqua,0,0,.24,.24);d.DrawEllipse(null,rim,new Point(),1,1);
                    d.Pop();d.Pop();
                }
            }else{
                double puff=Gate(s,2,8.24,.42);
                if(puff>0){
                    double r=puff*(65+54*Hill(s/2.1)+108*E((s-6.2)/1.82));
                    double y=-152-71*Hill(s/2.1);
                    d.DrawEllipse(bubble,soap,new Point(0,y),r,r);
                    Oval(d,Brushes.White,-r*.37,y-r*.46,r*.19,r*.14);
                    for(int k=-1;k<=1;k+=2){
                        double q=(s+.42*k)%1.7/1.7;
                        Badge(d,zed,null,sleepPen,k*(430+166*q),-238-284*q,83*puff*Arc(q),-11*k);
                    }
                }
                for(int k=0;k<9;k++){
                    double q=(s-8.04)/.85,angle=Tau*k/9;
                    Badge(d,droplet,aqua,null,(128+360*q)*Math.Sin(angle),-202-(128+285*q)*Math.Cos(angle),68*Arc(q),angle*360/Tau);
                }
            }
        }
        public static void Draw(DrawingContext d,Skin skin,Point center,double width,double phase,bool panel=false,bool cheer=false){
            double total=(phase%1)*Full,s=total%Seconds;
            int scene=(panel?3:0)+(int)(total/Seconds);
            double a=Gate(s,0,Seconds,.64);
            if(cheer){scene=0;s=7.6+phase*4.4;a=Gate(phase,0,1,.15);}
            double scale=width/1416;
            d.PushTransform(new MatrixTransform(scale,0,0,scale,center.X,center.Y));
            double zoom=1-a*(scene==4?.27:scene==1?.23:scene==2?.26:scene==5?.17:scene==3?.16:.105);
            if(scene==2)zoom-=.073*(Gate(s,2.12,3.91,.43)+Gate(s,6.63,10.48,.43));
            for(int i=0;i<2;i++){
                var p=Act(s,scene,i,a);
                if(cheer){p=new Pose();CrackUp(ref p,s,a);p.Jump=117*a*Hill(phase*2);}
                Actor(d,skin.PairInk[i],i,p,zoom);
            }
            if(!cheer)Props(d,scene,s,a);
            d.Pop();
        }
    }
}
