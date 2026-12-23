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
        public readonly SolidColorBrush Paper,Ink,Muted,Accent,OnAccent,Mist,Memo,Line,Rim;
        public readonly Color Start,End,StripA,StripB;
        public readonly LinearGradientBrush Orb;
        public readonly Geometry Mark;
        public readonly bool Dark;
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
    // Surface = card, text, secondary text, toolbar, memo, border.
    // Primary = action, label, clock rim. Gradient = clock pair, edge pair.
    static readonly Skin[] Skins={
        new Skin("classic","经典青绿",18,"FFFFFF 192D36 667B84 EDF4F4 F5F8F8 CADADA","007D71 FFFFFF FFFFFF","13A693 005260 83DAFF 278CF2",null),
        new Skin("mono","极简黑白",4,"FFFFFF 18181A 58585D EFEFF0 F7F7F7 CACACD","202024 FFFFFF FFFFFF","3B3B40 080809 D5D5DC 444449",
            "M33,14 H47 V15 H33 Z M33,65 H47 V66 H33 Z"),
        new Skin("sky","晴空蓝",20,"F9FCFF 132F4A 486782 E0EFFF EDF6FF BBD7F0","1465BE FFFFFF E3F6FF","3087CA 163A99 8FEAFF 2175FA",
            "M25,17 Q25,14 30,14 Q33,7 39,13 Q44,12 45,17Z M44,67 Q44,63 48,63 Q51,57 55,62 Q59,62 59,67Z"),
        new Skin("leaf","抹茶绿",22,"FAFCF4 233C2B 536951 E5EEDA EDF4E3 C4D6BA","396F40 FFFFFF E8FBC7","6C953F 164A37 C6E88B 398960",
            "M39,19 Q29,19 28,10 Q39,10 39,19 M40,19 Q40,9 52,9 Q51,18 40,19 M32,65 Q39,60 48,65 Q40,68 32,65"),
        new Skin("kraft","复古牛皮纸",6,"FFF5DE 473321 785F43 F3E2BE F9EBCB D5B886","8C4926 FFFFFF FFE5AF","A36B3A 502A1C F4CE84 A2582D",
            "M26,15 H37 V16 H26 Z M43,15 H54 V16 H43 Z M40,12 L43,15 L40,18 L37,15 Z M26,64 H54 V65 H26 Z"),
        new Skin("sakura","樱花粉",24,"FFFAFC 482439 89526B FBE3EB FFF0F5 EDC1D2","AB345E FFFFFF FFE5F1","CF5883 852352 FFBFD9 D4427D",
            "M40,18 Q31,17 32,10 Q39,9 40,18 M41,18 Q40,9 47,9 Q48,15 41,18 M43,18 Q49,12 54,16 Q52,20 43,18 M28,62 Q35,60 37,68 Q30,70 28,62"),
        new Skin("dusk","落日橘",16,"FFFCF6 462D22 815A48 FCE7D2 FFF3E5 EAC5A3","B13D16 FFFFFF FFE3B3","DD6222 9E2643 FFC957 F35C45",
            "M33,18 A7,7 0 0 1 47,18 Z M28,19 H52 V20 H28 Z M23,63 Q30,60 40,63 T57,63 Q50,68 40,65 T23,63"),
        new Skin("lilac","柔雾紫",24,"FCFAFF 33254B 6B5683 EDE6FD F5F0FF D7C9EE","7142B8 FFFFFF EEE4FF","9168D7 44338F E0BAFF 8969F7",
            "M39,6 Q39,14 47,14 Q39,14 39,21 Q39,14 31,14 Q39,14 39,6 M51,10 L54,14 L51,18 L48,14 Z M40,60 L44,65 L40,70 L36,65 Z"),
        new Skin("graphite","石墨黑",10,"222327 F4F5F8 B2B6BF 36383E 2D2F34 4B4D53","E4E7EC 1E2024 D5D9E2","42464F 111216 BAC4D3 586272",
            "M32,12 H34 V17 H32 Z M39,9 H41 V17 H39 Z M46,12 H48 V17 H46 Z M33,65 H47 V66 H33 Z"),
        new Skin("night","午夜星空",18,"151F39 F1F5FF A9BBE1 263554 1D2A47 3E5277","FFCF79 342414 FFE2A3","394B95 10162F FFD787 7992FF",
            "M39,7 A7,7 0 1 0 47,16 A8,8 0 0 1 39,7 M25,13 L27,16 L25,19 L23,16 Z M53,11 L55,14 L53,17 L51,14 Z M36,62 L38,65 L36,68 L34,65 Z M48,60 L51,64 L48,68 L45,64 Z"),
        new Skin("neon","像素霓虹",3,"161525 F3EFFF B7B3D7 30284C 221E39 645791","52F9D4 0F2024 5BFFE5","743CA8 10244E F757DD 4CF7E2",
            "M28,14 H33 V19 H28 Z M34,9 H39 V14 H34 Z M41,9 H46 V14 H41 Z M47,14 H52 V19 H47 Z M28,62 H33 V67 H28 Z M35,62 H45 V67 H35 Z M47,62 H52 V67 H47 Z")
    };
    static Skin FindSkin(string id){return Skins.FirstOrDefault(s=>s.Id==id)??Skins[0];}
    // One shared brush per role. Updating the color keeps editors, scroll position and bindings alive.
    static readonly SolidColorBrush Ink=new SolidColorBrush(),Muted=new SolidColorBrush(),Accent=new SolidColorBrush(),
        OnAccent=new SolidColorBrush(),Mist=new SolidColorBrush(),Paper=new SolidColorBrush(),Memo=new SolidColorBrush(),
        Outline=new SolidColorBrush(),Danger=new SolidColorBrush();
    Skin skin;
    void PaintSkin(Skin value){
        skin=value;
        Ink.Color=skin.Ink.Color;Muted.Color=skin.Muted.Color;Accent.Color=skin.Accent.Color;
        Paper.Color=skin.Paper.Color;OnAccent.Color=skin.OnAccent.Color;
        Memo.Color=skin.Memo.Color;Mist.Color=skin.Mist.Color;Outline.Color=skin.Line.Color;
        Danger.Color=skin.Dark?Colors.LightSalmon:Colors.Firebrick;
        panel.Resources["CardRadius"]=new CornerRadius(skin.Radius);
        panel.Resources["FieldRadius"]=new CornerRadius(Math.Min(10,skin.Radius));
        panel.Resources["TabRadius"]=new CornerRadius(Math.Min(7,skin.Radius));
        face.StyleSkin=skin;face.InvalidateVisual();
        if(ball!=null){ball.Background=skin.Orb;ball.BorderBrush=skin.Rim;}
    }
    bool ApplySkin(Skin value){
        if(value==skin)return true;

        var oldId=data.Theme;
        data.Theme=value.Id;
        Changed();Flush();
        if(dirty){data.Theme=oldId;return false;}
        PaintSkin(value);
        return true;
    }
}
