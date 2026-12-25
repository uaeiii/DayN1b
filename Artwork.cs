using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

partial class DayN1b {
    // Only allow an ordinary PNG next to its JSON. Decode to a small, immutable bitmap.
    static BitmapSource ReadSticker(string jsonFile,bool memo=false){
        try {
            string file=Path.ChangeExtension(jsonFile,".png");
            var info=new FileInfo(file);
            if(!info.Exists||info.Length<32||info.Length>5*1024*1024||
               (info.Attributes&FileAttributes.ReparsePoint)!=0)return null;
            using(var stream=File.OpenRead(file)){
                var header=new byte[24];
                if(stream.Read(header,0,24)!=24||BitConverter.ToUInt64(header,0)!=0x0a1a0a0d474e5089UL||
                   BitConverter.ToUInt32(header,12)!=0x52444849U)return null;
                int w=System.Net.IPAddress.NetworkToHostOrder(BitConverter.ToInt32(header,16));
                int h=System.Net.IPAddress.NetworkToHostOrder(BitConverter.ToInt32(header,20));
                if(w<16||w>4096||h<16||h>4096||h>w*3||w>h*3)return null;
                stream.Position=0;
                var bmp=new BitmapImage();
                bmp.BeginInit();bmp.StreamSource=stream;bmp.CacheOption=BitmapCacheOption.OnLoad;
                if(memo&&(w!=459||h!=198))return null;
                bmp.DecodePixelWidth=memo?w:Math.Min(288,w);
                bmp.EndInit();bmp.Freeze();return bmp;
            }
        }catch(Exception e){
            if(e is OutOfMemoryException)throw;
            System.Diagnostics.Debug.WriteLine(e.Message);
            return null;
        }
    }
    static Image Sticker(Skin s,double width,double height){
        var icon=new Image{Source=s.Art,Width=width,Height=height,IsHitTestVisible=false,Stretch=Stretch.Uniform};
        RenderOptions.SetBitmapScalingMode(icon,BitmapScalingMode.HighQuality);
        return icon;
    }
    // The illustration has its own column. No text or editable content sits behind it.
    Border memoArt,progress;
    void ApplyArtwork(){
        if(memoArt==null)return;
        bool art=skin.Art!=null;
        cheer=null;memoArt.Child=null;
        if(art){
            var group=new Grid{Width=102,Height=82};
            if(!HasPetLoop(skin))group.Children.Add(Sticker(skin,102,82));
            cheer=new Pet(skin,Dock.Left,data.PetMotion,true);
            group.Children.Add(cheer);
            memoArt.Child=new Viewbox{Width=102,Stretch=Stretch.Uniform,StretchDirection=StretchDirection.DownOnly,Child=group};
            memoArt.Height=Math.Min(82,note.Height+15);
        }
        memoArt.Visibility=art?Visibility.Visible:Visibility.Collapsed;
        progress.Background=art?skin.Mist:Brushes.Transparent;
        progress.Padding=art?new Thickness(10,4,10,4):new Thickness();
        status.Foreground=art?skin.Accent:Muted;
        if(art){
            var bg=new LinearGradientBrush(skin.Memo.Color,skin.Mist.Color,0);
            bg.Freeze();memoCard.Background=bg;
        }else memoCard.Background=Memo;
    }
    Border memoCard;

}
