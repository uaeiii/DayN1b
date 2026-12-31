using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

partial class DayN1b {
    // Stable IDs are persisted. Names, ordering and presentation may change independently.
    sealed class Skin {
        public readonly string Id,Name;
        public readonly int Radius;
        public int ButtonRadius=8;
        public readonly SolidColorBrush Paper,Ink,Muted,Accent,OnAccent,Mist,Memo,Line,Rim;
        public readonly Color Start,End,StripA,StripB;
        public LinearGradientBrush Orb;
        public readonly Geometry Mark;
        public readonly bool Dark;
        System.Windows.Media.Imaging.BitmapSource picture;
        Action pendingArt;
        public bool RetryArt;
        public void DeferArt(Action read){pendingArt=read;}
        public void LoadArt(){
            if(pendingArt==null)return;
            var read=pendingArt;pendingArt=null;read();
            RetryArt=picture==null||(Animation=="solo"&&MemoInk==null);
        }
        public System.Windows.Media.Imaging.BitmapSource Art {get{LoadArt();return picture;}}
        public ImageBrush MemoInk;
        public System.Collections.Generic.Dictionary<Geometry,DrawingGroup> Parts;
        public ImageBrush[] PairInk;
        public string Animation;
        public bool Sun;
        public void SetArt(System.Windows.Media.Imaging.BitmapSource art,bool sun){
            picture=art;Sun=sun;
            PairInk=Animation=="duo"&&art!=null?DuoRig.Textures(art):null;
            if(Art==null)return;
            Parts=null;
            Orb=sun?new LinearGradientBrush(Parse("FFF4AE"),Parse("FFBD2F"),75):
                new LinearGradientBrush(Parse("4685F7"),Parse("123797"),75);
            Orb.Freeze();
        }
        public Skin(string id,string name,int radius,string surface,string primary,string gradient,string mark){
            Id=id;Name=name;Radius=radius;
            var bg=surface.Split(' ');
            Paper=Paint(bg[0]);Ink=Paint(bg[1]);Muted=Paint(bg[2]);Mist=Paint(bg[3]);Memo=Paint(bg[4]);Line=Paint(bg[5]);
            Dark=Paper.Color.G<128;
            var action=primary.Split(' ');
            Accent=Paint(action[0]);OnAccent=Paint(action[1]);Rim=Paint(action[2]);
            var colors=gradient.Split(' ');
            Start=Parse(colors[0]);End=Parse(colors[1]);
            StripA=Parse(colors[2]);StripB=Parse(colors[3]);
            Orb=new LinearGradientBrush(Start,End,60);Orb.Freeze();
            if(mark!=null){Mark=Geometry.Parse(mark);Mark.Freeze();}
        }
        static Color Parse(string hex){return (Color)ColorConverter.ConvertFromString("#"+hex);}
        static SolidColorBrush Paint(string hex){
            var b=new SolidColorBrush(Parse(hex));b.Freeze();return b;
        }
        // Original vector details in the clock's 80 x 80 design space.
        public void Decorate(DrawingContext dc,Point center){
            if(Mark==null)return;
            dc.PushTransform(new TranslateTransform(center.X-40,center.Y-40));
            dc.PushOpacity(.75);
            dc.DrawGeometry(Rim,null,Mark);
            dc.Pop();dc.Pop();
        }
    }
    static readonly Skin Classic=new Skin("classic","经典青绿",18,"FFFFFF 192D36 667B84 EDF4F4 F5F8F8 CADADA","007D71 FFFFFF FFFFFF","13A693 005260 83DAFF 278CF2",null);
    static Skin[] Skins=new[]{Classic};
    static Skin FindSkin(string id){return Skins.FirstOrDefault(s=>s.Id==id)??Skins[0];}
    // One shared brush per role. Updating the color keeps editors, scroll position and bindings alive.
    static readonly SolidColorBrush Ink=new SolidColorBrush(),Muted=new SolidColorBrush(),Accent=new SolidColorBrush(),
        OnAccent=new SolidColorBrush(),Mist=new SolidColorBrush(),Paper=new SolidColorBrush(),Memo=new SolidColorBrush(),
        Outline=new SolidColorBrush(),Danger=new SolidColorBrush();
    Skin skin;
    void PaintSkin(Skin value){
        value.LoadArt();skin=value;
        Ink.Color=skin.Ink.Color;Muted.Color=skin.Muted.Color;Accent.Color=skin.Accent.Color;
        Paper.Color=skin.Paper.Color;OnAccent.Color=skin.OnAccent.Color;
        Memo.Color=skin.Memo.Color;Mist.Color=skin.Mist.Color;Outline.Color=skin.Line.Color;
        Danger.Color=skin.Dark?Colors.LightSalmon:Colors.Firebrick;
        panel.Resources["CardRadius"]=new CornerRadius(skin.Radius);
        panel.Resources["FieldRadius"]=new CornerRadius(Math.Min(10,skin.Radius));
        panel.Resources["TabRadius"]=new CornerRadius(Math.Min(7,skin.Radius));
        Application.Current.Resources["ButtonRadius"]=new CornerRadius(skin.ButtonRadius);
        var palette=Application.Current.Resources;
        palette["SwitchTrack"]=skin.Dark?Brushes.DimGray:Brushes.Silver;
        palette["Accent"]=skin.Accent;palette["OnAccent"]=skin.OnAccent;
        palette["Muted"]=skin.Muted;palette["Ink"]=skin.Ink;
        palette["Paper"]=skin.Paper;palette["Outline"]=skin.Line;palette["Mist"]=skin.Mist;
        face.SetStyle(skin);face.EnableLife(data.PetMotion);
        ApplyArtwork();
        if(ball!=null){ball.Background=skin.Orb;ball.BorderBrush=skin.Rim;}
    }
    bool ApplySkin(Skin value){
        if(value==skin && data.Theme==value.Id)return true;

        var oldId=data.Theme;
        data.Theme=value.Id;
        Changed();Flush();
        if(dirty){data.Theme=oldId;return false;}
        PaintSkin(value);
        return true;
    }
}
