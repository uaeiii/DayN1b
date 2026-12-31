using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;

partial class DayN1b {
    TextBlock status=Label("",12);
    StackPanel tabs;
    ScrollViewer strip;
    ListBox list;
    TextBlock empty;
    TextBox name,note,input;
    int completed;
    TabHeader activeHeader;
    void Count() {
        UpdateDial();
        empty.Visibility=Current.Items.Count==0?Visibility.Visible:Visibility.Collapsed;
        if(status.ToolTip==null)status.Text=completed+" / "+Current.Items.Count+" 已完成";
    }
    sealed class TabHeader : Border {
        readonly TextBlock caption=new TextBlock{MaxWidth=105,TextTrimming=TextTrimming.CharacterEllipsis,FontSize=13};
        readonly Button title,remove;
        public TabHeader(DayN1b owner,Sheet sheet){
            title=Btn("","",delegate{owner.Select(sheet);});
            title.Content=caption;
            owner.DragHandle(title,()=>sheet);owner.DropTarget(this,()=>sheet);
            remove=Btn("×","",delegate{owner.RemoveTab(sheet);});
            remove.MinWidth=23;remove.Padding=new Thickness(3,0,5,0);
            Child=Line(title,remove);
            SetResourceReference(CornerRadiusProperty,"TabRadius");
            Margin=new Thickness(0,0,3,0);
            Rename(sheet.Title);
            SetActive(false);
        }
        public void Rename(string value){
            caption.Text=String.IsNullOrWhiteSpace(value)?"未命名":value;
            title.ToolTip=value;
            remove.ToolTip="删除清单 · "+value;
        }
        public void SetActive(bool selected){
            Background=selected?Paper:Brushes.Transparent;
            title.Foreground=selected?Accent:Muted;
            title.FontWeight=selected?FontWeights.Bold:FontWeights.Normal;
        }
    }
    void ShowTabs(){
        while(tabs.Children.Count<data.Tabs.Count){
            tabs.Children.Add(new TabHeader(this,data.Tabs[tabs.Children.Count]));
        }
        if(activeHeader!=null)activeHeader.SetActive(false);
        activeHeader=(TabHeader)tabs.Children[data.Index];
        activeHeader.SetActive(true);
        BringTabIntoView();
    }
    void BringTabIntoView(){
        activeHeader.BringIntoView();
    }
    void RenameTab(){
        Current.Title=name.Text;
        activeHeader.Rename(name.Text);
        BringTabIntoView();Changed();
    }
    void Select(Sheet sheet,bool persist=true) {
        if(memoHandle!=null && memoHandle.IsMouseCaptured)memoHandle.ReleaseMouseCapture();
        loading=true;
        data.Index=data.Tabs.IndexOf(sheet);
        name.Text=sheet.Title;note.Text=sheet.Note;input.Text=sheet.Draft;
        loading=false;
        DisplayMemo(Math.Min(DefaultMemo,sheet.MemoHeight));
        ShowTabs();RenderRows();QueueMemoFit();if(persist){NewSheetPulse();Changed();}
    }
    void NewTab() {
        var s=new Sheet{Title="新清单 "+(data.Tabs.Count+1)};
        data.Tabs.Add(s);Select(s);name.Focus();name.SelectAll();
    }
    void RemoveTab(Sheet sheet) {
        var keep=Current;
        int index=data.Tabs.IndexOf(sheet);
        if(index<0)return;
        var r=new Deleted{Page=sheet,Position=index};
        data.Tabs.RemoveAt(index);SyncAssociations();
        if(data.Tabs.Count==0){var blank=new Sheet();data.Tabs.Add(blank);r.Placeholder=blank.Id;}
        StoreDeletion(r);
        tabs.Children.RemoveAt(index);
        Select(keep==sheet?data.Tabs[Math.Min(index,data.Tabs.Count-1)]:keep);
    }
    // One editor per visible row. The list recycles editors as the user scrolls.
    public sealed class TaskRow : Border {
        readonly CheckBox check=new CheckBox{Template=TemplateFor("TaskCheck"),Cursor=Cursors.Hand,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(1,0,4,0)};
        readonly TextBox edit=Field("");
        readonly Button delete,more;
        readonly TextBlock details=Label("",11);
        Todo item;
        DayN1b Owner { get {return (DayN1b)Tag;} }

