using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Windows;

partial class DayN1b {
    static string ThemeFolder {get{return Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"theme");}}
    sealed class ThemeEntry {
        public string Text;
        public Skin Option;
        public long PictureTime,PictureLength,MemoTime,MemoLength;
        public bool SameSource(ThemeEntry other){
            return Text==other.Text&&PictureTime==other.PictureTime&&PictureLength==other.PictureLength&&
                MemoTime==other.MemoTime&&MemoLength==other.MemoLength;
        }
    }
    static Dictionary<string,ThemeEntry> catalog=new Dictionary<string,ThemeEntry>(StringComparer.OrdinalIgnoreCase);
    static ThemeEntry ThemeSource(string file){
        var info=new FileInfo(file);
        if(info.Length>16384 || (info.Attributes & FileAttributes.ReparsePoint)!=0)return null;
        var entry=new ThemeEntry{Text=File.ReadAllText(file,Encoding.UTF8)};
        var png=new FileInfo(Path.ChangeExtension(file,".png"));
        if(png.Exists&&(png.Attributes&FileAttributes.ReparsePoint)==0){
            entry.PictureTime=png.LastWriteTimeUtc.Ticks;
            entry.PictureLength=png.Length;
            var memo=new FileInfo(Path.ChangeExtension(file,null)+"-memo.png");
            if(memo.Exists&&(memo.Attributes&FileAttributes.ReparsePoint)==0){
                entry.MemoTime=memo.LastWriteTimeUtc.Ticks;
                entry.MemoLength=memo.Length;
            }
        }
        return entry;
    }
    static Skin LoadTheme(string file){
        var source=ThemeSource(file);
        if(source==null)return null;
        var result=ParseTheme(file,source.Text);
        if(result!=null)result.LoadArt();
        return result;
    }
    static Skin ParseTheme(string file,string text){
        var reader=new JavaScriptSerializer{MaxJsonLength=16384,RecursionLimit=3};
        var fields=reader.DeserializeObject(text) as Dictionary<string,object>;
        if(fields==null)return null;
        Func<string,string> field=k=>fields.ContainsKey(k)?fields[k] as string:null;
        var id=field("id");var name=field("name");
        if(id==null||!Regex.IsMatch(id,@"\A[a-z0-9_-]{1,48}\z")||
           String.IsNullOrWhiteSpace(name)||name.Length>24||name.Any(Char.IsControl))return null;
        if(!fields.ContainsKey("radius")||!(fields["radius"] is int))return null;
        int radius=(int)fields["radius"];
        if(radius<0||radius>32)return null;
        var mark=field("mark");
        if(mark!=null && (mark.Length>2048||!Regex.IsMatch(mark,@"\A[MmLlHhVvCcSsQqTtAaZz0-9., \-]+\z")))return null;
        var colors="paper ink muted toolbar memo border accent buttonText rim ballStart ballEnd edgeStart edgeEnd".Split(' ').Select(field).ToArray();
        if(colors.Any(c=>c==null||!Regex.IsMatch(c,@"\A[0-9a-fA-F]{6}\z")))return null;
        var result=new Skin(id,name,radius,String.Join(" ",colors,0,6),String.Join(" ",colors,6,3),String.Join(" ",colors,9,4),mark);
        object radiusValue;
        if(fields.TryGetValue("buttonRadius",out radiusValue)&&radiusValue is int)
            result.ButtonRadius=Math.Max(0,Math.Min(32,(int)radiusValue));
        if(result.Mark!=null && !new Rect(0,0,80,80).Contains(result.Mark.Bounds))return null;
        if(fields.ContainsKey("illustration") && true.Equals(fields["illustration"])){
            bool sun=field("motif")=="sun";
            result.Animation=field("animation");
            result.DeferArt(delegate{LoadPictures(result,file,sun);});
        }
        return result;
    }
    static void LoadPictures(Skin result,string file,bool sun){
        result.SetArt(ReadSticker(file),sun);
        if(SoloRig.Active(result)){
            var memo=ReadSticker(Path.ChangeExtension(file,null)+"-memo.png",true);
            if(memo!=null){
                result.MemoInk=new System.Windows.Media.ImageBrush(memo){
                    ViewportUnits=System.Windows.Media.BrushMappingMode.Absolute,
                    Viewport=new Rect(0,0,2295,990),Stretch=System.Windows.Media.Stretch.Fill};
                result.MemoInk.Freeze();
            }
        }
    }
    static Skin[] ReadThemes(string folder){
        var updated=new Dictionary<string,ThemeEntry>(StringComparer.OrdinalIgnoreCase);
        var options=new List<Skin>{Classic};
        var ids=new HashSet<string>(StringComparer.OrdinalIgnoreCase){Classic.Id};
        string[] paths;
        try {paths=Directory.GetFiles(folder,"*.json",SearchOption.TopDirectoryOnly);}
        catch(IOException){return options.ToArray();}
        catch(UnauthorizedAccessException){return options.ToArray();}
        Array.Sort(paths,StringComparer.OrdinalIgnoreCase);
        foreach(var path in paths){
            try {
                var next=ThemeSource(path);
                if(next==null)continue;
                ThemeEntry old;
                var option=catalog.TryGetValue(path,out old)&&old.SameSource(next)&&!old.Option.RetryArt
                    ?old.Option:ParseTheme(path,next.Text);
                if(option!=null&&ids.Add(option.Id)){
                    options.Add(option);next.Option=option;updated[path]=next;
                }
            } catch(Exception e){
                // A damaged optional file must not prevent the other themes from loading.
                if(e is OutOfMemoryException)throw;
                System.Diagnostics.Debug.WriteLine(e.Message);
            }
        }
        catalog=updated;
        return options.ToArray();
    }
    void RefreshThemes(){
        Skins=ReadThemes(ThemeFolder);
        var selected=FindSkin(data.Theme);
        if(selected!=skin)PaintSkin(selected);
    }
    void OpenThemeFolder(Window owner){
        try{
            Directory.CreateDirectory(ThemeFolder);
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(ThemeFolder){UseShellExecute=true});
        }catch(Exception e){MessageBox.Show(owner,e.Message,"无法打开皮肤文件夹");}
    }
    static string SaveLink(string desktop){
        var exe=typeof(DayN1b).Assembly.Location;
        var location=Path.Combine(desktop,"DayN1b.lnk");
        dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell",true));
        if(File.Exists(location)){
            dynamic existing=shell.CreateShortcut(location);
            if(String.Equals((string)existing.TargetPath,exe,StringComparison.OrdinalIgnoreCase)
                && String.IsNullOrEmpty((string)existing.Arguments))return "桌面已经有当前版本的快捷方式。";
            throw new IOException("桌面已有其他同名快捷方式，请先把它改名。");
        }
        dynamic link=shell.CreateShortcut(location);
        link.TargetPath=exe;
        link.WorkingDirectory=Path.GetDirectoryName(exe);
        link.Description="DayN1b 桌面清单";
        link.Save();
        if(!File.Exists(location))throw new IOException("未能在桌面创建快捷方式。");
        return "已在桌面创建 DayN1b 快捷方式。";
    }
    static void CreateDesktopLink(Window owner){
        try{
            var path=Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            if(String.IsNullOrEmpty(path))throw new IOException("找不到桌面文件夹。");
            MessageBox.Show(owner,SaveLink(path),"DayN1b");
        }catch(Exception e){MessageBox.Show(owner,e.Message,"创建快捷方式失败");}
    }
}
