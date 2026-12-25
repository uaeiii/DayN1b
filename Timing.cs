using System;
using System.Windows.Threading;

partial class DayN1b {
    // The clock and the hover timeout have different lifetimes. Neither needs a polling loop.
    readonly DispatcherTimer minute=new DispatcherTimer();
    readonly DispatcherTimer hide=new DispatcherTimer();
    readonly System.Diagnostics.Stopwatch typing=new System.Diagnostics.Stopwatch();

    void RefreshTime(){
        minute.Stop();
        var now=DateTime.Now;
        face.Update(now);
        if(dot.Content!=ball)return;
        long remaining=TimeSpan.TicksPerMinute-now.Ticks%TimeSpan.TicksPerMinute;
        minute.Interval=TimeSpan.FromTicks(remaining)+TimeSpan.FromMilliseconds(5);
        minute.Start();
    }
    void StartTimers(){
        running=!testing;alarms.Tick+=delegate{Poll();};pulse.Tick+=delegate{TickFocus();};
        minute.Tick+=delegate{RefreshTime();};
        hide.Tick+=delegate{
            hide.Stop();
            if(dialog||resizingMemo||sorting!=null||pressed||edges!=0||panel.IsMouseOver||dot.IsMouseOver)return;
            if(typing.IsRunning && typing.ElapsedMilliseconds<2000){ArmHide();return;}
            if(panel.IsVisible)panel.Hide();
            if(!data.Pin && front)SetFront(false);
            FoldAtEdge();
        };
        dot.MouseEnter+=delegate{hide.Stop();};
        panel.MouseEnter+=delegate{hide.Stop();};
        dot.MouseLeave+=delegate{ArmHide();};
        panel.MouseLeave+=delegate{ArmHide();};
        panel.IsVisibleChanged+=delegate{
            if(!panel.IsVisible && !dragging && !data.Pin && front)SetFront(false);
            ArmHide();
        };
        RefreshTime();
        ArmHide();
    }
    void KeyActivity(){
        typing.Restart();
        ArmHide();
    }
    void ArmHide(){
        hide.Stop();
        if(dialog||resizingMemo||sorting!=null||pressed||edges!=0||dot.IsMouseOver||panel.IsMouseOver)return;
        if(!panel.IsVisible && (!docked.HasValue||!data.Fold||dot.Content!=ball||focusing))return;
        long delay=480;
        if(typing.IsRunning)delay+=Math.Max(0,2000-typing.ElapsedMilliseconds);
        hide.Interval=TimeSpan.FromMilliseconds(delay);
        hide.Start();
    }
    void StopTimers(){
        running=false;alarms.Stop();pulse.Stop();undoTimer.Stop();minute.Stop();hide.Stop();save.Stop();StopMotion();
    }
}
