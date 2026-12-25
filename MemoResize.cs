using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

partial class DayN1b {
    const double DefaultMemo=66, MinMemo=32;
    Border memoHandle;
    ScrollViewer taskScroll;
    bool resizingMemo, memoPending;
    double memoStart, memoY, memoLimit;

    // The virtualizing list scrolls in pixels. Only its unused space can be
    // transferred to the memo. Include wrapped text and reminder / link rows.
    double MemoLimit(){
        if(taskScroll==null || !list.IsLoaded)return DefaultMemo;
        double available=taskScroll.ViewportHeight;
        double occupied=Current.Items.Count==0?42:taskScroll.ExtentHeight;
        if(Current.Items.Count>0 && occupied<=0)return DefaultMemo;
        return Math.Max(MinMemo,Math.Floor(note.ActualHeight+available-occupied-1));
    }
    void DisplayMemo(double height){
        if(Math.Abs(note.Height-height)<0.01)return;
        note.Height=height;
        memoArt.Height=Math.Min(82,height+15);
    }
    void QueueMemoFit(){
        if(memoPending || resizingMemo || note==null)return;
        memoPending=true;
        panel.Dispatcher.BeginInvoke(DispatcherPriority.Loaded,new Action(delegate{
            memoPending=false;
            if(resizingMemo||!panel.IsVisible||Current.MemoHeight<=DefaultMemo)return;
            // If a list must scroll anyway, keep the original default editing area.
            DisplayMemo(Math.Min(Current.MemoHeight,Math.Max(DefaultMemo,MemoLimit())));
        }));
    }
    void ResetMemo(){
        Current.MemoHeight=DefaultMemo;DisplayMemo(DefaultMemo);Changed();
    }
    void BeginMemoDrag(double y){
        memoY=y;memoStart=note.ActualHeight;
        memoLimit=Math.Max(memoStart,MemoLimit());
        resizingMemo=true;hide.Stop();
    }
    void MoveMemo(double y){
        if(!resizingMemo)return;
        double wanted=Clamp(Math.Round(memoStart+memoY-y),MinMemo,memoLimit);
        if(wanted==note.Height)return;
        Current.MemoHeight=wanted;
        DisplayMemo(wanted);Changed();
    }
    void EndMemoDrag(){
        if(!resizingMemo)return;
        resizingMemo=false;QueueMemoFit();ArmHide();
    }
    void BuildMemoHandle(DockPanel body){
        var grip=Box(null,Muted,2,0);
        grip.Width=38;grip.Height=3;grip.Opacity=.55;grip.IsHitTestVisible=false;
        memoHandle=Box(grip,Brushes.Transparent,0,0);
        memoHandle.Height=11;memoHandle.Cursor=Cursors.SizeNS;
        memoHandle.ToolTip="上下拖动调整备忘高度 · 双击恢复默认";
        System.Windows.Automation.AutomationProperties.SetName(memoHandle,"调整备忘高度");
        memoHandle.MouseEnter+=delegate{grip.Background=Accent;grip.Opacity=1;};
        memoHandle.MouseLeave+=delegate{grip.Background=Muted;grip.Opacity=.55;};
        memoHandle.MouseLeftButtonDown+=(o,e)=>{
            e.Handled=true;
            if(e.ClickCount==2){ResetMemo();return;}
            if(memoHandle.CaptureMouse())BeginMemoDrag(e.GetPosition(panel).Y);
        };
        memoHandle.MouseMove+=(o,e)=>{if(resizingMemo)MoveMemo(e.GetPosition(panel).Y);};
        memoHandle.MouseLeftButtonUp+=(o,e)=>{
            if(!resizingMemo)return;
            MoveMemo(e.GetPosition(panel).Y);
            memoHandle.ReleaseMouseCapture();e.Handled=true;
        };
        memoHandle.LostMouseCapture+=delegate{EndMemoDrag();};
        DockPanel.SetDock(memoHandle,Dock.Bottom);body.Children.Add(memoHandle);
        list.AddHandler(ScrollViewer.ScrollChangedEvent,new ScrollChangedEventHandler((o,e)=>{
            var viewer=e.OriginalSource as ScrollViewer;
            if(viewer==null||viewer.TemplatedParent!=list)return;
            taskScroll=viewer;
            if(e.ExtentHeightChange!=0||e.ViewportHeightChange!=0||e.ViewportWidthChange!=0)QueueMemoFit();
        }));
        panel.IsVisibleChanged+=delegate{
            if(panel.IsVisible)QueueMemoFit();
            else if(memoHandle.IsMouseCaptured)memoHandle.ReleaseMouseCapture();
        };
    }
}
