using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Automation;

partial class DayN1b {
    static TextBlock Caption(string value,int size,Brush color,bool bold=false){
        var text=Label(value,size);
        text.Foreground=color;
        if(bold)text.FontWeight=FontWeights.SemiBold;
        return text;
    }
    static Border Swatch(Skin style,int size){
        var icon=Box(null,style.Orb,size,0);
        icon.Width=icon.Height=size;
        icon.BorderBrush=style.Rim;icon.BorderThickness=new Thickness(1);
        icon.VerticalAlignment=VerticalAlignment.Center;
        return icon;
    }
    FrameworkElement StyleSetting(Window owner){
        var value=Caption(skin.Name,14,Ink,true);
        value.MaxWidth=108;value.TextTrimming=TextTrimming.CharacterEllipsis;
        var icon=Swatch(skin,20);if(skin.Art!=null)icon.Child=Sticker(skin,18,18);icon.Margin=new Thickness(0,0,7,0);
        var current=Label("当前风格",13);current.Margin=new Thickness(0,0,12,0);
        var row=new StackPanel{Orientation=Orientation.Horizontal};
        row.Children.Add(current);row.Children.Add(icon);row.Children.Add(value);
        var change=Btn("更换","更换风格",delegate{
            RefreshThemes();
            var picker=NewPicker(owner);
            picker.ShowDialog();
            value.Text=skin.Name;icon.Background=skin.Orb;icon.BorderBrush=skin.Rim;
            icon.Child=skin.Art==null?null:Sticker(skin,18,18);
        });
        change.Foreground=Accent;change.Background=Mist;change.Width=62;
        var line=Line(row,change);
        var frame=Box(line,Brushes.Transparent,0,0);
        frame.Padding=new Thickness(0,0,0,14);
        frame.Margin=new Thickness(0,0,0,10);
        frame.BorderBrush=Mist;frame.BorderThickness=new Thickness(0,0,0,1);
        return frame;
    }
    Window NewPicker(Window owner){
        var area=Area();
        var w=new Window{Title="DayN1b  ·  更换风格",Owner=owner,ShowInTaskbar=false,Topmost=true,
            FontFamily=dot.FontFamily,FontSize=14,Foreground=Ink,Background=Paper,UseLayoutRounding=true,
            Width=Math.Min(712,area.Width),Height=Math.Min(540,area.Height),ResizeMode=ResizeMode.NoResize,
            WindowStyle=WindowStyle.ToolWindow};
        w.Left=Clamp(owner.Left+(owner.ActualWidth-w.Width)/2,area.Left,area.Right-w.Width);
        w.Top=Clamp(owner.Top+(owner.ActualHeight-w.Height)/2,area.Top,area.Bottom-w.Height);
        w.Content=new Viewbox{StretchDirection=StretchDirection.DownOnly,Child=new Picker(this,w)};
        return w;
    }

