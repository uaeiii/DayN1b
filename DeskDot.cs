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
}

class DeskDot {
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x,int y,int w,int h,uint flags);
    [StructLayout(LayoutKind.Sequential)]
    struct Pos { public IntPtr hwnd, after; public int x,y,w,h; public uint flags; }
    // Pin both windows to the bottom even during activation or text entry.
    static IntPtr Layer(IntPtr hwnd,int msg,IntPtr wp,IntPtr lp,ref bool handled) {
        if(msg==0x46) {
            var p=(Pos)Marshal.PtrToStructure(lp,typeof(Pos));
            if((p.flags & 4)==0) {
                p.after=new IntPtr(1);
                Marshal.StructureToPtr(p,lp,false);
            }
        }
        return IntPtr.Zero;
    }
    static Window Surface(int w,int h) {
        var win=new Window{Title="DeskDot",Width=w,Height=h,WindowStyle=WindowStyle.None,
            AllowsTransparency=true,Background=Brushes.Transparent,ResizeMode=ResizeMode.NoResize,
            ShowActivated=false, ShowInTaskbar=false,FontFamily=new FontFamily("Microsoft YaHei UI"),
            FontSize=14,Foreground=Ink,UseLayoutRounding=true};
        win.SourceInitialized+=delegate {
            var handle=new WindowInteropHelper(win).Handle;
            HwndSource.FromHwnd(handle).AddHook(Layer);
            SetWindowPos(handle,new IntPtr(1),0,0,0,0,19);
        };
        return win;
    }
    static Brush ColorOf(string s) { return (Brush)new BrushConverter().ConvertFromString(s); }
    static Brush Ink=ColorOf("#192D36"), Teal=ColorOf("#007D71"), Muted=ColorOf("#667B84"), Mist=ColorOf("#EDF4F4");
    Window dot=Surface(54,54), panel=Surface(380,446);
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
    bool Confirm(string s) {
        dialog=true;
        try{return MessageBox.Show(s,"DeskDot",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes;}
        finally{dialog=false;leave=DateTime.UtcNow;}
    }
    void ShowTabs() {
        tabs.Children.Clear();
        foreach(var sheet in data.Tabs) {
            var b=Btn("",sheet.Title,delegate{Select(sheet);});
            b.Content=new TextBlock{Text=String.IsNullOrWhiteSpace(sheet.Title)?"未命名":sheet.Title,
                MaxWidth=105,TextTrimming=TextTrimming.CharacterEllipsis,FontSize=13};
            b.Margin=new Thickness(0,0,3,0);
            tabs.Children.Add(b);
            if(sheet==Current){b.Background=Brushes.White;b.Foreground=Teal;b.FontWeight=FontWeights.Bold;}
        }
        strip.UpdateLayout();
        ((Button)tabs.Children[data.Index]).BringIntoView();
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
    void RemoveTab() {
        if(data.Tabs.Count==1 || !Confirm("删除「"+Current.Title+"」及其中的待办和备忘？"))return;
        data.Tabs.RemoveAt(data.Index);Select(data.Tabs[Math.Min(data.Index,data.Tabs.Count-1)]);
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
            var del=Btn("×","删除待办",delegate{if(Confirm("删除这条待办？")){Current.Items.Remove(item);RenderRows();Changed();}});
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
        var close=Btn("×","删除当前标签页（保留最后一页）",RemoveTab);
        var head=Line(name,close,status);head.Margin=new Thickness(0,12,0,10);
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
        dot.Content=orb;dot.Cursor=Cursors.Hand;
        dot.MouseEnter+=delegate{if(!pressed)Expand();};
        dot.MouseLeftButtonDown+=(s,e)=>{start=CursorPoint();offset=e.GetPosition(dot);pressed=true;dot.CaptureMouse();};
        dot.MouseMove+=delegate{
            if(!pressed)return;
            var p=CursorPoint();
            if(!dragging && (p-start).Length<4)return;
            dragging=true;panel.Hide();dot.Left=p.X-offset.X;dot.Top=p.Y-offset.Y;
        };
        dot.LostMouseCapture+=delegate{if(pressed){pressed=false;if(dragging)Place(true);dragging=false;}};
        dot.MouseLeftButtonUp+=delegate{dot.ReleaseMouseCapture();Expand();};
        dot.MouseRightButtonUp+=delegate{if(Confirm("退出 DeskDot？清单会自动保存。"))Quit();};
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
        if(snap && x-lo<=24)return lo;
        if(snap && hi-x<=24)return hi;
        return Clamp(x,lo,hi);
    }
    void Place(bool snap) {
        var a=Area();
        data.X=dot.Left=Snap(dot.Left,a.Left,a.Right-dot.Width,snap);
        data.Y=dot.Top=Snap(dot.Top,a.Top,a.Bottom-dot.Height,snap);
        data.Placed=true;Changed();
    }
    void Expand() {
        if(dragging||dialog)return;
        var a=Area();
        panel.Width=Math.Min(380,a.Width);panel.Height=Math.Min(446,a.Height);
        panel.Left=Clamp(dot.Left+64+panel.Width<=a.Right?dot.Left+64:dot.Left-panel.Width-10,a.Left,a.Right-panel.Width);
        panel.Top=Clamp(dot.Top-16,a.Top,a.Bottom-panel.Height);
        leave=DateTime.UtcNow;
        panel.Show();ShowTabs();
    }
    void Reset(){
        dot.Left=SystemParameters.WorkArea.Right-82;dot.Top=SystemParameters.WorkArea.Top+100;
        Place(false);
    }
    void Init(string path) {
        file=path;
        data=File.Exists(file)?json.Deserialize<Data>(File.ReadAllText(file)):new Data();
        save.Tick+=delegate{Flush();};
        Build();Select(Current);
        var src=HwndSource.FromHwnd(new WindowInteropHelper(dot).EnsureHandle());
        scale=src.CompositionTarget.TransformToDevice.M11;
        if(data.Placed){dot.Left=data.X;dot.Top=data.Y;Place(false);}else Reset();
    }
    void Run(){
        var dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DeskDot");
        Directory.CreateDirectory(dir);Init(Path.Combine(dir,"lists.json"));
        tray=new Forms.NotifyIcon{Text="DeskDot · 桌面清单",Icon=System.Drawing.SystemIcons.Application,Visible=true};
        var menu=new Forms.ContextMenuStrip();
        menu.Items.Add("重置悬浮球位置",null,delegate{Reset();panel.Hide();});
        menu.Items.Add("退出 DeskDot",null,delegate{Quit();});
        tray.ContextMenuStrip=menu;
        Application.Current.Exit+=delegate{Flush();tray.Dispose();};
        var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(120)};
        timer.Tick+=delegate{
            if(!panel.IsVisible||dialog||pressed)return;
            if(panel.IsMouseOver||dot.IsMouseOver|| (DateTime.UtcNow-lastKey).TotalSeconds<2)
                leave=DateTime.UtcNow;
            else if((DateTime.UtcNow-leave).TotalMilliseconds>480)panel.Hide();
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
        var path=Path.GetTempFileName();File.Delete(path);Init(path);
        if(data.Tabs.Count!=1)throw new Exception("tabs");
                var normal=new Window{Width=100,Height=100,ShowActivated=false,ShowInTaskbar=false};
        normal.Show();
        dot.Show();Expand();panel.UpdateLayout();
        CheckLayer(dot,normal);CheckLayer(panel,normal);
        input.Text="测试";Add();note.Text="第一行\n第二行";input.Text="草稿";
        NewTab();name.Text="购物";input.Text="牛奶";Add();Current.Items[0].Done=true;RenderRows();
        Select(data.Tabs[0]);Flush();
        var copy=json.Deserialize<Data>(File.ReadAllText(path));
        if(copy.Tabs.Count!=2||copy.Tabs[1].Title!="购物"||!copy.Tabs[1].Items[0].Done||input.Text!="草稿"||
           note.Text.Length<5||badge.Text!="1"||Snap(22,0,500,true)!=0||Snap(488,0,500,true)!=500||
           Snap(33,0,500,true)!=33||Snap(15,0,500,false)!=15)throw new Exception("state");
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

