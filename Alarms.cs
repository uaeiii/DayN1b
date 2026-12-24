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
    readonly DispatcherTimer alarms=new DispatcherTimer();
    bool running;
    Window alerts;
    readonly List<Todo> notices=new List<Todo>();
    string focusNotice;
    static string When(Todo task){
        if(task.Due==0)return "";
        var when=new DateTime(task.Snooze!=0?task.Snooze:task.Due);
        string repeat=task.Repeat==0?"":" · 每"+(task.Interval==1?"":task.Interval.ToString())+new[]{"","天","周","月"}[task.Repeat];
        return (task.Done&&task.Repeat>0?"下次 ":"")+when.ToString(when.Year==DateTime.Now.Year?"MM/dd HH:mm":"yyyy/MM/dd HH:mm")+repeat;
    }
    static long NextAlarm(Todo task,long now){
        DateTime prev=new DateTime(task.Due);
        if(task.Repeat==0)return 0;
        try{
            if(task.Repeat<3){
                long step=TimeSpan.TicksPerDay*task.Interval*(task.Repeat==2?7L:1L);
                return prev.AddTicks((Math.Max(0,now-task.Due)/step+1)*step).Ticks;
            }
            int day=task.MonthDay==0?prev.Day:task.MonthDay;
            var limit=new DateTime(now);
            int months=(limit.Year-prev.Year)*12+limit.Month-prev.Month;
            int skip=Math.Max(1,months/task.Interval);
            for(;;){
                var date=prev.AddMonths(task.Interval*skip++);
                long due=date.AddDays(Math.Min(day,DateTime.DaysInMonth(date.Year,date.Month))-date.Day).Ticks;
                if(due>now)return due;
            }
        }catch(ArgumentOutOfRangeException){return 0;}
    }
    void DoneChanged(Todo task,bool done){
        task.Done=done;
        if(done){
            task.Snooze=0;
            if(task.Repeat!=0){
                task.BeforeDone=task.Due;task.Due=NextAlarm(task,DateTime.Now.Ticks);
                if(task.Due==0)task.Repeat=0;
            }
            task.Notified=false;
        }else if(task.BeforeDone>0&&task.Repeat!=0){
            task.Due=task.BeforeDone;task.BeforeDone=0;
            task.Notified=task.Due<=DateTime.Now.Ticks;
        }
        if(task.Due!=0)Schedule();
    }
    void Expire(){
        long now=DateTime.UtcNow.Ticks;
        if(data.Trash.RemoveAll(r=>r.At<=now-TimeSpan.TicksPerDay*7)>0)Changed();
        if(data.ScratchUntil>0&&data.ScratchUntil<=now){
            data.ScratchUntil=0;data.Scratch="";Changed();
        }
    }
    IEnumerable<Todo> Tasks(){return data.Tabs.SelectMany(x=>x.Items);}
    static long Deadline(Todo x){
        if(x.Due==0||x.Done&&x.Repeat==0)return 0;
        return x.Snooze!=0?x.Snooze:x.Due;
    }
    // Arm a single wake-up for the next real deadline. The window hooks also recheck
    // after resume and time changes. A sleeping PC never needs a per-minute scan.
    static double DelayTo(long localDeadline,DateTime now){
        if(localDeadline<=now.Ticks)return 120;
        var when=new DateTime(localDeadline,DateTimeKind.Local);
        double ms=(when.ToUniversalTime()-now.ToUniversalTime()).TotalMilliseconds;
        if(ms<=0)ms=(localDeadline-now.Ticks)/10000.0;
        return Clamp(ms+40,120,TimeSpan.FromHours(25).TotalMilliseconds);
    }
    void Schedule(){
        if(!running)return;
        alarms.Stop();
        DateTime now=DateTime.Now;
        long next=now.Date.AddDays(1).Ticks;
        HashSet<Todo> pending=notices.Count==0?null:new HashSet<Todo>();
        foreach(var tab in data.Tabs)foreach(var x in tab.Items){
            if(x.Due==0)continue;
            if(pending!=null&&!x.Done&&x.Snooze==0&&x.Notified)pending.Add(x);
            long due=Deadline(x);
            if(x.Notified)due=x.Repeat==0?0:NextAlarm(x,x.Due);
            if(due>0&&due<next)next=due;
        }
        if(pending!=null&&notices.RemoveAll(t=>!pending.Contains(t))>0)ShowAlerts();
        double wait=DelayTo(next,now);
        long utc=now.ToUniversalTime().Ticks;
        if(data.ScratchUntil>0)wait=Math.Min(wait,(data.ScratchUntil-utc)/10000.0+40);
        foreach(var r in data.Trash)wait=Math.Min(wait,(r.At+7*TimeSpan.TicksPerDay-utc)/10000.0+40);
        if(backupWarning!=null)wait=Math.Min(wait,60000);
        alarms.Interval=TimeSpan.FromMilliseconds(Math.Max(120,wait));
        alarms.Start();
    }
    bool DueNow(long now){
        bool changed=false;
        HashSet<Todo> showing=null;
        foreach(var tab in data.Tabs)foreach(var x in tab.Items){
            if(x.Due==0)continue;
            long due=Deadline(x);if(due==0||due>now)continue;
            if(x.Notified){
                if(x.Repeat==0)continue;
                long next=NextAlarm(x,x.Due);
                if(next==0||next>now)continue;
            }
            if(x.Repeat>0){
                if(x.Repeat<3){
                    long step=TimeSpan.TicksPerDay*x.Interval*(x.Repeat==2?7L:1L);
                    x.Due+=((now-x.Due)/step)*step;
                }else{
                    DateTime first=new DateTime(x.Due),today=new DateTime(now);
                    int months=((today.Year-first.Year)*12+today.Month-first.Month)/x.Interval*x.Interval;
                    if(months>0){
                        var last=first.AddMonths(months);
                        int day=x.MonthDay==0?first.Day:x.MonthDay;
                        long candidate=last.AddDays(Math.Min(day,DateTime.DaysInMonth(last.Year,last.Month))-last.Day).Ticks;
                        if(candidate>now){
                            last=first.AddMonths(months-x.Interval);
                            candidate=last.AddDays(Math.Min(day,DateTime.DaysInMonth(last.Year,last.Month))-last.Day).Ticks;
                        }
                        x.Due=candidate;
                    }
                }
            }
            x.BeforeDone=0;x.Snooze=0;x.Done=false;x.Notified=true;
            if(showing==null)showing=new HashSet<Todo>(notices);
            if(showing.Add(x))notices.Add(x);
            changed=true;
        }
        return changed;
    }
    void Poll(){
        if(!running)return;
        alarms.Stop();Expire();DailyBackup();
        if(DueNow(DateTime.Now.Ticks)){
            RefreshRows();Changed();ShowAlerts();
        }
        Schedule();
    }
    void RefreshRows(){
        if(list!=null){
            completed=Current.Items.Count(x=>x.Done);Count();
            foreach(var x in Current.Items.Where(x=>x.Due!=0||x.Notified)){
                var holder=list.ItemContainerGenerator.ContainerFromItem(x);
                if(holder!=null){var row=FindChild<TaskRow>(holder);if(row!=null)row.RefreshState();}
            }
        }else UpdateDial();
    }
    void CloseAlerts(){
        notices.Clear();focusNotice=null;
        if(alerts!=null){var old=alerts;alerts=null;old.Close();}
    }
    void ShowAlerts(){
        if(notices.Count==0&&focusNotice==null){CloseAlerts();return;}
        var win=alerts;
        if(win==null){
            win=ToolWindow("DayN1b · 提醒",354);
            win.ShowActivated=false;
            alerts=win;
            win.Closed+=delegate{if(alerts==win){alerts=null;notices.Clear();focusNotice=null;}};
        }
        var body=Body(win);
        if(focusNotice!=null){
            Header(body,focusNotice);
            ActionButton(body,"知道了",delegate{focusNotice=null;ShowAlerts();});
            if(!resting)ActionButton(body,"休息 "+data.BreakMinutes+" 分钟",delegate{focusNotice=null;StartFocus(null,true);ShowAlerts();});
        }
        var owners=new Dictionary<Todo,Sheet>();
        if(notices.Count>1)foreach(var tab in data.Tabs)foreach(var x in tab.Items)if(x.Notified)owners[x]=tab;
        foreach(var value in notices.ToArray()){
            var task=value;
            Sheet tab;
            if(!owners.TryGetValue(task,out tab))tab=data.Tabs.FirstOrDefault(x=>x.Items.Contains(task));
            if(tab==null)continue;
            body.Children.Add(Wrap(tab.Title+"   ·   "+When(task)));Header(body,task.Text);
            Action<int> choose=delegate(int n){
                notices.Remove(task);
                if(n==1){task.Notified=false;task.Snooze=DateTime.Now.AddMinutes(10).Ticks;}
                if(n==2){DoneChanged(task,true);if(data.DoneLast)SendToEnd(task);}
                Changed();RefreshRows();ShowAlerts();Schedule();
            };
            var done=Btn("完成","完成待办",()=>choose(2));done.Background=Accent;done.Foreground=OnAccent;
            body.Children.Add(Line(Btn("忽略","本次不再提醒",()=>choose(0)),done,Btn("10 分钟后","稍后再提醒",()=>choose(1))));
        }
        if(!win.IsVisible)win.Show();
        win.UpdateLayout();var a=Area();win.Left=a.Right-win.ActualWidth-12;win.Top=a.Bottom-win.ActualHeight-12;
    }
    static TextBox Number(int n,int width){
        var t=Field(n.ToString());t.Width=width;t.Height=32;t.TextAlignment=TextAlignment.Center;t.Background=Mist;
        return t;
    }
    static StackPanel Across(params UIElement[] fields){
        var row=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,4,0,10)};
        foreach(var f in fields)row.Children.Add(f);
        return row;
    }
    void AlarmEditor(Todo task,Window win){
        var body=Body(win);win.Title="提醒与重复";Header(body,task.Text);
        DateTime due=task.Due==0?DateTime.Now.AddMinutes(30):new DateTime(task.Due);
        var date=new DatePicker{SelectedDate=due.Date,Width=162,Height=32,VerticalContentAlignment=VerticalAlignment.Center};
        var time=Field(due.ToString("HH:mm"));time.Background=Mist;time.Width=90;time.Height=32;time.TextAlignment=TextAlignment.Center;
        body.Children.Add(Label("首次提醒  ·  本地时间",12));
        body.Children.Add(Across(date,Label("    ",12),time));
        Action<DateTime> set=delegate(DateTime v){date.SelectedDate=v.Date;time.Text=v.ToString("HH:mm");};
        body.Children.Add(Across(Btn("10 分钟后","",()=>set(DateTime.Now.AddMinutes(10))),Btn("半小时后","",()=>set(DateTime.Now.AddMinutes(30))),Btn("明早 9 点","",()=>set(DateTime.Today.AddDays(1).AddHours(9)))));
        var repeat=new ComboBox{ItemsSource=new[]{"仅一次","按天","按周","按月"},SelectedIndex=task.Repeat,Width=105,Height=32,VerticalContentAlignment=VerticalAlignment.Center};
        var interval=Number(task.Interval,50);
        interval.IsEnabled=task.Repeat!=0;repeat.SelectionChanged+=delegate{interval.IsEnabled=repeat.SelectedIndex!=0;};
        body.Children.Add(Label("重复方式",12));
        body.Children.Add(Across(repeat,Label("    间隔  ",13),interval,Label("   个周期",12)));
        body.Children.Add(Wrap("勾选重复待办后，到下次提醒时自动恢复为未完成。退出期间错过的提醒会在下次启动时显示。"));
        Action apply=delegate{
            notices.Remove(task);ShowAlerts();RefreshRows();Changed();Schedule();win.Close();
        };
        Primary(body,"保存提醒",delegate{
            DateTime clock;int n=1;
            if(!date.SelectedDate.HasValue||!DateTime.TryParseExact(time.Text.Trim(),new[]{"H:mm","HH:mm"},CultureInfo.InvariantCulture,DateTimeStyles.None,out clock)||
                repeat.SelectedIndex>0&&(!int.TryParse(interval.Text,out n)||n<1||n>365)){
                MessageBox.Show(win,"请填写日期、24 小时时间和 1 至 365 的间隔。");return;
            }
            var start=date.SelectedDate.Value.Date+clock.TimeOfDay;
            if(start<=DateTime.Now){MessageBox.Show(win,"请选择将来的提醒时间。");return;}
            task.Due=start.Ticks;task.Snooze=task.BeforeDone=0;task.Repeat=repeat.SelectedIndex;task.Interval=n;task.MonthDay=start.Day;
            task.Notified=false;task.Done=false;apply();
        });
        if(task.Due!=0)ActionButton(body,"取消提醒和重复",delegate{
            task.Due=task.Snooze=task.BeforeDone=0;task.Repeat=0;task.Notified=false;
            if(list!=null)list.Items.Refresh();apply();
        });
    }
}
