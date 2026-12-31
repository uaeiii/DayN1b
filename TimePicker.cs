using System;
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

partial class DayN1b {
    // One fixed-size viewport per column. The first and last labels only
    // come into view while sliding, even for the full range of calendar dates.
    sealed class Wheel : Grid {
        const int Pitch=32;
        readonly int count;
        readonly bool circular;
        readonly Func<int,string> format;
        readonly TextBlock[] labels=new TextBlock[7];
        readonly TranslateTransform offset=new TranslateTransform();
        readonly Border focus;
        int value,wheelDelta;
        double startY;
        int startValue;
        bool moved;
        int firstDigit=-1;
        int typedAt;
        public event Action Changed;
        public int Value {get{return value;}}
        public Wheel(string name,int length,int initial,bool wrap,Func<int,string> label){
            count=length;circular=wrap;format=label;
            Focusable=true;ClipToBounds=true;Height=Pitch*5;
            Cursor=Cursors.Hand;Background=Brushes.Transparent;
            ToolTip=name+" · 上下拖动、滚动或点选";
            var stack=new Grid{RenderTransform=offset,IsHitTestVisible=false};
            Children.Add(stack);
            for(int i=0;i<labels.Length;i++){
                int distance=Math.Abs(i-3);
                var text=Caption("",wrap?18:14,Muted);
                text.HorizontalAlignment=HorizontalAlignment.Center;
                text.Opacity=distance<2?1:distance==2?.53:.22;
                text.RenderTransform=new TranslateTransform(0,(i-3)*Pitch);
                if(wrap)text.FontFamily=new FontFamily("Segoe UI");
                stack.Children.Add(text);labels[i]=text;
            }
            focus=Box(null,Brushes.Transparent,9,0);
            focus.BorderThickness=new Thickness(1);focus.BorderBrush=Accent;
            focus.IsHitTestVisible=false;focus.Opacity=0;
            Children.Add(focus);
            AutomationProperties.SetAutomationId(this,name);
            Stylus.SetIsFlicksEnabled(this,false);
            Stylus.SetIsPressAndHoldEnabled(this,false);
            value=initial;Redraw();
        }
        int Normalize(int n){return circular?(n%count+count)%count:Math.Max(0,Math.Min(count-1,n));}
        void Redraw(){
            for(int i=0;i<labels.Length;i++){
                int n=value+i-3;
                var row=labels[i];
                row.Text=!circular&&(n<0||n>=count)?"":format(Normalize(n));
                row.Foreground=i==3?Ink:Muted;
                row.FontWeight=i==3?FontWeights.SemiBold:FontWeights.Normal;
            }
            AutomationProperties.SetName(this,AutomationProperties.GetAutomationId(this)+" "+format(value));
        }
        public void Set(int target){
            int next=Normalize(target);
            if(next==value)return;
            value=next;Redraw();
            if(Changed!=null)Changed();
        }
        void Settle(double y){
            offset.Y=0;
            EaseTo(offset,TranslateTransform.YProperty,Clamp(y,-Pitch,Pitch),0,135);
        }
        public void Step(int rows){
            int old=value;
            double y=offset.Y;
            Set(value+rows);
            if(old!=value)Settle(y+Pitch*rows);
        }
        protected override void OnMouseWheel(MouseWheelEventArgs e){
            e.Handled=true;
            if(IsMouseCaptured)return;
            wheelDelta+=e.Delta;
            int steps=wheelDelta/Mouse.MouseWheelDeltaForOneLine;
            wheelDelta%=Mouse.MouseWheelDeltaForOneLine;
            if(steps!=0){firstDigit=-1;Step(-steps);}
        }
        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e){
            e.Handled=true;Focus();focus.Opacity=0;firstDigit=-1;wheelDelta=0;
            BeginDrag(e.GetPosition(this).Y);
            if(CaptureMouse())Cursor=Cursors.SizeNS;
        }
        internal void BeginDrag(double y){
            offset.BeginAnimation(TranslateTransform.YProperty,null);
            startY=y;startValue=value;moved=false;
        }
        internal void DragTo(double y){
            double dy=y-startY;
            if(!moved&&Math.Abs(dy)<SystemParameters.MinimumVerticalDragDistance)return;
            moved=true;
            int rows=(int)Math.Round(-dy/Pitch,MidpointRounding.AwayFromZero);
            Set(startValue+rows);
            offset.Y=Clamp(dy+(circular?rows:value-startValue)*Pitch,-Pitch*.5,Pitch*.5);
        }
        protected override void OnMouseMove(MouseEventArgs e){
            if(!IsMouseCaptured)return;
            e.Handled=true;DragTo(e.GetPosition(this).Y);
        }
        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e){
            if(!IsMouseCaptured)return;
            e.Handled=true;EndDrag(e.GetPosition(this));
        }
        internal void EndDrag(Point p){
            DragTo(p.Y);
            if(IsMouseCaptured)ReleaseMouseCapture();
            if(!moved&&new Rect(RenderSize).Contains(p))Step((int)(p.Y/Pitch)-2);
        }
        protected override void OnLostMouseCapture(MouseEventArgs e){
            base.OnLostMouseCapture(e);
            Cursor=Cursors.Hand;
            Settle(offset.Y);
        }
        protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e){
            base.OnGotKeyboardFocus(e);focus.Opacity=.42;
        }
        protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e){
            base.OnLostKeyboardFocus(e);focus.Opacity=0;firstDigit=-1;
        }
        protected override void OnKeyDown(KeyEventArgs e){
            if(IsMouseCaptured)return;
            focus.Opacity=.42;
            int digit=e.Key>=Key.D0&&e.Key<=Key.D9?e.Key-Key.D0:
                e.Key>=Key.NumPad0&&e.Key<=Key.NumPad9?e.Key-Key.NumPad0:-1;
            if(circular&&digit>=0&&Keyboard.Modifiers==ModifierKeys.None){
                int number=firstDigit>=0&&unchecked((uint)(e.Timestamp-typedAt))<1100?firstDigit*10+digit:-1;
                bool pair=number>=0&&number<count;
                Set(pair?number:digit);firstDigit=pair?-1:digit;typedAt=e.Timestamp;
            }else{
                firstDigit=-1;
                switch(e.Key){
                    case Key.Up:Step(-1);break;
                    case Key.Down:Step(1);break;
                    case Key.PageUp:Step(-5);break;
                    case Key.PageDown:Step(5);break;
                    case Key.Home:Set(circular?0:DayIndex(DateTime.Today));break;
                    case Key.End:if(!circular)return;Set(count-1);break;
                    default:base.OnKeyDown(e);return;
                }
            }
            e.Handled=true;
        }
    }

    static int DayIndex(DateTime date){return (int)(date.Ticks/TimeSpan.TicksPerDay);}
    static DateTime DateAt(int day){return new DateTime((long)day*TimeSpan.TicksPerDay);}
    static string DayCaption(int day){
        DateTime date=DateAt(day);
        int delta=day-DayIndex(DateTime.Today);
        string label=delta==0?"今天":delta==1?"明天":delta==-1?"昨天":"周"+"日一二三四五六"[(int)date.DayOfWeek];
        return date.ToString("MM/dd",CultureInfo.InvariantCulture)+"  "+label;
    }
    static DateTime NextMinute(DateTime now){
        return new DateTime(now.Ticks-now.Ticks%TimeSpan.TicksPerMinute+TimeSpan.TicksPerMinute);
    }
    // Both editing a reminder and postponing one use local wall time.
    sealed class TimePicker : StackPanel {
        public readonly Wheel Day,Hour,Minute;
        readonly Button month;
        readonly Grid headings;
        readonly Border field;
        readonly StackPanel calendar=new StackPanel{Visibility=Visibility.Collapsed};
        readonly TextBlock message;
        DateTime page;
        public DateTime Value {
            get{return DateAt(Day.Value).AddHours(Hour.Value).AddMinutes(Minute.Value);}
        }
        public bool Validate(){
            if(Value>DateTime.Now)return true;
            message.Text="请选择将来的日期和时间";
            message.Visibility=Visibility.Visible;
            return false;
        }
        static Grid Columns(UIElement day,UIElement hour,UIElement minute){
            var line=new Grid();
            foreach(double units in new[]{1.65,1,1}){
                line.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(units,GridUnitType.Star)});
            }
            foreach(var element in new[]{day,hour,minute}){
                Grid.SetColumn(element,line.Children.Count);line.Children.Add(element);
            }
            return line;
        }
        public TimePicker(DateTime time){
            Margin=new Thickness(0,3,0,4);
            Day=new Wheel("日期",DayIndex(DateTime.MaxValue)+1,DayIndex(time),false,DayCaption);
            Func<int,string> number=i=>i.ToString("00",CultureInfo.InvariantCulture);
            Hour=new Wheel("小时",24,time.Hour,true,number);
            Minute=new Wheel("分钟",60,time.Minute,true,number);
            month=Btn("","打开或收起日历",ToggleCalendar);month.FontSize=13;
            month.Foreground=Ink;month.FontWeight=FontWeights.SemiBold;
            var hour=Label("小时",12);hour.HorizontalAlignment=HorizontalAlignment.Center;
            var minute=Label("分钟",12);minute.HorizontalAlignment=HorizontalAlignment.Center;
            headings=Columns(month,hour,minute);
            headings.Margin=new Thickness(0,0,0,4);
            Children.Add(headings);
            var wheels=new Grid();
            var selection=Box(null,Paper,10,0);
            selection.BorderBrush=Outline;selection.BorderThickness=new Thickness(1);selection.Height=34;
            wheels.Children.Add(selection);
            var columns=Columns(Day,Hour,Minute);
            var colon=Caption(":",17,Ink,true);
            colon.IsHitTestVisible=false;colon.HorizontalAlignment=HorizontalAlignment.Center;
            Grid.SetColumn(colon,1);Grid.SetColumnSpan(colon,2);columns.Children.Add(colon);
            wheels.Children.Add(columns);
            field=Box(wheels,Mist,14,4);Children.Add(field);
            Children.Add(calendar);
            message=Wrap("");message.Foreground=Danger;message.Visibility=Visibility.Collapsed;
            Children.Add(message);
            Day.Changed+=Update;Hour.Changed+=Update;Minute.Changed+=Update;
            Update();
        }
        void Update(){
            month.Content=Value.ToString("yyyy 年 M 月",CultureInfo.InvariantCulture)+"  ▾";
            message.Visibility=Visibility.Collapsed;
        }
        void ToggleCalendar(){
            bool expand=calendar.Visibility!=Visibility.Visible;
            calendar.Visibility=expand?Visibility.Visible:Visibility.Collapsed;
            field.Visibility=headings.Visibility=expand?Visibility.Collapsed:Visibility.Visible;
            if(expand){
                page=new DateTime(Value.Year,Value.Month,1);
                ShowMonth();
            }else Update();
        }
        void ShowMonth(){
            calendar.Children.Clear();
            var label=Btn(page.ToString("yyyy 年 M 月",CultureInfo.InvariantCulture)+"  ▴","收起日历",ToggleCalendar);
            label.Foreground=Ink;label.FontWeight=FontWeights.SemiBold;
            label.HorizontalAlignment=HorizontalAlignment.Center;
            var back=Btn("‹","上个月",delegate{page=page.AddMonths(-1);ShowMonth();});
            var next=Btn("›","下个月",delegate{page=page.AddMonths(1);ShowMonth();});
            back.FontSize=next.FontSize=21;
            back.IsEnabled=page>DateTime.MinValue;next.IsEnabled=page.Year<9999||page.Month<12;
            DockPanel.SetDock(back,Dock.Left);
            var nav=Line(label,next);nav.Children.Insert(0,back);calendar.Children.Add(nav);
            var grid=new UniformGrid{Columns=7};
            foreach(char c in "一二三四五六日"){
                var week=Label(c.ToString(),12);
                week.HorizontalAlignment=HorizontalAlignment.Center;week.Height=26;grid.Children.Add(week);
            }
            int shift=((int)page.DayOfWeek+6)%7;
            for(int i=0;i<shift;i++)grid.Children.Add(new Border());
            for(int i=1;i<=DateTime.DaysInMonth(page.Year,page.Month);i++){
                DateTime date=page.AddDays(i-1);
                var day=Btn(i.ToString(),DayCaption(DayIndex(date)),delegate{Day.Set(DayIndex(date));ToggleCalendar();});
                day.Foreground=Ink;day.Padding=new Thickness();day.FontSize=13;
                if(date==DateTime.Today){day.Background=Mist;day.FontWeight=FontWeights.Bold;}
                if(date==Value.Date){day.Background=Accent;day.Foreground=OnAccent;}
                grid.Children.Add(day);
            }
            calendar.Children.Add(grid);
        }
    }
}
