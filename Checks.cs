using System.Linq;
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Interop;
using System.Windows.Threading;

partial class DayN1b {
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
    static T FindChild<T>(DependencyObject parent) where T:DependencyObject {
        if(parent is T)return (T)parent;
        for(int i=0;i<VisualTreeHelper.GetChildrenCount(parent);i++){
            var child=FindChild<T>(VisualTreeHelper.GetChild(parent,i));
            if(child!=null)return child;
        }
        return null;
    }
    TaskRow GetEditor(int index){
        list.ScrollIntoView(Current.Items[index]);
        panel.UpdateLayout();
        var container=list.ItemContainerGenerator.ContainerFromIndex(index);
        var row=container==null?null:FindChild<TaskRow>(container);
        if(row==null||row.DataContext!=Current.Items[index])throw new Exception("scroll to item "+index);
        return row;
    }
    void TestRecycling(){
        var previous=Current;
        var large=new Sheet();
        for(int i=0;i<1000;i++)large.Items.Add(new Todo{Text="待办 "+i,Done=i%2==1});
        data.Tabs.Add(large);Select(large);panel.UpdateLayout();
        if(completed!=500||list.ItemContainerGenerator.ContainerFromIndex(500)!=null)
            throw new Exception("list virtualization");
        FindChild<TextBox>(GetEditor(0)).Text="第一行 🌱";
        var last=GetEditor(999);
        var edit=FindChild<TextBox>(last);
        var check=FindChild<CheckBox>(last);
        if(edit.Text!="待办 999"||check.IsChecked!=true||edit.CanUndo)throw new Exception("recycled state");
        edit.Text="最后一行";
        check.IsChecked=false;check.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
        if(completed!=499||large.Items[999].Done)throw new Exception("recycled checkbox");
        if(FindChild<TextBox>(GetEditor(0)).Text!="第一行 🌱"||large.Items[999].Text!="最后一行")
            throw new Exception("edit after scrolling");
        FindChild<Button>(GetEditor(501)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(completed!=498||large.Items.Count!=999||large.Items[501].Text!="待办 502")
            throw new Exception("delete after scrolling");
        input.Text="追加";Add();panel.UpdateLayout();
        if(list.ItemContainerGenerator.ContainerFromIndex(999)==null)throw new Exception("scroll after add");
        Select(previous);panel.UpdateLayout();Select(large);panel.UpdateLayout();
        if(completed!=498||list.ItemContainerGenerator.ContainerFromIndex(0)==null)
            throw new Exception("tab change");
        Select(previous);RemoveTab(large);
    }
    void TestTabOverflow(){
        var keep=Current;
        int originalCount=data.Tabs.Count;
        for(int i=0;i<8;i++)NewTab();
        name.Text="在最右边的清单标签";
        panel.UpdateLayout();
        panel.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(delegate{}));
        if(strip.HorizontalOffset<1 || strip.ScrollableWidth-strip.HorizontalOffset>6)
            throw new Exception("last tab clipped");
        while(data.Tabs.Count>originalCount)RemoveTab(Current);
        Select(keep);
        panel.UpdateLayout();
    }
    static void Capture(FrameworkElement view,string filename){
        view.UpdateLayout();
        var w=(int)Math.Ceiling(view.ActualWidth);
        var h=(int)Math.Ceiling(view.ActualHeight);
        var image=new System.Windows.Media.Imaging.RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
        var visual=new DrawingVisual();
        using(var dc=visual.RenderOpen()){
            dc.DrawRectangle(new VisualBrush(view),null,new Rect(0,0,w,h));
        }
        image.Render(visual);
        var encoder=new System.Windows.Media.Imaging.PngBitmapEncoder();
        encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(image));
        using(var f=File.Create(filename))encoder.Save(f);
    }
    static System.Windows.Media.Imaging.BitmapSource Shot(FrameworkElement element){
        element.UpdateLayout();
        var image=new System.Windows.Media.Imaging.RenderTargetBitmap((int)Math.Round(element.ActualWidth*2),
            (int)Math.Round(element.ActualHeight*2),192,192,PixelFormats.Pbgra32);
        var visual=new DrawingVisual();
        using(var dc=visual.RenderOpen()){
            var brush=new VisualBrush(element){ViewboxUnits=BrushMappingMode.Absolute,
                Viewbox=new Rect(element.RenderSize),Stretch=Stretch.Fill};
            dc.DrawRectangle(brush,null,new Rect(element.RenderSize));
        }
        image.Render(visual);
        return image;
    }
    // Sample the live dispatcher and rendered surfaces. No manual phase assignments here.
    void CheckRealMotion(){
        previewTest=false;
        data.PetMotion=false; FoldAtEdge();
        if(clock.IsRunning||!(dot.Content is Pet))throw new Exception("motion switch off");
        Reveal();data.PetMotion=true;
        if(!MotionEnabled)throw new Exception("motion switch on");
        hide.Stop();
        int closing=0,opening=0,rest=0;
        var loop=new DispatcherFrame();
        var sampler=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(55)};
        var watch=System.Diagnostics.Stopwatch.StartNew();
        int stage=0;
        byte[] last=null;
        sampler.Tick+=delegate{
            if(watch.ElapsedMilliseconds>5500){loop.Continue=false;return;}
            var pet=dot.Content as Pet;
            if(stage==1 && rest>=5){
                stage=2;Animate(true);last=null;return;
            }
            if(stage==2 && dot.Content==ball){stage=3;loop.Continue=false;return;}
            if(pet!=null && stage==0){stage=1;last=null;}
            if(stage==1 && (pet==null||pet.Beat<=0))return;
            var frame=Shot((FrameworkElement)dot.Content);
            int stride=frame.PixelWidth*4;
            byte[] pixels=new byte[stride*frame.PixelHeight];
            frame.CopyPixels(pixels,stride,0);
            if(last!=null && System.Linq.Enumerable.SequenceEqual(last,pixels))return;
            last=pixels;
            if(stage==0)closing++;else if(stage==1)rest++;else opening++;
        };
        FoldAtEdge();sampler.Start();Dispatcher.PushFrame(loop);
        sampler.Stop();hide.Stop();previewTest=true;
        File.AppendAllText("motion-test.txt",skin.Id+" Windows="+SystemParameters.ClientAreaAnimation+
            " close="+closing+" idle="+rest+" open="+opening+" end="+stage+Environment.NewLine);
        if(stage!=3||closing<3||opening<3||rest<5)throw new Exception("not enough distinct frames "+skin.Id);
        if(TestDuo||SoloRig.Active(skin)&&Environment.GetEnvironmentVariable("DAYN1B_TEST_LOOP")=="1"){
            previewTest=false;ShowStrip();dot.UpdateLayout();
            var parked=(Pet)dot.Content;
            CheckCycle("folded",parked,()=>parked.Beat,38200);
            if(!parked.Looping||cheer.Looping||face.Phase!=0)throw new Exception("hidden animation");
            Reveal();dot.UpdateLayout();previewTest=true;
        }
    }
    bool TestDuo {get{return DuoRig.Active(skin)&&Environment.GetEnvironmentVariable("DAYN1B_DUO_TEST")=="1";}}
    void CheckCycle(string name,FrameworkElement view,Func<double> phase,int length){
        var pump=new DispatcherFrame();
        var timer=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(115)};
        var wall=System.Diagnostics.Stopwatch.StartNew();
        bool nai=DuoRig.Active(skin);
        double previous=-1;
        int wraps=0,changes=0,still=0,longest=0,scenes=0,prior=-1;
        double maxSkew=0;bool order=true;
        var log=new System.Text.StringBuilder();
        byte[] last=null;
        timer.Tick+=delegate{
            double current=phase();
            if(wall.ElapsedMilliseconds>2000||name!="memo-after-task"){
                bool memo=name=="memo-after-task";
                double diff=Math.Abs(current-(nai?DuoRig.Phase(memo):memo?SoloRig.MemoPhase:SoloRig.CurrentPhase));
                maxSkew=Math.Max(maxSkew,Math.Min(diff,1-diff)*(memo&&!nai?30:36));
                int scene=SoloRig.Scene(current);
                scenes|=1<<scene;
                if(prior!=scene){
                    if(prior!=-1 && (prior+1)%3!=scene)order=false;
                    prior=scene;log.Append(" "+scene+"@"+wall.ElapsedMilliseconds);
                }
            }
            if(current<previous-.5)wraps++;
            previous=current;
            var frame=Shot(view);
            int stride=frame.PixelWidth*4;
            var pixels=new byte[stride*frame.PixelHeight];frame.CopyPixels(pixels,stride,0);
            if(last!=null&&System.Linq.Enumerable.SequenceEqual(pixels,last))longest=Math.Max(longest,++still);
            else {changes++;still=0;}
            last=pixels;
            if(wall.ElapsedMilliseconds>=length) pump.Continue=false;
        };
        timer.Start();Dispatcher.PushFrame(pump);timer.Stop();
        File.AppendAllText("motion-test.txt",name+" wraps="+wraps+" changed="+changes+" maxRepeatedSamples="+longest+" skew="+maxSkew+" order="+log+Environment.NewLine);
        if(!order || maxSkew>.45 || longest>3 || changes<12 ||
                (name=="memo-after-task"&&(wraps<1||scenes!=7||(nai?DuoRig.Seconds<10:SoloRig.MemoSeconds!=30)))||
                ((name=="folded"||nai&&name=="clock")&&(wraps<1||scenes!=7||(nai?DuoRig.Seconds:SoloRig.SceneSeconds)<10)))throw new Exception("animation loop "+name);
    }
    void CheckEffect(){
        if(!MotionEnabled)throw new Exception("illustration animations disabled unexpectedly");
        Celebrate(true);
        var pump=new DispatcherFrame();
        var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(235)};
        timer.Tick+=delegate{timer.Stop();pump.Continue=false;};
        timer.Start();Dispatcher.PushFrame(pump);
        if(cheer.Beat<=0||cheer.Beat>=1)throw new Exception("reward did not advance");
        if(TestDuo||SoloRig.Active(skin)&&(Environment.GetEnvironmentVariable("DAYN1B_TEST_LOOP")=="1"||Environment.GetEnvironmentVariable("MEMO_TEST")=="1")){
            CheckCycle("memo-after-task",cheer,()=>cheer.Beat,TestDuo?39500:33400);
            if(!cheer.Looping)throw new Exception("memo failed to resume");
            cheer.SetLoop(false);face.EnableLife(false);
            if(cheer.Looping||cheer.Beat!=0||face.Phase!=0)throw new Exception("off switch");
            cheer.SetLoop(true);face.EnableLife(true);
            CheckCycle("clock",face,()=>face.Phase,TestDuo?38200:3500);
        }
    }
    void CheckIllustration(Skin s){
        var dock=docked;
        if(SoloRig.Active(s)&&Environment.GetEnvironmentVariable("DAYN1B_CHECK_PAIR")=="1"&&s.MemoInk==null)throw new Exception("Missing standing texture");
        if(memoArt.Visibility!=Visibility.Visible || note.ActualWidth<120)throw new Exception("no room");
        var image=Shot(ball);
        if(Environment.GetEnvironmentVariable("DAYN1B_CHECK_PAIR")=="1"){
            var row=new DrawingVisual();
            using(var canvas=row.RenderOpen()){
                canvas.DrawRectangle(s.Mist,null,new Rect(0,0,560,80));
                for(int k=0;k<7;k++){
                    canvas.PushTransform(new TranslateTransform(80*k,0));
                    canvas.PushClip(new RectangleGeometry(new Rect(0,0,80,80)));
                    if(k<2){
                        var pet=new Pet(s,Dock.Left,false){Beat=k==0?0:.37};
                        pet.Measure(new Size(80,80));pet.Arrange(new Rect(0,0,80,80));
                        canvas.DrawImage(Shot(pet),new Rect(0,0,80,80));
                    }else if(k==6)canvas.DrawImage(image,new Rect(0,0,80,80));
                    else Pet.Tide(canvas,face,Dock.Left,(k-1)/5.0,2);
                    canvas.Pop();canvas.Pop();
                }
            }
            var sheet=new System.Windows.Media.Imaging.RenderTargetBitmap(1120,160,192,192,PixelFormats.Pbgra32);
            sheet.Render(row);
            var png=new System.Windows.Media.Imaging.PngBitmapEncoder();
            png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(sheet));
            using(var f=File.Create(s.Id+"-steps.png"))png.Save(f);
        }
        foreach(Dock side in Enum.GetValues(typeof(Dock))){
            docked=side;ShowStrip();dot.UpdateLayout();
            var pet=dot.Content as Pet;
            if(pet==null||pet.Palette!=s||pet.Side!=side||pet.ActualWidth!=80)throw new Exception("pet layout");
            if(cheer==null||cheer.IsHitTestVisible)throw new Exception("celebration blocks input");
            var scene=new EdgeMotion{Face=face,Side=side,Width=80,Height=80};
            scene.Measure(new Size(80,80));scene.Arrange(new Rect(0,0,80,80));
            for(int i=0;i<=12;i++){
                scene.Phase=i/12.0;scene.InvalidateVisual();Shot(scene);
                pet.Beat=i/12.0;Shot(pet);
            }
        }
        docked=Dock.Left;ShowStrip();dot.UpdateLayout();
        var stripImage=Shot((Pet)dot.Content);
        Reveal();docked=dock;dot.UpdateLayout();
        var card=Shot((FrameworkElement)panel.Content);
        CheckEffect();
        panel.Width=300;panel.Height=350;panel.UpdateLayout();
        if(note.ActualWidth<120||list.ActualHeight<40||input.ActualWidth<100)
            throw new Exception("compact layout");
        panel.Width=380;panel.Height=446;panel.UpdateLayout();
        var view=new DrawingVisual();
        using(var dc=view.RenderOpen()){
            dc.DrawRectangle(s.Mist,null,new Rect(0,0,428,592));
            var title=new FormattedText(s.Name,System.Globalization.CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight,new Typeface(new FontFamily("Microsoft YaHei UI"),FontStyles.Normal,FontWeights.Bold,FontStretches.Normal),24,s.Ink,2);
            dc.DrawText(title,new Point(28,29));
            var sub=new FormattedText("DayN1b   /   插画皮肤",System.Globalization.CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight,new Typeface("Microsoft YaHei UI"),13,s.Muted,2);
            dc.DrawText(sub,new Point(29,68));
            dc.DrawImage(stripImage,new Rect(251,18,80,80));
            dc.DrawImage(image,new Rect(324,18,80,80));
            dc.DrawImage(card,new Rect(24,119,380,446));
        }
        var bmp=new System.Windows.Media.Imaging.RenderTargetBitmap(856,1184,192,192,PixelFormats.Pbgra32);
        bmp.Render(view);
        var encoder=new System.Windows.Media.Imaging.PngBitmapEncoder();
        encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp));
        using(var f=File.Create(s.Id+".png"))encoder.Save(f);
    }
    void TestSkins(){
        if(Skins.Length<1||FindSkin(null)!=Skins[0]||FindSkin("#missing")!=Skins[0]||
           FindSkin(json.Deserialize<Data>("{}").Theme)!=Skins[0])throw new Exception("theme compatibility");
        if(Environment.GetEnvironmentVariable("DAYN1B_CHECK_PAIR")=="1"){
            if(Skins.Length!=13 || !Skins.Any(z=>z.Animation=="solo"&&z.Art!=null) || !Skins.Any(z=>z.Animation=="duo"&&z.Art!=null))
                throw new Exception("animated theme inventory");
        }
        var before=StableState();
        data.Theme="#missing";
        RefreshThemes();
        if(skin!=Classic)throw new Exception("missing theme fallback");
        data.Theme=Classic.Id;
        var editor=input;
        var sample=new Picker(this,null);
        var frame=Box(sample,Paper,0,24);
        frame.Measure(new Size(710,540));frame.Arrange(new Rect(frame.DesiredSize));
        for(int i=0;i<Skins.Length;i++){
            sample.Choose(i);frame.UpdateLayout();
            if(FindSkin(Skins[i].Id)!=Skins[i]||before!=StableState()||skin!=Skins[0])
                throw new Exception("preview must be isolated");
            if(i==Math.Min(2,Skins.Length-1))Capture(frame,"styles.png");
        }
        using(File.Open(file,FileMode.Open,FileAccess.Read,FileShare.None)){
            if((Skins.Length>1 && ApplySkin(Skins[1]))||skin!=Skins[0]||before!=StableState())throw new Exception("rollback");
        }
        Flush();
        for(int i=1;i<=Skins.Length;i++){
            var targetSkin=Skins[i%Skins.Length];
            if(!ApplySkin(targetSkin))throw new Exception("save theme");
            panel.UpdateLayout();dot.UpdateLayout();
            if(targetSkin.Art!=null)CheckIllustration(targetSkin);
            else if(memoArt.Visibility!=Visibility.Collapsed||memoArt.Child!=null)throw new Exception("stale art");
            var card=(Border)panel.Content;
            if(FindSkin(json.Deserialize<Data>(File.ReadAllText(file)).Theme)!=targetSkin||
               card.CornerRadius.TopLeft!=targetSkin.Radius||((SolidColorBrush)card.Background).Color!=targetSkin.Paper.Color||
               ball.Background!=targetSkin.Orb||editor!=input)throw new Exception("live style "+targetSkin.Id);
        }
        if(before!=StableState())throw new Exception("theme altered user data");
    }
    void Test() {
        testing=true;
        previewTest=true;
        if(!LicenseText().Contains("LicenseRef-MITNC-1.0"))throw new Exception("license");
        using(var icon=System.Drawing.Icon.ExtractAssociatedIcon(typeof(DayN1b).Assembly.Location)){
            if(icon==null)throw new Exception("icon");
        }
        string root=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
        string oldDir=Directory.CreateDirectory(Path.Combine(root,"DeskDot")).FullName;
        string old=Path.Combine(oldDir,"lists.json");
        File.WriteAllText(old,"legacy");
        string fresh=DataPath(root);
        if(File.ReadAllText(fresh)!="legacy")throw new Exception("migration");
        File.WriteAllText(fresh,"updated");
        if(File.ReadAllText(DataPath(root))!="updated"||File.ReadAllText(old)!="legacy")throw new Exception("migration overwrite");
        File.Delete(old);File.Delete(fresh);Directory.Delete(oldDir);Directory.Delete(Path.Combine(root,"DayN1b"));Directory.Delete(root);
        var path=Path.GetTempFileName();File.Delete(path);Init(path);
        if(data.Tabs.Count!=1||panel.Content!=null)throw new Exception("lazy tabs");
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
        dot.Left=a.Right-Diameter-26;dot.Top=a.Top+20;Place(true);
        if(Math.Abs(dot.Left-(a.Right-Diameter))>0.7||Math.Abs(dot.Top-(a.Top))>0.7)throw new Exception("snap");
        dot.Left=a.Left+20;dot.Top=a.Bottom-Diameter-21;Place(false);
        if(Math.Abs(dot.Left-(a.Left+20))>0.7||Math.Abs(dot.Top-(a.Bottom-Diameter-21))>0.7)throw new Exception("off");
        Place(true);
        if(Math.Abs(dot.Left-(a.Left))>0.7||Math.Abs(dot.Top-(a.Bottom-Diameter))>0.7)throw new Exception("snap2");
        panel.Hide();
        foreach(Dock side in Enum.GetValues(typeof(Dock))){
            dot.Left=side==Dock.Left?a.Left:side==Dock.Right?a.Right-Diameter:a.Left+150;
            dot.Top=side==Dock.Top?a.Top:side==Dock.Bottom?a.Bottom-Diameter:a.Top+150;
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
        panel.UpdateLayout();
        var row=FindChild<TaskRow>(list);
        if(row==null)throw new Exception("no task editor");
        ((Button)((DockPanel)row.Child).Children[1]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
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
           note.Text.Length<5||Snap(22,0,500,true)!=0||Snap(488,0,500,true)!=500||
           Snap(53,0,500,true)!=53||Snap(15,0,500,false)!=15)throw new Exception("state");
        data.X+=1e-10;
        Place(false);
        if(dirty||save.IsEnabled)throw new Exception("redundant write");
        using(File.Open(path,FileMode.Open,FileAccess.Read,FileShare.None)){
            Changed();Flush();
            if(!dirty||!save.IsEnabled||status.ToolTip==null)throw new Exception("save retry");
        }
        Flush();
        if(dirty||save.IsEnabled||status.ToolTip!=null||save.Interval!=SaveDelay||
           !File.Exists(path+".bak"))throw new Exception("save recovery");
        TestRecycling();
        TestTabOverflow();HideUndo();
        CheckLayer(panel,normal);
        face.Update(new DateTime(2026,12,31,23,59,59));
        if(face.DateLine!="2026.12.31"||face.TimeLine!="23:59")throw new Exception("clock");
        face.Update(new DateTime(2027,1,1,0,0,0));
        if(face.DateLine!="2027.01.01"||face.TimeLine!="00:00")throw new Exception("midnight");
        face.Update(DateTime.Now);
        name.Text="今天";note.Text="周五下午三点开会，记得带资料。";
        Current.Items[0].Text="整理本周工作报告";
        input.Text="确认下周的日程";Add();input.Text="回复邮件";Add();
        Current.Items[2].Done=true;input.Clear();list.ItemsSource=null;RenderRows();
        panel.UpdateLayout();dot.UpdateLayout();
        var bmp=new System.Windows.Media.Imaging.RenderTargetBitmap(490,446,96,96,PixelFormats.Pbgra32);
        var visual=new DrawingVisual();
        using(var dc=visual.RenderOpen()) {
            dc.DrawRectangle(new VisualBrush((Visual)panel.Content),null,new Rect(0,0,380,446));
            dc.DrawRectangle(new VisualBrush((Visual)dot.Content),null,new Rect(396,16,Diameter,Diameter));
        }
        bmp.Render(visual);
        var encoder=new System.Windows.Media.Imaging.PngBitmapEncoder();
        encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp));
        using(var f=File.Create("preview.png"))encoder.Save(f);
        TestSkins();CheckFeatures();
        panel.Hide();previewTest=false;StartTimers();
        if(!minute.IsEnabled)throw new Exception("clock disabled");
        dot.Left=a.Right-Diameter;dot.Top=a.Top+150;Place(false);
        previewTest=true;
        foreach(var style in Skins){
            PaintSkin(style);
            FoldAtEdge();
            if(style.Art!=null){
                if(!(dot.Content is Pet)||minute.IsEnabled)throw new Exception("folded pet");
                if(!MotionEnabled)throw new Exception("art motion skipped");
                {
                    previewTest=false;
                    Animate(true);motion.Phase=.37;Animate(false);
                    if(target!=0||from!=.37||!clock.IsRunning)throw new Exception("closing reversal");
                    motion.Phase=.22;Animate(true);
                    if(target!=1||from!=.22)throw new Exception("opening reversal");
                    FinishAnimation();previewTest=true;
                    if(dot.Content!=ball||clock.IsRunning)throw new Exception("animated clock");
                    if(Environment.GetEnvironmentVariable("DAYN1B_CHECK_PAIR")=="1")CheckRealMotion();

                }
                Reveal();continue;
            }
            var gradient=(LinearGradientBrush)((Border)stripHit.Child).Background;
            if(gradient.GradientStops[0].Color!=style.StripA||gradient.GradientStops[1].Color!=style.StripB)
                throw new Exception("strip colors "+style.Name);
            Reveal();
        }
        PaintSkin(Skins[0]);
        previewTest=false;
        FoldAtEdge();
        if(!MotionEnabled){Reveal();StopTimers();Flush();File.Delete(path);File.Delete(path+".bak");return;}
        if(!clock.IsRunning||target!=0)throw new Exception("start fold");
        motion.Phase=.45;
        Expand();
        if(!clock.IsRunning||target!=1||from!=.45)throw new Exception("reverse");
        FinishAnimation();
        if(clock.IsRunning||dot.Content!=ball)throw new Exception("finish opening");
        panel.Hide();FoldAtEdge();FinishAnimation();
        if(clock.IsRunning||dot.Content==ball)throw new Exception("finish folding");
        if(minute.IsEnabled)throw new Exception("hidden clock");
        Reveal();
        if(!minute.IsEnabled)throw new Exception("clock not restored");
        StopTimers();Flush();
        File.Delete(path);File.Delete(path+".bak");
    }
}