    sealed class Picker : StackPanel {
        readonly DayN1b app;
        readonly Window window;
        readonly Border[] choices=new Border[Skins.Length];
        readonly TextBlock[] checks=new TextBlock[Skins.Length];
        readonly Border preview=Box(null,null,14,0);
        readonly TextBlock feedback=Caption("",13,Muted);
        readonly Button apply;
        int selected=-1;
        public Picker(DayN1b owner,Window dialog){
            app=owner;window=dialog;
            Width=650;
            var folder=Btn("打开皮肤文件夹","增删 JSON 后重新打开风格选择窗口",delegate{app.OpenThemeFolder(window);});
            folder.Background=Mist;folder.Foreground=Accent;
            var heading=Line(Caption("选择风格",22,Ink,true),folder);
            heading.Margin=new Thickness(0,0,0,16);
            Children.Add(heading);
            var content=new DockPanel();
            var menu=new StackPanel{Width=332};
            menu.Children.Add(Choice(0));
            var grid=new System.Windows.Controls.Primitives.UniformGrid{Columns=2};
            for(int i=1;i<Skins.Length;i++)grid.Children.Add(Choice(i));
            var scroll=new ScrollViewer{Height=300,Content=grid,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,
                VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
            if(Skins.Length==1){
                var empty=Caption("没有其他皮肤。将 JSON 文件放入 theme 文件夹后，再次打开此窗口。",13,Muted);
                empty.TextWrapping=TextWrapping.Wrap;empty.Margin=new Thickness(12,22,12,0);
                scroll.Content=empty;
            }
            menu.Children.Add(scroll);
            preview.Width=294;preview.Margin=new Thickness(0,0,24,0);
            preview.BorderThickness=new Thickness(1);
            content.Children.Add(preview);content.Children.Add(menu);
            Children.Add(content);
            var cancel=Btn("取消","保留当前风格",delegate{window.Close();});
            cancel.Width=68;cancel.Height=34;cancel.Margin=new Thickness(0,0,10,0);
            cancel.IsCancel=true;
            apply=Btn("应用风格","保存所选风格",Confirm);
            apply.Width=106;apply.Height=34;apply.Foreground=OnAccent;apply.Background=Accent;
            apply.IsDefault=true;
            var foot=Line(feedback,apply,cancel);
            foot.Margin=new Thickness(0,18,0,0);
            Children.Add(foot);
            Choose(Array.IndexOf(Skins,app.skin));
            Loaded+=delegate{choices[selected].BringIntoView();};
        }
        Button Choice(int index){
            var style=Skins[index];
            var chip=Swatch(style,28);if(style.Art!=null)chip.Child=Sticker(style,24,24);chip.Margin=new Thickness(0,0,9,0);
            var row=new StackPanel{Orientation=Orientation.Horizontal};
            row.Children.Add(chip);
            var label=Caption(style.Name,13,Ink,true);label.MaxWidth=76;label.TextTrimming=TextTrimming.CharacterEllipsis;
            row.Children.Add(label);
            if(index==0){
                var tag=Caption("默认",11,Muted);tag.Margin=new Thickness(9,0,0,0);row.Children.Add(tag);
            }
            var check=checks[index]=Caption("✓",15,Accent,true);
            check.Visibility=Visibility.Hidden;
            var tile=choices[index]=Box(Line(row,check),Paper,10,0);
            tile.Padding=new Thickness(10,0,9,0);
            tile.Width=index==0?324:(Skins.Length>11?148:158);tile.Height=52;
            tile.BorderThickness=new Thickness(1);tile.BorderBrush=Outline;
            var button=Btn("",style.Name,delegate{Choose(index);});
            button.Content=tile;
            button.Height=60;button.Padding=new Thickness();
            AutomationProperties.SetName(button,style.Name);
            return button;
        }
        public void Choose(int index){
            if(index==selected)return;
            if(selected>=0){
                choices[selected].Background=Paper;
                choices[selected].BorderBrush=Outline;
                choices[selected].BorderThickness=new Thickness(1);
                checks[selected].Visibility=Visibility.Hidden;
            }
            selected=index;
            choices[index].Background=Mist;choices[index].BorderBrush=Accent;
            choices[index].BorderThickness=new Thickness(2);
            checks[index].Visibility=Visibility.Visible;
            var style=Skins[index];
            preview.Background=style.Mist;
            preview.BorderBrush=style.Line;
            preview.Child=Sample(style);
            feedback.Foreground=Muted;
            feedback.Text=style==app.skin?"当前风格  ·  "+style.Name:"预览中  ·  "+style.Name;
            apply.Content=style==app.skin?"完成":"应用风格";
        }
        void Confirm(){
            if(app.ApplySkin(Skins[selected]))window.Close();
            else {feedback.Foreground=Danger;feedback.Text="保存失败，请检查文件后重试";}
        }
        // This sample has no bindings to the user's sheets. Previewing never edits the real list.
        FrameworkElement Sample(Skin style){
            var stack=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
            var clock=new ClockFace{StyleSkin=style};
            clock.Update(DateTime.Now);clock.EnableLife(app.data.PetMotion);
            var orb=Swatch(style,Diameter);orb.Child=clock;
            orb.BorderThickness=new Thickness(2);orb.Margin=new Thickness(0,0,0,15);
            if(style.Art==null)stack.Children.Add(orb);
            else{
                var ledge=new Grid{Width=164,Height=94};
                var pet=new Pet(style,Dock.Left,app.data.PetMotion&&HasPetLoop(style)){HorizontalAlignment=HorizontalAlignment.Left};
                ledge.Children.Add(pet);
                orb.Margin=new Thickness(27,0,0,0);ledge.Children.Add(orb);stack.Children.Add(ledge);
                pet.Loaded+=delegate{if(app.data.PetMotion&&!HasPetLoop(style))pet.Play(1450);};
            }
            var body=new StackPanel();
            var head=Line(Caption("今天",18,style.Ink,true),Caption("1 / 2 已完成",11,style.Muted));
            body.Children.Add(head);
            var add=Caption("添加",12,style.OnAccent,true);add.HorizontalAlignment=HorizontalAlignment.Center;
            var button=Box(add,style.Accent,Math.Min(7,style.Radius),0);button.Width=46;button.Height=26;
            var entry=Box(Line(Caption("  输入待办",12,style.Muted),button),style.Mist,Math.Min(10,style.Radius),4);
            entry.Margin=new Thickness(0,10,0,4);body.Children.Add(entry);
            body.Children.Add(ExampleTask("整理今天的计划",false,style));
            body.Children.Add(ExampleTask("给绿植浇水",true,style));
            var memo=Line(Caption("  午后去散步",12,style.Ink));
            var label=Caption("备忘",12,style.Accent,true);
            memo.Children.Insert(0,label);
            FrameworkElement art=HasPetLoop(style)
                ?(FrameworkElement)new Viewbox{Width=52,Height=42,Child=new Pet(style,Dock.Left,app.data.PetMotion,true)}
                :style.Art==null?null:Sticker(style,52,42);
            var note=Box(art==null?memo:Line(memo,art),style.Memo,Math.Min(10,style.Radius),9);
            note.Margin=new Thickness(0,7,0,0);body.Children.Add(note);
            var card=Box(body,style.Paper,style.Radius,15);
            card.Width=246;card.BorderThickness=new Thickness(1);card.BorderBrush=style.Line;
            stack.Children.Add(card);
            return stack;
        }
        static FrameworkElement ExampleTask(string text,bool done,Skin style){
            var caption=Caption(text,13,done?style.Muted:style.Ink);
            if(done)caption.TextDecorations=TextDecorations.Strikethrough;
            var check=new CheckBox{IsChecked=done,IsHitTestVisible=false,Focusable=false,
                VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(2,0,7,0)};
            var row=Line(caption,Caption("× ",14,style.Muted));row.Children.Insert(0,check);
            var border=Box(row,Brushes.Transparent,0,0);
            border.BorderThickness=new Thickness(0,0,0,1);border.BorderBrush=style.Mist;border.Height=33;
            return border;
        }
    }
}
