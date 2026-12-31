using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

partial class DayN1b {
    // Read the current animated value before replacing a transition, including
    // when the user clicks again before the previous release has finished.
    static void EaseTo(IAnimatable target,DependencyProperty property,double from,double to,int milliseconds){
        if(!SystemParameters.ClientAreaAnimation||from==to||milliseconds==0){
            target.BeginAnimation(property,null);
            return;
        }
        var animation=new DoubleAnimation(from,to,TimeSpan.FromMilliseconds(milliseconds)){
            EasingFunction=new QuadraticEase{EasingMode=EasingMode.EaseOut},FillBehavior=FillBehavior.Stop
        };
        target.BeginAnimation(property,animation,HandoffBehavior.SnapshotAndReplace);
    }

    // Compiled into the EXE. Only the embedded resource is loaded as markup.
    static readonly Lazy<ResourceDictionary> controls=new Lazy<ResourceDictionary>(delegate{
        using(var stream=typeof(DayN1b).Assembly.GetManifestResourceStream("DayN1b.Controls.xaml"))
            return (ResourceDictionary)System.Windows.Markup.XamlReader.Load(stream);
    });
    static ControlTemplate TemplateFor(string name){return (ControlTemplate)controls.Value[name];}
    static void StyleSelector(ComboBox combo){
        combo.Template=TemplateFor("ListPicker");
        combo.ItemContainerStyle=(Style)controls.Value["ListOption"];
    }
    sealed class OptionToggle : CheckBox {
        public OptionToggle(){
            Template=TemplateFor("OptionSwitch");Cursor=System.Windows.Input.Cursors.Hand;Foreground=Ink;
        }
        protected override void OnToggle(){
            base.OnToggle();
            var thumb=GetTemplateChild("thumb") as Border;
            if(thumb==null||!SystemParameters.ClientAreaAnimation)return;
            var slide=new TranslateTransform();
            thumb.RenderTransform=slide;
            EaseTo(slide,TranslateTransform.XProperty,IsChecked==true?-14:14,0,115);
        }
    }

    sealed class ActionControl : Button {
        Border shade;
        Grid face;
        ScaleTransform scale;
        public ActionControl(){
            HorizontalContentAlignment=HorizontalAlignment.Center;
            VerticalContentAlignment=VerticalAlignment.Center;
            Template=TemplateFor("Action");
        }
        public override void OnApplyTemplate(){
            base.OnApplyTemplate();
            face=(Grid)GetTemplateChild("surface");
            shade=(Border)GetTemplateChild("shade");scale=null;
            UpdateFeedback(false);
        }
        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e){
            base.OnPropertyChanged(e);
            if(e.Property==IsPressedProperty||e.Property==IsMouseOverProperty||e.Property==IsEnabledProperty)
                UpdateFeedback(true);
        }
        void UpdateFeedback(bool animate){
            if(shade==null)return;
            bool down=IsEnabled&&IsPressed;
            double opacity=down?.16:IsEnabled&&IsMouseOver?.075:0;
            double old=shade.Opacity;
            shade.Opacity=opacity;
            EaseTo(shade,OpacityProperty,old,opacity,animate?(down?0:105):0);
            if(scale==null){
                if(!down)return;
                scale=new ScaleTransform();face.RenderTransform=scale;
            }
            double factor=down?1-Math.Min(.045,2.8/Math.Max(1,ActualWidth)):1;
            double start=scale.ScaleX;
            scale.ScaleX=scale.ScaleY=factor;
            int duration=animate&&!down?125:0;
            EaseTo(scale,ScaleTransform.ScaleXProperty,start,factor,duration);
            EaseTo(scale,ScaleTransform.ScaleYProperty,start,factor,duration);
        }
    }

    static Button MenuAction(StackPanel body,string title,string icon,string detail,Action action){
        var b=Btn("",title,action);
        AutomationProperties.SetName(b,title);
        b.Background=Brushes.Transparent;b.Foreground=Ink;
        b.Height=38;b.Padding=new Thickness(7,0,9,0);
        b.HorizontalContentAlignment=HorizontalAlignment.Stretch;
        var shape=new System.Windows.Shapes.Path{
            Data=Geometry.Parse(icon),Stroke=Ink,StrokeThickness=1.4,
            StrokeLineJoin=PenLineJoin.Round,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,
            Width=18,Height=18,Margin=new Thickness(0,0,10,0),VerticalAlignment=VerticalAlignment.Center
        };
        var label=Caption(title,14,Ink);
        var secondary=Caption(detail,12,Muted);
        secondary.TextTrimming=TextTrimming.CharacterEllipsis;
        secondary.HorizontalAlignment=HorizontalAlignment.Right;
        var content=new DockPanel{VerticalAlignment=VerticalAlignment.Center};
        content.Children.Add(shape);
        label.Margin=new Thickness(0,0,6,0);content.Children.Add(label);
        content.Children.Add(secondary);b.Content=content;
        body.Children.Add(b);return b;
    }
}
