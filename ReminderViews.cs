using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

partial class DayN1b {
    // Keep the recurrence anchored to Due. A deferral reaching the next
    // occurrence joins it there, including when the machine was asleep.
    static long DeferredTime(Todo task,DateTime requested){
        long next=NextAlarm(task,task.Due);
        return next>0 ? Math.Min(requested.Ticks,next) : requested.Ticks;
    }
    void ResolveNotice(Todo task,bool done,DateTime? until){
        if(!notices.Remove(task))return;
        if(until.HasValue){
            task.Snooze=DeferredTime(task,until.Value);
            task.Notified=false;
        }
        if(done){DoneChanged(task,true);if(data.DoneLast)SendToEnd(task);}
        Changed();RefreshRows();ShowAlerts();Schedule();
    }
    void NoticeActions(StackPanel body,Todo task){
        var done=Btn("完成","完成待办",()=>ResolveNotice(task,true,null));
        done.Background=Accent;done.Foreground=OnAccent;
        var later=Btn("10 分钟后","仅推迟本次提醒",()=>ResolveNotice(task,false,DateTime.Now.AddMinutes(10)));
        var more=Btn("更多 ▾","选择稍后提醒的时间",delegate{});
        more.Foreground=Accent;
        var skip=Btn("忽略","本次不再提醒",()=>ResolveNotice(task,false,null));
        body.Children.Add(Line(skip,done,more,later));
        var area=new StackPanel{Visibility=Visibility.Collapsed,Margin=new Thickness(0,7,0,5)};
        body.Children.Add(area);
        more.Click+=delegate{
            bool show=area.Visibility!=Visibility.Visible;
            area.Visibility=show?Visibility.Visible:Visibility.Collapsed;
            more.Content=show?"收起 ▴":"更多 ▾";
            if(!show||area.Children.Count!=0)return;
            Action<DateTime> pick=t=>ResolveNotice(task,false,t);
            var quick=Across(Btn("30 分钟后","",()=>pick(DateTime.Now.AddMinutes(30))),
                Btn("1 小时后","",()=>pick(DateTime.Now.AddHours(1))),
                Btn("明早 9 点","",()=>pick(DateTime.Today.AddDays(1).AddHours(9))));
            foreach(Button b in quick.Children){b.Foreground=Accent;b.Background=Mist;b.Margin=new Thickness(0,0,4,0);}
            area.Children.Add(quick);
            var at=DateTime.Now.AddHours(2);
            var date=new DatePicker{SelectedDate=at.Date,Width=143,Height=32,VerticalContentAlignment=VerticalAlignment.Center};
            var time=Field(at.ToString("HH:mm",CultureInfo.InvariantCulture));
            time.Name="SnoozeTime";time.Width=65;time.Height=32;time.Background=Mist;time.Margin=new Thickness(5,0,5,0);time.TextAlignment=TextAlignment.Center;
            var message=Wrap("也可以指定日期和时间，例如 15:30。");
            var minutes=Number(20,65);minutes.Name="SnoozeMinutes";minutes.MaxLength=5;
            var delay=Btn("按分钟延后","可选 1 至 10080 分钟",delegate{
                int n;
                if(!Int32.TryParse(minutes.Text.Trim(),out n)||n<1||n>10080){
                    message.Text="请输入 1 至 10080 之间的整分钟数。";return;
                }
                pick(DateTime.Now.AddMinutes(n));
            });
            delay.Foreground=Accent;delay.Background=Mist;
            area.Children.Add(Across(minutes,Label("  分钟    ",13),delay));
            var apply=Btn("确定","按指定时间提醒",delegate{
                DateTime clock;
                if(date.SelectedDate==null||!DateTime.TryParseExact(time.Text.Trim(),new[]{"H:mm","HH:mm"},CultureInfo.InvariantCulture,DateTimeStyles.None,out clock)){
                    message.Text="请填写日期和 24 小时制时间。";return;
                }
                var when=date.SelectedDate.Value.Date+clock.TimeOfDay;
                if(when<=DateTime.Now){message.Text="请选择将来的时间。";return;}
                pick(when);
            });
            apply.Background=Accent;apply.Foreground=OnAccent;
            area.Children.Add(Across(date,time,apply));area.Children.Add(message);
            long next=NextAlarm(task,task.Due);
            if(next!=0)area.Children.Add(Wrap("延后至 "+new DateTime(next).ToString("MM/dd HH:mm")+" 或更晚，将与下一次提醒合并。"));
        };
    }

