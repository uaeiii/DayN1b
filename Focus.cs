using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using System.Globalization;

partial class DayN1b {
    readonly DispatcherTimer pulse=new DispatcherTimer();
    void ArmPulse(){
        // Align redraws to actual changes in the countdown, including after a delayed tick.
        double delay=(until-DateTime.UtcNow).TotalMilliseconds-(left-1)*1000.0;
        pulse.Interval=TimeSpan.FromMilliseconds(Clamp(delay+10,30,1010));pulse.Start();
    }
    bool focusing,paused,resting;
    DateTime until;
    int left,total;
    Todo focused;
    string TimeLeft {get{return (left/60).ToString("00")+":"+(left%60).ToString("00");}}
    string Mode {get{return paused?"已暂停":resting?"休息":"专注";}}
    TextBlock remaining;
    void StartFocus(Todo task,bool rest){
        focused=task;resting=rest;focusing=true;paused=false;
        total=left=60*(rest?data.BreakMinutes:data.FocusMinutes);
        until=DateTime.UtcNow.AddSeconds(total);
        ArmPulse();Reveal();UpdateDial();ArmHide();
    }
    void StopFocus(){
        focusing=false;paused=false;pulse.Stop();focused=null;
        UpdateDial();ArmHide();
    }
    void PauseFocus(){
        if(!focusing)return;
        if(paused){until=DateTime.UtcNow.AddSeconds(left);ArmPulse();}else pulse.Stop();
        paused=!paused;UpdateDial();
    }
    void TickFocus(){
        if(!focusing||paused)return;
        int next=(int)Math.Ceiling((until-DateTime.UtcNow).TotalSeconds);
        if(next<=0){
            focusNotice=(resting?"休息结束":"专注完成")+(focused==null?"":" · "+focused.Text);
            StopFocus();ShowAlerts();
        }else{
            if(next!=left){left=Math.Min(total,next);UpdateDial();}
            ArmPulse();
        }
    }
    void FocusEditor(Todo task,Window win){
        win.Title="专注与番茄钟";
        var body=Body(win);
        if(focusing){
            Header(body,focused==null?(resting?"短暂休息":"自由专注"):focused.Text);
            remaining=Caption(Mode+"   "+TimeLeft,24,Accent,true);body.Children.Add(remaining);
            win.Closed+=delegate{remaining=null;};
            Primary(body,paused?"继续":"暂停",delegate{PauseFocus();win.Close();});
            ActionButton(body,"结束计时",delegate{StopFocus();win.Close();});return;
        }
        Header(body,task==null?"自由专注":task.Text);
        var work=Number(data.FocusMinutes,52);var pause=Number(data.BreakMinutes,52);
        body.Children.Add(Across(Label("专注  ",13),work,Label("  分钟       休息  ",13),pause,Label("  分钟",13)));
        body.Children.Add(Wrap("计时期间悬浮球显示倒计时，不会收成细条。到时可选择休息，退出程序会结束计时。"));
        Action<bool> start=delegate(bool rest){
            int f,b;
            if(!int.TryParse(work.Text,out f)||f<1||f>180||!int.TryParse(pause.Text,out b)||b<1||b>60){
                MessageBox.Show(win,"专注可设 1–180 分钟，休息可设 1–60 分钟。");return;
            }
            data.FocusMinutes=f;data.BreakMinutes=b;Changed();
            StartFocus(rest?null:task,rest);win.Close();panel.Hide();
        };
        Primary(body,"开始专注",()=>start(false));
        ActionButton(body,"先休息一下",()=>start(true));
    }
    void UpdateDial(){
        int count=Current.Items.Count;
        double ratio=-1;
        if(data.Ring){
            if(focusing)ratio=1-left/(double)total;
            else if(data.RingAll){
                count=data.Tabs.Sum(t=>t.Items.Count);
                ratio=count==0?0:Tasks().Count(x=>x.Done)/(double)count;
            }else ratio=count==0?0:(list==null?Current.Items.Count(x=>x.Done):completed)/(double)count;
        }
        face.Progress(ratio,focusing?Mode:null,focusing?TimeLeft:null);
        if(remaining!=null)remaining.Text=focusing?Mode+"   "+TimeLeft:"本轮已结束";
        if(focusButton!=null)focusButton.Content=focusing?TimeLeft:"•••";
    }
    Transform displayScale=Transform.Identity;
    int scaleSize=80;
    void Put(FrameworkElement view){
        if(scaleSize!=data.Size){
            scaleSize=data.Size;
            displayScale=scaleSize==80?Transform.Identity:new ScaleTransform(scaleSize/80.0,scaleSize/80.0);
            if(!displayScale.IsFrozen)displayScale.Freeze();
        }
        if(view.LayoutTransform!=displayScale)view.LayoutTransform=displayScale;
        dot.Content=view;
    }
    void SetSize(int size,bool move){
        Reveal();double diff=dot.Width-size;
        data.Size=size;dot.Width=dot.Height=size;Put(ball);
        if(!move)return;
        dot.Left+=docked==Dock.Right?diff:docked==Dock.Left?0:diff/2;
        dot.Top+=docked==Dock.Bottom?diff:docked==Dock.Top?0:diff/2;
        Place(false);Changed();
    }
    partial class ClockFace {
        string upper,lower;
        double fraction=-1;
        Geometry arc;
        static readonly Pen track=new Pen(ColorOf("#54000000"),3);
        static readonly Pen fill=new Pen(ColorOf("#FFFAFCFF"),3){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
        public void Progress(double ratio,string top,string bottom){
            if(fraction==ratio&&upper==top&&lower==bottom)return;
            if(upper!=top)lines[0]=null;
            if(lower!=bottom)lines[1]=null;
            upper=top;lower=bottom;
            if(fraction==ratio){InvalidateVisual();return;}
            fraction=ratio;arc=null;
            if(ratio>0&&ratio<1){
                double theta=ratio*2*Math.PI;
                var g=new StreamGeometry();
                using(var c=g.Open()){
                    c.BeginFigure(new Point(0,-36),false,false);
                    c.ArcTo(new Point(36*Math.Sin(theta),-36*Math.Cos(theta)),new Size(36,36),0,ratio>.5,SweepDirection.Clockwise,true,false);
                }
                g.Freeze();arc=g;
            }
            InvalidateVisual();
        }
        void Ring(DrawingContext dc,Point center){
            if(fraction<0)return;
            dc.DrawEllipse(null,fraction>=1?fill:track,center,36,36);
            if(arc!=null){
                dc.PushTransform(new TranslateTransform(center.X,center.Y));dc.DrawGeometry(null,fill,arc);dc.Pop();
            }
        }
    }
}