        public TaskRow(){
            System.Windows.Automation.AutomationProperties.SetName(check,"标记完成");
            BorderBrush=Mist;BorderThickness=new Thickness(0,0,0,1);
            edit.TextWrapping=TextWrapping.Wrap;
            delete=Btn("×","删除待办",delegate{if(item!=null)Owner.Delete(item);});
            more=Btn("···","提醒、专注和关联文件",delegate{Owner.TaskOptions(item);});
            more.Foreground=Accent;more.MinWidth=24;more.Padding=new Thickness(3,0,3,0);
            var content=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
            content.Children.Add(edit);content.Children.Add(details);details.Foreground=Accent;
            details.TextTrimming=TextTrimming.CharacterEllipsis;details.Margin=new Thickness(4,0,0,5);
            var grip=Label("≡",16);grip.Cursor=Cursors.SizeAll;grip.ToolTip="拖动排序或移到其他标签";grip.Width=18;
            var line=Line(content,delete,more);
            DockPanel.SetDock(grip,Dock.Left);line.Children.Insert(1,grip);
            bool wired=false;
            Loaded+=delegate{if(!wired){Owner.DragHandle(grip,()=>item);Owner.DropTarget(this,()=>item);wired=true;}};
            MouseRightButtonUp+=(o,e)=>{if(!edit.IsMouseOver){e.Handled=true;Owner.TaskOptions(item);}};
            DockPanel.SetDock(check,Dock.Left);line.Children.Insert(0,check);
            line.MinHeight=38;Child=line;

            DataContextChanged+=delegate{
                if(item==DataContext)return;
                // Programmatic changes during recycling must never edit the previous task.
                item=null;
                var next=DataContext as Todo;
                edit.IsUndoEnabled=false;
                edit.Text=next==null?"":next.Text;
                edit.IsUndoEnabled=true;
                edit.Select(0,0);
                item=next;
                check.IsChecked=item!=null && item.Done;
                ApplyStyle();
            };
            details.MouseLeftButtonUp+=delegate{
                if(item==null)return;
                if(!String.IsNullOrEmpty(item.Link))OpenTarget(Owner.panel,item.Link);else Owner.TaskOptions(item);
            };
            check.Click+=delegate{
                if(item==null)return;
                bool done=check.IsChecked==true;
                if(done==item.Done)return;
                Owner.DoneChanged(item,done);
                Owner.completed+=done?1:-1;
                ApplyStyle();Owner.Count();Owner.Changed();
                if(done)Owner.Celebrate(Owner.completed==Owner.Current.Items.Count);
                if(done&&Owner.data.DoneLast)Owner.SendToEnd(item);
            };
            edit.TextChanged+=delegate{
                if(item==null)return;
                item.Text=edit.Text;Owner.Changed();
            };
        }
        public void Locate(){
            BringIntoView();edit.Focus();edit.SelectAll();
        }
        public void RefreshState(){check.IsChecked=item!=null&&item.Done;ApplyStyle();}
        void ApplyStyle(){
            bool done=item!=null && item.Done;
            string meta=item==null?"":When(item);
            if(item!=null&&!String.IsNullOrEmpty(item.Link))meta+="   ↗ "+item.Link;
            details.Text=meta.Trim();details.ToolTip=details.Text;
            details.Visibility=details.Text.Length==0?Visibility.Collapsed:Visibility.Visible;
            details.Cursor=Cursors.Hand;
            edit.Foreground=done?Muted:Ink;
            edit.TextDecorations=done?TextDecorations.Strikethrough:null;
        }
    }

