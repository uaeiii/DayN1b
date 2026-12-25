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
    static readonly string BaseDir=AppDomain.CurrentDomain.BaseDirectory;
    static string Flag {get{return Path.Combine(BaseDir,"portable.flag");}}
    static string LiveFile(bool portable){
        if(portable)return Path.Combine(BaseDir,"data","lists.json");
        return DataPath(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));
    }
    // An installation remembers an explicit switch back to the user profile.
    // Rename one small marker instead of rewriting either copy of the lists.
    static string LocalFlag(string flag){return Path.Combine(Path.GetDirectoryName(flag),"profile.flag");}
    static void StoreMode(string flag,bool portable){
        var local=LocalFlag(flag);
        string chosen=portable?flag:local,other=portable?local:flag;
        if(File.Exists(chosen)){
            if(File.Exists(other))File.Delete(other);
        }else if(File.Exists(other))File.Move(other,chosen);
        else File.WriteAllText(chosen,"DayN1b");
    }
    static bool ChoosePortable(string flag,string target,string profile){
        if(File.Exists(flag))return true;
        if(File.Exists(LocalFlag(flag)))return false;
        // A copied portable directory wins. Never replace an existing portable database on launch.
        Directory.CreateDirectory(Path.GetDirectoryName(target));
        if(!File.Exists(target)&&File.Exists(profile)){
            var temp=target+"."+Guid.NewGuid().ToString("N")+".tmp";
            try{File.Copy(profile,temp);File.Move(temp,target);}
            finally{if(File.Exists(temp))File.Delete(temp);}
        }
        StoreMode(flag,true);return true;
    }
    static string ProfileRoot {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DayN1b");}}
    void OpenStorage(){
        var target=LiveFile(true);
        try{
            var profile=Path.Combine(ProfileRoot,"lists.json");
            if(!File.Exists(Flag)&&!File.Exists(LocalFlag(Flag))&&!File.Exists(target)&&!File.Exists(profile))
                profile=Path.Combine(Path.GetDirectoryName(ProfileRoot),"DeskDot","lists.json");
            isPortable=ChoosePortable(Flag,target,profile);
        }catch(Exception ex){
            if(!(ex is UnauthorizedAccessException||ex is IOException))throw;
            if(File.Exists(target))throw new IOException("便携数据目录不可写，请把整个文件夹移到可写位置。",ex);
            isPortable=false;
            MessageBox.Show("程序目录不可写，已改用当前 Windows 用户的数据目录。\n"+ex.Message,"DayN1b");
        }
        Init(isPortable?target:LiveFile(false));DailyBackup();
    }
    // Startup is per Windows user, independent of exported or copied lists.
    // A shortcut removed outside the app is also respected after the first run.
    static void DefaultStartup(string marker,Func<string> getPath){
        if(File.Exists(marker))return;
        var path=getPath();
        Directory.CreateDirectory(Path.GetDirectoryName(marker));
        if(!File.Exists(path))Startup(path,true);
        File.WriteAllText(marker,"DayN1b");
    }
    static void ConfigureStartup(){
        try{DefaultStartup(Path.Combine(ProfileRoot,"startup.initialized"),StartupPath);}
        catch(Exception ex){MessageBox.Show("未能启用开机自启动，可在设置里重试。\n"+ex.Message,"DayN1b");}
    }
    bool isPortable,testing;
    string BackupDir {get{return Path.Combine(Path.GetDirectoryName(file),"backup");}}
    DateTime backed;
    string backupWarning;
    static void Persist(string path,string contents){
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        string stage=path+".tmp";
        File.WriteAllText(stage,contents);
        if(File.Exists(path))File.Replace(stage,path,path+".bak");
        else File.Move(stage,path);
    }
    static void CheckTodo(Todo x){
        if(x==null||x.Text==null||x.Repeat<0||x.Repeat>3||x.Interval<1||x.Interval>365||
           x.BeforeDone<0||x.BeforeDone>DateTime.MaxValue.Ticks||x.MonthDay<0||x.MonthDay>31||x.Due<0||x.Due>DateTime.MaxValue.Ticks||
           x.Snooze<0||x.Snooze>DateTime.MaxValue.Ticks||x.Repeat>0&&x.Due==0)
            throw new InvalidDataException("待办数据或提醒时间无效。");
    }
    static void ValidateSheet(Sheet tab,HashSet<string> ids){
        if(tab==null||!(tab.MemoHeight>=MinMemo&&tab.MemoHeight<=100000)||tab.Items==null||tab.Title==null||tab.Note==null||tab.Draft==null||
            String.IsNullOrWhiteSpace(tab.Id)||!ids.Add(tab.Id))throw new InvalidDataException("清单格式无效或编号重复。");
        foreach(var x in tab.Items)CheckTodo(x);
    }
    Data ReadData(string path){
        string raw=File.ReadAllText(path);
        var map=json.DeserializeObject(raw) as Dictionary<string,object>;
        if(map==null||!map.ContainsKey("Tabs")||!(map["Tabs"] is object[])||((object[])map["Tabs"]).Any(e=>!(e is Dictionary<string,object>)||!((Dictionary<string,object>)e).ContainsKey("Items")))throw new InvalidDataException("请选择 DayN1b 导出的 JSON 数据文件。");
        var d=json.ConvertToType<Data>(map);
        if(d==null||d.Tabs==null||d.Tabs.Count==0||d.Trash==null||d.Index<0||d.Index>=d.Tabs.Count||
            d.Size<56||d.Size>144||d.Mods<0||d.Mods>7||d.KeyCode<1||d.KeyCode>254||
            d.FocusMinutes<1||d.FocusMinutes>180||d.BreakMinutes<1||d.BreakMinutes>60||
            !(Math.Abs(d.X)<1000000&&Math.Abs(d.Y)<1000000&&d.Width>=300&&d.Height>=350&&d.Width<100000&&d.Height<100000))
            throw new InvalidDataException("清单或设置数据不完整。");
        var ids=new HashSet<string>();
        foreach(var tab in d.Tabs)ValidateSheet(tab,ids);
        foreach(var r in d.Trash){
            if(r==null||(r.Page==null)==(r.Item==null)||r.At<0||r.At>DateTime.MaxValue.Ticks||r.Position<0)
                throw new InvalidDataException("回收站数据无效。");
            if(r.Page!=null)ValidateSheet(r.Page,ids);else CheckTodo(r.Item);
        }
        return d;
    }
    void DailyBackup(){
        if(testing||backed==DateTime.Today||!File.Exists(file))return;
        try{
            WriteSnapshot(BackupDir,file,DateTime.Today);
            backed=DateTime.Today;backupWarning=null;
        }catch(Exception ex){backupWarning=ex.Message;}
    }
    static void WriteSnapshot(string root,string source,DateTime date){
        Directory.CreateDirectory(root);
        string name=Path.Combine(root,"daily-"+date.ToString("yyyyMMdd",CultureInfo.InvariantCulture)+".json");
        if(!File.Exists(name))File.Copy(source,name);
        foreach(string entry in Directory.GetFiles(root,"daily-????????.json")){
            DateTime day;
            if(DateTime.TryParseExact(Path.GetFileNameWithoutExtension(entry).Substring(6),"yyyyMMdd",
                CultureInfo.InvariantCulture,DateTimeStyles.None,out day)&&day<date.Date.AddDays(-6))File.Delete(entry);
        }
    }
    static void Preserve(string path,string reason){
        if(!File.Exists(path))return;
        var dir=Path.Combine(Path.GetDirectoryName(path),"backup");
        Directory.CreateDirectory(dir);
        File.Copy(path,Path.Combine(dir,reason+"-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fffffff")+".json"));
    }
    void SaveNow(){
        if(!dirty&&!File.Exists(file))Changed();
        Flush();
        if(dirty)throw new IOException("当前清单尚未保存，请先检查文件夹权限和磁盘空间。");
    }
    void Migrate(string target,string flag,bool portable){
        SaveNow();
        if(File.Exists(target+".pending"))throw new IOException("目标位置有尚未恢复的清单。请先恢复该位置的内容。");
        Preserve(target,"before-switch");
        Persist(target,Encode(data));
        StoreMode(flag,portable);
        file=target;isPortable=portable;backed=DateTime.MinValue;
        DailyBackup();
    }
    static bool Confirm(Window win,string text){
        return MessageBox.Show(win,text,"DayN1b",MessageBoxButton.OKCancel,MessageBoxImage.Information)==MessageBoxResult.OK;
    }
    static void Guard(Window win,Action f){
        try{f();}catch(Exception ex){MessageBox.Show(win,ex.Message,"DayN1b · 操作未完成");}
    }
    void ExportData(Window win){
        var picker=new Microsoft.Win32.SaveFileDialog{Filter="DayN1b 数据 (*.json)|*.json",FileName="DayN1b-"+DateTime.Today.ToString("yyyyMMdd")+".json"};
        if(picker.ShowDialog(win)!=true)return;
        if(String.Equals(picker.FileName,file,StringComparison.OrdinalIgnoreCase))throw new IOException("请另选导出位置。");
        ExportTo(picker.FileName);
    }
    void ExportTo(string destination){
        SaveNow();File.Copy(file,destination,true);
    }
    void ImportData(Window win,string dir){
        var picker=new Microsoft.Win32.OpenFileDialog{Filter="DayN1b 数据 (*.json;*.bak)|*.json;*.bak"};
        if(dir!=null&&Directory.Exists(dir))picker.InitialDirectory=dir;
        if(picker.ShowDialog(win)!=true)return;
        Data next=ReadData(picker.FileName);
        if(!Confirm(win,"导入 "+next.Tabs.Count+" 张清单和设置，替换当前数据？\n\n当前数据会先备份。正在进行的专注将结束。"))return;
        ImportChecked(next);win.Close();
    }
    void ImportChecked(Data next){
        SaveNow();Preserve(file,"before-import");
        int savedMods=data.Mods,savedKey=data.KeyCode;
        if(!testing&&!Bind(next.Mods,next.KeyCode))throw new IOException("导入的快捷键已被占用，请更改快捷键后重试。");
        try{Persist(file,Encode(next));}
        catch{if(!testing)Bind(savedMods,savedKey);throw;}
        StopFocus();CloseAlerts();
        data=next;dirty=false;save.Stop();undoTimer.Stop();Expire();
        SetFront(data.Pin);PaintSkin(FindSkin(data.Theme));
        SetSize(data.Size,false);
        if(data.Placed){dot.Left=data.X;dot.Top=data.Y;Place(false);}else Reset();
        if(tabs!=null){tabs.Children.Clear();activeHeader=null;Select(Current,false);HideUndo();}
        UpdateDial();SyncAssociations();Schedule();
    }
    static string StartupPath(){
        var dir=Environment.GetFolderPath(Environment.SpecialFolder.Startup);
        if(String.IsNullOrEmpty(dir))throw new IOException("找不到当前用户的启动文件夹。");
        return Path.Combine(dir,"DayN1b.lnk");
    }
    // Use the Windows shortcut automation interface without loading the runtime C# compiler on first use.
    static object ShortcutMember(object obj,string name,System.Reflection.BindingFlags action,params object[] args){
        return obj.GetType().InvokeMember(name,action,null,obj,args,CultureInfo.InvariantCulture);
    }
    static bool ShortcutFile(string path,bool create){
        object shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell",true)),entry=null;
        try{
            entry=ShortcutMember(shell,"CreateShortcut",System.Reflection.BindingFlags.InvokeMethod,path);
            var exe=typeof(DayN1b).Assembly.Location;
            if(create){
                ShortcutMember(entry,"TargetPath",System.Reflection.BindingFlags.SetProperty,exe);
                ShortcutMember(entry,"WorkingDirectory",System.Reflection.BindingFlags.SetProperty,BaseDir);
                ShortcutMember(entry,"Save",System.Reflection.BindingFlags.InvokeMethod);
                return File.Exists(path);
            }
            var target=(string)ShortcutMember(entry,"TargetPath",System.Reflection.BindingFlags.GetProperty);
            var args=(string)ShortcutMember(entry,"Arguments",System.Reflection.BindingFlags.GetProperty);
            return String.Equals(target,exe,StringComparison.OrdinalIgnoreCase)&&String.IsNullOrEmpty(args);
        }finally{
            if(entry!=null)System.Runtime.InteropServices.Marshal.ReleaseComObject(entry);
            System.Runtime.InteropServices.Marshal.ReleaseComObject(shell);
        }
    }
    static bool AutoOn(string path){return File.Exists(path)&&ShortcutFile(path,false);}
    static void Startup(string path,bool enabled){
        if(File.Exists(path)){
            if(!AutoOn(path))throw new IOException("启动文件夹中已有其他版本的 DayN1b 快捷方式，请先在原版中关闭自启动。");
            if(!enabled)File.Delete(path);
            return;
        }
        if(enabled&&(!ShortcutFile(path,true)||!AutoOn(path)))throw new IOException("无法创建启动快捷方式。");
    }
}
