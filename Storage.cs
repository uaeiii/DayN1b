using System;
using System.IO;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Windows.Threading;
using System.Web.Script.Serialization;

public class Todo {
    public string Text = "";
    public bool Done;
}
public class Sheet {
    public string Title = "我的清单", Note = "", Draft = "";
    public ObservableCollection<Todo> Items = new ObservableCollection<Todo>();
}
public class Data {
    public List<Sheet> Tabs = new List<Sheet>{new Sheet()};
    public int Index;
    public string Theme="classic";
    public double X, Y;
    public bool Placed;
    public bool Pin=true, Magnet=true, Fold=true;
    public double Width=380, Height=446;
    public int Mods=3, KeyCode=32;
}

partial class DayN1b {
    Data data;
    Sheet Current { get {return data.Tabs[data.Index];} }
    string file;
    JavaScriptSerializer json=new JavaScriptSerializer{MaxJsonLength=int.MaxValue};
    static readonly TimeSpan SaveDelay=TimeSpan.FromMilliseconds(300);
    readonly DispatcherTimer save=new DispatcherTimer{Interval=SaveDelay};
    void Changed() {
        if(loading)return;
        dirty=true;save.Stop();save.Start();
    }
    void Flush() {
        save.Stop();
        if(!dirty)return;
        try {
            File.WriteAllText(file+".tmp",json.Serialize(data));
            if(File.Exists(file))File.Replace(file+".tmp",file,file+".bak");
            else File.Move(file+".tmp",file);
            dirty=false;
            save.Interval=SaveDelay;
            if(status.ToolTip!=null){
                status.ToolTip=null;
                if(list!=null)Count();
            }
        } catch(Exception e) {status.Text="保存失败";status.ToolTip=e.Message;save.Interval=TimeSpan.FromSeconds(5);save.Start();}
    }
    static string DataPath(string root){
        var dir=Path.Combine(root,"DayN1b");
        Directory.CreateDirectory(dir);
        var dest=Path.Combine(dir,"lists.json");
        var old=Path.Combine(root,"DeskDot","lists.json");
        if(!File.Exists(dest) && File.Exists(old)){
            var temp=Path.Combine(dir,Guid.NewGuid().ToString("N")+".tmp");
            File.Copy(old,temp);
            File.Move(temp,dest);
        }
        return dest;
    }
}
