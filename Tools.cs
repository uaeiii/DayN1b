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
    Button focusButton;
    static TextBlock Wrap(string message){
        var l=Label(message,12);l.TextWrapping=TextWrapping.Wrap;
        l.Margin=new Thickness(0,3,0,8);return l;
    }
    static void Header(Panel box,string title){
        var l=Caption(title,17,Ink,true);l.TextWrapping=TextWrapping.Wrap;
        l.Margin=new Thickness(0,0,0,12);box.Children.Add(l);
    }
    static Button ActionButton(Panel box,string title,Action run){
        var b=Btn(title,title,run);b.Foreground=Accent;b.Background=Mist;
        b.Height=35;b.Margin=new Thickness(0,4,0,6);box.Children.Add(b);return b;
    }
    static void Primary(Panel box,string title,Action run){
        var b=ActionButton(box,title,run);b.Foreground=OnAccent;b.Background=Accent;
    }
    Window ToolWindow(string title,int width){
        var a=Area();
        var win=new Window{Title=title,Width=Math.Min(width,a.Width),MaxHeight=Math.Max(200,a.Height-18),
            SizeToContent=SizeToContent.Height,WindowStyle=WindowStyle.ToolWindow,ResizeMode=ResizeMode.NoResize,Topmost=true,
            ShowInTaskbar=false,FontFamily=dot.FontFamily,FontSize=14,Foreground=Ink,Background=Paper,UseLayoutRounding=true};
        win.Left=Clamp(dot.Left+dot.Width+10+width<=a.Right?dot.Left+dot.Width+10:dot.Left-width-10,a.Left,a.Right-width);
        win.Top=Clamp(dot.Top-18,a.Top,a.Bottom-340);
        win.SizeChanged+=delegate{win.Top=Clamp(win.Top,a.Top,a.Bottom-win.ActualHeight-6);};
        win.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape&&!e.Handled){e.Handled=true;win.Close();}};
        return win;
    }
    static ScrollViewer Scroll(UIElement body){
        return new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,CanContentScroll=false};
    }
    static StackPanel Body(Window win){
        var body=new StackPanel{Margin=new Thickness(20,17,20,20)};win.Content=Scroll(body);return body;
    }
    void Popup(string title,Action<Window,StackPanel> setup){
        if(dialog)return;
        dialog=true;hide.Stop();panel.IsEnabled=false;
        var w=ToolWindow(title,366);
        w.Closed+=delegate{panel.IsEnabled=true;dialog=false;Flush();ArmHide();};
        setup(w,Body(w));w.Show();w.Activate();
    }
    void OpenTrash(){
        Expire();
        Popup("回收站",delegate(Window w,StackPanel body){
            Header(body,"回收站   ·   "+data.Trash.Count);
            body.Children.Add(Wrap("最近 7 天删除的清单和待办。原清单不存在时，单条待办会恢复到当前清单。"));
            foreach(var value in data.Trash.AsEnumerable().Reverse()){
                var r=value;
                string title=r.Page!=null?"清单 · "+r.Page.Title+"（"+r.Page.Items.Count+" 项）":r.Item.Text;
                var line=Caption(title,13,Ink,true);line.TextTrimming=TextTrimming.CharacterEllipsis;line.ToolTip=title;
                var meta=new StackPanel();meta.Children.Add(line);
                meta.Children.Add(Label(new DateTime(r.At,DateTimeKind.Utc).ToLocalTime().ToString("MM/dd  HH:mm"),11));
                var restore=Btn("恢复","恢复此项",delegate{Restore(r);w.Close();Expand();});
                restore.Foreground=Accent;
                var card=Box(Line(meta,restore),Mist,9,9);card.Margin=new Thickness(0,4,0,2);body.Children.Add(card);
            }
        });
    }
    void FocusPanel(){Popup("专注与番茄钟",delegate(Window w,StackPanel b){FocusEditor(null,w);});}
    void Tools(){
        Popup("清单工具",delegate(Window w,StackPanel b){
            Header(b,Current.Title);
            Primary(b,"提醒汇总",delegate{w.Close();OpenAgenda();});
            ActionButton(b,"应用关联备忘",delegate{w.Close();OpenAssociations();});
            ActionButton(b,focusing?Mode+"   "+TimeLeft:"专注与番茄钟",delegate{FocusEditor(null,w);});
            ActionButton(b,"临时便签   ·   中键点击悬浮球",delegate{w.Close();Scratch();});
            ActionButton(b,"回收站   ·   "+data.Trash.Count,delegate{w.Close();OpenTrash();});
            ActionButton(b,"设置",delegate{w.Close();Settings();});
            b.Children.Add(Wrap("拖动 ≡ 排序，拖到标签上可移至其他清单。拖动标签可调整顺序。点待办旁的 ··· 设置提醒或开始专注。"));
        });
    }
    Button Extras(){
        focusButton=Btn("•••","清单工具 · 提醒汇总、应用关联备忘、专注与设置",delegate{Tools();});
        focusButton.Foreground=Accent;focusButton.FontSize=12;focusButton.Padding=new Thickness(5,0,4,0);
        focusButton.Margin=new Thickness(4,0,0,0);return focusButton;
    }
    static CheckBox Toggle(Panel box,string title,bool value,Action<bool> change){
        var c=new OptionToggle{Content=title,IsChecked=value,Margin=new Thickness(0,4,0,10)};
        c.Click+=delegate{change(c.IsChecked==true);};box.Children.Add(c);return c;
    }
    void BallOptions(Window win,StackPanel body){
        var ring=Toggle(body,"悬浮球进度环",data.Ring,delegate(bool value){data.Ring=value;UpdateDial();Changed();});
        ring.ToolTip="当前清单的完成比例，专注时显示计时进度";
        var scope=Toggle(body,"进度环汇总所有清单",data.RingAll,delegate(bool value){data.RingAll=value;UpdateDial();Changed();});
        scope.Margin=new Thickness(18,0,0,10);scope.IsEnabled=data.Ring;

        ring.Click+=delegate{scope.IsEnabled=data.Ring;};
        CheckBox auto=null;bool on=false;
        try{on=AutoOn(StartupPath());}catch(Exception){}
        auto=Toggle(body,"开机自启动",on,delegate(bool value){
            Guard(win,delegate{Startup(StartupPath(),value);on=value;});
            auto.IsChecked=on;
        });
        var text=Caption(data.Size+" px",13,Accent,true);
        body.Children.Add(Line(Label("悬浮球大小",13),text));
        var size=new Slider{Template=TemplateFor("SizeSlider"),Minimum=56,Maximum=144,Value=data.Size,TickFrequency=4,IsSnapToTickEnabled=true,
            Margin=new Thickness(0,5,0,12),SmallChange=4,LargeChange=8};
        size.ValueChanged+=delegate{SetSize((int)size.Value,true);text.Text=data.Size+" px";};
        size.ToolTip="默认 80，贴边状态同步缩放";body.Children.Add(size);
    }
    void DataPanel(Window win,StackPanel body){
        Header(body,"本地数据");
        var path=Wrap(file);
        CheckBox portable=null;
        portable=Toggle(body,"便携模式",isPortable,delegate(bool value){
            Guard(win,delegate{
                var target=LiveFile(value);
                if(File.Exists(target)&&!Confirm(win,"目标目录中已有数据，将先备份该文件再写入当前清单和设置。\n\n"+target+"\n\n继续切换？"))return;
                Migrate(target,Flag,value);path.Text=file;
            });
            portable.IsChecked=isPortable;
        });
        body.Children.Add(Wrap("开启后，清单、便签和设置保存在程序旁的 data 文件夹中。退出后复制整个文件夹即可迁移。自启动仅对本机有效。"));
        body.Children.Add(path);
        ActionButton(body,"打开数据文件夹",delegate{Guard(win,delegate{System.Diagnostics.Process.Start(Path.GetDirectoryName(file));});});
        var export=Btn("导出数据","导出 JSON",()=>Guard(win,()=>ExportData(win)));
        var import=Btn("导入数据","从 JSON 恢复",()=>Guard(win,()=>ImportData(win,null)));
        var pair=new System.Windows.Controls.Primitives.UniformGrid{Columns=2,Margin=new Thickness(0,6,0,10)};
        foreach(var b in new[]{export,import}){b.Background=Mist;b.Foreground=Accent;b.Margin=new Thickness(2,0,2,0);pair.Children.Add(b);}
        body.Children.Add(pair);
        body.Children.Add(Wrap("导出包含全部清单、设置、文件路径、临时便签与回收站。JSON 为明文，不含关联的原文件和皮肤。"));
        Header(body,"备份与恢复");
        body.Children.Add(Wrap("使用期间每天自动备份一次，保留近 7 天。导入或切换时对即将覆盖的数据单独备份。"));
        var info=Wrap(backupWarning??"");
        ActionButton(body,"立即备份",delegate{Guard(win,delegate{SaveNow();Preserve(file,"manual");info.Text="已备份   "+DateTime.Now.ToString("MM/dd  HH:mm:ss");});});
        ActionButton(body,"选择备份恢复",delegate{Guard(win,delegate{SaveNow();Directory.CreateDirectory(BackupDir);ImportData(win,BackupDir);});});
        body.Children.Add(info);
    }
    void SettingsPages(Window win,StackPanel general,FrameworkElement footer){
        var root=new DockPanel{Margin=new Thickness(18,14,18,15)};
        var nav=new System.Windows.Controls.Primitives.UniformGrid{Columns=3,Margin=new Thickness(0,0,0,14)};
        DockPanel.SetDock(nav,Dock.Top);root.Children.Add(nav);
        DockPanel.SetDock(footer,Dock.Bottom);root.Children.Add(footer);
        var scroll=Scroll(general);root.Children.Add(scroll);
        general.Margin=new Thickness(4,2,8,0);
        var tools=new StackPanel{Margin=general.Margin};
        Header(tools,"清单工具");
        Toggle(tools,"勾选后移到清单末尾",data.DoneLast,delegate(bool value){data.DoneLast=value;Changed();});
        ActionButton(tools,"提醒汇总",delegate{win.Close();OpenAgenda();});
        ActionButton(tools,"应用关联备忘",delegate{win.Close();OpenAssociations();});
        ActionButton(tools,"回收站   ·   "+data.Trash.Count,delegate{win.Close();OpenTrash();});
        ActionButton(tools,"临时便签",delegate{win.Close();Scratch();});
        ActionButton(tools,"专注与番茄钟",delegate{win.Close();FocusPanel();});
        tools.Children.Add(Wrap("中键点击悬浮球可直接打开便签。把文件、文件夹、网页链接或选中的文字拖到球上即可创建待办。"));
        tools.Children.Add(Wrap("拖动待办左侧的 ≡ 排序，或将它拖到其他标签页。点待办旁的 ··· 可设置定时提醒、重复周期或专注时间。"));
        var vault=new StackPanel{Margin=general.Margin};
        DataPanel(win,vault);
        var views=new[]{general,tools,vault};
        Action<int> choose=delegate(int index){
            scroll.Content=views[index];scroll.ScrollToTop();
            for(int j=0;j<3;j++){
                var btn=(Button)nav.Children[j];btn.Background=j==index?Accent:Mist;btn.Foreground=j==index?OnAccent:Muted;
            }
        };
        foreach(string title in new[]{"常规","工具","数据"}){
            int i=nav.Children.Count;var btn=Btn(title,title,()=>choose(i));btn.Margin=new Thickness(2,0,2,0);
            nav.Children.Add(btn);
        }
        choose(0);win.Content=root;
    }
}
