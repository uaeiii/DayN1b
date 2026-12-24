using System;
using System.Windows;
using System.Windows.Media;

// The source texture stays untouched. Joint pivots and masks refer to the portrait's 1254px design space.
partial class DayN1b {
    static partial class SoloRig {
        // Cap only these small loops. Hidden views detach their clocks.
        public static System.Windows.Media.Animation.DoubleAnimation Loop(){
            if(!watch.IsRunning)watch.Start();
            var a=new System.Windows.Media.Animation.DoubleAnimation(0,1,TimeSpan.FromSeconds(ShowSeconds)){
                BeginTime=TimeSpan.FromSeconds(-CurrentPhase*ShowSeconds),
                RepeatBehavior=System.Windows.Media.Animation.RepeatBehavior.Forever};
            System.Windows.Media.Animation.Timeline.SetDesiredFrameRate(a,24);
            a.Freeze();return a;
        }
        public enum Action { Snack, Peek, Cheer, Wake }
        static readonly Rect atlas=new Rect(0,0,1254,1254);
        public static bool Active(Skin s){return s!=null && s.Animation=="solo" && s.Art!=null;}
        static Geometry G(string path){var g=Geometry.Parse(path);g.Freeze();return g;}
        static readonly Geometry
            tail=G("M910 846 L1120 810 L1254 750 V1254 H985 L952 1110 L987 1095 Q950 984 886 955Z"),
            skirt=G("M0 1254 V817 L212 790 L295 810 L844 796 L880 846 L879 942 L864 965 Q930 966 989 1100 L976 1254Z"),
            apron=G("M279 890 Q546 819 804 889 L790 1031 Q721 1135 429 1105 Q326 1067 268 1010Z"),
            face=G("M0 0 H1254 V755 L1137 792 L985 839 L915 847 Q884 775 772 789 L641 859 H370 L313 799 Q276 781 211 816 L0 825Z"),
            curl=G("M544 135 C533 44 676 -60 774 32 Q843 113 735 152 L686 107 Q621 111 675 231 Q571 227 544 135Z"),
            arms=G("M306 787 Q332 778 365 806 Q409 765 444 774 Q463 737 509 748 Q540 722 566 745 Q601 735 621 761 Q678 757 692 797 L739 815 Q753 792 800 790 C887 785 941 875 918 962 Q895 1018 797 1027 Q730 1057 658 1019 Q635 1047 611 1046 L604 1080 Q521 1099 443 1082 L434 1050 Q373 1037 352 1012 Q277 1039 201 980 C139 925 184 803 306 787Z"),
            leftEye=G("M318 480 Q343 486 385 459 Q466 432 507 522 L502 527 Q527 592 475 619 Q403 598 345 604 Q320 575 346 516 Q326 510 318 480Z"),
            rightEye=G("M641 526 Q661 509 657 503 Q711 418 806 468 Q857 503 891 496 Q885 523 854 533 Q873 599 830 619 Q721 604 652 621 Q625 578 650 530Z"),
            lashes=G("M334 549 Q404 472 488 553 M672 554 Q753 470 841 544 M349 535 L322 524 M829 532 L858 517"),
            closed=G("M338 546 Q404 607 482 554 M669 552 Q757 605 837 544"),
            smile=G("M506 629 Q555 650 621 624 Q595 732 551 710 Q521 701 506 629Z"),
            tongue=G("M535 683 Q563 653 595 683 Q561 727 535 683Z");
        static readonly Brush blouse=ColorOf("#1A2450"), curlBase=ColorOf("#3561FA"),navy=ColorOf("#0B1034"),skin=ColorOf("#FFE3D6"),pink=ColorOf("#FF8686"),
            blush=ColorOf("#77FF7A79"),lip=ColorOf("#591D29"),blue=ColorOf("#B9CDF4");
        static readonly Pen lashPen=InkPen(navy,27),thinPen=InkPen(navy,11);
        static Pen InkPen(Brush b,double width){
            var p=new Pen(b,width){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
            p.Freeze();return p;
        }
        static double Ease(double x){x=Clamp(x,0,1);return x*x*(3-2*x);}
        static double Pulse(double t,double start,double rise,double fall,double end){
            return Ease((t-start)/(rise-start))*(1-Ease((t-fall)/(end-fall)));
        }
        // Keep the original high-quality clipping and bitmaps, but retain the immutable
        // drawing commands between frames. Only the transforms and expression animate.
        static void Layer(DrawingContext dc,Skin s,Geometry shape){
            if(s.Parts==null)s.Parts=new System.Collections.Generic.Dictionary<Geometry,DrawingGroup>(5);
            DrawingGroup part;
            if(!s.Parts.TryGetValue(shape,out part)){
                part=new DrawingGroup();
                using(var layer=part.Open()){
                    layer.PushClip(shape);
                    if(shape==face)layer.PushClip(noCurl);
                    layer.DrawImage(s.Art,atlas);
                    if(shape==face)layer.Pop();
                    layer.Pop();
                }
                part.Freeze();s.Parts.Add(shape,part);
            }
            dc.DrawDrawing(part);
        }
        static void Expression(DrawingContext dc,double blink,double happy,double bite){
            if(blink>.48){
                dc.DrawGeometry(skin,null,leftEye);
                dc.DrawGeometry(skin,null,rightEye);
                dc.DrawGeometry(null,lashPen,happy>.1?lashes:closed);
            }
            if(happy>.01||bite>.01){
                dc.PushOpacity(Math.Max(happy,bite));
                dc.DrawEllipse(skin,null,new Point(562,660),80,56);
                if(happy>.01){
                    dc.DrawGeometry(lip,null,smile);dc.DrawGeometry(pink,null,tongue);
                }else{
                    dc.DrawEllipse(lip,null,new Point(560,663),30,33);
                }
                dc.DrawEllipse(blush,null,new Point(354,651),72,41);
                dc.DrawEllipse(blush,null,new Point(783,656),78,43);
                dc.Pop();
            }
        }
        public static void Draw(DrawingContext dc,Skin s,Point c,double width,double t,Action act,bool cycle=false){
            double z=width/1254.0;
            if(!cycle&&(t<=.001||t>=.999)){
                dc.DrawImage(s.Art,new Rect(c.X-width/2,c.Y-width/2,width,width));return;
            }
            bool party=act==Action.Cheer, snack=act==Action.Snack, wake=act==Action.Wake;
            double a=Math.Sin(Math.PI*t), beat=Math.Sin(2*Math.PI*t), flutter=Math.Sin(4*Math.PI*t);
            if(cycle)a=a*a;
            double eat=snack?Pulse(t,.22,.44,.57,.77):0;
            double joy=party?Pulse(t,.09,.22,.63,.86):0;
            double blink=snack?Math.Max(Pulse(t,.07,.105,.14,.185),Pulse(t,.40,.47,.61,.69)):
                party?joy:Pulse(t,.12,.18,.26,.34);
            double lift=party?Pulse(t,.08,.27,.54,.81):eat;
            double breath=18*a, rise=party?105*Math.Pow(Math.Sin(2*Math.PI*t),2)*a:0;
            double tilt=(wake?12:party?7:10)*beat*a;
            double bob=snack?36*eat+14*flutter*a:wake?-35*a:(party?-60*joy:-20*a);
            double tailSwing=19*flutter*a,curlSwing=-20*flutter*a,lean=beat*22*a,turn=0;
            double bowl=(party?151:129)*lift+6*a,roll=(party?5:3)*flutter*a;
            if(cycle){
                var p=Act(t);
                tilt=p.Tilt;bob=p.Nod;lean=p.Lean;turn=p.Turn;
                tailSwing=p.Tail;curlSwing=p.Curl;blink=p.Blink;joy=p.Joy;eat=p.Open;
                bowl=p.Lift;roll=p.Roll;lift=bowl/150;
                breath=p.Breath;rise=p.Jump*(width>60?.62:width<36?.43:1);
            }
            dc.PushTransform(new MatrixTransform(z,0,0,z,c.X-width/2,c.Y-width/2-(breath+rise)*z));
            dc.PushTransform(new RotateTransform(turn,627,750));
            dc.PushTransform(new RotateTransform(tailSwing,943,1038));
            Layer(dc,s,tail);dc.Pop();
            Layer(dc,s,skirt);
            // Apron fabric revealed as the arms rise.
            dc.DrawGeometry(Brushes.White,null,apron);
            if(lift>.05){
                dc.DrawEllipse(blouse,null,new Point(265,892-58*lift),87,97);
                dc.DrawEllipse(blouse,null,new Point(819,910-65*lift),86,106);
                dc.DrawEllipse(Brushes.White,null,new Point(542,985),230,104);
                dc.DrawEllipse(blue,null,new Point(527,1033-98*lift),117,26);
            }
            dc.PushTransform(new TranslateTransform(lean,bob));
            dc.PushTransform(new RotateTransform(tilt,566,680));
            Layer(dc,s,face);
            dc.DrawEllipse(Brushes.White,null,new Point(628,149),76,66);
            dc.DrawEllipse(curlBase,null,new Point(625,217),58,17);
            dc.PushTransform(new RotateTransform(curlSwing-tilt*.42,648,204));
            Layer(dc,s,curl);dc.Pop();
            Expression(dc,blink,joy,eat);
            dc.Pop();dc.Pop();
            dc.PushTransform(new TranslateTransform(lean*.35,-bowl));
            dc.PushTransform(new RotateTransform(roll,550,903));
            Layer(dc,s,arms);
            dc.Pop();dc.Pop();dc.Pop();dc.Pop();
            if(cycle)Signs(dc,c,width,t);
        }
        static readonly Geometry noCurl=WithoutCurl();
        static Geometry WithoutCurl(){
            var g=Geometry.Combine(new RectangleGeometry(atlas),curl,GeometryCombineMode.Exclude,null);
            g.Freeze();return g;
        }
    }
}
