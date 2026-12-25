using System;
using System.IO;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Windows.Threading;
using System.Web.Script.Serialization;

public class Todo {
    public string Text = "";
    public bool Done;
    public string Link="";
    // Local wall time for alarms, UTC for retention.
    public long Due, Snooze, BeforeDone;
    public int Repeat, Interval=1, MonthDay;
    public bool Notified;
}
public class Deleted {
    public long At;
    public int Position;
    public string Parent, Placeholder;
    public Sheet Page;
    public Todo Item;
}
public class Sheet {
    public string Id=Guid.NewGuid().ToString("N");
    public string Title = "我的清单", Note = "", Draft = "";
    public double MemoHeight=66;
    public ObservableCollection<Todo> Items = new ObservableCollection<Todo>();
}
public class Data {
    public List<Sheet> Tabs = new List<Sheet>{new Sheet()};
    public int Index;
    public string Theme="classic";
    public double X, Y;
    public bool Placed;
    public bool Pin=true, Magnet=true, Fold=true;
    public bool PetMotion=true;
    public bool Ring=true, RingAll, DoneLast;
    public int Size=80, FocusMinutes=25, BreakMinutes=5;
    public string Scratch="";
    public long ScratchUntil;
    public List<Deleted> Trash=new List<Deleted>();
    public double Width=380, Height=446;
    public int Mods=3, KeyCode=32;
}

partial class DayN1b {
    Data data;
    Sheet Current { get {return data.Tabs[data.Index];} }
    string file;
    // Keep the same field names. Older builds already initialize absent optional fields.
    // A sparse row avoids creating nine unused values for every ordinary task.
    sealed class TaskJson : JavaScriptConverter {
        static readonly Type[] types={typeof(Todo)};
        public override IEnumerable<Type> SupportedTypes {get{return types;}}
        public override IDictionary<string,object> Serialize(object value,JavaScriptSerializer serializer){
            var t=(Todo)value;
            var row=new Dictionary<string,object>(t.Due!=0?11:3){{"Text",t.Text},{"Done",t.Done}};
            if(t.Link!="")row["Link"]=t.Link;
            if(t.Due!=0)row["Due"]=t.Due;
            if(t.Snooze!=0)row["Snooze"]=t.Snooze;
            if(t.BeforeDone!=0)row["BeforeDone"]=t.BeforeDone;
            if(t.Repeat!=0)row["Repeat"]=t.Repeat;
            if(t.Interval!=1)row["Interval"]=t.Interval;
            if(t.MonthDay!=0)row["MonthDay"]=t.MonthDay;
            if(t.Notified)row["Notified"]=true;
            return row;
        }
        public override object Deserialize(IDictionary<string,object> row,Type type,JavaScriptSerializer serializer){
            object v;
            var t=new Todo();
            if(row.TryGetValue("Text",out v))t.Text=(string)v;
            if(row.TryGetValue("Done",out v))t.Done=(bool)v;
            if(row.TryGetValue("Link",out v))t.Link=(string)v;
            if(row.TryGetValue("Due",out v))t.Due=Convert.ToInt64(v);
            if(row.TryGetValue("Snooze",out v))t.Snooze=Convert.ToInt64(v);
            if(row.TryGetValue("BeforeDone",out v))t.BeforeDone=Convert.ToInt64(v);
            if(row.TryGetValue("Repeat",out v))t.Repeat=Convert.ToInt32(v);
            if(row.TryGetValue("Interval",out v))t.Interval=Convert.ToInt32(v);
            if(row.TryGetValue("MonthDay",out v))t.MonthDay=Convert.ToInt32(v);
            if(row.TryGetValue("Notified",out v))t.Notified=(bool)v;
            return t;
        }
    }
    static JavaScriptSerializer DataCodec(){
        var codec=new JavaScriptSerializer{MaxJsonLength=int.MaxValue};
        codec.RegisterConverters(new JavaScriptConverter[]{new TaskJson()});return codec;
    }
    readonly JavaScriptSerializer json=DataCodec();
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
            Persist(file,json.Serialize(data));
            DailyBackup();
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
