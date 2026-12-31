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
    Border undoBox;
    readonly DispatcherTimer undoTimer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(6)};
    void HideUndo(){
        if(undoBox==null)return;
        undoBox.Visibility=Visibility.Collapsed;
        (VisualTreeHelper.GetParent(status) is Border?(FrameworkElement)VisualTreeHelper.GetParent(status):status).Visibility=Visibility.Visible;
    }
    void StoreDeletion(Deleted record){
        record.At=DateTime.UtcNow.Ticks;
        data.Trash.Add(record);
        (VisualTreeHelper.GetParent(status) is Border?(FrameworkElement)VisualTreeHelper.GetParent(status):status).Visibility=Visibility.Collapsed;
        undoBox.Visibility=Visibility.Visible;
        undoTimer.Stop();undoTimer.Start();Schedule();
    }
    void UndoLast(){
        if(data.Trash.Count>0)Restore(data.Trash.Last());
    }
    void Restore(Deleted r){
        if(!data.Trash.Remove(r))return;
        if(panel.Content==null)BuildPanel();
        HideUndo();
        Sheet destination=r.Page;
        if(destination!=null){
            var blank=data.Tabs.FirstOrDefault(x=>x.Id==r.Placeholder);
            if(blank!=null&&blank.Title=="我的清单"&&blank.Items.Count==0&&blank.Note==""&&blank.Draft=="")data.Tabs.Remove(blank);
            data.Tabs.Insert(Math.Min(data.Tabs.Count,r.Position),destination);
            tabs.Children.Clear();activeHeader=null;
        }else{
            destination=data.Tabs.FirstOrDefault(x=>x.Id==r.Parent)??Current;
            destination.Items.Insert(Math.Min(destination.Items.Count,r.Position),r.Item);
        }
        Select(destination);if(r.Page!=null)SyncAssociations();if(r.Item!=null)list.ScrollIntoView(r.Item);
        Schedule();
    }
    object sorting;
    void DragHandle(FrameworkElement grip,Func<object> fetch){
        Point origin=new Point();bool ready=false;
        grip.PreviewMouseLeftButtonDown+=(o,e)=>{
            ready=true;origin=e.GetPosition(panel);
            if(grip is TextBlock)grip.CaptureMouse();
        };
        grip.PreviewMouseLeftButtonUp+=delegate{ready=false;if(grip is TextBlock&&grip.IsMouseCaptured)grip.ReleaseMouseCapture();};
        grip.LostMouseCapture+=delegate{ready=false;};
        grip.PreviewMouseMove+=(o,e)=>{
            if(e.LeftButton!=MouseButtonState.Pressed){ready=false;return;}
            if(!ready||sorting!=null||(e.GetPosition(panel)-origin).Length<5)return;
            ready=false;sorting=fetch();if(sorting==null)return;
            e.Handled=true;Mouse.Capture(null);hide.Stop();
            try{DragDrop.DoDragDrop(grip,new DataObject("DayN1b.Move","move"),DragDropEffects.Move);}
            finally{ClearMark();sorting=null;ArmHide();}
        };
    }
    Border marked;
    Brush previousStroke;
    Thickness previousEdge;
    void ClearMark(){
        if(marked==null)return;
        marked.BorderThickness=previousEdge;marked.BorderBrush=previousStroke;marked=null;
    }
    void MarkTarget(Border row,bool tab,bool after){
        if(marked!=row){
            ClearMark();marked=row;previousEdge=row.BorderThickness;previousStroke=row.BorderBrush;
        }
        row.BorderBrush=Accent;
        row.BorderThickness=tab?(sorting is Todo?new Thickness(2):after?new Thickness(0,0,2,0):new Thickness(2,0,0,0)):
            after?new Thickness(0,0,0,2):new Thickness(0,2,0,0);
    }
    void DropTarget(Border el,Func<object> fetch){
        el.AllowDrop=true;
        el.PreviewDragLeave+=delegate{if(marked==el)ClearMark();};
        el.PreviewDragOver+=(o,e)=>{
            if(sorting==null)return;
            var dest=fetch();
            e.Effects=dest is Sheet||sorting is Todo?DragDropEffects.Move:DragDropEffects.None;
            var cursor=e.GetPosition(el);
            if(dest!=sorting&&e.Effects!=DragDropEffects.None)MarkTarget(el,dest is Sheet,dest is Sheet?cursor.X>el.ActualWidth/2:cursor.Y>el.ActualHeight/2);
            else ClearMark();
            if(dest is Sheet){
                double x=e.GetPosition(strip).X;
                if(x<22)strip.LineLeft();else if(x>strip.ActualWidth-22)strip.LineRight();
            }else{
                double y=e.GetPosition(list).Y;
                if(y<20||y>list.ActualHeight-20){
                    var sv=FindChild<ScrollViewer>(list);
                    if(sv!=null){if(y<20)sv.LineUp();else sv.LineDown();}
                }
            }
            e.Handled=true;
        };
        el.PreviewDrop+=(o,e)=>{
            if(sorting==null)return;
            var p=e.GetPosition(el);var dest=fetch();
            MoveTo(sorting,dest,dest is Sheet?p.X>el.ActualWidth*.5:p.Y>el.ActualHeight*.5);
            ClearMark();e.Handled=true;
        };
    }
    void SendToEnd(Todo item){
        var sheet=data.Tabs.FirstOrDefault(t=>t.Items.Contains(item));
        if(sheet!=null)sheet.Items.Move(sheet.Items.IndexOf(item),sheet.Items.Count-1);
    }
    void MoveTo(object source,object dest,bool after){
        if(source==dest||dest==null)return;
        Sheet tab=dest as Sheet,keep=Current;
        if(source is Sheet&&tab!=null){
            data.Tabs.Remove((Sheet)source);
            data.Tabs.Insert(data.Tabs.IndexOf(tab)+(after?1:0), (Sheet)source);
            tabs.Children.Clear();activeHeader=null;Select(keep);return;
        }
        var task=source as Todo;
        if(task==null||!keep.Items.Contains(task))return;
        if(tab!=null){
            if(tab==keep)return;
            keep.Items.Remove(task);tab.Items.Add(task);Select(tab);list.ScrollIntoView(task);
        }else if(dest is Todo){
            int start=keep.Items.IndexOf(task),end=keep.Items.IndexOf((Todo)dest);
            if(end<0)return;
            keep.Items.Move(start,end+(after?1:0)-(start<end?1:0));Changed();
        }
    }
    static bool IsWeb(string value){
        Uri uri;return Uri.TryCreate(value,UriKind.Absolute,out uri)&&(uri.Scheme=="http"||uri.Scheme=="https");
    }
    static List<Todo> Dropped(IDataObject obj){
        var result=new List<Todo>();
        if(obj.GetDataPresent(DataFormats.FileDrop)){
            var paths=obj.GetData(DataFormats.FileDrop) as string[];
            if(paths!=null)foreach(string p in paths){
                if(String.IsNullOrEmpty(p))continue;
                var title=Path.GetFileName(p.TrimEnd('\\','/'));
                result.Add(new Todo{Text=String.IsNullOrEmpty(title)?p:title,Link=p});
            }
        }else{
            var text=obj.GetData(DataFormats.UnicodeText) as string??obj.GetData(DataFormats.Text) as string;
            if(!String.IsNullOrWhiteSpace(text)){
                text=text.Trim();
                result.Add(new Todo{Text=text,Link=IsWeb(text)?text:""});
            }
        }
        return result;
    }
    static void OpenTarget(Window owner,string target){
        Guard(owner,delegate{
            if(!IsWeb(target)){
                if(!Path.IsPathRooted(target)||!File.Exists(target)&&!Directory.Exists(target))
                    throw new IOException("找不到原文件或文件夹。");
                string ext=Path.GetExtension(target).ToLowerInvariant();
                if(!Directory.Exists(target)&&!new[]{".txt",".pdf",".png",".jpg",".jpeg",".bmp",".gif",".webp",".doc",".docx",".ppt",".pptx",".xls",".xlsx",".csv",".md",".mp4",".mp3"}.Contains(ext)){
                    System.Diagnostics.Process.Start("explorer.exe","/select,\""+Path.GetFullPath(target)+"\"");return;
                }
            }
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(target){UseShellExecute=true});
        });
    }
    static DragDropEffects CopyEffect(DragDropEffects allowed){
        return (allowed&DragDropEffects.Copy)!=0?DragDropEffects.Copy:allowed&DragDropEffects.Link;
    }
    void EnableDrop(){
        dot.AllowDrop=true;
        dot.DragOver+=(o,e)=>{
            e.Effects=!dialog&&sorting==null&&(e.Data.GetDataPresent(DataFormats.FileDrop)||e.Data.GetDataPresent(DataFormats.UnicodeText)||e.Data.GetDataPresent(DataFormats.Text))?
                CopyEffect(e.AllowedEffects):DragDropEffects.None;
            e.Handled=true;
        };
        dot.Drop+=(o,e)=>{
            e.Handled=true;e.Effects=DragDropEffects.None;
            var allowed=CopyEffect(e.AllowedEffects);
            if(dialog||sorting!=null||allowed==DragDropEffects.None)return;
            Guard(dot,delegate{
                var items=Dropped(e.Data);if(items.Count==0)return;
                Expand();foreach(var x in items)Current.Items.Add(x);
                Count();list.ScrollIntoView(items.Last());Changed();KeyActivity();e.Effects=allowed;
            });
        };
        dot.MouseDown+=(o,e)=>{if(e.ChangedButton==MouseButton.Middle&&!dialog){e.Handled=true;Scratch();}};
    }
    void TaskOptions(Todo item){
        if(item==null||dialog)return;
        Popup("待办选项",delegate(Window w,StackPanel body){
            Header(body,item.Text);
            if(!String.IsNullOrWhiteSpace(item.Link)){
                body.Children.Add(Wrap(item.Link));
                MenuAction(body,"打开关联文件或网页","M8,3 H3 V15 H15 V10 M9,9 L16,2 M10,2 H16 V8","",delegate{OpenTarget(w,item.Link);});
            }
            MenuAction(body,"提醒与重复","M4,7 A5,5 0 0 1 14,7 V10 L16,13 H2 L4,10 Z M7,15 A2.2,2.2 0 0 0 11,15",
                item.Due>0?When(item):"设置时间",delegate{AlarmEditor(item,w);});
            MenuAction(body,"开始专注","M9,4 A6,6 0 1 1 8.99,4 M7,1.5 H11 M9,7 V10 L11,11",
                data.FocusMinutes+" 分钟",delegate{FocusEditor(item,w);});
            MenuAction(body,"移至顶部","M3,2 H15 M4,10 L9,5 14,10 M9,5 V16","",
                delegate{Current.Items.Move(Current.Items.IndexOf(item),0);Changed();w.Close();});
            if(data.Tabs.Count>1){
                var to=new ComboBox{ItemsSource=data.Tabs.Where(t=>t!=Current).Select(t=>t.Title),SelectedIndex=0,Height=31,VerticalContentAlignment=VerticalAlignment.Center};
                StyleSelector(to);
                var move=Line(to,Btn("移至清单","转移待办",delegate{
                    if(to.SelectedIndex>=0)MoveTo(item,data.Tabs.Where(t=>t!=Current).ElementAt(to.SelectedIndex),true);w.Close();
                }));
                move.Margin=new Thickness(0,10,0,0);body.Children.Add(move);
            }
        });
    }
    void Scratch(){
        if(dialog)return;
        Expire();
        Popup("临时便签",delegate(Window w,StackPanel stack){
            var pad=Field(data.Scratch);
            pad.AcceptsReturn=true;pad.TextWrapping=TextWrapping.Wrap;pad.Height=184;
            pad.VerticalContentAlignment=VerticalAlignment.Top;pad.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;
            stack.Children.Add(Box(pad,Memo,10,8));
            var expire=new OptionToggle{Content="最后编辑 24 小时后清空",IsChecked=data.ScratchUntil>0,Margin=new Thickness(0,14,0,8)};
            stack.Children.Add(expire);
            Action savePad=delegate{
                bool wasTimed=data.ScratchUntil!=0;
                data.Scratch=pad.Text;
                data.ScratchUntil=expire.IsChecked==true?DateTime.UtcNow.AddDays(1).Ticks:0;
                Changed();
                // Editing only postpones expiry. The original timer can safely re-arm then.
                if(wasTimed!=(data.ScratchUntil!=0))Schedule();
            };
            pad.TextChanged+=delegate{savePad();};expire.Click+=delegate{savePad();};
            var copy=Btn("复制","复制全部",delegate{if(pad.Text!="")Guard(w,()=>Clipboard.SetText(pad.Text));});
            var clear=Btn("清空","清空便签",delegate{pad.Clear();});
            var add=Btn("转为待办","添加到当前清单",delegate{
                if(String.IsNullOrWhiteSpace(pad.Text))return;
                var x=new Todo{Text=pad.Text.Trim()};Current.Items.Add(x);pad.Clear();
                if(list!=null)Count();else UpdateDial();Changed();w.Close();
            });
            add.Background=Accent;add.Foreground=OnAccent;
            stack.Children.Add(Line(copy,add,clear));w.ContentRendered+=delegate{pad.Focus();pad.CaretIndex=pad.Text.Length;};
        });
    }
}