    sealed class AgendaItem {
        public Todo Task;
        public Sheet Tab;
        public long At;
        public int Group;
        public bool Next;
    }
    static List<AgendaItem> AgendaRows(Data source,DateTime now){
        var rows=new List<AgendaItem>();
        var today=now.Date;
        foreach(var tab in source.Tabs)foreach(var task in tab.Items){
            long time=Deadline(task);
            if(time==0)continue;
            // An unfinished task stays overdue, even if the popup was dismissed.
            var day=new DateTime(time).Date;
            rows.Add(new AgendaItem{Task=task,Tab=tab,At=time,Next=task.Done && task.Repeat!=0,
                Group=time<now.Ticks?0:day==today?1:day==today.AddDays(1)?2:3});
        }
        return rows.OrderBy(r=>r.At).ToList();
    }
    void JumpTo(Sheet tab,Todo task){
        if(dialog||pressed||dragging||edges!=0||!data.Tabs.Contains(tab)||task!=null&&!tab.Items.Contains(task))return;
        Summon();
        if(panel.Content==null)return;
        if(Current!=tab)Select(tab);
        if(task==null){note.Focus();note.BringIntoView();KeyActivity();return;}
        list.ScrollIntoView(task);
        panel.UpdateLayout();
        Action locate=delegate{
            if(Current!=tab||!panel.IsVisible)return;
            var holder=list.ItemContainerGenerator.ContainerFromItem(task);
            var row=holder==null?null:FindChild<TaskRow>(holder);
            if(row!=null&&row.DataContext==task){row.Locate();KeyActivity();}
        };
        panel.Dispatcher.BeginInvoke(DispatcherPriority.Loaded,locate);
    }
    Action redrawAgenda;
    void OpenAgenda(){
        Popup("DayN1b · 提醒汇总",delegate(Window w,StackPanel body){
            int page=0;
            const int size=36;
            var labels=new[]{"已过期","今天","明天","以后"};
            redrawAgenda=delegate{
                var view=(ScrollViewer)w.Content;
                double scroll=view.VerticalOffset;
                body.Children.Clear();
                var rows=AgendaRows(data,DateTime.Now);
                page=Math.Min(page,Math.Max(0,(rows.Count-1)/size));
                var refresh=Btn("刷新","重新按当前时间分组",()=>redrawAgenda());
                refresh.Foreground=Accent;
                body.Children.Add(Line(Caption("提醒汇总   ·   "+rows.Count,18,Ink,true),refresh));
                body.Children.Add(Wrap(rows.Count==0?"还没有提醒。点待办右侧的 ··· 设置时间。":"点击一项回到原清单。稍后提醒按延后的时间排列。"));
                int last=-1;
                foreach(var item in rows.Skip(page*size).Take(size)){
                    var r=item;
                    if(r.Group!=last){
                        last=r.Group;
                        var line=Caption(labels[last]+"   "+rows.Count(v=>v.Group==r.Group),13,r.Group==0?Danger:Accent,true);
                        line.Margin=new Thickness(1,9,0,4);body.Children.Add(line);
                    }
                    var date=new DateTime(r.At);
                    var stamp=date.ToString(r.Group==1||r.Group==2?"HH:mm":date.Year==DateTime.Now.Year?"MM/dd HH:mm":"yyyy/MM/dd HH:mm");
                    var meta=Caption(stamp+(r.Task.Snooze!=0?"  ·  已延后":r.Next?"  ·  下次":r.Task.Repeat!=0?"  ·  重复":"")+"   /   "+r.Tab.Title,12,r.Group==0?Danger:Accent,false);
                    meta.TextTrimming=TextTrimming.CharacterEllipsis;
                    var name=Caption(String.IsNullOrWhiteSpace(r.Task.Text)?"未命名待办":r.Task.Text,14,Ink,true);
                    name.TextTrimming=TextTrimming.CharacterEllipsis;
                    var stack=new StackPanel{Width=252};stack.Children.Add(meta);stack.Children.Add(name);
                    var btn=Btn("",r.Tab.Title+" · "+r.Task.Text,delegate{w.Close();JumpTo(r.Tab,r.Task);});
                    btn.Content=Line(stack,Caption("›",18,Muted,false));btn.Background=Mist;btn.Height=57;
                    btn.HorizontalContentAlignment=HorizontalAlignment.Stretch;
                    btn.Margin=new Thickness(0,2,0,3);body.Children.Add(btn);
                }
                if(rows.Count>size){
                    var prev=Btn("上一页","",delegate{page--;redrawAgenda();view.ScrollToTop();});
                    var next=Btn("下一页","",delegate{page++;redrawAgenda();view.ScrollToTop();});
                    prev.IsEnabled=page>0;next.IsEnabled=(page+1)*size<rows.Count;
                    body.Children.Add(Line(Label((page+1)+" / "+((rows.Count+size-1)/size),12),next,prev));
                }
                view.ScrollToVerticalOffset(scroll);
            };
            w.Closed+=delegate{redrawAgenda=null;};
            redrawAgenda();
        });
    }
}
