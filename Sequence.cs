using System;
using System.Windows;
using System.Windows.Media;

partial class DayN1b {
    static partial class SoloRig {
        public const int SceneSeconds=12;
        public const int ShowSeconds=3*SceneSeconds;
        static readonly System.Diagnostics.Stopwatch watch=new System.Diagnostics.Stopwatch();
        public static double CurrentPhase {get{return (watch.Elapsed.TotalSeconds/ShowSeconds)%1;}}
        public static int Scene(double t){return (int)(3*(t-Math.Floor(t)));}
        public static double Seconds(double t){return (t-Math.Floor(t))*ShowSeconds%SceneSeconds;}
        static double Sin(double seconds,double period){return Math.Sin(seconds*2*Math.PI/period);}
        static double Blink(double s,double start){return Pulse(s,start,start+.07,start+.19,start+.27);}
        static double Hop(double s,double start,double duration){
            double p=Clamp((s-start)/duration,0,1);
            return 4*p*(1-p);
        }
        public struct Pose {
            public double Tilt,Nod,Lean,Lift,Roll,Tail,Curl,Blink,Joy,Open,Jump,Breath,Turn;
        }
        static Pose Act(double t){
            int scene=Scene(t);
            double s=Seconds(t), envelope=Pulse(s,0,.65,11.4,12);
            double wave=Sin(s,3), wag=Sin(s,2), breath=1-Math.Cos(s*Math.PI*2/3);
            var p=new Pose{Tilt=3*wave,Lean=17*wave,Nod=11*wag,Tail=14*wag,
                Curl=14*Sin(s,1.5),Breath=14*breath,Roll=2*wave};
            if(scene==0){
                // A glance, two different bites with chewing, and a satisfied smile.
                double look=Pulse(s,.15,.8,1.25,1.85);
                double first=Pulse(s,1.6,2.42,3.04,3.64),second=Pulse(s,5.35,5.87,7.0,7.62);
                double bite=first+second;
                double chew=Pulse(s,3.12,3.6,4.9,5.55)+Pulse(s,7.05,7.55,8.95,9.55);
                double happy=Pulse(s,9.18,9.72,10.91,11.56);
                p.Blink=Blink(s,.72)+Pulse(s,2.21,2.35,2.95,3.12)+Blink(s,4.46)+
                    Pulse(s,6.03,6.22,6.94,7.18)+happy;
                p.Open=bite;p.Joy=happy;p.Lift=137*first+153*second+22*chew+36*happy;
                p.Tilt+=9*look-6*first+6*second+7*happy;
                p.Nod+=42*bite+24*chew*Sin(s,.52)-38*happy;
                p.Turn=3*look-3*happy;p.Curl+=10*chew*Sin(s,.52);
                p.Roll+=5*first-5*second;
                p.Jump=46*Hop(s,9.6,.58)+28*Hop(s,10.18,.49);
            }else if(scene==1){
                // Follow the fish, dodge two fountains, then ride the swell.
                double follow=Sin(s,4)*envelope;
                double duck=Pulse(s,2.3,2.67,2.84,3.14)+Pulse(s,5.24,5.55,5.9,6.2);
                double splash=Pulse(s,3.08,3.42,4.3,4.69)+Pulse(s,6.08,6.55,7.68,8.06);
                double surf=Pulse(s,7.87,8.5,10.84,11.75);
                p.Jump=112*Hop(s,3.05,.83)+138*Hop(s,6.04,.96)+
                    70*Hop(s,8.28,.77)+96*Hop(s,9.25,.91)+55*Hop(s,10.38,.73)-30*duck;
                p.Tilt+=8*follow-6*duck;p.Lean+=19*follow;
                p.Turn=7*follow+6*surf*wag;p.Nod+=36*duck-29*splash;
                p.Blink=Blink(s,1.4)+duck+splash+Blink(s,9.01)+Blink(s,10.74);
                p.Joy=splash;p.Open=duck;
                p.Tail+=11*Sin(s,.75);p.Curl+=12*Sin(s,1.2);
                p.Roll+=7*follow;p.Lift=18*breath+47*duck+66*splash;
            }else{
                // Fight sleep, settle into slow breathing, then startle and recover.
                double yawn=Pulse(s,.7,1.23,2.06,2.68),doze=Pulse(s,2.1,3.46,7.69,8.05);
                double start=Pulse(s,7.88,8.1,8.93,9.47);
                double relief=Pulse(s,9.99,10.35,11.18,11.83);
                double nod=Pulse(s,.01,.35,.52,.85)+Pulse(s,2.32,2.58,2.77,3.05);
                p.Blink=Clamp(nod+yawn+doze+Blink(s,9.32)+Blink(s,9.64)+relief,0,1);
                p.Open=yawn+start;p.Joy=relief;
                p.Nod+=38*nod+doze*(44+14*wave)-37*yawn-52*start;
                p.Tilt+=12*doze-8*yawn+5*start*Sin(s,.28);
                p.Turn=5*doze-6*start+3*relief;
                p.Lift=18*doze+100*start;p.Roll+=5*doze;
                p.Jump=148*Hop(s,7.92,.75)+48*Hop(s,8.67,.43);
                p.Tail*=1-.83*doze;p.Curl+=13*start*Sin(s,.31);
                p.Breath+=15*doze*breath;
            }
            return p;
        }
        static readonly Geometry heart=G("M0 7 C-3 4 -11 -1 -7 -6 Q-4 -9 0 -5 Q5 -10 8 -5 C11 0 4 4 0 7Z"),
            snooze=G("M-5 -5 H5 L-5 5 H5"), bang=G("M0 -8 L0 1 M0 6 L0 6.4"),
            gleam=G("M0 -7 Q1 -1 6 0 Q1 1 0 7 Q-1 1 -6 0 Q-1 -1 0 -7Z");
        static readonly Brush rose=ColorOf("#FF4777"),ice=ColorOf("#4273E9"),lemon=ColorOf("#FFC42C");
        static readonly Pen accentBorder=InkPen(Brushes.White,2),whiteEdge=InkPen(Brushes.White,5.4),zEdge=InkPen(ice,2.9),bangEdge=InkPen(rose,3.4);
        static void Symbol(DrawingContext dc,Geometry shape,Point c,double width,double x,double y,double opacity){
            if(opacity<.01)return;
            dc.PushOpacity(Clamp(opacity,0,1));
            double scale=width/64*(.7+.3*opacity);
            dc.PushTransform(new MatrixTransform(scale,0,0,scale,c.X+x*width,c.Y+y*width));
            if(shape==snooze||shape==bang){
                dc.DrawGeometry(null,whiteEdge,shape);
                dc.DrawGeometry(null,shape==bang?bangEdge:zEdge,shape);
            }else dc.DrawGeometry(shape==heart?rose:lemon,accentBorder,shape);
            dc.Pop();dc.Pop();
        }
        static void Signs(DrawingContext dc,Point c,double width,double t){
            double s=Seconds(t);
            switch(Scene(t)){
                case 0:
                    Symbol(dc,heart,c,width,.34,-.26-.14*Hop(s,3.45,1.85),Pulse(s,3.45,3.82,4.76,5.3));
                    Symbol(dc,heart,c,width,-.33,-.24-.12*Hop(s,7.56,1.46),Pulse(s,7.56,7.97,8.5,9.02));
                    Symbol(dc,heart,c,width,.33,-.34+.04*Sin(s,1),Pulse(s,9.26,9.69,10.96,11.47));
                    break;
                case 1:
                    Symbol(dc,gleam,c,width,.35,-.31,Pulse(s,3.12,3.37,3.99,4.43)+Pulse(s,6.09,6.49,7.08,7.58));
                    Symbol(dc,gleam,c,width,-.38,-.25,Pulse(s,8.15,8.68,9.25,9.79));
                    break;
                default:
                    for(int i=0;i<4;i++){
                        double q=Clamp((s-2.67-i*1.15)/1.8,0,1);
                        Symbol(dc,snooze,c,width,-.22-.16*q,-.18-.22*q,Math.Sin(Math.PI*q));
                    }
                    Symbol(dc,bang,c,width,.37,-.32,Pulse(s,7.88,8.05,8.97,9.3));
                    break;
            }
        }
    }
}
