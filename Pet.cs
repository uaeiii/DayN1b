using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

partial class DayN1b {
    // Articulated pets loop while visible. Other pets retain their intermittent idle motions.
    sealed class Pet : FrameworkElement {
        public readonly Skin Palette;
        public readonly Dock Side;
        readonly bool reward;
        DispatcherTimer idle;
        public static readonly DependencyProperty BeatProperty=DependencyProperty.Register("Beat",typeof(double),typeof(Pet),
            new FrameworkPropertyMetadata(0.0,FrameworkPropertyMetadataOptions.AffectsRender));
        public double Beat {get{return (double)GetValue(BeatProperty);} set{SetValue(BeatProperty,value);}}
        public Pet(Skin s,Dock side,bool live,bool panelEffect=false){
            Palette=s; Side=side; reward=panelEffect;
            Width=Height=80;
            if(panelEffect&&HasPetLoop(s)){Width=100;Height=82;}
            ClipToBounds=true;IsHitTestVisible=!panelEffect;
            RenderOptions.SetBitmapScalingMode(this,BitmapScalingMode.HighQuality);
            if(HasPetLoop(s)){
                loop=live;
                Loaded+=delegate{SyncLoop();};
                IsVisibleChanged+=delegate{SyncLoop();};
            }else if(live&&!reward){
                Loaded+=delegate{
                    if(idle==null){
                        idle=new DispatcherTimer(DispatcherPriority.Background);
                        idle.Tick+=delegate{
                            if(IsVisible)Play(1560);
                            idle.Interval=TimeSpan.FromSeconds(6+DateTime.Now.Second%3);
                        };
                    }
                    idle.Interval=TimeSpan.FromMilliseconds(720);idle.Start();
                };
            }
            Unloaded+=delegate{if(idle!=null)idle.Stop();StopBeat();};
        }
        bool celebrating,loop;
        int generation;
        public bool Looping {get{return loop&&!celebrating&&IsVisible&&HasAnimatedProperties;}}
        public void SetLoop(bool on){
            if(!HasPetLoop(Palette))return;
            loop=on;SyncLoop();
        }
        void StopBeat(){
            generation++;celebrating=false;
            BeginAnimation(BeatProperty,null);
        }
        void SyncLoop(){
            StopBeat();
            if(loop&&IsVisible&&IsLoaded)
                BeginAnimation(BeatProperty,DuoRig.Active(Palette)?DuoRig.Loop(reward):reward?SoloRig.MemoLoop():SoloRig.Loop());
        }
        public void Play(int ms,bool completed=false){
            int ticket=++generation;
            celebrating=completed;
            var animation=new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(ms)){FillBehavior=FillBehavior.Stop};
            if(loop)animation.Completed+=delegate{if(ticket==generation)SyncLoop();};
            BeginAnimation(BeatProperty,animation);
        }
        static double Ease(double p){p=Clamp(p,0,1);return p*p*(3-2*p);}
        static double Wave(double t){return Math.Sin(Math.PI*Clamp(t,0,1));}
        static readonly Brush hitPaint=ColorOf("#01000000"),sea=ColorOf("#229FFE"),deep=ColorOf("#133875"),cyan=ColorOf("#88FAFF"),
            pearl=ColorOf("#AAF5FFFF"),foam=ColorOf("#7151C9FF"),glow=ColorOf("#FFF689"),honey=ColorOf("#F09011"),
            amber=ColorOf("#7A3B0A"),brown=ColorOf("#713713"),eye=ColorOf("#87BC53"),mouth=ColorOf("#411B11");
        static readonly Brush gold=Light("#FFF17B","#F6A111"),cream=Light("#FFF4CD","#F2BC83");
        static Brush Light(string center,string rim){
            var b=new RadialGradientBrush(((SolidColorBrush)ColorOf(center)).Color,((SolidColorBrush)ColorOf(rim)).Color);
            b.GradientOrigin=new Point(.34,.22);b.RadiusX=b.RadiusY=.7;b.Freeze();return b;
        }
        static Geometry PathOf(string data){var g=Geometry.Parse(data);g.Freeze();return g;}
        static readonly Geometry star=PathOf("M0 -1 Q.13 -.13 1 0 Q.13 .13 0 1 Q-.13 .13 -1 0 Q-.13 -.13 0 -1Z"),
            fin=PathOf("M-9 2 Q-14 2 -17 -4 Q-13 -5 -11 -2 Q-11 -6 -7 -7 Q-6 -2 -9 2Z"),
            flipper=PathOf("M-3 1 Q-3 6 -8 5 Q-8 2 -5 0Z"),
            foot=PathOf("M-6 9 L-5 16 Q-1 18 -1 15 L-1 9 Z"),
            grin=PathOf("M-3 0 Q1 1 5 -1 Q2 6 -3 0 Z"),
            lips=PathOf("M-2 0 Q1 .5 4 -.6 Q1 2 -2 0Z");
        static void Oval(DrawingContext dc,Brush b,double x,double y,double w,double h){
            dc.DrawEllipse(b,null,new Point(x,y),w,h);
        }
        static Pen Stroke(Brush brush,double width){
            var pen=new Pen(brush,width);pen.Freeze();return pen;
        }
        static readonly Pen bubbleEdge=Stroke(cyan,1.25),whaleEdge=Stroke(deep,1.1);
        static void Spark(DrawingContext dc,bool sun,double x,double y,double r){
            if(r<.12)return;
            if(sun){
                dc.PushTransform(new MatrixTransform(r,0,0,r,x,y));
                dc.DrawGeometry(glow,new Pen(honey,.8/r),star);dc.Pop();
            }else{
                dc.DrawEllipse(foam,r*.55>=1.25?bubbleEdge:new Pen(cyan,r*.55),new Point(x,y),r,r);
                Oval(dc,Brushes.White,x-r*.32,y-r*.35,r*.25,r*.22);
            }
        }
        // A tiny original whale. The tail beats independently of the flipper and the spray.
        static void Swim(DrawingContext dc,double x,double y,double t,double size,int dir){
            dc.PushTransform(new MatrixTransform(dir*size,0,0,size,x,y));
            dc.PushTransform(new RotateTransform(16*Math.Sin(t*2*Math.PI)-6));
            var outline=whaleEdge;
            dc.PushTransform(new RotateTransform(24*Math.Sin(6*Math.PI*t),-9,1));
            dc.DrawGeometry(sea,outline,fin);dc.Pop();
            dc.DrawEllipse(sea,outline,new Point(0,0),10,7.7);
            Oval(dc,pearl,1.1,3.8,7,3.2);
            dc.DrawGeometry(deep,null,flipper);
            Oval(dc,deep,4,-1,1.35,1.7);Oval(dc,Brushes.White,4.4,-1.7,.45,.5);
            Oval(dc,cyan,6.5,1,1.7,.8);
            double spray=Wave(t*1.45-.18);
            for(int k=-1;k<=1;k++){
                double h=(k==0?11:7)*spray;
                if(h>0)Spark(dc,false,k*6*spray,-8-h,1.75*spray);
            }
            dc.Pop();dc.Pop();
        }
        // Two independent articulated poses based on the supplied belly-laugh reference.
        static void Laugh(DrawingContext dc,double x,double y,double t,int dir,double size){
            double a=Wave(t),laugh=a*(.5-.5*Math.Cos(t*8*Math.PI)),hop=3.6*laugh;
            dc.PushTransform(new MatrixTransform(dir*size,0,0,size,x,y-hop));
            dc.PushTransform(new RotateTransform(-1-8*laugh,0,11));
            var line=new Pen(amber,.62);
            dc.DrawGeometry(honey,line,foot);
            dc.PushTransform(new ScaleTransform(-1,1));dc.DrawGeometry(honey,line,foot);dc.Pop();
            dc.DrawEllipse(gold,line,new Point(0,1),10.4,12.8);
            Oval(dc,cream,2.5,4,7.5,7.4+.6*laugh);
            dc.PushTransform(new RotateTransform(-16*laugh,2,-7));
            Oval(dc,gold,1,-8,8.1,7.8);
            dc.DrawEllipse(gold,line,new Point(2.65,-13),6.25,5.85);
            double blink=1-.9*Wave((t-.57)*13);
            foreach(double u in new[]{2.0,7.65}){
                dc.DrawEllipse(eye,line,new Point(u,-14),1.95,2.15*blink);
                Oval(dc,Brushes.Black,u+.55,-14,1,1.35*blink);
                Oval(dc,Brushes.White,u+.98,-14.62,.4,.44*blink);
            }
            dc.PushTransform(new MatrixTransform(1,0,0,.87+1.1*laugh,4,-11.8));
            dc.DrawGeometry(mouth,null,grin);dc.DrawGeometry(Brushes.White,null,lips);dc.Pop();dc.Pop();
            dc.PushTransform(new RotateTransform(-14*laugh,-7,-3));
            dc.DrawLine(new Pen(honey,5){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round},new Point(-7,-2),new Point(-3,4));
            Oval(dc,brown,-2,4,2.7,2.3);
            for(int j=-1;j<=1;j++)Oval(dc,brown,.2,4+j*1.36,1.75,.58);
            dc.Pop();
            Oval(dc,brown,9,4-laugh,1.6,2.3);
            dc.Pop();dc.Pop();
        }
        static Point Position(Dock side,double offset){
            if(side==Dock.Left)return new Point(offset,40);
            if(side==Dock.Right)return new Point(80-offset,40);
            return new Point(40,side==Dock.Top?offset:80-offset);
        }
        static void Pair(DrawingContext dc,Point c,double t,double size){
            Laugh(dc,c.X-11.8*size,c.Y,t,1,size);
            Laugh(dc,c.X+11.8*size,c.Y,Clamp((t-.08)/.92,0,1),-1,size);
        }
        protected override void OnRender(DrawingContext dc){
            double t=Beat,a=Wave(t);
            bool cycling=loop&&!celebrating;
            if(DuoRig.Active(Palette)){
                Point anchor=reward?new Point(50,42):Position(Side,35);
                if(!reward)dc.DrawRectangle(hitPaint,null,new Rect(anchor.X-32,anchor.Y-25,64,50));
                DuoRig.Draw(dc,Palette,anchor,reward?87:60,t,reward,celebrating);
                if(celebrating)Burst(dc,true,anchor,t,39,true);
                return;
            }
            double seconds=SoloRig.Seconds(t);
            int scene=SoloRig.Scene(t);
            double bob=seconds/3.0%1;
            if(cycling){
                a=Wave(bob);a*=a;
                if(scene==2)a*=.45;
            }
            int dir=Side==Dock.Right?-1:1;
            if(reward){
                if(SoloRig.Active(Palette)){
                    SoloRig.Stand(dc,Palette,t,celebrating);
                }
                if(cycling||t<=0||t>=1)return;
                dc.PushOpacity(Math.Min(1,a*3));
                Burst(dc,Palette.Sun,new Point(Width/2,43),t,32,SoloRig.Active(Palette));
                if(!Palette.Sun)Swim(dc,Width-14,65-22*a,t,.77,-1);
                dc.Pop();return;
            }
            var c=Position(Side,20);
            dc.DrawRectangle(hitPaint,null,new Rect(c.X-20,c.Y-20,40,40));
            if(Palette.Sun){
                Pair(dc,Position(Side,20+5*a),t,1.1);
            }else if(SoloRig.Active(Palette)){
                var look=Position(Side,20+9*a);
                SoloRig.Draw(dc,Palette,look,46+4*a,t,SoloRig.Action.Snack,cycling);
            }else{
                dc.DrawImage(Palette.Art,new Rect(c.X-23,c.Y-23,46,46));
            }
            for(int k=0;k<4;k++){
                double x=c.X+dir*(k%2==0?20:-17),y=c.Y+(k<2?-18:17);
                Spark(dc,Palette.Sun,x+dir*a*(4+k),y-a*(3+k),2.1+(k%2)*.85+a);
            }
            if(cycling){
                double tide=Math.Sin(2*Math.PI*bob);
                double x=c.X+dir*(32+9*a), y=c.Y+(Side==Dock.Top?1:-1)*(10+10*a)+6*tide;
                if(scene==1){
                    double chase=Math.Sin(seconds*Math.PI/2);
                    x+=dir*5*chase;
                    y+=17*chase;
                    double splash=Wave((seconds-2.28)/1.55)+Wave((seconds-5.22)/1.8);
                    if(splash>.01){
                        for(int k=0;k<6;k++){
                            double q=k/5.0;
                            Spark(dc,false,x-dir*(6+27*q),y-splash*(14+14*Math.Sin(q*Math.PI)),splash*(2+q));
                        }
                    }
                }else if(scene==2){
                    double snooze=Ease((seconds-2)/1.3)*(1-Ease((seconds-7.6)/.6));
                    y+=snooze*19;
                    x+=dir*6*snooze;
                }
                Swim(dc,x,y,bob,.85,dir);
                if(scene!=2||seconds<2.8||seconds>=7.7)Burst(dc,false,c,bob,32,true);
            }else if(t>0&&t<1){
                dc.PushOpacity(Math.Min(1,a*3));
                if(!Palette.Sun){
                    double x=c.X+dir*(22+19*a), y=c.Y+(Side==Dock.Top?19:-19)*a+8*Math.Sin(t*2*Math.PI);
                    Swim(dc,x,y,t,.9,dir);
                }
                Burst(dc,Palette.Sun,c,t,32,SoloRig.Active(Palette));
                dc.Pop();
            }
        }
        static void Burst(DrawingContext dc,bool sun,Point c,double t,double reach,bool outer=false){
            for(int k=0;k<10;k++){
                double p=Clamp((t-.055*(k%4))*1.21,0,1);
                double r=reach*(.22+.78*(1-(1-p)*(1-p))),theta=k*2.4;
                if(outer)r+=22*(1-p)+4;
                double y=r*Math.Sin(theta)+(sun?14*p*p-7*p:-10*p);
                Spark(dc,sun,c.X+r*Math.Cos(theta),c.Y+y,Wave(p)*(2+k%4));
            }
        }
        // The same timeline runs backwards when the pointer interrupts a close.
        public static void Tide(DrawingContext dc,ClockFace face,Dock side,double t,double dpi){
            Skin s=face.StyleSkin;
            double a=Wave(t),u=Ease((t-.08)/.75);
            var center=Position(side,20+20*u);
            double radius=39*Ease((t-.04)/.81)-2.3*Wave((t-.84)/.16);
            dc.DrawRectangle(hitPaint,null,new Rect(0,0,80,80));
            if(radius>.01){
                dc.DrawEllipse(s.Orb,new Pen(s.Rim,2),center,radius,radius);
                if(!s.Sun && a>.01){
                    dc.PushClip(new EllipseGeometry(center,radius,radius));
                    dc.PushOpacity(a*.7);
                    for(int j=0;j<2;j++){
                        var foamLine=new StreamGeometry();
                        using(var g=foamLine.Open()){
                            double level=80-88*t+j*8;
                            g.BeginFigure(new Point(-20,level),true,true);
                            for(int k=0;k<=10;k++){
                                double x=k*10-10,y=level+4*Math.Sin(k*1.21-7*t+j);
                                g.LineTo(new Point(x,y),true,false);
                            }
                            g.LineTo(new Point(90,85),false,false);g.LineTo(new Point(-20,85),false,false);
                        }
                        dc.DrawGeometry(j==0?cyan:sea,null,foamLine);
                    }
                    dc.Pop();dc.Pop();
                }
            }
            double ink=Ease((t-.46)/.44);
            if(ink>0){
                dc.PushOpacity(ink);
                face.Paint(dc,new Point(40,40+6*(1-ink)),.74+.26*ink,dpi,true);
                dc.Pop();
            }
            if(DuoRig.Active(s)){
                var p=Position(side,35+5*u);
                p.Y+=(18-p.Y)*u;
                DuoRig.Draw(dc,s,p,60-23*u,DuoRig.Phase(false));
            }else if(s.Sun){
                dc.PushOpacity(1-Ease((t-.57)/.35));
                Pair(dc,new Point(center.X,center.Y-17*Wave(t*.9)),t,1.1-.4*u);
                dc.Pop();
            }else{
                if(SoloRig.Active(s)){
                    double slide=Ease(t/.8);
                    var landing=Position(side,20+20*slide);
                    landing.Y+=(18-landing.Y)*slide;
                    double arc=side==Dock.Top?4:-5;
                    landing.Y+=arc*a;
                    landing.Y=Math.Max(15+9*(1-slide),landing.Y);
                    SoloRig.Draw(dc,s,landing,46-16*slide+5*Wave(t*1.65),t,SoloRig.Action.Wake);
                }
                dc.PushOpacity(Ease(t/.15)*(1-Ease((t-.48)/.24)));
                int dir=side==Dock.Right?-1:1;
                Swim(dc,center.X+dir*25*a,center.Y+13*a-22*Ease((t-.33)/.36),t,.97-.29*u,dir);
                dc.Pop();
            }
            if(t>.65&&!HasPetLoop(s)){
                double shine=Wave((t-.65)/.35);
                Spark(dc,s.Sun,40,18,6*shine);
                Spark(dc,s.Sun,24,20,2.5*shine);
                Spark(dc,s.Sun,56,17,3*shine);
            }
            Burst(dc,s.Sun,center,t,37,SoloRig.Active(s));
        }
    }
    Pet cheer;
    void NewSheetPulse(){
        if(skin.Art==null||previewTest||!MotionEnabled||list==null||!panel.IsVisible)return;
        var move=new TranslateTransform();
        list.RenderTransform=move;
        var glide=new DoubleAnimation(6,0,TimeSpan.FromMilliseconds(210)){
            EasingFunction=new QuadraticEase{EasingMode=EasingMode.EaseOut},FillBehavior=FillBehavior.Stop};
        move.BeginAnimation(TranslateTransform.YProperty,glide);
        list.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(.46,1,TimeSpan.FromMilliseconds(170)){FillBehavior=FillBehavior.Stop});
    }
    void Celebrate(bool all){
        if(skin.Art==null||cheer==null||!MotionEnabled)return;
        cheer.Play(SoloRig.Active(skin)?(all?1820:1440):(all?1260:850),true);
        progress.RenderTransformOrigin=new Point(.5,.5);
        var zoom=new ScaleTransform();progress.RenderTransform=zoom;
        var pop=new DoubleAnimationUsingKeyFrames{FillBehavior=FillBehavior.Stop};
        pop.KeyFrames.Add(new LinearDoubleKeyFrame(1,TimeSpan.Zero));
        pop.KeyFrames.Add(new LinearDoubleKeyFrame(.94,TimeSpan.FromMilliseconds(75)));
        pop.KeyFrames.Add(new LinearDoubleKeyFrame(all?1.14:1.08,TimeSpan.FromMilliseconds(180)));
        pop.KeyFrames.Add(new LinearDoubleKeyFrame(1,TimeSpan.FromMilliseconds(360)));
        zoom.BeginAnimation(ScaleTransform.ScaleXProperty,pop);zoom.BeginAnimation(ScaleTransform.ScaleYProperty,pop);
    }
}
