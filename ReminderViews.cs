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
    // Rebuilding a batch after one notice is handled must not reset another picker.
    readonly Dictionary<Todo,DateTime> postpone=new Dictionary<Todo,DateTime>();
    void NoticeActions(StackPanel body,Todo task){
        var done=Btn("完成","完成待办",()=>ResolveNotice(task,true,null));
        done.Background=Accent;done.Foreground=OnAccent;done.MinWidth=70;
        var later=Btn("稍后提醒","选择本次提醒的时间",delegate{});
        later.Background=Mist;later.Foreground=Ink;later.MinWidth=94;
        later.Margin=new Thickness(0,0,8,0);
        var skip=Btn("忽略","本次不再提醒",()=>ResolveNotice(task,false,null));
        skip.HorizontalAlignment=HorizontalAlignment.Left;
        var row=Line(skip,done,later);row.Margin=new Thickness(0,2,0,8);
        body.Children.Add(row);
        var area=new StackPanel{Margin=new Thickness(0,1,0,12),Visibility=Visibility.Collapsed};
        body.Children.Add(area);
        Action open=delegate{
            DateTime at;
            if(!postpone.TryGetValue(task,out at))at=NextMinute(DateTime.Now);
            var picker=new TimePicker(at);
            Action remember=delegate{postpone[task]=picker.Value;};
            picker.Day.Changed+=remember;picker.Hour.Changed+=remember;picker.Minute.Changed+=remember;
            remember();
            area.Children.Add(picker);
            long next=NextAlarm(task,task.Due);
            if(next!=0)area.Children.Add(Wrap("超过 "+new DateTime(next).ToString("MM/dd HH:mm")+" 将与下一次提醒合并。"));
            Primary(area,"确定",delegate{
                if(picker.Validate())ResolveNotice(task,false,picker.Value);
            });
            later.Content="收起";area.Visibility=Visibility.Visible;
        };
        later.Click+=delegate{
            if(area.Visibility==Visibility.Collapsed)open();
            else{
                later.Content="稍后提醒";area.Visibility=Visibility.Collapsed;
                area.Children.Clear();postpone.Remove(task);
            }
        };
        if(postpone.ContainsKey(task))open();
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
