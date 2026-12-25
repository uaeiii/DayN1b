using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Web;

partial class DayN1b {
    // Stream task fields into the shared buffer without allocating a map per row.
    // Non-task settings still use the framework serializer for precision and escaping.
    static readonly FieldInfo[] dataFields=typeof(Data).GetFields();
    static readonly FieldInfo[] sheetFields=typeof(Sheet).GetFields();
    static readonly FieldInfo[] deletedFields=typeof(Deleted).GetFields();
    static void StringValue(StringBuilder b,string value){
        if(value==null){b.Append("null");return;}
        b.Append('"').Append(HttpUtility.JavaScriptStringEncode(value)).Append('"');
    }
    static void WriteTodo(StringBuilder b,Todo t){
        b.Append("{\"Text\":");StringValue(b,t.Text);
        b.Append(t.Done?",\"Done\":true":",\"Done\":false");
        if(t.Link!=""){b.Append(",\"Link\":");StringValue(b,t.Link);}
        if(t.Due!=0)b.Append(",\"Due\":").Append(t.Due.ToString(CultureInfo.InvariantCulture));
        if(t.Snooze!=0)b.Append(",\"Snooze\":").Append(t.Snooze.ToString(CultureInfo.InvariantCulture));
        if(t.BeforeDone!=0)b.Append(",\"BeforeDone\":").Append(t.BeforeDone.ToString(CultureInfo.InvariantCulture));
        if(t.Repeat!=0)b.Append(",\"Repeat\":").Append(t.Repeat.ToString(CultureInfo.InvariantCulture));
        if(t.Interval!=1)b.Append(",\"Interval\":").Append(t.Interval.ToString(CultureInfo.InvariantCulture));
        if(t.MonthDay!=0)b.Append(",\"MonthDay\":").Append(t.MonthDay.ToString(CultureInfo.InvariantCulture));
        if(t.Notified)b.Append(",\"Notified\":true");
        b.Append('}');
    }
    void WriteNode(StringBuilder b,object value){
        if(value is Todo){WriteTodo(b,(Todo)value);return;}
        if(value is IList){
            b.Append('[');bool first=true;
            foreach(object item in (IList)value){
                if(!first)b.Append(',');
                WriteNode(b,item);first=false;
            }
            b.Append(']');return;
        }
        FieldInfo[] fields=value is Data?dataFields:value is Sheet?sheetFields:value is Deleted?deletedFields:null;
        if(fields==null){json.Serialize(value,b);return;}
        b.Append('{');
        for(int i=0;i<fields.Length;i++){
            if(i!=0)b.Append(',');
            b.Append('"').Append(fields[i].Name).Append("\":");
            WriteNode(b,fields[i].GetValue(value));
        }
        b.Append('}');
    }
    string Encode(Data source){
        var b=new StringBuilder(2048);
        WriteNode(b,source);return b.ToString();
    }

    // A recovery file is committed only if the normal exit retries fail.
    // An incomplete .tmp from an interrupted write is never used as input.
    bool recoveryActive;
    Data LoadSnapshot(string path){
        string pending=path+".pending";
        recoveryActive=File.Exists(pending);
        if(recoveryActive && (!File.Exists(path)||File.GetLastWriteTimeUtc(pending)>=File.GetLastWriteTimeUtc(path))){
            var latest=ReadData(pending);
            dirty=true;
            return latest;
        }
        return File.Exists(path)?ReadData(path):new Data();
    }
    void CommitSnapshot(){
        Persist(file,Encode(data));
        if(recoveryActive){
            File.Delete(file+".pending");recoveryActive=false;
        }
    }
    bool SaveBeforeExit(){
        Flush();
        if(!dirty)return true;
        Flush();
        if(!dirty)return true;
        try{
            var pending=file+".pending";
            string contents=Encode(data);
            Persist(pending,contents);
            if(!String.Equals(File.ReadAllText(pending),contents,StringComparison.Ordinal))return false;
            recoveryActive=true;
            return true;
        }catch(Exception ex){status.ToolTip=ex.Message;return false;}
    }
}
