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
using System.Web.Script.Serialization;

partial class DayN1b {
    // The order returned by reflection can change when a type's field cache is reclaimed.
    string StableState(){return OrderedJson(json.DeserializeObject(json.Serialize(data)));}
    string OrderedJson(object o){
        var map=o as Dictionary<string,object>;
        if(map!=null)return "{"+String.Join(",",map.Keys.OrderBy(k=>k,StringComparer.Ordinal).Select(k=>json.Serialize(k)+":"+OrderedJson(map[k])))+"}";
        var list=o as object[];
        return list==null?json.Serialize(o):"["+String.Join(",",list.Select(OrderedJson))+"]";
    }
    static void Expect(bool ok,string message){if(!ok)throw new Exception("v2.6 · "+message);}
    Window LatestWindow(){
        return Application.Current.Windows.Cast<Window>().Last(w=>w.IsVisible&&w!=panel&&w!=dot);
    }
    static void ClickIn(Window w,string label){
        var button=Descendants(w).OfType<Button>().First(b=>Object.Equals(b.Content,label));
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));w.UpdateLayout();
    }
    static IEnumerable<DependencyObject> Descendants(DependencyObject root){
        for(int n=0;n<VisualTreeHelper.GetChildrenCount(root);n++){
            var child=VisualTreeHelper.GetChild(root,n);yield return child;
            foreach(var leaf in Descendants(child))yield return leaf;
        }
    }
    static void Snapshot(Window w,string name){
        w.UpdateLayout();Capture((FrameworkElement)w.Content,name+".png");
    }
    void CheckDefaults(string dir){
        string home=Directory.CreateDirectory(Path.Combine(dir,"safe-defaults")).FullName;
        string marker=Path.Combine(home,"portable.flag"),target=Path.Combine(home,"data","lists.json"),
            profile=Path.Combine(home,"previous.json");
        File.WriteAllText(profile,"{\"Tabs\":[{\"Items\":[{\"Text\":\"第一版\"}]}],\"Ring\":false}");
        Expect(new Data().Ring&&ChoosePortable(marker,target,profile),"defaults");
        Expect(File.ReadAllText(target)==File.ReadAllText(profile)&&!ReadData(target).Ring,"existing data and explicit setting");
        StoreMode(marker,false);Expect(!ChoosePortable(marker,target,profile)&&!File.Exists(marker),"remember storage opt-out");
        StoreMode(marker,true);
        File.WriteAllText(profile,"{}");Expect(ChoosePortable(marker,target,profile)&&ReadData(target).Tabs.Count==1,"portable wins");
        string stamp=Path.Combine(home,"startup.initialized"),link=Path.Combine(home,"start.lnk");
        DefaultStartup(stamp,()=>link);Expect(AutoOn(link),"first launch");
        Startup(link,false);DefaultStartup(stamp,()=>link);Expect(!File.Exists(link),"remember startup opt-out");
        string empty=Directory.CreateDirectory(Path.Combine(home,"empty")).FullName;
        Expect(ChoosePortable(Path.Combine(empty,"portable.flag"),Path.Combine(empty,"data","lists.json"),Path.Combine(empty,"missing")),"new portable install");
        var all=new Todo{Text="空格 \" & \\ 中文\n🧭",Done=true,Due=638777777777777777L,BeforeDone=638700001234567890L,
            Snooze=638877777777777777L,MonthDay=29,Interval=3,Repeat=2,Link="https://example.org/a?q=1&v=2",Notified=true};
        var plain=new JavaScriptSerializer();
        string full=plain.Serialize(all);
        Expect(OrderedJson(plain.DeserializeObject(plain.Serialize(json.Deserialize<Todo>(full))))==OrderedJson(plain.DeserializeObject(full)),"legacy values");
        Expect(OrderedJson(plain.DeserializeObject(plain.Serialize(plain.Deserialize<Todo>(json.Serialize(all)))))==OrderedJson(plain.DeserializeObject(full)),"complete data export");
        var minimal=plain.Deserialize<Todo>(json.Serialize(new Todo{Text="单条"}));
        Expect(minimal.Interval==1&&minimal.Text=="单条"&&minimal.Link==""&&minimal.Due==0,"sparse row defaults");
    }
    void TestMemoResize(){
        var originalSheet=Current;
        var originalW=panel.Width;var originalH=panel.Height;
        var oldSkin=skin;
        var example=new Sheet{Title="高度检查",Note="记得带上资料"};
        data.Tabs.Add(example);
        Action settle=delegate{
            panel.UpdateLayout();
            panel.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(delegate{}));
            panel.UpdateLayout();
        };
        Action<double> move=y=>{BeginMemoDrag(100);MoveMemo(100-y);EndMemoDrag();settle();};
        Action lastVisible=delegate{
            var end=list.ItemContainerGenerator.ContainerFromIndex(example.Items.Count-1) as ListBoxItem;
            Expect(end!=null,"missing last row");
            double y=end.TranslatePoint(new Point(0,end.ActualHeight),memoHandle).Y;
            Expect(y<=.1 && y>=-4,"gap to last item "+y+" width="+panel.Width+" pref="+example.MemoHeight+" skin="+skin.Id+" h="+note.Height+" extent="+taskScroll.ExtentHeight+" viewport="+taskScroll.ViewportHeight);
        };
        try{
            panel.Width=380;panel.Height=550;
            if(!panel.IsVisible)panel.Show();
            Select(example);settle();
            Expect(taskScroll!=null,"task viewport");
            move(5000);Expect(note.ActualHeight>150&&list.ActualHeight>=40,"empty area");
            example.Items.Add(new Todo{Text="确认会议时间"});
            example.Items.Add(new Todo{Text="整理笔记，发布前再复核一遍",Link="https://example.org/"});
            settle();lastVisible();
            move(-5000);Expect(note.ActualHeight==MinMemo,"min memo");
            move(5000);lastVisible();
            var pref=example.MemoHeight;
            SaveNow();Expect(ReadData(file).Tabs.Last().MemoHeight==pref,"memo round trip");
            Select(originalSheet);settle();Expect(note.Height==DefaultMemo,"independent tab");
            Select(example);settle();lastVisible();
            var row=Descendants(list).OfType<TaskRow>().Last();
            Descendants(row).OfType<TextBox>().First().Text="这一条待办会自动换行，为备忘区域留出恰当的空间。增加一行文字后的清单末尾仍然应该完整显示。";
            settle();lastVisible();Expect(note.Height<pref,"wrap adapts");
            panel.Width=320;panel.Height=610;settle();Expect(note.Height==pref,"restore preferred height");move(5000);lastVisible();
            Snapshot(panel,"memo-resize");
            foreach(var style in Skins.Where(s=>s.Art!=null)){
                PaintSkin(style);settle();move(-5000);
                Expect(memoArt.ActualHeight<=MinMemo+16&&memoArt.ActualHeight>0,"art scaled");
                move(5000);lastVisible();
            }
            panel.Width=300;panel.Height=350;
            for(int i=0;i<120;i++)example.Items.Add(new Todo{Text="长清单 "+i});
            settle();Expect(note.Height<=DefaultMemo&&list.ActualHeight>0,"small panel");
            double h=note.Height;move(1000);Expect(note.Height<=h&&taskScroll.ScrollableHeight>0,"full list");
            list.ScrollIntoView(example.Items.Last());settle();
            Expect(list.ItemContainerGenerator.ContainerFromIndex(example.Items.Count-1)!=null,"can reach last row");
            move(-500);ResetMemo();settle();Expect(note.Height==DefaultMemo&&example.Note=="记得带上资料","reset");
        }finally{
            PaintSkin(oldSkin);panel.Width=originalW;panel.Height=originalH;
            Select(originalSheet);data.Tabs.Remove(example);
            while(tabs.Children.Count>data.Tabs.Count)tabs.Children.RemoveAt(tabs.Children.Count-1);
            settle();
        }
    }
    void CheckPicker(){
        var t=new TimePicker(new DateTime(2028,2,28,23,59,0));
        t.Day.Step(1);t.Hour.Step(1);t.Minute.Step(1);
        Expect(t.Value==new DateTime(2028,2,29),"date and independent wheel wrap");
        t.Minute.Step(-1);t.Day.Step(1);t.Hour.Step(-1);
        Expect(t.Value==new DateTime(2028,3,1,23,59,0),"backwards wrap");
        t.Day.Set(0);t.Day.Step(-1);Expect(t.Day.Value==0&&!t.Validate(),"calendar minimum and past time");
        t.Day.Set(DayIndex(DateTime.MaxValue));t.Day.Step(1);
        Expect(t.Value.Date==DateTime.MaxValue.Date,"calendar maximum");
        var m=t.Minute;
        m.Measure(new Size(90,160));m.Arrange(new Rect(0,0,90,160));
        m.BeginDrag(80);m.DragTo(47);
        Expect(m.Value==0,"drag up over 59");
        m.EndDrag(new Point(30,16));Expect(m.Value==1,"drag two rows in total");
        m.BeginDrag(16);m.EndDrag(new Point(30,65));Expect(m.Value==59,"snap downward");
        m.BeginDrag(112);m.EndDrag(new Point(30,112));Expect(m.Value==0,"click neighbor");
        m.BeginDrag(112);m.EndDrag(new Point(-1,112));Expect(m.Value==0,"outside click");
        Expect(NextMinute(new DateTime(2027,12,31,23,59,58))==new DateTime(2028,1,1),"midnight");
        var task=new Todo{Repeat=2,Interval=3};
        var choice=new RepeatChoice(task);
        int interval;
        Expect(choice.Mode==2&&choice.GetInterval(out interval)&&interval==3,"legacy interval");
    }
    void CheckUpgrade(string dir){
        CheckPicker();
        var original=data;
        data=new Data();var a=Current;
        a.Title="工作";a.Draft="尚未提交的草稿";
        var b=new Sheet{Title="生活",Note="不在弹窗展示这段备忘",MemoHeight=105};
        data.Tabs.Add(b);tabs.Children.Clear();activeHeader=null;Select(a,false);
        var now=DateTime.Now;
        var one=new Todo{Text="提交周报",Due=now.AddMinutes(-2).Ticks,Repeat=2,Interval=1};
        var two=new Todo{Text="领取快递",Due=now.AddMinutes(-1).Ticks};
        a.Items.Add(one);b.Items.Add(two);
        var due=one.Due;
        Expect(DueNow(now.Ticks)&&notices.Count==2,"batch alert");
        ShowAlerts();ClickIn(alerts,"稍后提醒");
        var first=Descendants(alerts).OfType<TimePicker>().First();
        first.Day.Set(DayIndex(now)-1);ClickIn(alerts,"确定");
        Expect(one.Snooze==0&&notices.Count==2,"reject past delay");
        first.Day.Set(DayIndex(now)+1);first.Hour.Set(11);first.Minute.Set(36);
        Snapshot(alerts,"delay");
        ClickIn(alerts,"稍后提醒");
        var second=Descendants(alerts).OfType<TimePicker>().Last();
        second.Day.Set(DayIndex(now)+1);second.Hour.Set(17);second.Minute.Set(23);
        ClickIn(alerts,"确定");
        Expect(one.Due==due&&one.Snooze==first.Value.Ticks&&two.Snooze==0&&notices.Single()==two,"delay selected only");
        Expect(FindChild<TimePicker>(alerts).Value==second.Value,"other selection survives");
        ClickIn(alerts,"确定");
        Expect(two.Snooze==now.Date.AddDays(1).AddHours(17).AddMinutes(23).Ticks&&postpone.Count==0,"exact snooze");
        long next=NextAlarm(one,due);
        one.Snooze=DeferredTime(one,new DateTime(next).AddDays(1));
        Expect(one.Snooze==next&&one.Due==due,"cross recurrence");
        two.Done=true;two.Snooze=0;
        Expect(DueNow(next)&&!DueNow(next)&&notices.Single()==one&&one.Due==next,"coalesce repeat");
        CloseAlerts();one.Due=now.AddMinutes(-10).Ticks;one.Notified=true;
        var same=new Todo{Text=one.Text,Due=now.AddMinutes(15).Ticks};
        for(int i=0;i<90;i++)b.Items.Add(new Todo{Text="示例 "+i});
        b.Items.Add(same);
        b.Items.Add(new Todo{Text="浇花",Due=now.Date.AddDays(1).AddHours(9).Ticks,Repeat=1,Done=true});
        a.Items.Add(new Todo{Text="准备下周材料",Due=now.Date.AddDays(5).Ticks});
        var rows=AgendaRows(data,now);
        Expect(rows.Count==4&&rows[0].Group==0&&rows[1].Task==same&&rows[2].Next&&rows.Last().Group==3,"agenda sections");
        OpenAgenda();var agenda=LatestWindow();Snapshot(agenda,"summary");
        var jump=Descendants(agenda).OfType<Button>().First(v=>Object.Equals(v.ToolTip,b.Title+" · "+same.Text));
        jump.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        panel.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle,new Action(delegate{}));
        Expect(Current==b&&a.Draft=="尚未提交的草稿"&&list.ItemContainerGenerator.ContainerFromItem(same)!=null&&redrawAgenda==null,"jump to original");
        string path=Path.Combine(dir,"Example.exe");
        appConfig=Path.Combine(dir,"bindings.json");
        StoreAssociations(WithAssociation(path,a));
        StoreAssociations(WithAssociation(path.ToUpperInvariant(),b));
        Expect(associations.Rules.Count==1&&!Encode(data).Contains("EXAMPLE.EXE"),"local binding only");
        Expect(SameApp(AppIdentity(new System.Windows.Interop.WindowInteropHelper(dot).Handle),typeof(DayN1b).Assembly.Location),"process path");
        InstallForegroundListener();Expect(foregroundHook!=IntPtr.Zero,"foreground event registration");
        StopAssociations();Expect(foregroundHook==IntPtr.Zero,"listener released");
        Select(a);OpenAssociations();var apps=LatestWindow();Snapshot(apps,"apps");apps.Close();
        OnActiveApp(path);
        var hint=hintWindow;Expect(hint!=null&&!hint.ShowActivated&&Current==a,"passive hint");
        Snapshot(hint,"hint");OnActiveApp(path);Expect(hintWindow==hint,"same program");
        ClickIn(hint,"查看备忘");Expect(hintWindow==null&&Current==b&&a.Draft=="尚未提交的草稿","open associated memo");
        StoreAssociations(new AppPrefs{Enabled=false,Rules=associations.Rules});OnActiveApp(path);
        Expect(hintWindow==null,"disabled binding");StoreAssociations(WithAssociation(path,null));
        Expect(associations.Rules.Count==0,"unbind");
        associations=new AppPrefs();appConfig=null;
        Expect(AgendaRows(data,now.Date.AddDays(1)).Count(v=>v.Group==0)>=2,"midnight regroup");
        // Interrupt the final replace, edit again and keep the file locked through exit.
        Changed();Flush();string baseline=File.ReadAllText(file);
        using(File.Open(file,FileMode.Open,FileAccess.Read,FileShare.None)){
            b.Note="先修改";Changed();Flush();
            b.Note="最后修改 🌊";Changed();
            Expect(SaveBeforeExit()&&dirty&&File.Exists(file+".pending"),"recover on locked exit");
        }
        save.Stop();dirty=false;
        Expect(File.ReadAllText(file)==baseline,"failed replace leaves previous data");
        data=LoadSnapshot(file);Expect(dirty&&Current.Note=="最后修改 🌊","latest edit restored");
        Flush();
        Expect(!dirty&&!File.Exists(file+".pending")&&File.ReadAllText(file+".bak")==baseline&&ReadData(file).Tabs.Last().Note=="最后修改 🌊","recovery commit");
        var sample=new Todo{Text="☃ \"\n<&>\\\t中文🧭",Link="https://example.org/a?x=2&y=3",Done=true,Due=now.Ticks,
            Snooze=now.Ticks,Repeat=3,BeforeDone=now.Ticks,MonthDay=31,Interval=2,Notified=true};
        var removed=new Sheet{MemoHeight=44.5};removed.Items.Add(sample);removed.Items.Add(new Todo{Text="省略"});
        data.Trash.Add(new Deleted{Page=removed});data.Trash.Add(new Deleted{Item=sample});
        string encoded=Encode(data);
        Expect(OrderedJson(json.DeserializeObject(encoded))==StableState(),"snapshot fields and escaping");
        File.WriteAllText(file,encoded);
        Expect(ReadData(file).Trash.First().Page.MemoHeight==44.5,"recycled sheet preference");
        data=original;tabs.Children.Clear();activeHeader=null;Select(Current,false);HideUndo();
        Changed();Flush();
    }
    void CheckFeatures(){
        var prior=file;
        var previous=data;
        var dir=Path.Combine(Path.GetTempPath(),"DayN1bTest-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        file=Path.Combine(dir,"lists.json");
        try{
            CheckDefaults(dir);
            File.WriteAllText(file,"{\"Tabs\":[{\"Title\":\"Old\",\"Items\":[{\"Text\":\"keep\"}]}],\"Index\":0}");
            data=ReadData(file);
            Expect(Current.Items[0].Text=="keep"&&data.Ring&&data.Size==80,"legacy import");
            var wrong=Path.Combine(dir,"invalid.json");
            File.WriteAllText(wrong,"{}");
            bool caught=false;try{ReadData(wrong);}catch(InvalidDataException){caught=true;}
            Expect(caught,"bad import accepted");
            data=new Data();tabs.Children.Clear();activeHeader=null;Select(Current,false);HideUndo();
            CheckUpgrade(dir);
            TestMemoResize();
            var a=Current;name.Text="工作";note.Text="保留备忘";input.Text="整理会议纪要";Add();
            input.Text="读书 20 分钟";Add();input.Text="复习";Add();
            var task=a.Items[0];
            MoveTo(task,a.Items[2],true);Expect(a.Items[2]==task,"reorder");
            NewTab();var b=Current;name.Text="生活";MoveTo(b,a,false);Expect(data.Tabs[0]==b&&Current==b,"tab order");
            Select(a);MoveTo(task,b,false);Expect(b.Items.Single()==task,"transfer");
            Delete(task);SaveNow();Expect(ReadData(file).Trash.Last().Item.Text==task.Text,"trash on disk");
            UndoLast();Expect(Current==b&&b.Items.Single()==task,"undo task");
            RemoveTab(a);UndoLast();Expect(Current==a&&a.Note=="保留备忘"&&a.Items.Count==2,"undo sheet");
            RemoveTab(b);RemoveTab(a);UndoLast();Expect(Current==a&&data.Tabs.Count==1,"undo last sheet");
            data.Trash[0].At=DateTime.UtcNow.AddDays(-8).Ticks;data.Scratch="expire";data.ScratchUntil=1;Expire();
            Expect(data.Trash.Count==0&&data.Scratch=="","expiry");
            var text=new DataObject(DataFormats.UnicodeText,"https://example.org/");Expect(Dropped(text).Single().Link!="","url");
            Expect(Dropped(new DataObject(DataFormats.UnicodeText,"散步")).Single().Text=="散步","text");
            Expect(CopyEffect(DragDropEffects.All)==DragDropEffects.Copy&&CopyEffect(DragDropEffects.Move)==DragDropEffects.None,"never move external source");
            var paths=new DataObject(DataFormats.FileDrop,new[]{file,dir});
            Expect(Dropped(paths).Count==2&&Dropped(paths)[0].Link==file&&File.Exists(file),"file drag");
            var x=Current.Items[0];x.Due=new DateTime(2028,1,31,9,30,0).Ticks;x.MonthDay=31;x.Repeat=3;
            x.Due=NextAlarm(x,x.Due);Expect(new DateTime(x.Due).Day==29&&new DateTime(NextAlarm(x,x.Due)).Day==31,"month ends");
            x.Interval=2;x.Repeat=2;Expect(NextAlarm(x,x.Due)==x.Due+14*TimeSpan.TicksPerDay,"fortnight");
            var now=DateTime.Now.Ticks;x.Due=now-TimeSpan.TicksPerDay*2;x.Repeat=1;x.Interval=1;x.Done=true;
            Expect(DueNow(now)&&!x.Done&&x.Due==now&&!DueNow(now)&&notices.Count==1,"catch-up");
            ShowAlerts();Snapshot(alerts,"alert");ClickIn(alerts,"稍后提醒");
            FindChild<TimePicker>(alerts).Day.Set(DayIndex(DateTime.Today)+1);ClickIn(alerts,"确定");
            Expect(x.Snooze>now&&!DueNow(now)&&DueNow(x.Snooze),"snooze");
            ShowAlerts();ClickIn(alerts,"完成");Expect(x.Done&&x.Due>now,"finish");
            long scheduled=x.Due;DoneChanged(x,false);DoneChanged(x,true);Expect(x.Due==scheduled,"recurrence recheck");
            RenderRows();data.Ring=true;UpdateDial();dot.UpdateLayout();
            var edge=Area();dot.Left=edge.Right-80;dot.Top=edge.Top+90;Place(false);
            SetSize(120,true);dot.UpdateLayout();Expect(Math.Abs(dot.Left+120-edge.Right)<1&&dot.ActualWidth==120,"resize docked");
            Capture(ball,"dial.png");
            SetSize(56,true);dot.UpdateLayout();Expect(dot.ActualWidth==56,"small clock");
            SetSize(80,true);
            TaskOptions(x);var w=LatestWindow();Snapshot(w,"actions");
            Action openReminder=delegate{
                Descendants(w).OfType<Button>().First(v=>System.Windows.Automation.AutomationProperties.GetName(v)=="提醒与重复")
                    .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                w.UpdateLayout();
            };
            openReminder();
            var picker=FindChild<TimePicker>(w);
            picker.Day.Step(1);ClickIn(w,"每月");ClickIn(w,"取消");
            Expect(x.Due==scheduled&&x.Repeat==1&&x.Done,"cancel preserves the original reminder");
            TaskOptions(x);w=LatestWindow();openReminder();picker=FindChild<TimePicker>(w);
            picker.Day.Set(DayIndex(DateTime.Today)+1);picker.Hour.Set(9);picker.Minute.Set(18);
            picker.Minute.RaiseEvent(new MouseWheelEventArgs(Mouse.PrimaryDevice,Environment.TickCount,120){RoutedEvent=Mouse.MouseWheelEvent});
            Expect(picker.Minute.Value==17,"mouse wheel selects individual minutes");
            ClickIn(w,"每月");ClickIn(w,"每周");ClickIn(w,"不重复");ClickIn(w,"每天");
            Snapshot(w,"schedule");
            ClickIn(w,"保存提醒");
            Expect(!x.Done&&new DateTime(x.Due)==picker.Value&&x.Repeat==1&&x.Interval==1,"editor");
            FocusPanel();w=LatestWindow();Snapshot(w,"focus");ClickIn(w,"开始专注");
            Expect(focusing&&left==1500&&pulse.IsEnabled,"focus");PauseFocus();Expect(paused&&!pulse.IsEnabled,"pause");PauseFocus();
            until=DateTime.UtcNow.AddSeconds(-2);TickFocus();Expect(!focusing&&focusNotice!=null,"focus end");CloseAlerts();
            Scratch();w=LatestWindow();FindChild<TextBox>(w).Text="临时记录";ClickIn(w,"转为待办");
            Expect(data.Scratch==""&&Current.Items.Last().Text=="临时记录","scratch");
            SaveNow();
            var exported=Path.Combine(dir,"export.json");
            var extra=new Sheet{Title="另一页",Note="异机迁移 🧭",MemoHeight=105,Draft="草稿"};
            extra.Items.Add(new Todo{Text="重复提醒",Due=DateTime.Today.AddDays(4).Ticks,Repeat=2,Interval=2});
            data.Tabs.Add(extra);Changed();
            ExportTo(exported);
            var transferred=StableState();
            var copy=Path.Combine(Directory.CreateDirectory(Path.Combine(dir,"device-b")).FullName,"transfer.json");
            File.Copy(exported,copy);
            data.Tabs.Remove(extra);
            data.Scratch="before import";RemoveTab(Current);
            ImportChecked(ReadData(copy));
            Expect(StableState()==transferred,"single file transfer");
            var previousFile=Directory.GetFiles(BackupDir,"before-import*.json").Single();
            Expect(ReadData(previousFile).Scratch=="before import","target backup content");
            Expect(Current.Title=="工作"&&Current.Items.Count==3&&data.Scratch==""&&data.Ring,"import restore");
            Expect(Directory.GetFiles(BackupDir,"before-import*.json").Length==1,"safety copy");
            var local=Path.Combine(dir,"data","lists.json");var marker=Path.Combine(dir,"portable.flag");
            Migrate(local,marker,true);Expect(File.Exists(marker)&&ReadData(local).Tabs[0].Items.Count==3,"portable on");
            var original=Path.Combine(dir,"lists.json");Migrate(original,marker,false);Expect(!File.Exists(marker)&&file==original&&ReadData(original).Ring,"portable off");
            for(int day=0;day<10;day++)WriteSnapshot(BackupDir,file,DateTime.Today.AddDays(day-9));
            Expect(Directory.GetFiles(BackupDir,"daily-*.json").Length==7,"retention");
            string shortcut=Path.Combine(dir,"test.lnk");Startup(shortcut,true);Expect(AutoOn(shortcut),"test link");Startup(shortcut,false);Expect(!File.Exists(shortcut),"remove test link");
            panel.UpdateLayout();Snapshot(panel,"tasks");
            running=true;alarms.Tick+=delegate{Poll();};
            var dueTask=Current.Items.Last();
            var future=Current.Items[0];
            var savedDue=future.Due;future.Due=0;
            Schedule();var nowLocal=DateTime.Now;
            if(nowLocal.TimeOfDay.TotalMinutes<1438)Expect(alarms.Interval>TimeSpan.FromMinutes(1),"no minute polling");
            future.Due=savedDue;
            dueTask.Due=DateTime.Now.AddMilliseconds(280).Ticks;
            Schedule();
            var pump=new DispatcherFrame();var wait=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(750)};
            wait.Tick+=delegate{wait.Stop();pump.Continue=false;};wait.Start();Dispatcher.PushFrame(pump);
            Expect(alerts!=null&&notices.Contains(dueTask),"live dispatcher reminder");ClickIn(alerts,"忽略");
            running=false;alarms.Stop();
            Expect(dueTask.Notified&&alerts==null,"dismiss");
            data.Ring=true;UpdateDial();Settings();w=LatestWindow();Snapshot(w,"general");ClickIn(w,"工具");Snapshot(w,"tools");ClickIn(w,"数据");Snapshot(w,"data");w.Close();
            File.WriteAllText("features-ok.txt","Reminder wheels, drag, cancel, snooze, agenda, app matching, locked exit, sparse encoding, old JSON, file transfer, validation, moves, trash, drag payloads, repeat, reminders, focus, dial, scratch, memo resize, portable, backups, shortcut, settings OK");
        }finally{
            save.Stop();dirty=false;file=prior;data=previous;isPortable=false;
            tabs.Children.Clear();activeHeader=null;Select(Current,false);HideUndo();UpdateDial();
            Directory.Delete(dir,true);
        }
    }
}
