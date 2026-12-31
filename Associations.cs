using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

partial class DayN1b {
    public sealed class AppRule {
        public string Path,Tab;
    }
    public sealed class AppPrefs {
        public bool Enabled=true;
        public List<AppRule> Rules=new List<AppRule>();
    }

    // Keep device-specific executable paths out of the portable file and exports.
    AppPrefs associations=new AppPrefs();
    string appConfig;
    string appWarning;
    Window hintWindow;
    IntPtr foregroundHook;
    ForegroundHandler foregroundHandler;
    string lastApp;
    bool foregroundQueued;
    delegate void ForegroundHandler(IntPtr hook,uint type,IntPtr window,int obj,int child,uint thread,uint time);
    [DllImport("user32.dll")] static extern IntPtr SetWinEventHook(uint min,uint max,IntPtr module,ForegroundHandler handler,uint process,uint thread,uint flags);
    [DllImport("user32.dll")] static extern bool UnhookWinEvent(IntPtr hook);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
    [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint access,bool inherit,uint pid);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr h,uint flags,StringBuilder name,ref int length);
    static string AppIdentity(IntPtr window){
        uint pid;
        if(window==IntPtr.Zero||GetWindowThreadProcessId(window,out pid)==0||pid==0)return null;
        var h=OpenProcess(0x1000,false,pid); // PROCESS_QUERY_LIMITED_INFORMATION
        if(h==IntPtr.Zero)return null;
        try{
            int size=1024;
            var text=new StringBuilder(size);
            return QueryFullProcessImageName(h,0,text,ref size)?text.ToString():null;
        }finally{CloseHandle(h);}
    }
    static bool SameApp(string a,string b){return String.Equals(a,b,StringComparison.OrdinalIgnoreCase);}
    void LoadAssociations(){
        appConfig=Path.Combine(ProfileRoot,"app-links.json");
        try{
            if(File.Exists(appConfig)){
                var value=json.Deserialize<AppPrefs>(File.ReadAllText(appConfig));
                if(value==null||value.Rules==null||value.Rules.Any(r=>r==null||String.IsNullOrEmpty(r.Tab)||String.IsNullOrEmpty(r.Path)||!Path.IsPathRooted(r.Path)))
                    throw new InvalidDataException();
                associations=value;
            }
            SyncAssociations();
        }catch(Exception){appWarning="无法读取本机关联设置。原文件已保留，请检查 app-links.json。";}
    }
    void StoreAssociations(AppPrefs next){
        Directory.CreateDirectory(Path.GetDirectoryName(appConfig));
        string stage=appConfig+".tmp";
        File.WriteAllText(stage,json.Serialize(next));
        if(File.Exists(appConfig))File.Replace(stage,appConfig,null);else File.Move(stage,appConfig);
        associations=next;appWarning=null;SyncAssociations();
    }
    AppPrefs WithAssociation(string exe,Sheet sheet){
        var next=new AppPrefs{Enabled=sheet!=null||associations.Enabled};
        next.Rules.AddRange(associations.Rules.Where(r=>!SameApp(exe,r.Path)));
        if(sheet!=null)next.Rules.Add(new AppRule{Path=exe,Tab=sheet.Id});
        return next;
    }
    void DismissHint(){
        if(hintWindow!=null){var w=hintWindow;hintWindow=null;w.Close();}
    }
    void StopAssociations(){
        if(foregroundHook!=IntPtr.Zero){UnhookWinEvent(foregroundHook);foregroundHook=IntPtr.Zero;}
        lastApp=null;DismissHint();
    }
    void SyncAssociations(){
        StopAssociations();
        if(testing||quitting||!associations.Enabled||!associations.Rules.Any(r=>data.Tabs.Any(t=>t.Id==r.Tab)))return;
        InstallForegroundListener();
    }
    void InstallForegroundListener(){
        if(foregroundHandler==null)foregroundHandler=ForegroundChanged;
        // EVENT_SYSTEM_FOREGROUND only, delivered out of process. No timer or keyboard hook.
        foregroundHook=SetWinEventHook(3,3,IntPtr.Zero,foregroundHandler,0,0,2);
        if(foregroundHook==IntPtr.Zero)appWarning="Windows 未启用应用切换通知，请重新开启关联提示。";
    }
    void ForegroundChanged(IntPtr hook,uint type,IntPtr window,int obj,int child,uint thread,uint time){
        if(testing||foregroundQueued||hook!=foregroundHook||quitting||dot.Dispatcher.HasShutdownStarted)return;
        foregroundQueued=true;
        dot.Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(delegate{
            foregroundQueued=false;
            if(quitting||foregroundHook==IntPtr.Zero)return;
            OnActiveApp(AppIdentity(GetForegroundWindow()));
        }));
    }
    void OnActiveApp(string exe){
        if(!associations.Enabled||SameApp(exe,lastApp))return;
        lastApp=null;DismissHint();
        if(String.IsNullOrEmpty(exe)||dialog||pressed||sorting!=null||resizingMemo||edges!=0)return;
        var rule=associations.Rules.FirstOrDefault(r=>SameApp(r.Path,exe));
        if(rule==null)return;
        var tab=data.Tabs.FirstOrDefault(t=>t.Id==rule.Tab);
        if(tab!=null){lastApp=exe;ShowHint(tab,Path.GetFileNameWithoutExtension(exe));}
    }
    void ShowHint(Sheet tab,string name){
        DismissHint();
        var w=ToolWindow("DayN1b · 关联备忘",312);
        hintWindow=w;w.ShowActivated=false;
        var body=Body(w);
        var tag=Caption(name+"   ·   关联备忘",12,Accent,true);
        tag.TextTrimming=TextTrimming.CharacterEllipsis;
        body.Children.Add(tag);
        var heading=Caption(String.IsNullOrWhiteSpace(tab.Title)?"未命名清单":tab.Title,17,Ink,true);
        heading.Margin=new Thickness(0,5,0,7);heading.TextTrimming=TextTrimming.CharacterEllipsis;
        body.Children.Add(heading);
        Primary(body,"查看备忘",delegate{w.Close();JumpTo(tab,null);});
        var timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(9)};
        timer.Tick+=delegate{if(!w.IsMouseOver)w.Close();};
        w.Closed+=delegate{timer.Stop();if(hintWindow==w)hintWindow=null;};
        w.Show();w.UpdateLayout();
        var a=Area();w.Left=a.Right-w.ActualWidth-12;
        w.Top=alerts!=null?a.Top+12:a.Bottom-w.ActualHeight-12;
        timer.Start();
    }
    void OpenAssociations(){
        DismissHint();
        Popup("DayN1b · 应用关联备忘",delegate(Window w,StackPanel body){
            Sheet selected=Current;
            Action render=null;
            render=delegate{
                body.Children.Clear();
                Header(body,"应用关联备忘");
                body.Children.Add(Wrap("切换到指定程序时，短暂显示清单名称。点击提示才打开备忘，不会自动切页。"));
                if(appWarning!=null){var warning=Wrap(appWarning);warning.Foreground=Danger;body.Children.Add(warning);}
                if(associations.Rules.Count>0){
                    Toggle(body,"启用应用切换提示",associations.Enabled,delegate(bool value){
                        Guard(w,()=>StoreAssociations(new AppPrefs{Enabled=value,Rules=associations.Rules}));render();
                    });
                }
                body.Children.Add(Label("要打开的清单",12));
                var groups=new ComboBox{Height=34,Margin=new Thickness(0,5,0,6),VerticalContentAlignment=VerticalAlignment.Center,
                    ItemsSource=data.Tabs.Select((t,i)=>(i+1)+"   "+t.Title).ToArray(),SelectedIndex=data.Tabs.IndexOf(selected)};
                StyleSelector(groups);
                groups.SelectionChanged+=delegate{if(groups.SelectedIndex>=0)selected=data.Tabs[groups.SelectedIndex];};
                body.Children.Add(groups);
                Primary(body,"＋  选择应用并关联",delegate{
                    var picker=new Microsoft.Win32.OpenFileDialog{Title="选择应用程序或快捷方式",Filter="应用程序或快捷方式|*.exe;*.lnk",DereferenceLinks=true,CheckFileExists=true};
                    if(picker.ShowDialog(w)!=true)return;
                    Guard(w,delegate{
                        string path=Path.GetFullPath(picker.FileName);
                        if(!String.Equals(Path.GetExtension(path),".exe",StringComparison.OrdinalIgnoreCase)||SameApp(path,typeof(DayN1b).Assembly.Location))
                            throw new IOException("请选择其他应用的 .exe 文件。");
                        Changed();SaveNow();StoreAssociations(WithAssociation(path,selected));
                    });render();
                });
                body.Children.Add(Wrap("同一应用重新关联会替换原清单。关联只在本机保存，不随清单导出。仅匹配前台程序路径，不读取窗口标题或文档。"));
                foreach(var value in associations.Rules){
                    var rule=value;
                    var tab=data.Tabs.FirstOrDefault(t=>t.Id==rule.Tab);
                    var labels=new StackPanel();
                    var name=Caption(Path.GetFileName(rule.Path),14,Ink,true);name.ToolTip=rule.Path;
                    name.TextTrimming=TextTrimming.CharacterEllipsis;labels.Children.Add(name);
                    var target=Caption(tab==null?"清单不可用 · 已暂停":tab.Title,12,tab==null?Danger:Accent);
                    target.TextTrimming=TextTrimming.CharacterEllipsis;labels.Children.Add(target);
                    var clear=Btn("解除","取消此关联",delegate{Guard(w,()=>StoreAssociations(WithAssociation(rule.Path,null)));render();});
                    var card=Box(Line(labels,clear),Mist,9,9);card.Margin=new Thickness(0,3,0,3);body.Children.Add(card);
                }
            };
            render();
        });
    }
}
