using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Interop;
using Forms = System.Windows.Forms;

[assembly:System.Reflection.AssemblyTitle("DayN1b")]
[assembly:System.Reflection.AssemblyProduct("DayN1b")]
[assembly:System.Reflection.AssemblyCopyright("Copyright (c) 2026 uaeiii")]
[assembly:System.Reflection.AssemblyVersion("2.5.0.0")]
[assembly:System.Reflection.AssemblyInformationalVersion("2.5.0")]
partial class DayN1b {
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x,int y,int w,int h,uint flags);
    [StructLayout(LayoutKind.Sequential)]
    struct Pos { public IntPtr hwnd, after; public int x,y,w,h; public uint flags; }
    // Enforce desktop order only outside pinned and temporary foreground mode.
    IntPtr Layer(IntPtr hwnd,int msg,IntPtr wp,IntPtr lp,ref bool handled) {
        if((msg==0x1e||msg==0x218) && dot.Content!=null){RefreshTime();if(running)dot.Dispatcher.BeginInvoke(new Action(Poll));}
        if(msg==0x312 && HotId!=0 && wp.ToInt32()==HotId){Summon();handled=true;}
        if(msg==0x46 && !front) {
            var p=(Pos)Marshal.PtrToStructure(lp,typeof(Pos));
            if((p.flags & 4)==0) {
                p.after=new IntPtr(1);
                Marshal.StructureToPtr(p,lp,false);
            }
        }
        return IntPtr.Zero;
    }
    Window Surface(int w,int h) {
        var win=new Window{Title="DayN1b",Width=w,Height=h,WindowStyle=WindowStyle.None,
            AllowsTransparency=true,Background=Brushes.Transparent,ResizeMode=ResizeMode.NoResize,
            ShowActivated=false, ShowInTaskbar=false,FontFamily=new FontFamily("Microsoft YaHei UI"),
            FontSize=14,Foreground=Ink,UseLayoutRounding=true};
        win.SourceInitialized+=delegate {
            var handle=new WindowInteropHelper(win).Handle;
            HwndSource.FromHwnd(handle).AddHook(Layer);
            SetWindowPos(handle,new IntPtr(front?-1:1),0,0,0,0,19);
        };
        return win;
    }
    static Brush ColorOf(string s) {
        var brush=(Brush)new BrushConverter().ConvertFromString(s);
        brush.Freeze();
        return brush;
    }
    Window dot, panel;
    bool front=true;
    const int Diameter=80;
    DayN1b(){dot=Surface(Diameter,Diameter);panel=Surface(380,446);}
    ClockFace face=new ClockFace();
    Forms.NotifyIcon tray;
    bool loading,dialog,dirty,dragging,pressed;
    Point start,offset;

    double scale;
    static TextBlock Label(string text,int size) {
        return new TextBlock{Text=text,FontSize=size,VerticalAlignment=VerticalAlignment.Center,Foreground=Muted};
    }
    static TextBox Field(string s) {
        return new TextBox{Text=s,Background=Brushes.Transparent,BorderThickness=new Thickness(0),
            VerticalContentAlignment=VerticalAlignment.Center,Padding=new Thickness(3),Foreground=Ink,CaretBrush=Ink};
    }
    static readonly Lazy<ControlTemplate> ButtonTemplate=new Lazy<ControlTemplate>(CreateButtonTemplate);
    static ControlTemplate CreateButtonTemplate(){
        var box=new FrameworkElementFactory(typeof(Border),"box");
        box.SetValue(Border.CornerRadiusProperty,new CornerRadius(7));
        box.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(Control.BackgroundProperty));
        box.SetValue(Border.PaddingProperty,new TemplateBindingExtension(Control.PaddingProperty));
        var content=new FrameworkElementFactory(typeof(ContentPresenter));
        content.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Center);
        content.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);
        box.AppendChild(content);
        var template=new ControlTemplate(typeof(Button)){VisualTree=box};
        var hover=new Trigger{Property=UIElement.IsMouseOverProperty,Value=true};
        hover.Setters.Add(new Setter(UIElement.OpacityProperty,.72,"box"));
        template.Triggers.Add(hover);
        return template;
    }
    static Button Btn(string title,string hint,Action action) {
        var b=new Button{Content=title,ToolTip=hint,MinWidth=30,Height=30,Padding=new Thickness(7,0,7,0),
            Background=Brushes.Transparent,Foreground=Muted,BorderThickness=new Thickness(0),Cursor=Cursors.Hand};
        b.Template=ButtonTemplate.Value;
        b.Click+=delegate{action();};
        return b;
    }
    static DockPanel Line(UIElement main,params UIElement[] right) {
        var line=new DockPanel();
        foreach(var e in right){DockPanel.SetDock(e,Dock.Right);line.Children.Add(e);}
        line.Children.Add(main);
        return line;
    }
    static Border Box(UIElement child,Brush bg,int radius,int pad) {
        return new Border{Child=child,CornerRadius=new CornerRadius(radius),Background=bg,Padding=new Thickness(pad)};
    }
    void Build(){
        face.Update(DateTime.Now);
        var orb=Box(face,skin.Orb,Diameter/2,0);
        orb.BorderThickness=new Thickness(2);orb.BorderBrush=skin.Rim;
        ball=orb;
        dot.Width=dot.Height=data.Size;Put(ball);UpdateDial();EnableDrop();dot.Cursor=Cursors.Hand;
        dot.MouseEnter+=delegate{if(!pressed)Expand();};
        dot.MouseLeftButtonDown+=(s,e)=>{
            Reveal();
            start=CursorPoint();offset=e.GetPosition(dot);pressed=dot.CaptureMouse();
        };
        dot.MouseMove+=delegate{
            if(!pressed)return;
            var p=CursorPoint();
            if(!dragging && (p-start).Length<4)return;
            if(!dragging){dragging=true;panel.Hide();SetFront(true);}
            dot.Left=p.X-offset.X;dot.Top=p.Y-offset.Y;
        };
        dot.MouseLeftButtonUp+=delegate{FinishMove(true);};
        dot.LostMouseCapture+=delegate{FinishMove(false);};
        dot.MouseRightButtonUp+=delegate{Settings();};
        EnableResize();
    }
    void FinishMove(bool released) {
        if(!pressed)return;
        pressed=false;
        bool moved=dragging;
        dragging=false;
        if(moved){
            // Use the release coordinates even if Windows coalesced the last mouse move.
            var p=CursorPoint();
            dot.Left=p.X-offset.X;dot.Top=p.Y-offset.Y;
            Place(data.Magnet);Flush();
        }
        if(dot.IsMouseCaptured)dot.ReleaseMouseCapture();
        if(moved)SetFront(data.Pin);
        else if(released)Summon();
        ArmHide();
    }
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hwnd,int id,uint mods,uint key);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hwnd,int id);
    int HotId;
    bool Bind(int mods,int key) {
        var hwnd=new WindowInteropHelper(dot).Handle;
        if(HotId!=0 && data.Mods==mods && data.KeyCode==key)return true;
        int next=HotId==1?2:1;
        if(!RegisterHotKey(hwnd,next,(uint)(mods|0x4000),(uint)key))return false;
        if(HotId!=0)UnregisterHotKey(hwnd,HotId);
        HotId=next;
        if(data.Mods!=mods||data.KeyCode!=key){
            data.Mods=mods;data.KeyCode=key;Changed();
        }
        return true;
    }
    void RaiseDot() {
        if(front)SetWindowPos(new WindowInteropHelper(dot).Handle,new IntPtr(-1),0,0,0,0,19);
    }
    void SetFront(bool value) {
        if(front==value)return;
        front=value;
        foreach(var win in new[]{panel,dot}) {
            var h=new WindowInteropHelper(win).Handle;
            if(h!=IntPtr.Zero)SetWindowPos(h,new IntPtr(value?-1:1),0,0,0,0,19);
        }
    }
    void Summon() {
        if(dialog||pressed||edges!=0)return;
        SetFront(true);Expand();
        panel.Activate();input.Focus();RaiseDot();KeyActivity();
    }
    string Shortcut(){
        return ((data.Mods&2)!=0?"Ctrl + ":"")+((data.Mods&1)!=0?"Alt + ":"")+
            ((data.Mods&4)!=0?"Shift + ":"")+KeyInterop.KeyFromVirtualKey(data.KeyCode);
    }
    void Settings() {
        if(dialog)return;
        dialog=true;panel.Hide();Reveal();RefreshThemes();
        var win=new Window{Title="DayN1b  ·  设置",Width=368,SizeToContent=SizeToContent.Height,
            WindowStyle=WindowStyle.ToolWindow,ResizeMode=ResizeMode.NoResize,Topmost=true,
            ShowInTaskbar=false,FontFamily=dot.FontFamily,FontSize=14,Foreground=Ink,Background=Paper};
        var a=Area();
        win.MaxHeight=a.Height-12;
        win.Left=Clamp(dot.Left+dot.Width+378<=a.Right?dot.Left+dot.Width+10:dot.Left-378,a.Left,a.Right-368);
        win.SizeChanged+=delegate{win.Top=Clamp(win.Top,a.Top,a.Bottom-win.ActualHeight-6);};
        win.Top=Clamp(dot.Top-20,a.Top,a.Bottom-448);
        var stack=new StackPanel{Margin=new Thickness(22,16,22,18)};

        stack.Children.Add(StyleSetting(win));
        var pin=new CheckBox{Foreground=Ink,Content="悬浮球置顶",IsChecked=data.Pin,Margin=new Thickness(0,6,0,12)};
        var snap=new CheckBox{Foreground=Ink,Content="自动吸附",IsChecked=data.Magnet,Margin=new Thickness(0,0,0,12)};
        var fold=new CheckBox{Foreground=Ink,Content="自动贴边（按皮肤收起）",IsChecked=data.Fold,Margin=new Thickness(0,0,0,18)};
        pin.Click+=delegate{data.Pin=pin.IsChecked==true;SetFront(data.Pin);Changed();};
        snap.Click+=delegate{data.Magnet=snap.IsChecked==true;Changed();};
        fold.Click+=delegate{data.Fold=fold.IsChecked==true;Changed();};
        stack.Children.Add(pin);stack.Children.Add(snap);stack.Children.Add(fold);
        var play=new CheckBox{Foreground=Ink,Content="插画皮肤动画",IsChecked=data.PetMotion,
            ToolTip="单独控制彩色插画皮肤的动画，不更改 Windows 设置",Margin=new Thickness(0,0,0,14)};
        play.Click+=delegate{data.PetMotion=play.IsChecked==true;face.EnableLife(data.PetMotion);if(cheer!=null)cheer.SetLoop(data.PetMotion);Changed();};
        if(Skins.Any(option=>option.Animation!=null)||skin.Art!=null)stack.Children.Add(play);
        BallOptions(win,stack);
        stack.Children.Add(Label("唤出清单的全局快捷键",13));
        bool recording=false;
        var key=Btn(Shortcut(),"点击后按下新快捷键",delegate{});
        key.Background=Mist;key.Foreground=Accent;key.Margin=new Thickness(0,8,0,6);
        key.Click+=delegate{recording=true;key.Content="请按下快捷键…";};
        stack.Children.Add(key);
        var tip=Label("点击上方修改，Esc 取消录入",12);
        tip.TextWrapping=TextWrapping.Wrap;stack.Children.Add(tip);
        win.PreviewKeyDown+=(s,e)=>{
            if(!recording){if(e.Key==Key.Escape)win.Close();return;}
            e.Handled=true;
            var k=e.Key==Key.System?e.SystemKey:e.Key;
            if(k==Key.Escape){recording=false;key.Content=Shortcut();tip.Text="已取消修改";return;}
            if(k>=Key.LeftShift && k<=Key.RightAlt || k==Key.LWin||k==Key.RWin)return;
            int mods=(int)Keyboard.Modifiers;
            if((mods&8)!=0 || k==Key.F12 || ((mods&3)==0 && (k<Key.F1||k>Key.F11))) {
                tip.Text="请用 Ctrl 或 Alt 组合键，或单独按 F1–F11";return;
            }
            if(!Bind(mods,KeyInterop.VirtualKeyFromKey(k))){tip.Text="快捷键已被占用，请换一个";return;}
            recording=false;key.Content=Shortcut();tip.Text="已保存新快捷键";
        };
        var exit=Btn("退出 DayN1b","保存并退出",delegate{win.Close();Quit();});
        exit.Foreground=Danger;
        var done=Btn("完成","保存并关闭",delegate{win.Close();});
        done.Background=Accent;done.Foreground=OnAccent;done.Width=78;
        var shortcut=Btn("创建桌面快捷方式","将 DayN1b 快捷方式放到当前用户桌面",delegate{CreateDesktopLink(win);});
        shortcut.Background=Mist;shortcut.Foreground=Accent;shortcut.Margin=new Thickness(0,12,0,0);
        stack.Children.Add(shortcut);
        var foot=Line(exit,done);foot.Margin=new Thickness(0,20,0,0);SettingsPages(win,stack,foot);
        win.Closed+=delegate{dialog=false;ArmHide();SetFront(data.Pin);Flush();};
        win.Show();win.Activate();
    }
    int edges;
    Rect original;
    Point anchor;
    int Hit(Point p){
        return (p.X<9?1:p.X>panel.ActualWidth-9?2:0) |
               (p.Y<9?4:p.Y>panel.ActualHeight-9?8:0);
    }
    void Resize(Vector delta){
        var a=Area();
        double l=original.Left,r=original.Right,t=original.Top,b=original.Bottom;
        if((edges&1)!=0)l=Clamp(l+delta.X,a.Left,r-300);
        if((edges&2)!=0)r=Clamp(r+delta.X,l+300,a.Right);
        if((edges&4)!=0)t=Clamp(t+delta.Y,a.Top,b-350);
        if((edges&8)!=0)b=Clamp(b+delta.Y,t+350,a.Bottom);
        panel.Left=l;panel.Top=t;
        data.Width=panel.Width=r-l;data.Height=panel.Height=b-t;
    }
    void EnableResize(){
        panel.PreviewMouseLeftButtonDown+=(s,e)=>{
            edges=Hit(e.GetPosition(panel));if(edges==0)return;
            anchor=CursorPoint();original=new Rect(panel.Left,panel.Top,panel.Width,panel.Height);
            if(!panel.CaptureMouse())edges=0;
            e.Handled=true;
        };
        panel.PreviewMouseMove+=(s,e)=>{
            if(edges!=0){Resize(CursorPoint()-anchor);return;}
            int h=Hit(e.GetPosition(panel));
            panel.Cursor=h==0?null:h<=2?Cursors.SizeWE:h==4||h==8?Cursors.SizeNS:
                h==5||h==10?Cursors.SizeNWSE:Cursors.SizeNESW;
        };
        panel.PreviewMouseLeftButtonUp+=(s,e)=>{
            if(edges==0)return;
            Resize(CursorPoint()-anchor);panel.ReleaseMouseCapture();e.Handled=true;
        };
        panel.LostMouseCapture+=delegate{
            if(edges==0)return;
            edges=0;ArmHide();Changed();RaiseDot();
        };
    }
    bool quitting;
    void Quit(){
        if(!SaveBeforeExit()){
            MessageBox.Show("清单和恢复副本都未能写入，已取消退出。请检查文件夹权限或磁盘空间，然后重试。","DayN1b");
            return;
        }
        quitting=true;Application.Current.Shutdown();
    }
    Point CursorPoint(){var p=Forms.Cursor.Position;return new Point(p.X/scale,p.Y/scale);}
    Rect Area() {
        var a=Forms.Screen.FromPoint(new System.Drawing.Point((int)((dot.Left+dot.Width/2)*scale),(int)((dot.Top+dot.Height/2)*scale))).WorkingArea;
        return new Rect(a.X/scale,a.Y/scale,a.Width/scale,a.Height/scale);
    }
    static double Clamp(double x,double min,double max){return Math.Max(min,Math.Min(max,x));}
    static double Snap(double x,double lo,double hi,bool snap) {
        if(snap && x-lo<=48)return lo;
        if(snap && hi-x<=48)return hi;
        return Clamp(x,lo,hi);
    }
    void Place(bool snap) {
        Reveal();
        var a=Area();
        dot.Left=Snap(dot.Left,a.Left,a.Right-dot.Width,snap);
        dot.Top=Snap(dot.Top,a.Top,a.Bottom-dot.Height,snap);
        // Fractional DPI coordinates can differ by a few ULPs after a JSON round-trip.
        if(!data.Placed||Math.Abs(data.X-dot.Left)>.000001||Math.Abs(data.Y-dot.Top)>.000001){
            data.X=dot.Left;data.Y=dot.Top;data.Placed=true;Changed();
        }
        docked=null;
        if(Math.Abs(data.X-a.Left)<1)docked=Dock.Left;
        else if(Math.Abs(data.X+dot.Width-a.Right)<1)docked=Dock.Right;
        else if(Math.Abs(data.Y-a.Top)<1)docked=Dock.Top;
        else if(Math.Abs(data.Y+dot.Height-a.Bottom)<1)docked=Dock.Bottom;
    }
    void Expand() {
        if(dragging||dialog||panel.IsVisible)return;
        if(panel.Content==null)BuildPanel();
        bool comingFromEdge=docked.HasValue && dot.Content!=ball;
        if(comingFromEdge){face.Update(DateTime.Now);Animate(true);}
        var a=Area();
        panel.Width=Math.Min(data.Width,a.Width);panel.Height=Math.Min(data.Height,a.Height);
        panel.Left=Clamp(dot.Left+dot.Width+10+panel.Width<=a.Right?dot.Left+dot.Width+10:dot.Left-panel.Width-10,a.Left,a.Right-panel.Width);
        panel.Top=Clamp(dot.Top-16,a.Top,a.Bottom-panel.Height);

        var card=(FrameworkElement)panel.Content;
        card.BeginAnimation(UIElement.OpacityProperty,null);
        card.RenderTransform=Transform.Identity;
        if((comingFromEdge && clock.IsRunning || skin.Art!=null) && MotionEnabled && !previewTest) {
            var duration=new Duration(TimeSpan.FromMilliseconds(skin.Art==null?185:310));
            var ease=new System.Windows.Media.Animation.QuadraticEase{EasingMode=System.Windows.Media.Animation.EasingMode.EaseOut};
            var slide=new TranslateTransform();
            card.RenderTransform=slide;
            slide.BeginAnimation(TranslateTransform.XProperty,new System.Windows.Media.Animation.DoubleAnimation(
                (panel.Left<dot.Left?1:-1)*(skin.Art==null?12:24),0,duration){EasingFunction=skin.Art==null?(System.Windows.Media.Animation.IEasingFunction)ease:new System.Windows.Media.Animation.BackEase{Amplitude=.52,EasingMode=System.Windows.Media.Animation.EasingMode.EaseOut}});
            card.BeginAnimation(UIElement.OpacityProperty,new System.Windows.Media.Animation.DoubleAnimation(0,1,duration){EasingFunction=ease});
        }
        panel.Show();BringTabIntoView();RaiseDot();ArmHide();
    }
    void Reset(){
        dot.Left=SystemParameters.WorkArea.Right-dot.Width-28;dot.Top=SystemParameters.WorkArea.Top+100;
        Place(false);ArmHide();
    }
    void Init(string path) {
        file=path;
        data=LoadSnapshot(file);
        save.Tick+=delegate{Flush();};
        if(dirty)Flush();
        Skins=ReadThemes(ThemeFolder);front=data.Pin;PaintSkin(FindSkin(data.Theme));Build();
        var src=HwndSource.FromHwnd(new WindowInteropHelper(dot).EnsureHandle());
        scale=src.CompositionTarget.TransformToDevice.M11;
        if(data.Placed){dot.Left=data.X;dot.Top=data.Y;Place(false);}else Reset();
    }
    static string LicenseText(){
        using(var reader=new StreamReader(typeof(DayN1b).Assembly.GetManifestResourceStream("DayN1b.LICENSE")))
            return reader.ReadToEnd();
    }
    void Run(string[] args){
        OpenStorage();
        if(args.Length==2 && args[0]=="--skin"){
            var requested=Skins.FirstOrDefault(option=>option.Id==args[1]);
            if(requested!=null && !ApplySkin(requested))
                MessageBox.Show("皮肤设置写入失败。","DayN1b");
        }
        if(!Bind(data.Mods,data.KeyCode))
            MessageBox.Show("快捷键已被占用。请右键悬浮球，在设置里更换快捷键。","DayN1b");
        var icon=System.Drawing.Icon.ExtractAssociatedIcon(typeof(DayN1b).Assembly.Location);
        tray=new Forms.NotifyIcon{Text="DayN1b · 桌面清单",Icon=icon,Visible=true};
        var menu=new Forms.ContextMenuStrip();
        menu.Items.Add("设置",null,delegate{Settings();});
        menu.Items.Add("提醒汇总",null,delegate{OpenAgenda();});
        menu.Items.Add("应用关联备忘",null,delegate{OpenAssociations();});
        menu.Items.Add("临时便签",null,delegate{Scratch();});
        menu.Items.Add("专注与番茄钟",null,delegate{FocusPanel();});
        menu.Items.Add("回收站",null,delegate{if(!dialog)OpenTrash();});
        menu.Items.Add("DayN1b 2.5.0 · 许可证",null,delegate{
            var viewer=new Window{Title="DayN1b · MITNC-1.0",Width=680,Height=510,WindowStartupLocation=WindowStartupLocation.CenterScreen};
            viewer.Content=new TextBox{Text=LicenseText(),IsReadOnly=true,TextWrapping=TextWrapping.Wrap,
                Padding=new Thickness(16),VerticalScrollBarVisibility=ScrollBarVisibility.Auto,FontSize=14};
            viewer.Show();
        });
        menu.Items.Add("重置悬浮球位置",null,delegate{Reset();panel.Hide();});
        menu.Items.Add("退出 DayN1b",null,delegate{Quit();});
        tray.ContextMenuStrip=menu;
        dot.Closing+=delegate(object sender,System.ComponentModel.CancelEventArgs e){
            if(quitting)return;
            if(!SaveBeforeExit()){
                e.Cancel=true;
                MessageBox.Show("清单和恢复副本都未能写入，已取消退出。请检查文件夹权限或磁盘空间。","DayN1b");
            }else quitting=true;
        };
        Application.Current.Exit+=delegate{StopAssociations();StopTimers();if(!quitting)SaveBeforeExit();tray.Dispose();menu.Dispose();icon.Dispose();};
        StartTimers();
        dot.Loaded+=delegate{Poll();LoadAssociations();};
        dot.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.ApplicationIdle,new Action(ConfigureStartup));
        Application.Current.Run(dot);
    }
    [STAThread] static int Main(string[] args) {
        bool test=args.Contains("--test");
        // The two small transparent windows do not need a persistent GPU context.
        System.Windows.Media.RenderOptions.ProcessRenderMode=RenderMode.SoftwareOnly;
        var app=new Application{ShutdownMode=ShutdownMode.OnMainWindowClose};
        try{
            if(test){new DayN1b().Test();return 0;}
            bool first;
            using(var mutex=new System.Threading.Mutex(true,"Local\\DayN1b.App.1",out first)){
                if(first){
                    bool available;
                    using(var legacy=new System.Threading.Mutex(true,"Local\\DeskDot.App.1",out available)){
                        if(!available){MessageBox.Show("请先退出旧版 DeskDot，再打开 DayN1b。","DayN1b");return 1;}
                        new DayN1b().Run(args);
                    }
                }
            }
            return 0;
        } catch(Exception e){
            if(test)File.WriteAllText("test-error.log",e.ToString());
            else MessageBox.Show(e.Message,"DayN1b");
            return 1;
        }
    }
}
