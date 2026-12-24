using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

partial class DayN1b {
    partial class ClockFace : FrameworkElement {
        public Skin StyleSkin;
        static readonly DependencyProperty PeekProperty=DependencyProperty.Register("Peek",typeof(double),typeof(ClockFace),
            new FrameworkPropertyMetadata(0.0,FrameworkPropertyMetadataOptions.AffectsRender));
        public double Phase {get{return (double)GetValue(PeekProperty);}}
        bool lively;
        public ClockFace(){
            RenderOptions.SetBitmapScalingMode(this,BitmapScalingMode.HighQuality);
            IsVisibleChanged+=delegate{EnableLife(lively);};
            Loaded+=delegate{EnableLife(lively);};
            Unloaded+=delegate{StopLife();};
        }
        void StopLife(){
            BeginAnimation(PeekProperty,null);
        }
        public void EnableLife(bool enabled){
            lively=enabled;StopLife();
            if(!lively||!HasPetLoop(StyleSkin)||!IsVisible)return;
            BeginAnimation(PeekProperty,DuoRig.Active(StyleSkin)?DuoRig.Loop(false):SoloRig.Loop());
        }
        public void SetStyle(Skin style){
            StyleSkin=style;lines[0]=lines[1]=null;InvalidateVisual();
        }
        DateTime displayed;
        readonly FormattedText[] lines=new FormattedText[2];
        static readonly Typeface[] fonts={
            new Typeface(new FontFamily("Segoe UI"),FontStyles.Normal,FontWeights.SemiBold,FontStretches.Normal),
            new Typeface(new FontFamily("Segoe UI"),FontStyles.Normal,FontWeights.Bold,FontStretches.Normal)
        };
        public string DateLine,TimeLine;
        public void Update(DateTime now){
            if(displayed.Ticks/TimeSpan.TicksPerMinute==now.Ticks/TimeSpan.TicksPerMinute)return;
            displayed=now;
            DateLine=now.ToString("yyyy.MM.dd",System.Globalization.CultureInfo.InvariantCulture);
            TimeLine=now.ToString("HH:mm",System.Globalization.CultureInfo.InvariantCulture);
            lines[0]=lines[1]=null;
            InvalidateVisual();
        }
        protected override void OnRender(DrawingContext dc){
            Paint(dc,new Point(ActualWidth/2,ActualHeight/2),1,VisualTreeHelper.GetDpi(this).PixelsPerDip);
        }
        DrawingGroup clockInk;
        Point inkCenter;
        FormattedText topLine,bottomLine;
        Skin inkStyle;
        static readonly Geometry glints=Shape("M17 17L18 20 21 21 18 22 17 25 16 22 13 21 16 20Z M63 17L64 20 67 21 64 22 63 25 62 22 59 21 62 20Z M35 68Q40 72 45 68Q40 75 35 68Z"),
            wave=Shape("M31 69Q34 67 37 69T43 69T49 69");
        static Geometry Shape(string path){var shape=Geometry.Parse(path);shape.Freeze();return shape;}
        void DrawClockInk(DrawingContext dc,Point center){
            if(clockInk==null||inkStyle!=StyleSkin||inkCenter!=center||topLine!=lines[0]||bottomLine!=lines[1]){
                var picture=new DrawingGroup();
                using(var ink=picture.Open()){
                    var s=StyleSkin;
                    ink.PushTransform(new TranslateTransform(center.X-40,center.Y-40));
                    var detail=s.Sun?s.Accent:s.Rim;
                    if(s.Sun)ink.DrawGeometry(detail,null,glints);
                    else{
                        var pen=new Pen(detail,1.2);
                        ink.DrawEllipse(null,pen,new Point(18,21),2.1,2.1);
                        ink.DrawEllipse(detail,null,new Point(22,16),1.2,1.2);
                        ink.DrawEllipse(null,pen,new Point(61,18),1.8,1.8);
                        ink.DrawEllipse(detail,null,new Point(64,24),1.4,1.4);
                        ink.DrawGeometry(null,pen,wave);
                    }
                    ink.Pop();
                    for(int i=0;i<2;i++){
                        var line=lines[i];
                        ink.DrawText(line,new Point(center.X-line.Width/2,center.Y+(i==0?0:15)-line.Height/2));
                    }
                }
                picture.Freeze();clockInk=picture;inkCenter=center;inkStyle=StyleSkin;
                topLine=lines[0];bottomLine=lines[1];
            }
            dc.DrawDrawing(clockInk);
        }
        public void Paint(DrawingContext dc,Point center,double size,double dpi,bool transition=false){
            // Shape the two lines once per minute and reuse them through the transition.
            if(size!=1)dc.PushTransform(new ScaleTransform(size,size,center.X,center.Y));
            bool art=StyleSkin.Art!=null;
            if(!art)StyleSkin.Decorate(dc,center);
            else if(size==1&&!transition){
                var s=StyleSkin;
                double h=30,w=h*s.Art.PixelWidth/s.Art.PixelHeight;
                if(w>43){h*=43/w;w=43;}
                if(SoloRig.Active(s))SoloRig.Draw(dc,s,new Point(center.X,center.Y-22),w,Phase,SoloRig.Action.Peek,lively);
                else if(DuoRig.Active(s))DuoRig.Draw(dc,s,new Point(center.X,center.Y-22),37,Phase);
                else dc.DrawImage(s.Art,new Rect(center.X-w/2,center.Y-22-h/2,w,h));
            }
            for(int i=0;i<2;i++){
                if(lines[i]==null||lines[i].PixelsPerDip!=dpi){
                    lines[i]=new FormattedText(i==0?(upper??DateLine):(lower??TimeLine),System.Globalization.CultureInfo.InvariantCulture,
                        FlowDirection.LeftToRight,fonts[i],art?(i==0?11:19.5):(i==0?11.5:22),art&&StyleSkin.Sun?StyleSkin.Ink:Brushes.White,dpi);
                }
                if(art&&size==1&&!transition)continue;
                var line=lines[i];
                dc.DrawText(line,new Point(center.X-line.Width/2,center.Y+(art?(i==0?0:15):(i==0?-11:8))-line.Height/2));
            }
            if(art&&size==1&&!transition)DrawClockInk(dc,center);
            Ring(dc,center);
            if(size!=1)dc.Pop();
        }
    }
    // Each row traces half the outline, from the screen edge to the outer tip.
    // Mirroring the four cubic segments keeps the neck smooth in all orientations.
    class EdgeMotion : FrameworkElement {
        public EdgeMotion(){RenderOptions.SetBitmapScalingMode(this,BitmapScalingMode.HighQuality);}
        static readonly double[] times={0,.14,.34,.51,.66,.81,1};
        static readonly double[][] frames={
            new double[]{2.75, 2.75,14,2.75,25.25,5.5,25.25, 7,25.25,8.25,24,8.25,22, 8.25,19,8.25,15,8.25,12, 8.25,8,8.25,4,8.25,0},
            new double[]{2, 2,14,2,25,5,25, 9,25,7,13,10,10, 12,8,15,8,16,6, 18,4,18,2,18,0},
            new double[]{2, 2,11,2,20,5,20, 9,20,6,8,12,8, 16,8,19,15,28,15, 37,15,43,9,43,0},
            new double[]{3, 3,6,3,10,6,10, 9,10,10,8,13,9, 18,11,19,21,33,21, 45,21,53,12,53,0},
            new double[]{9, 9,6,11,12,15,16, 19,20,25,23,31,23, 37,23,43,20,47,16, 51,12,53,6,53,0},
            new double[]{1, 1,7,3.5,14,8,19, 12.5,24,19,26,26,26, 33,26,39.5,24,44,19, 48.5,14,51,7,51,0},
            new double[]{1, 1,7.9,3.74,13.5,8.62,18.38, 13.5,23.26,20.1,26,27,26, 33.9,26,40.5,23.26,45.38,18.38, 50.26,13.5,53,6.9,53,0}
        };
        readonly double[] f=new double[25];
        public Dock Side;
        public double Phase;
        public ClockFace Face;
        Point Map(double x,double y) {
            double growth=Clamp(Phase/.66,0,1);
            double scale=1+(Diameter-54)*growth/52;
            x=1+(x-1)*scale;
            y=Diameter/2+y*scale;
            if(Side==Dock.Left)return new Point(x,y);
            if(Side==Dock.Right)return new Point(Diameter-x,y);
            if(Side==Dock.Top)return new Point(y,x);
            return new Point(y,Diameter-x);
        }
        static Color Mix(Color a,Color b,double t){
            return Color.FromArgb((byte)(a.A+(b.A-a.A)*t),(byte)(a.R+(b.R-a.R)*t),
                (byte)(a.G+(b.G-a.G)*t),(byte)(a.B+(b.B-a.B)*t));
        }
        protected override void OnRender(DrawingContext dc) {
            if(Face.StyleSkin.Art!=null){
                Pet.Tide(dc,Face,Side,Phase,VisualTreeHelper.GetDpi(this).PixelsPerDip);
                return;
            }
            int i=1;
            while(i<times.Length-1 && Phase>times[i])i++;
            double t=(Phase-times[i-1])/(times[i]-times[i-1]);
            if(i>=5)t=t*t*(3-2*t);

            for(int j=0;j<f.Length;j++)f[j]=frames[i-1][j]+(frames[i][j]-frames[i-1][j])*t;
            var shape=new StreamGeometry();
            using(var g=shape.Open()){
                g.BeginFigure(Map(f[0],0),true,true);
                for(int j=1;j<25;j+=6)
                    g.BezierTo(Map(f[j],-f[j+1]),Map(f[j+2],-f[j+3]),Map(f[j+4],-f[j+5]),true,true);
                for(int j=19;j>=1;j-=6)
                    g.BezierTo(Map(f[j+2],f[j+3]),Map(f[j],f[j+1]),Map(f[j==1?0:j-2],j==1?0:f[j-1]),true,true);
            }
            double blend=Clamp((Phase-.04)/.62,0,1);
            var palette=Face.StyleSkin;
            var fill=new LinearGradientBrush(Mix(palette.StripA,palette.Orb.GradientStops[0].Color,blend),
                Mix(palette.StripB,palette.Orb.GradientStops[1].Color,blend),
                (Side==Dock.Left||Side==Dock.Right?90:0)*(1-blend)+60*blend);
            var stroke=new SolidColorBrush(Mix(Color.FromArgb(194,44,60,71),palette.Rim.Color,blend));
            dc.DrawRectangle(new SolidColorBrush(Color.FromArgb(1,0,0,0)),null,new Rect(0,0,Diameter,Diameter));
            dc.DrawGeometry(fill,new Pen(stroke,1.5+.5*blend),shape);
            double alpha=Clamp((Phase-.47)/.32,0,1);
            if(alpha>0){
                var center=Map((f[0]+f[23])/2+7*(1-alpha),0);
                dc.PushOpacity(alpha);
                Face.Paint(dc,center,.48+.52*alpha,VisualTreeHelper.GetDpi(this).PixelsPerDip);
                dc.Pop();
            }
        }
    }
    EdgeMotion motion;
    readonly System.Diagnostics.Stopwatch clock=new System.Diagnostics.Stopwatch();
    double from,target;
    bool previewTest;
    void StopMotion(){
        if(!clock.IsRunning)return;
        CompositionTarget.Rendering-=Step;
        clock.Reset();
    }
    bool MotionEnabled { get {return skin.Art==null?SystemParameters.ClientAreaAnimation:data.PetMotion;} }
    void Animate(bool opening){
        double goal=opening?1:0;
        if(clock.IsRunning && target==goal)return;
        if(!clock.IsRunning && (dot.Content==ball)==opening)return;
        target=goal;
        from=clock.IsRunning?motion.Phase:1-goal;
        StopMotion();
        if(previewTest||!MotionEnabled||Math.Abs(goal-from)<.001){
            FinishAnimation();return;
        }
        if(motion==null)motion=new EdgeMotion{Face=face};
        motion.Side=docked.Value;motion.Phase=from;motion.InvalidateVisual();
        Put(motion);
        clock.Start();
        CompositionTarget.Rendering+=Step;
    }
    void Step(object sender,EventArgs e){
        double duration=(skin.Art==null?(target==1?360:280):(target==1?570:460))*Math.Abs(target-from);
        double t=clock.Elapsed.TotalMilliseconds/Math.Max(1,duration);
        if(t>=1){FinishAnimation();return;}
        motion.Phase=from+(target-from)*t;
        motion.InvalidateVisual();
    }
    void FinishAnimation(){
        StopMotion();
        if(target==1){Put(ball);RefreshTime();if(!panel.IsVisible)ArmHide();}
        else ShowStrip();
    }
    Border ball;
    Dock? docked;
    void Reveal() {
        StopMotion();
        if(dot.Content!=ball){Put(ball);RefreshTime();}
    }
    void FoldAtEdge() {
        if(focusing||!data.Fold||!docked.HasValue||dot.Content!=ball||panel.IsVisible||pressed||dialog)return;
        Animate(false);
    }
    Grid stripRoot;
    Border stripHit;
    void ShowStrip() {
        var side=docked.Value;
        if(skin.Art!=null){
            hide.Stop();minute.Stop();
            Put(new Pet(skin,side,!previewTest && MotionEnabled));
            return;
        }
        bool vertical=side==Dock.Left||side==Dock.Right;
        if(stripRoot==null){
            var barBorder=Box(null,null,4,0);
            barBorder.BorderBrush=ColorOf("#C22C3C47");barBorder.BorderThickness=new Thickness(1.5);
            stripHit=Box(barBorder,ColorOf("#01000000"),0,0);
            stripRoot=new Grid();stripRoot.Children.Add(stripHit);
        }
        var hit=stripHit;
        var bar=(Border)hit.Child;
        bar.Background=new LinearGradientBrush(skin.StripA,skin.StripB,vertical?90:0);
        bar.Width=vertical?7:52;bar.Height=vertical?52:7;
        // Keep the ball's coordinates fixed. Only the strip and its narrow hit area catch input.
        hit.Width=vertical?11:54;hit.Height=vertical?54:11;
        hit.HorizontalAlignment=vertical?(side==Dock.Left?HorizontalAlignment.Left:HorizontalAlignment.Right):HorizontalAlignment.Center;
        hit.VerticalAlignment=vertical?VerticalAlignment.Center:(side==Dock.Top?VerticalAlignment.Top:VerticalAlignment.Bottom);

        hide.Stop();minute.Stop();Put(stripRoot);
    }
}
