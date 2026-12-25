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
    static void Expect(bool ok,string message){if(!ok)throw new Exception("v2.4 · "+message);}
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
            ShowAlerts();Snapshot(alerts,"alert");ClickIn(alerts,"10 分钟后");
            Expect(x.Snooze>now&&!DueNow(now)&&DueNow(x.Snooze),"snooze");
            ShowAlerts();ClickIn(alerts,"完成");Expect(x.Done&&x.Due>now,"finish");
            long scheduled=x.Due;DoneChanged(x,false);DoneChanged(x,true);Expect(x.Due==scheduled,"recurrence recheck");
            RenderRows();data.Ring=true;UpdateDial();dot.UpdateLayout();
            var edge=Area();dot.Left=edge.Right-80;dot.Top=edge.Top+90;Place(false);
            SetSize(120,true);dot.UpdateLayout();Expect(Math.Abs(dot.Left+120-edge.Right)<1&&dot.ActualWidth==120,"resize docked");
            Capture(ball,"dial.png");
            SetSize(56,true);dot.UpdateLayout();Expect(dot.ActualWidth==56,"small clock");
            SetSize(80,true);
            TaskOptions(x);var w=LatestWindow();Snapshot(w,"actions");AlarmEditor(x,w);Snapshot(w,"schedule");
            ClickIn(w,"明早 9 点");ClickIn(w,"保存提醒");Expect(!x.Done&&new DateTime(x.Due).Hour==9,"editor");
            FocusPanel();w=LatestWindow();Snapshot(w,"focus");ClickIn(w,"开始专注");
            Expect(focusing&&left==1500&&pulse.IsEnabled,"focus");PauseFocus();Expect(paused&&!pulse.IsEnabled,"pause");PauseFocus();
            until=DateTime.UtcNow.AddSeconds(-2);TickFocus();Expect(!focusing&&focusNotice!=null,"focus end");CloseAlerts();
            Scratch();w=LatestWindow();FindChild<TextBox>(w).Text="临时记录";ClickIn(w,"转为待办");
            Expect(data.Scratch==""&&Current.Items.Last().Text=="临时记录","scratch");
            SaveNow();
            var exported=Path.Combine(dir,"export.json");
            ExportTo(exported);
            data.Scratch="before import";RemoveTab(Current);
            ImportChecked(ReadData(exported));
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
            File.WriteAllText("features-ok.txt","old JSON, validation, moves, trash, drag payloads, repeat, reminders, focus, dial, scratch, memo resize, portable, backups, shortcut, settings OK");
        }finally{
            save.Stop();dirty=false;file=prior;data=previous;isPortable=false;
            tabs.Children.Clear();activeHeader=null;Select(Current,false);HideUndo();UpdateDial();
            Directory.Delete(dir,true);
        }
    }
}