    void BuildList(DockPanel body){
        list=new ListBox{BorderThickness=new Thickness(0),Background=Brushes.Transparent,Padding=new Thickness(0)};
        VirtualizingPanel.SetIsVirtualizing(list,true);
        VirtualizingPanel.SetVirtualizationMode(list,VirtualizationMode.Recycling);
        VirtualizingPanel.SetScrollUnit(list,ScrollUnit.Pixel);
        VirtualizingPanel.SetCacheLength(list,new VirtualizationCacheLength(.5));
        ScrollViewer.SetHorizontalScrollBarVisibility(list,ScrollBarVisibility.Disabled);
        ScrollViewer.SetVerticalScrollBarVisibility(list,ScrollBarVisibility.Auto);
        ScrollViewer.SetCanContentScroll(list,true);
        var style=new Style(typeof(ListBoxItem));
        style.Setters.Add(new Setter(Control.TemplateProperty,new ControlTemplate(typeof(ListBoxItem)){
            VisualTree=new FrameworkElementFactory(typeof(ContentPresenter))}));
        style.Setters.Add(new Setter(UIElement.FocusableProperty,false));
        list.ItemContainerStyle=style;
        var row=new FrameworkElementFactory(typeof(TaskRow));
        row.SetValue(FrameworkElement.TagProperty,this);
        list.ItemTemplate=new DataTemplate{VisualTree=row};
        var layer=new Grid{Margin=new Thickness(0,6,0,0)};
        empty=Label("在上方输入第一条待办，按回车添加",13);
        empty.HorizontalAlignment=HorizontalAlignment.Center;
        empty.VerticalAlignment=VerticalAlignment.Center;
        layer.Children.Add(list);layer.Children.Add(empty);
        BuildMemoHandle(body);body.Children.Add(layer);
    }
    void Add() {
        string text=input.Text.Trim();
        if(text.Length==0)return;
        var item=new Todo{Text=text};
        Current.Items.Add(item);
        input.Clear();Count();list.ScrollIntoView(item);input.Focus();Changed();
    }
    void Delete(Todo item){
        int at=Current.Items.IndexOf(item);
        if(Current.Items.Remove(item)){
            StoreDeletion(new Deleted{Item=item,Position=at,Parent=Current.Id});
            if(item.Done)completed--;
            Count();Changed();
        }
    }
    void RenderRows(){
        completed=Current.Items.Count(item=>item.Done);
        list.ItemsSource=Current.Items;
        Count();
        if(Current.Items.Count>0)list.ScrollIntoView(Current.Items[0]);
    }
    void BuildPanel() {
        tabs=new StackPanel{Orientation=Orientation.Horizontal};
        strip=new ScrollViewer();
        name=Field("");note=Field("");input=Field("");
        var body=new DockPanel();
        var card=Box(body,Paper,18,16);
        card.SetResourceReference(Border.CornerRadiusProperty,"CardRadius");
        card.BorderBrush=Outline;card.BorderThickness=new Thickness(1);
        panel.Content=card;
        undoBox=Box(Line(Label("已删除",12),Btn("撤销","恢复刚删除的项目",UndoLast)),Mist,8,2);
        undoBox.Visibility=Visibility.Collapsed;undoBox.Background=Paper;
        undoTimer.Tick+=delegate{undoTimer.Stop();HideUndo();};
        panel.PreviewKeyDown+=(o,e)=>{
            if(e.Key==Key.Z&&Keyboard.Modifiers==ModifierKeys.Control&&data.Trash.Count>0){
                var editor=Keyboard.FocusedElement as TextBox;
                if(undoBox.IsVisible||editor==null||!editor.CanUndo){e.Handled=true;UndoLast();}
            }
        };
        strip.Content=tabs;strip.HorizontalScrollBarVisibility=ScrollBarVisibility.Hidden;
        strip.VerticalScrollBarVisibility=ScrollBarVisibility.Disabled;
        strip.PreviewMouseWheel+=(s,e)=>{strip.ScrollToHorizontalOffset(strip.HorizontalOffset-e.Delta);e.Handled=true;};
        var addTab=Btn("＋","新建标签页",NewTab);addTab.FontSize=18;addTab.Foreground=Accent;
        var bar=Box(Line(strip,addTab),Mist,10,4);
        DockPanel.SetDock(bar,Dock.Top);body.Children.Add(bar);
        name.FontWeight=FontWeights.Bold;name.FontSize=20;name.MaxLength=40;name.ToolTip="点击修改标签名";
        name.TextChanged+=delegate{if(!loading){RenameTab();}};
        name.KeyDown+=(s,e)=>{if(e.Key==Key.Enter)input.Focus();};
        progress=Box(status,Brushes.Transparent,14,0);
        progress.VerticalAlignment=VerticalAlignment.Center;
        var head=Line(name,Extras(),undoBox,progress);head.Margin=new Thickness(0,12,0,10);
        DockPanel.SetDock(head,Dock.Top);body.Children.Add(head);
        input.TextChanged+=delegate{if(!loading){Current.Draft=input.Text;Changed();}};
        input.KeyDown+=(s,e)=>{if(e.Key==Key.Enter){Add();e.Handled=true;}};
        var hint=Label("输入待办，按回车添加",13);hint.IsHitTestVisible=false;hint.Margin=new Thickness(6,0,0,0);
        input.TextChanged+=delegate{hint.Visibility=input.Text.Length==0?Visibility.Visible:Visibility.Hidden;};
        var entry=new Grid();entry.Children.Add(input);entry.Children.Add(hint);
        var add=Btn("添加","添加待办",Add);add.Background=Accent;add.Foreground=OnAccent;add.Width=54;
        var box=Box(Line(entry,add),Mist,10,5);DockPanel.SetDock(box,Dock.Top);body.Children.Add(box);
        note.AcceptsReturn=true;note.TextWrapping=TextWrapping.Wrap;note.Height=DefaultMemo;
        note.VerticalContentAlignment=VerticalAlignment.Top;note.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;
        note.TextChanged+=delegate{if(!loading){Current.Note=note.Text;Changed();}};
        var memo=new StackPanel();var title=Label("  备忘",12);title.Foreground=Accent;title.FontWeight=FontWeights.Bold;
        memo.Children.Add(title);memo.Children.Add(note);
        memoArt=Box(null,null,0,0);memoArt.IsHitTestVisible=false;
        var bottom=memoCard=Box(Line(memo,memoArt),Memo,10,9);
        ApplyArtwork();
        bottom.MouseEnter+=delegate{if(cheer!=null && MotionEnabled && !HasPetLoop(skin) && cheer.Beat==0)cheer.Play(1030);};
        DockPanel.SetDock(bottom,Dock.Bottom);body.Children.Add(bottom);
        foreach(var field in new[]{bar,box,bottom})field.SetResourceReference(Border.CornerRadiusProperty,"FieldRadius");
        BuildList(body);
        panel.PreviewKeyDown+=delegate{KeyActivity();};panel.KeyDown+=(s,e)=>{if(e.Key==Key.Escape)panel.Hide();};
        panel.Closing+=(s,e)=>{if(!quitting){e.Cancel=true;panel.Hide();}};
        Select(Current,false);
    }
}
