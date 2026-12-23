using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Web.Script.Serialization;
using Forms = System.Windows.Forms;

[assembly:System.Reflection.AssemblyVersion("1.3.0.0")]
[assembly:System.Reflection.AssemblyInformationalVersion("1.3.0")]
public class Todo {
    public string Text = "";
    public bool Done;
}
public class Sheet {
    public string Title = "我的清单", Note = "", Draft = "";
    public List<Todo> Items = new List<Todo>();
}
public class Data {
    public List<Sheet> Tabs = new List<Sheet>{new Sheet()};
    public int Index;
    public double X, Y;
    public bool Placed;
    public bool Pin=true, Magnet=true, Fold=true;
    public double Width=380, Height=446;
    public int Mods=3, KeyCode=32;
}

class DeskDot {
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x,int y,int w,int h,uint flags);
    [StructLayout(LayoutKind.Sequential)]
    struct Pos { public IntPtr hwnd, after; public int x,y,w,h; public uint flags; }
    // Enforce desktop order only outside pinned and temporary foreground mode.
    IntPtr Layer(IntPtr hwnd,int msg,IntPtr wp,IntPtr lp,ref bool handled) {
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
        var win=new Window{Title="DeskDot",Width=w,Height=h,WindowStyle=WindowStyle.None,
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
    static Brush ColorOf(string s) { return (Brush)new BrushConverter().ConvertFromString(s); }
    static Brush Ink=ColorOf("#192D36"), Teal=ColorOf("#007D71"), Muted=ColorOf("#667B84"), Mist=ColorOf("#EDF4F4");
    Window dot, panel;
    bool front=true;
    DeskDot(){dot=Surface(54,54);panel=Surface(380,446);}
    TextBlock badge=Label("",19), status=Label("",12);
    StackPanel tabs=new StackPanel{Orientation=Orientation.Horizontal}, rows=new StackPanel();
    ScrollViewer strip=new ScrollViewer(), list=new ScrollViewer();
    TextBox name=Field(""), note=Field(""), input=Field("");
    Forms.NotifyIcon tray;
    Data data;
    Sheet Current { get {return data.Tabs[data.Index];} }
    string file;
    JavaScriptSerializer json=new JavaScriptSerializer{MaxJsonLength=int.MaxValue};
    DispatcherTimer save=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(300)};
    bool loading,dialog,dirty,dragging,pressed;
    Point start,offset;
    DateTime leave,lastKey;
    double scale;
    static TextBlock Label(string text,int size) {
        return new TextBlock{Text=text,FontSize=size,VerticalAlignment=VerticalAlignment.Center,Foreground=Muted};
    }
    static TextBox Field(string s) {
        return new TextBox{Text=s,Background=Brushes.Transparent,BorderThickness=new Thickness(0),
            VerticalContentAlignment=VerticalAlignment.Center,Padding=new Thickness(3),Foreground=Ink};
    }
    static Button Btn(string title,string hint,Action action) {
        var b=new Button{Content=title,ToolTip=hint,MinWidth=30,Height=30,Padding=new Thickness(7,0,7,0),
            Background=Brushes.Transparent,Foreground=Muted,BorderThickness=new Thickness(0),Cursor=Cursors.Hand};
        b.Template=(ControlTemplate)System.Windows.Markup.XamlReader.Parse(
          "<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'><Border Name='box' CornerRadius='7' Background='{TemplateBinding Background}' Padding='{TemplateBinding Padding}'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='box' Property='Opacity' Value='0.72'/><Setter Property='Foreground' Value='#00A390'/></Trigger></ControlTemplate.Triggers></ControlTemplate>");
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
    void Changed() {
        if(loading)return;
        dirty=true;save.Stop();save.Start();
    }
    void Flush() {
        save.Stop();
        if(!dirty)return;
        try {
            File.WriteAllText(file+".tmp",json.Serialize(data));
            if(File.Exists(file))File.Replace(file+".tmp",file,file+".bak");
            else File.Move(file+".tmp",file);
            dirty=false;
        } catch(Exception e) {status.Text="保存失败";status.ToolTip=e.Message;save.Interval=TimeSpan.FromSeconds(5);save.Start();}
    }
    void Count() {
        int n=data.Tabs.Sum(s=>s.Items.Count(i=>!i.Done));
        badge.Text=n==0?"✓":n>99?"99+":n.ToString();
        status.Text=Current.Items.Count(i=>i.Done)+" / "+Current.Items.Count+" 已完成";
    }
    void ShowTabs() {
        tabs.Children.Clear();
        foreach(var sheet in data.Tabs) {
            var b=Btn("",sheet.Title,delegate{Select(sheet);});
            b.Content=new TextBlock{Text=String.IsNullOrWhiteSpace(sheet.Title)?"未命名":sheet.Title,
                MaxWidth=105,TextTrimming=TextTrimming.CharacterEllipsis,FontSize=13};
            var x=Btn("×","删除清单 · "+sheet.Title,delegate{RemoveTab(sheet);});
            x.MinWidth=23;x.Padding=new Thickness(3,0,5,0);
            var tab=Box(Line(b,x),sheet==Current?Brushes.White:Brushes.Transparent,7,0);
            tab.Margin=new Thickness(0,0,3,0);
            tabs.Children.Add(tab);
            if(sheet==Current){b.Foreground=Teal;b.FontWeight=FontWeights.Bold;}
        }
        strip.UpdateLayout();
        ((Border)tabs.Children[data.Index]).BringIntoView();
    }
    void Select(Sheet sheet) {
        loading=true;
        data.Index=data.Tabs.IndexOf(sheet);
        name.Text=sheet.Title;note.Text=sheet.Note;input.Text=sheet.Draft;
        loading=false;
        ShowTabs();RenderRows();list.ScrollToTop();Changed();
    }
    void NewTab() {
        var s=new Sheet{Title="新清单 "+(data.Tabs.Count+1)};
        data.Tabs.Add(s);Select(s);name.Focus();name.SelectAll();
    }
    void RemoveTab(Sheet sheet) {
        var keep=Current;
        int index=data.Tabs.IndexOf(sheet);
        if(index<0)return;
        data.Tabs.RemoveAt(index);
        if(data.Tabs.Count==0)data.Tabs.Add(new Sheet());
        Select(keep==sheet?data.Tabs[Math.Min(index,data.Tabs.Count-1)]:keep);
    }
    void Add() {
        if(input.Text.Trim().Length==0)return;
        Current.Items.Add(new Todo{Text=input.Text.Trim()});
        input.Clear();RenderRows();list.ScrollToEnd();input.Focus();Changed();
    }
    void RenderRows() {
        rows.Children.Clear();Count();
        if(Current.Items.Count==0) {
            var empty=Label("在上方输入第一条待办，按回车添加",13);
            empty.HorizontalAlignment=HorizontalAlignment.Center;empty.Margin=new Thickness(0,48,0,0);
            rows.Children.Add(empty);
        }
        foreach(var item in Current.Items) {
            var check=new CheckBox{IsChecked=item.Done,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(3,0,7,0)};
            var edit=Field(item.Text);edit.TextWrapping=TextWrapping.Wrap;
            Action style=delegate{edit.Foreground=item.Done?Muted:Ink;edit.TextDecorations=item.Done?TextDecorations.Strikethrough:null;};
            style();
            check.Click+=delegate{item.Done=check.IsChecked==true;style();Count();Changed();};
            edit.TextChanged+=delegate{item.Text=edit.Text;Changed();};
            var del=Btn("×","删除待办",delegate{Current.Items.Remove(item);RenderRows();Changed();});
            var line=Line(edit,del);DockPanel.SetDock(check,Dock.Left);line.Children.Insert(0,check);
            line.MinHeight=38;
            rows.Children.Add(new Border{Child=line,BorderBrush=Mist,BorderThickness=new Thickness(0,0,0,1)});
        }
    }
    void Build() {
        var body=new DockPanel();
        var card=Box(body,Brushes.White,18,16);
        card.BorderBrush=ColorOf("#CADADA");card.BorderThickness=new Thickness(1);
        panel.Content=card;
        strip.Content=tabs;strip.HorizontalScrollBarVisibility=ScrollBarVisibility.Hidden;
        strip.VerticalScrollBarVisibility=ScrollBarVisibility.Disabled;
        strip.PreviewMouseWheel+=(s,e)=>{strip.ScrollToHorizontalOffset(strip.HorizontalOffset-e.Delta);e.Handled=true;};
        var addTab=Btn("＋","新建标签页",NewTab);addTab.FontSize=18;addTab.Foreground=Teal;
        var bar=Box(Line(strip,addTab),Mist,10,4);
        DockPanel.SetDock(bar,Dock.Top);body.Children.Add(bar);
        name.FontWeight=FontWeights.Bold;name.FontSize=20;name.MaxLength=40;name.ToolTip="点击修改标签名";
        name.TextChanged+=delegate{if(!loading){Current.Title=name.Text;ShowTabs();Changed();}};
        name.KeyDown+=(s,e)=>{if(e.Key==Key.Enter)input.Focus();};
        var head=Line(name,status);head.Margin=new Thickness(0,12,0,10);
        DockPanel.SetDock(head,Dock.Top);body.Children.Add(head);
        input.TextChanged+=delegate{if(!loading){Current.Draft=input.Text;Changed();}};
        input.KeyDown+=(s,e)=>{if(e.Key==Key.Enter){Add();e.Handled=true;}};
        var hint=Label("输入待办，按回车添加",13);hint.IsHitTestVisible=false;hint.Margin=new Thickness(6,0,0,0);
        input.TextChanged+=delegate{hint.Visibility=input.Text.Length==0?Visibility.Visible:Visibility.Hidden;};
        var entry=new Grid();entry.Children.Add(input);entry.Children.Add(hint);
        var add=Btn("添加","添加待办",Add);add.Background=Teal;add.Foreground=Brushes.White;add.Width=54;
        var box=Box(Line(entry,add),Mist,10,5);DockPanel.SetDock(box,Dock.Top);body.Children.Add(box);
        note.AcceptsReturn=true;note.TextWrapping=TextWrapping.Wrap;note.Height=66;
        note.VerticalContentAlignment=VerticalAlignment.Top;note.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;
        note.TextChanged+=delegate{if(!loading){Current.Note=note.Text;Changed();}};
        var memo=new StackPanel();var title=Label("  备忘",12);title.Foreground=Teal;title.FontWeight=FontWeights.Bold;
        memo.Children.Add(title);memo.Children.Add(note);
        var bottom=Box(memo,ColorOf("#F5F8F8"),10,9);bottom.Margin=new Thickness(0,8,0,0);
        DockPanel.SetDock(bottom,Dock.Bottom);body.Children.Add(bottom);
        list.Content=rows;list.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;
        list.Margin=new Thickness(0,6,0,0);body.Children.Add(list);
        panel.PreviewKeyDown+=delegate{lastKey=DateTime.UtcNow;};panel.KeyDown+=(s,e)=>{if(e.Key==Key.Escape)panel.Hide();};
        panel.Closing+=(s,e)=>{if(!quitting){e.Cancel=true;panel.Hide();}};
        badge.Foreground=Brushes.White;badge.FontWeight=FontWeights.Bold;badge.HorizontalAlignment=HorizontalAlignment.Center;
        var orb=Box(badge,new LinearGradientBrush(Color.FromRgb(27,192,164),Color.FromRgb(0,96,107),60),27,0);
        orb.BorderThickness=new Thickness(2);orb.BorderBrush=Brushes.White;
        ball=orb;
        dot.Content=ball;dot.Cursor=Cursors.Hand;
        dot.MouseEnter+=delegate{if(!pressed)Expand();};
        dot.MouseLeftButtonDown+=(s,e)=>{
            Reveal();
            start=CursorPoint();offset=e.GetPosition(dot);pressed=dot.CaptureMouse();
        };
        dot.MouseMove+=delegate{
            if(!pressed)return;
            var p=CursorPoint();
            if(!dragging && (p-start).Length<4)return;
            dragging=true;panel.Hide();SetFront(true);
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
            Place(data.Magnet);leave=DateTime.UtcNow;Flush();
        }
        if(dot.IsMouseCaptured)dot.ReleaseMouseCapture();
        if(moved)SetFront(data.Pin);
        else if(released)Summon();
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
        HotId=next;data.Mods=mods;data.KeyCode=key;Changed();return true;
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
        panel.Activate();input.Focus();RaiseDot();lastKey=DateTime.UtcNow;
    }
    string Shortcut(){
        return ((data.Mods&2)!=0?"Ctrl + ":"")+((data.Mods&1)!=0?"Alt + ":"")+
            ((data.Mods&4)!=0?"Shift + ":"")+KeyInterop.KeyFromVirtualKey(data.KeyCode);
    }
    void Settings() {
        if(dialog)return;
        dialog=true;panel.Hide();Reveal();
        var win=new Window{Title="DeskDot  ·  设置",Width=330,SizeToContent=SizeToContent.Height,
            WindowStyle=WindowStyle.ToolWindow,ResizeMode=ResizeMode.NoResize,Topmost=true,
            ShowInTaskbar=false,FontFamily=dot.FontFamily,FontSize=14,Foreground=Ink};
        var a=Area();
        win.Left=Clamp(dot.Left+64+330<=a.Right?dot.Left+64:dot.Left-340,a.Left,a.Right-330);
        win.Top=Clamp(dot.Top-20,a.Top,a.Bottom-350);
        var stack=new StackPanel{Margin=new Thickness(22,16,22,18)};
        win.Content=stack;
        var pin=new CheckBox{Content="悬浮球置顶",IsChecked=data.Pin,Margin=new Thickness(0,6,0,12)};
        var snap=new CheckBox{Content="自动吸附",IsChecked=data.Magnet,Margin=new Thickness(0,0,0,12)};
        var fold=new CheckBox{Content="自动贴边（收成细条）",IsChecked=data.Fold,Margin=new Thickness(0,0,0,18)};
        pin.Click+=delegate{data.Pin=pin.IsChecked==true;SetFront(data.Pin);Changed();};
        snap.Click+=delegate{data.Magnet=snap.IsChecked==true;Changed();};
        fold.Click+=delegate{data.Fold=fold.IsChecked==true;Changed();};
        stack.Children.Add(pin);stack.Children.Add(snap);stack.Children.Add(fold);
        stack.Children.Add(Label("唤出清单的全局快捷键",13));
        bool recording=false;
        var key=Btn(Shortcut(),"点击后按下新快捷键",delegate{});
        key.Background=Mist;key.Foreground=Teal;key.Margin=new Thickness(0,8,0,6);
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
        var exit=Btn("退出 DeskDot","保存并退出",delegate{win.Close();Quit();});
        exit.Foreground=Brushes.Firebrick;
        var done=Btn("完成","保存并关闭",delegate{win.Close();});
        done.Background=Teal;done.Foreground=Brushes.White;done.Width=78;
        var foot=Line(exit,done);foot.Margin=new Thickness(0,20,0,0);stack.Children.Add(foot);
        win.Closed+=delegate{dialog=false;leave=DateTime.UtcNow;SetFront(data.Pin);Flush();};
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
            edges=0;leave=DateTime.UtcNow;Changed();RaiseDot();
        };
    }
    bool quitting;
    void Quit(){quitting=true;Flush();Application.Current.Shutdown();}
    Point CursorPoint(){var p=Forms.Cursor.Position;return new Point(p.X/scale,p.Y/scale);}
    Rect Area() {
        var a=Forms.Screen.FromPoint(new System.Drawing.Point((int)((dot.Left+27)*scale),(int)((dot.Top+27)*scale))).WorkingArea;
        return new Rect(a.X/scale,a.Y/scale,a.Width/scale,a.Height/scale);
    }
    static double Clamp(double x,double min,double max){return Math.Max(min,Math.Min(max,x));}
    static double Snap(double x,double lo,double hi,bool snap) {
        if(snap && x-lo<=48)return lo;
        if(snap && hi-x<=48)return hi;
        return Clamp(x,lo,hi);
    }
    // Each row traces half the outline, from the screen edge to the outer tip.
    // Mirroring the four cubic segments keeps the neck smooth in all orientations.
    class EdgeMotion : FrameworkElement {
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
        public Dock Side;
        public double Phase;
        public string Caption;
        Point Map(double x,double y) {
            if(Side==Dock.Left)return new Point(x,27+y);
            if(Side==Dock.Right)return new Point(54-x,27+y);
            if(Side==Dock.Top)return new Point(27+y,x);
            return new Point(27+y,54-x);
        }
        static Color Mix(Color a,Color b,double t){
            return Color.FromArgb((byte)(a.A+(b.A-a.A)*t),(byte)(a.R+(b.R-a.R)*t),
                (byte)(a.G+(b.G-a.G)*t),(byte)(a.B+(b.B-a.B)*t));
        }
        protected override void OnRender(DrawingContext dc) {
            int i=1;
            while(i<times.Length-1 && Phase>times[i])i++;
            double t=(Phase-times[i-1])/(times[i]-times[i-1]);
            if(i>=5)t=t*t*(3-2*t);
            var f=new double[25];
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
            var fill=new LinearGradientBrush(Mix(Color.FromRgb(131,218,255),Color.FromRgb(27,192,164),blend),
                Mix(Color.FromRgb(39,140,242),Color.FromRgb(0,96,107),blend),
                (Side==Dock.Left||Side==Dock.Right?90:0)*(1-blend)+60*blend);
            var stroke=new SolidColorBrush(Mix(Color.FromArgb(194,44,60,71),Colors.White,blend));
            dc.DrawRectangle(new SolidColorBrush(Color.FromArgb(1,0,0,0)),null,new Rect(0,0,54,54));
            dc.DrawGeometry(fill,new Pen(stroke,1.5+.5*blend),shape);
            double alpha=Clamp((Phase-.38)/.3,0,1);
            if(alpha>0){
                var label=new FormattedText(Caption,System.Globalization.CultureInfo.CurrentCulture,
                    FlowDirection.LeftToRight,new Typeface(new FontFamily("Microsoft YaHei UI"),FontStyles.Normal,FontWeights.Bold,FontStretches.Normal),
                    19*(.65+.35*alpha),Brushes.White,VisualTreeHelper.GetDpi(this).PixelsPerDip);
                var center=Map(f[11]+(f[23]-f[11])*(1-alpha)*.42,0);
                dc.PushOpacity(alpha);
                dc.DrawText(label,new Point(center.X-label.Width/2,center.Y-label.Height/2));
                dc.Pop();
            }
        }
    }
    EdgeMotion motion;
    readonly System.Diagnostics.Stopwatch clock=new System.Diagnostics.Stopwatch();
    double from,target;
    bool previewTest;
    void StopMotion(){
        CompositionTarget.Rendering-=Step;
        clock.Reset();
    }
    void Animate(bool opening){
        double goal=opening?1:0;
        if(clock.IsRunning && target==goal)return;
        if(!clock.IsRunning && (dot.Content==ball)==opening)return;
        target=goal;
        from=clock.IsRunning?motion.Phase:1-goal;
        StopMotion();
        if(previewTest||Math.Abs(goal-from)<.001){
            FinishAnimation();return;
        }
        motion=new EdgeMotion{Side=docked.Value,Caption=badge.Text,Phase=from};
        dot.Content=motion;
        clock.Start();
        CompositionTarget.Rendering+=Step;
    }
    void Step(object sender,EventArgs e){
        double duration=(target==1?360:280)*Math.Abs(target-from);
        double t=clock.Elapsed.TotalMilliseconds/Math.Max(1,duration);
        if(t>=1){FinishAnimation();return;}
        motion.Phase=from+(target-from)*t;
        motion.InvalidateVisual();
    }
    void FinishAnimation(){
        StopMotion();
        if(target==1)dot.Content=ball;
        else ShowStrip();
    }
    Border ball;
    Dock? docked;
    void Reveal() {
        StopMotion();
        if(dot.Content!=ball)dot.Content=ball;
    }
    void FoldAtEdge() {
        if(!data.Fold||!docked.HasValue||dot.Content!=ball||panel.IsVisible||pressed||dialog)return;
        Animate(false);
    }
    void ShowStrip() {
        var side=docked.Value;
        bool vertical=side==Dock.Left||side==Dock.Right;
        var fill=new LinearGradientBrush(Color.FromRgb(131,218,255),Color.FromRgb(39,140,242),vertical?90:0);
        var bar=Box(null,fill,4,0);
        bar.BorderBrush=ColorOf("#C22C3C47");bar.BorderThickness=new Thickness(1.5);
        bar.Width=vertical?7:52;bar.Height=vertical?52:7;
        // Keep the ball's coordinates fixed. Only the strip and its narrow hit area catch input.
        var hit=Box(bar,ColorOf("#01000000"),0,0);
        hit.Width=vertical?11:54;hit.Height=vertical?54:11;
        hit.HorizontalAlignment=vertical?(side==Dock.Left?HorizontalAlignment.Left:HorizontalAlignment.Right):HorizontalAlignment.Center;
        hit.VerticalAlignment=vertical?VerticalAlignment.Center:(side==Dock.Top?VerticalAlignment.Top:VerticalAlignment.Bottom);
        var root=new Grid();root.Children.Add(hit);
        dot.Content=root;
    }
    void Place(bool snap) {
        Reveal();
        var a=Area();
        data.X=dot.Left=Snap(dot.Left,a.Left,a.Right-dot.Width,snap);
        data.Y=dot.Top=Snap(dot.Top,a.Top,a.Bottom-dot.Height,snap);
        docked=null;
        if(Math.Abs(data.X-a.Left)<1)docked=Dock.Left;
        else if(Math.Abs(data.X+dot.Width-a.Right)<1)docked=Dock.Right;
        else if(Math.Abs(data.Y-a.Top)<1)docked=Dock.Top;
        else if(Math.Abs(data.Y+dot.Height-a.Bottom)<1)docked=Dock.Bottom;
        data.Placed=true;Changed();
    }
    void Expand() {
        if(dragging||dialog||panel.IsVisible)return;
        bool comingFromEdge=docked.HasValue && dot.Content!=ball;
        if(comingFromEdge)Animate(true);
        var a=Area();
        panel.Width=Math.Min(data.Width,a.Width);panel.Height=Math.Min(data.Height,a.Height);
        panel.Left=Clamp(dot.Left+64+panel.Width<=a.Right?dot.Left+64:dot.Left-panel.Width-10,a.Left,a.Right-panel.Width);
        panel.Top=Clamp(dot.Top-16,a.Top,a.Bottom-panel.Height);
        leave=DateTime.UtcNow;
        var card=(FrameworkElement)panel.Content;
        card.BeginAnimation(UIElement.OpacityProperty,null);
        card.RenderTransform=Transform.Identity;
        if(comingFromEdge && clock.IsRunning) {
            var duration=new Duration(TimeSpan.FromMilliseconds(185));
            var ease=new System.Windows.Media.Animation.QuadraticEase{EasingMode=System.Windows.Media.Animation.EasingMode.EaseOut};
            var slide=new TranslateTransform();
            card.RenderTransform=slide;
            slide.BeginAnimation(TranslateTransform.XProperty,new System.Windows.Media.Animation.DoubleAnimation(
                panel.Left<dot.Left?12:-12,0,duration){EasingFunction=ease});
            card.BeginAnimation(UIElement.OpacityProperty,new System.Windows.Media.Animation.DoubleAnimation(0,1,duration){EasingFunction=ease});
        }
        panel.Show();ShowTabs();RaiseDot();
    }
    void Reset(){
        dot.Left=SystemParameters.WorkArea.Right-82;dot.Top=SystemParameters.WorkArea.Top+100;
        Place(false);
    }
    void Init(string path) {
        file=path;
        data=File.Exists(file)?json.Deserialize<Data>(File.ReadAllText(file)):new Data();
        save.Tick+=delegate{Flush();};
        front=data.Pin;Build();Select(Current);
        var src=HwndSource.FromHwnd(new WindowInteropHelper(dot).EnsureHandle());
        scale=src.CompositionTarget.TransformToDevice.M11;
        if(data.Placed){dot.Left=data.X;dot.Top=data.Y;Place(false);}else Reset();
    }
    void Run(){
        var dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DeskDot");
        Directory.CreateDirectory(dir);Init(Path.Combine(dir,"lists.json"));
        if(!Bind(data.Mods,data.KeyCode))
            MessageBox.Show("快捷键已被占用。请右键悬浮球，在设置里更换快捷键。","DeskDot");
        tray=new Forms.NotifyIcon{Text="DeskDot · 桌面清单",Icon=System.Drawing.SystemIcons.Application,Visible=true};
        var menu=new Forms.ContextMenuStrip();
        menu.Items.Add("设置",null,delegate{Settings();});
        menu.Items.Add("重置悬浮球位置",null,delegate{Reset();panel.Hide();});
        menu.Items.Add("退出 DeskDot",null,delegate{Quit();});
        tray.ContextMenuStrip=menu;
        Application.Current.Exit+=delegate{Flush();tray.Dispose();};
        var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(120)};
        timer.Tick+=delegate{
            if(dialog||pressed||edges!=0)return;
            if(!panel.IsVisible && !data.Pin && front)SetFront(false);
            if(panel.IsMouseOver||dot.IsMouseOver|| (DateTime.UtcNow-lastKey).TotalSeconds<2)
                leave=DateTime.UtcNow;
            else if((DateTime.UtcNow-leave).TotalMilliseconds>480){
                if(panel.IsVisible)panel.Hide();
                FoldAtEdge();
            }
        };
        timer.Start();
        Application.Current.Run(dot);
    }
    [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h,uint cmd);
    static void CheckLayer(Window below,Window above) {
        var key=new WindowInteropHelper(above).Handle;
        var h=new WindowInteropHelper(below).Handle;
        for(int i=0;i<4096 && h!=IntPtr.Zero;i++) {
            h=GetWindow(h,3);
            if(h==key)return;
        }
        throw new Exception("Window order");
    }
    void Test() {
        previewTest=true;
        var path=Path.GetTempFileName();File.Delete(path);Init(path);
        if(data.Tabs.Count!=1)throw new Exception("tabs");
        var normal=new Window{Width=100,Height=100,ShowActivated=false,ShowInTaskbar=false};
        normal.Show();
        dot.Show();Expand();panel.UpdateLayout();
        if(!data.Pin||!data.Magnet||!data.Fold||!json.Deserialize<Data>("{\"Magnet\":false}").Fold)
            throw new Exception("default switches");
        CheckLayer(normal,dot);CheckLayer(normal,panel);
        data.Pin=false;SetFront(false);
        CheckLayer(dot,normal);CheckLayer(panel,normal);
        SetFront(true);CheckLayer(normal,dot);CheckLayer(normal,panel);
        SetFront(false);
        var a=Area();
        dot.Left=a.Right-80;dot.Top=a.Top+20;Place(true);
        if(Math.Abs(dot.Left-(a.Right-54))>0.7||Math.Abs(dot.Top-(a.Top))>0.7)throw new Exception("snap");
        dot.Left=a.Left+20;dot.Top=a.Bottom-75;Place(false);
        if(Math.Abs(dot.Left-(a.Left+20))>0.7||Math.Abs(dot.Top-(a.Bottom-75))>0.7)throw new Exception("off");
        Place(true);
        if(Math.Abs(dot.Left-(a.Left))>0.7||Math.Abs(dot.Top-(a.Bottom-54))>0.7)throw new Exception("snap2");
        panel.Hide();
        foreach(Dock side in Enum.GetValues(typeof(Dock))){
            dot.Left=side==Dock.Left?a.Left:side==Dock.Right?a.Right-54:a.Left+150;
            dot.Top=side==Dock.Top?a.Top:side==Dock.Bottom?a.Bottom-54:a.Top+150;
            Place(false);FoldAtEdge();dot.UpdateLayout();
            if(docked!=side||dot.Content==ball)throw new Exception("edge folding");
            var hit=(Border)((Grid)dot.Content).Children[0];
            if(hit.Width!=(side==Dock.Left||side==Dock.Right?11:54))throw new Exception("orientation");
            Expand();
            if(dot.Content!=ball||!panel.IsVisible)throw new Exception("reveal");
            panel.Hide();data.Fold=false;FoldAtEdge();
            if(dot.Content!=ball)throw new Exception("fold switch");
            data.Fold=true;
        }
        Reset();FoldAtEdge();
        if(dot.Content!=ball)throw new Exception("free position");
        Expand();
        original=new Rect(a.Left+50,a.Top+50,380,446);edges=10;Resize(new Vector(30,20));
        if(data.Width!=410||data.Height!=466)throw new Exception("resize");
        edges=5;original=new Rect(panel.Left,panel.Top,panel.Width,panel.Height);Resize(new Vector(30,20));edges=0;
        if(data.Width!=380||data.Height!=446)throw new Exception("resize2");
        NewTab();var selected=Current;RemoveTab(data.Tabs[0]);
        if(Current!=selected)throw new Exception("background tab");
        input.Text="temp";Add();
        ((Button)((DockPanel)((Border)rows.Children[0]).Child).Children[1]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(Current.Items.Count!=0)throw new Exception("delete");
        RemoveTab(selected);if(Current==selected||data.Tabs.Count!=1)throw new Exception("last");
        if(!Bind(7,0x77)||!Bind(7,0x78))throw new Exception("hotkey");
        UnregisterHotKey(new WindowInteropHelper(dot).Handle,HotId);
        HotId=0;
        input.Text="测试";Add();note.Text="第一行\n第二行";input.Text="草稿";
        NewTab();name.Text="购物";input.Text="牛奶";Add();Current.Items[0].Done=true;RenderRows();
        Select(data.Tabs[0]);Flush();
        var copy=json.Deserialize<Data>(File.ReadAllText(path));
        if(copy.Tabs.Count!=2||copy.Tabs[1].Title!="购物"||!copy.Tabs[1].Items[0].Done||input.Text!="草稿"||
           note.Text.Length<5||badge.Text!="1"||Snap(22,0,500,true)!=0||Snap(488,0,500,true)!=500||
           Snap(53,0,500,true)!=53||Snap(15,0,500,false)!=15)throw new Exception("state");
        CheckLayer(panel,normal);
        name.Text="今天";note.Text="周五下午三点开会，提前准备好资料。";
        Current.Items[0].Text="整理本周工作报告";
        input.Text="确认下周的日程";Add();input.Text="回复邮件";Add();
        Current.Items[2].Done=true;input.Clear();RenderRows();
        panel.UpdateLayout();dot.UpdateLayout();
        var bmp=new System.Windows.Media.Imaging.RenderTargetBitmap(450,446,96,96,PixelFormats.Pbgra32);
        var visual=new DrawingVisual();
        using(var dc=visual.RenderOpen()) {
            dc.DrawRectangle(new VisualBrush((Visual)panel.Content),null,new Rect(0,0,380,446));
            dc.DrawRectangle(new VisualBrush((Visual)dot.Content),null,new Rect(396,16,54,54));
        }
        bmp.Render(visual);
        var encoder=new System.Windows.Media.Imaging.PngBitmapEncoder();
        encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp));
        using(var f=File.Create("preview.png"))encoder.Save(f);
        panel.Hide();previewTest=false;
        dot.Left=a.Right-54;dot.Top=a.Top+150;Place(false);
        FoldAtEdge();
        if(!clock.IsRunning||target!=0)throw new Exception("start fold");
        motion.Phase=.45;
        Expand();
        if(!clock.IsRunning||target!=1||from!=.45)throw new Exception("reverse");
        FinishAnimation();
        if(clock.IsRunning||dot.Content!=ball)throw new Exception("finish opening");
        panel.Hide();FoldAtEdge();FinishAnimation();
        if(clock.IsRunning||dot.Content==ball)throw new Exception("finish folding");
        File.Delete(path);File.Delete(path+".bak");
    }
    [STAThread] static int Main(string[] args) {
        bool test=args.Contains("--test");
        var app=new Application{ShutdownMode=ShutdownMode.OnMainWindowClose};
        try{
            if(test){new DeskDot().Test();return 0;}
            bool first;
            using(var mutex=new System.Threading.Mutex(true,"Local\\DeskDot.App.1",out first)){
                if(first)new DeskDot().Run();
            }
            return 0;
        } catch(Exception e){
            if(test)File.WriteAllText("test-error.log",e.ToString());
            else MessageBox.Show(e.Message,"DeskDot");
            return 1;
        }
    }
}
