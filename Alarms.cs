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
        if(redrawAgenda!=null)redrawAgenda();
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
            var host=FindChild<VirtualizingStackPanel>(list);
            if(host!=null)foreach(UIElement cell in host.Children){
                var row=FindChild<TaskRow>(cell);if(row!=null)row.RefreshState();
            }
        }else UpdateDial();
    }
    void CloseAlerts(){
        notices.Clear();postpone.Clear();focusNotice=null;
        if(alerts!=null){var old=alerts;alerts=null;old.Close();}
    }
    void ShowAlerts(){
        if(notices.Count==0&&focusNotice==null){CloseAlerts();return;}
        if(postpone.Count!=0)foreach(var key in postpone.Keys.ToArray())if(!notices.Contains(key))postpone.Remove(key);
        var win=alerts;
        if(win==null){
            win=ToolWindow("DayN1b · 提醒",370);
            win.ShowActivated=false;
            alerts=win;
            win.SizeChanged+=delegate{var edge=Area();win.Top=Math.Max(edge.Top,edge.Bottom-win.ActualHeight-12);};
            win.Closed+=delegate{if(alerts==win){alerts=null;notices.Clear();postpone.Clear();focusNotice=null;}};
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
            NoticeActions(body,task);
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
    sealed class RepeatChoice : StackPanel {
        readonly Button[] options=new Button[4];
        readonly Button intervalButton;
        readonly TextBox number;
        readonly StackPanel details;
        readonly TextBlock unit;
        public int Mode {get;private set;}
        public RepeatChoice(Todo task){
            Margin=new Thickness(0,8,0,4);
            number=Number(task.Interval,52);number.MaxLength=3;
            unit=Label("",13);
            details=Across(Label("每   ",13),number,unit);
            details.Visibility=Visibility.Collapsed;
            intervalButton=Btn("","调整重复间隔",delegate{
                details.Visibility=details.IsVisible?Visibility.Collapsed:Visibility.Visible;
                if(details.IsVisible){number.Focus();number.SelectAll();}
                UpdateInterval();
            });
            intervalButton.FontSize=12;intervalButton.Height=25;
            var heading=Line(Caption("重复",13,Ink,true),intervalButton);
            heading.Margin=new Thickness(0,0,0,6);Children.Add(heading);
            var buttons=new System.Windows.Controls.Primitives.UniformGrid{Columns=4};
            string[] labels={"不重复","每天","每周","每月"};
            for(int i=0;i<labels.Length;i++){
                int index=i;
                var b=options[i]=Btn(labels[i],labels[i],()=>SelectMode(index));
                b.FontSize=13;b.Padding=new Thickness(2,0,2,0);
                buttons.Children.Add(b);
            }
            Children.Add(Box(buttons,Mist,16,3));Children.Add(details);
            number.TextChanged+=delegate{UpdateInterval();};
            Mode=task.Repeat;SelectMode(task.Repeat);
        }
        void SelectMode(int index){
            if(Mode!=index){
                details.Visibility=Visibility.Collapsed;
                number.Text="1";
            }
            Mode=index;
            for(int i=0;i<options.Length;i++){
                options[i].Background=i==index?Accent:Brushes.Transparent;
                options[i].Foreground=i==index?OnAccent:Muted;
                options[i].FontWeight=i==index?FontWeights.SemiBold:FontWeights.Normal;
            }
            intervalButton.Visibility=index==0?Visibility.Hidden:Visibility.Visible;
            UpdateInterval();
        }
        void UpdateInterval(){
            string units=new[]{"","天","周","个月"}[Mode];
            unit.Text="   "+units;
            int n;
            intervalButton.Content=(int.TryParse(number.Text,out n)&&n>1&&n<=365?"每 "+n+" "+units:"自定义间隔")+
                (details.Visibility==Visibility.Visible?"  ▴":"  ▾");
        }
        public bool GetInterval(out int interval){
            interval=1;
            if(Mode==0||int.TryParse(number.Text,out interval)&&interval>=1&&interval<=365)return true;
            details.Visibility=Visibility.Visible;UpdateInterval();number.Focus();number.SelectAll();
            return false;
        }
    }

    void AlarmEditor(Todo task,Window win){
        var body=Body(win);win.Title="提醒与重复";Header(body,task.Text);
        var due=task.Due==0?NextMinute(DateTime.Now):new DateTime(task.Due);
        var picker=new TimePicker(due);
        var repeat=new RepeatChoice(task);
        body.Children.Add(picker);body.Children.Add(repeat);
        Action apply=delegate{
            notices.Remove(task);ShowAlerts();RefreshRows();Changed();Schedule();win.Close();
        };
        var error=Wrap("");error.Foreground=Danger;error.Visibility=Visibility.Collapsed;
        body.Children.Add(error);
        var saveAlarm=Btn("保存提醒","保存所选的本地时间",delegate{
            int n;
            error.Visibility=Visibility.Collapsed;
            if(!picker.Validate())return;
            if(!repeat.GetInterval(out n)){
                error.Text="重复间隔应为 1 至 365 的整数";error.Visibility=Visibility.Visible;return;
            }
            var start=picker.Value;
            // Changing only the time on a short month must not lose a 29th–31st anchor.
            if(task.Repeat!=3||repeat.Mode!=3||task.MonthDay==0||start.Date!=due.Date)task.MonthDay=start.Day;
            task.Due=start.Ticks;task.Snooze=task.BeforeDone=0;task.Repeat=repeat.Mode;task.Interval=n;
            task.Notified=false;task.Done=false;apply();
        });
        saveAlarm.IsDefault=true;saveAlarm.Background=Accent;saveAlarm.Foreground=OnAccent;
        saveAlarm.Height=36;saveAlarm.MinWidth=106;saveAlarm.FontWeight=FontWeights.SemiBold;
        var cancel=Btn("取消","放弃更改",win.Close);cancel.Height=36;cancel.MinWidth=64;
        cancel.Margin=new Thickness(0,0,6,0);
        var remove=Btn("移除提醒","同时停止重复",delegate{
            task.Due=task.Snooze=task.BeforeDone=0;task.Repeat=0;task.Notified=false;
            if(list!=null)list.Items.Refresh();apply();
        });
        remove.Foreground=Danger;remove.HorizontalAlignment=HorizontalAlignment.Left;
        remove.Visibility=task.Due==0?Visibility.Hidden:Visibility.Visible;
        var footer=Line(remove,saveAlarm,cancel);footer.Margin=new Thickness(0,14,0,0);
        body.Children.Add(footer);
    }
}
