using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

partial class DayN1b {
    static partial class SoloRig {
        public const int MemoSeconds=30;
        static readonly System.Diagnostics.Stopwatch memoClock=new System.Diagnostics.Stopwatch();
        public static double MemoPhase {get{return (memoClock.Elapsed.TotalSeconds/MemoSeconds)%1;}}
        public static DoubleAnimation MemoLoop(){
            if(!memoClock.IsRunning)memoClock.Start();
            var animation=new DoubleAnimation(0,1,TimeSpan.FromSeconds(MemoSeconds)){
                BeginTime=TimeSpan.FromSeconds(-MemoPhase*MemoSeconds),RepeatBehavior=RepeatBehavior.Forever};
            Timeline.SetDesiredFrameRate(animation,24);animation.Freeze();return animation;
        }
        struct Stance {
            public double X,Y,Lean,Look,Closed,Smile,Yawn,Tail,Sway,Left,Right,LeftBend,RightBend;
            public double LeftUp,RightUp,LeftOut,RightOut,Jump,LeftTurn,RightTurn;
        }
        static Stance StandPose(double phase,bool cheering){
            double s=phase*MemoSeconds%10;
            double breath=1-Math.Cos(s*Math.PI),sway=Sin(s,2.5),light=Sin(s,1.25);
            var p=new Stance{
                Left=24-4*sway,Right=24+4*sway,LeftBend=8,RightBend=8,
                Y=-.52*breath,Lean=2*sway,Look=-2*sway,Tail=12*sway+5*light,Sway=3*sway
            };
            if(cheering){
                double up=Pulse(phase,0,.15,.74,.99);
                p.Left=p.Right=24+113*up;p.LeftBend=p.RightBend=8+15*up;
                p.Jump=5*Hop(phase,.1,.32)+3*Hop(phase,.45,.29);
                p.LeftOut=p.RightOut=3*up;p.Smile=p.Closed=up;
                p.Look=7*Sin(phase,1)*up;p.Y=-up;p.Tail=20*Sin(phase,.5);return p;
            }
            int act=Scene(phase);
            if(act==0){
                // Hesitate, wave with the near hand, swap hands, then bow.
                double wave=Pulse(s,.36,1.04,3.38,4.06),reverse=Pulse(s,4.22,4.82,6.72,7.32);
                double bow=Pulse(s,7.55,8.17,8.46,9.33);
                p.Left+=wave*(71+9*Sin(s,.85));p.LeftBend+=wave*(34+25*Sin(s,.85));
                p.Right+=reverse*(72+8*Sin(s,.68));p.RightBend+=reverse*(37+23*Sin(s,.68));
                p.LeftTurn=18*Sin(s,.85)*wave;p.RightTurn=19*Sin(s,.68)*reverse;
                p.Lean+=5*(reverse-wave)-4*bow;p.Look+=9*(wave-reverse)+8*bow;
                p.X=1.5*(wave-reverse);p.Y+=3.6*bow;p.Tail+=7*Sin(s,.625)*(wave+reverse);
                p.Smile=Pulse(s,.5,.93,3.31,3.8)+Pulse(s,4.5,5.15,6.48,7.19);
                p.Closed=Blink(s,.22)+Pulse(s,1.4,1.6,2.27,2.45)+Blink(s,4.12)+Pulse(s,5.67,5.8,6.29,6.5)+bow;
                p.Left-=20*bow;p.Right-=20*bow;
            }else if(act==1){
                // Alternate weight between the planted feet. Two quick kicks finish the dance.
                double dance=Pulse(s,.02,.48,6.88,7.54),step=Sin(s,1.48)*dance;
                double l=Math.Max(0,step),r=Math.Max(0,-step),beat=l+r;
                double kickL=Hop(s,7.44,.78),kickR=Hop(s,8.34,.84),finish=Hop(s,9.24,.55);
                p.LeftUp=5.3*l+9*kickL;p.RightUp=5.3*r+9*kickR;
                p.LeftOut=4*l+7*kickL;p.RightOut=4*r+7*kickR;
                p.X=4.3*step+2.8*(kickL-kickR);p.Y+=1.2*dance-2.4*beat;
                p.Lean+=6*step;p.Look-=10*step;p.Sway+=10*step;
                p.Left+=74*r+9*l+84*kickR+74*finish;p.Right+=74*l+9*r+84*kickL+74*finish;
                p.LeftBend+=18*r;p.RightBend+=18*l;p.Jump=3.6*finish;
                p.Tail+=12*step;
                p.Closed=Blink(s,.04)+Blink(s,2.54)+Pulse(s,4.1,4.21,4.74,5)+Pulse(s,7.76,7.94,8.86,9.12);
                p.Smile=Pulse(s,.5,.86,2.33,2.72)+Pulse(s,3.65,4.18,5.86,6.45)+Pulse(s,7.47,7.74,9.27,9.7);
            }else{
                // Yawn, reach overhead, stretch each side and relax.
                double yawn=Pulse(s,.2,.77,1.79,2.4),reach=Pulse(s,1.64,2.84,7.71,8.65);
                double side=Pulse(s,3.01,3.8,4.41,5.18)-Pulse(s,5.18,5.94,6.6,7.35);
                double sigh=Pulse(s,8.21,8.63,8.97,9.73);
                p.Y+=1.85*yawn-2.15*reach+2.3*sigh;
                p.Lean+=9*side;p.Look+=4*side-8*yawn+5*sigh;
                p.Left+=reach*(107+6*sway)+16*yawn;p.Right+=reach*(107-6*sway)+16*yawn;
                p.LeftBend+=reach*18;p.RightBend+=reach*18;
                p.LeftTurn=-18*reach;p.RightTurn=-18*reach;
                p.Yawn=yawn;p.Closed=Clamp(yawn+reach+sigh,0,1);p.Smile=Pulse(s,2.54,3.15,7.62,8.27);
                p.Tail-=15*side;p.Sway+=6*side;
            }
            return p;
        }
        // Paths in 5x design coordinates of the front view. Each part samples the same
        // unmodified texture. The side and back views are outside the drawing masks.
        static readonly Geometry
            bonnet=G("M184 330 L185 290 L201 284 Q199 226 226 217 Q217 166 256 161 Q265 120 305 122 L309 107 Q352 91 348 92 Q383 72 403 94 Q437 76 457 94 Q480 68 529 110 Q570 120 589 154 Q652 203 665 272 L677 282 L676 324 Q713 364 760 389 Q730 423 684 418 L620 415 Q619 467 553 479 Q513 480 468 496 Q406 509 338 496 Q295 487 266 461 L221 433 L168 434 L194 416 Q136 420 90 383 Q139 357 184 317Z"),
            fringe=G("M311 111 C275 47 418 -29 443 79 L440 100 L419 95 Q416 45 350 57 Q310 68 311 111Z"),
            locksL=G("M208 382 Q220 453 149 492 Q92 518 100 569 C37 591 17 651 69 679 Q58 720 89 732 L84 689 Q153 734 77 755 Q91 780 121 766 Q97 809 143 827 Q125 786 151 784 Q143 856 193 838 Q199 861 220 866 L222 839 Q267 873 290 859 L266 780 L362 486 L301 406Z M134 554 Q117 519 189 498 Q173 540 134 554Z M77 665 Q35 652 83 605 Q71 631 77 665Z"),
            locksR=G("M471 443 L667 395 Q689 463 726 485 Q777 517 758 565 C812 598 830 670 772 674 Q804 638 771 608 Q780 675 732 695 Q695 730 724 776 L699 769 Q707 792 657 798 L481 733Z M690 487 Q754 496 736 550 Q714 548 690 487Z"),
            train=G("M538 832 Q556 774 634 771 Q721 855 750 767 Q687 743 728 656 L772 701 L850 637 Q886 739 790 775 Q750 950 543 889Z"),
            uniform=G("M341 505 L488 503 C528 508 592 542 578 581 L526 631 Q447 678 315 631 L273 578 Q289 508 341 481Z"),
            skirtFront=G("M305 613 L391 626 L506 613 Q537 646 554 669 L604 702 L677 754 Q610 841 498 859 Q319 886 208 811 Q162 794 149 755 Q188 724 225 689 L280 668Z"),
            lapL=G("M223 678 Q206 612 268 589 L309 613 Q248 629 273 731 L207 729Z"),
            lapR=G("M507 619 Q554 578 585 596 L632 724 L526 734 Q542 649 507 619Z"),
            shoeL=G("M298 849 L377 852 L370 902 Q390 933 376 959 Q306 976 301 926 Q285 907 309 897Z"),
            shoeR=G("M458 852 L534 837 L542 897 Q563 901 546 949 Q493 976 458 955 Q454 922 476 904Z"),
            cuffL=G("M311 616 Q259 547 199 625 L177 626 L179 646 L139 649 Q141 675 178 676 L167 689 L201 685 L217 696 L273 665 Q311 671 311 616Z"),
            cuffR=G("M517 629 Q544 560 612 606 L636 630 L652 631 L649 648 L688 654 Q685 675 650 679 L659 692 L627 687 L610 697 L562 676 Q518 676 517 629Z"),
            strandL=G("M230 398 Q239 472 312 497 L306 543 Q312 569 260 589 Q248 554 294 536 Q249 534 230 398Z"),
            strandR=G("M592 397 Q602 470 528 494 L505 540 Q499 580 541 597 L564 564 Q520 553 558 512 Q605 491 592 397Z"),
            winkLeft=G("M292 413 Q321 374 366 415"),
            winkRight=G("M446 397 Q483 354 529 395"),
            sleepyLeft=G("M293 413 Q327 453 364 413"),
            sleepyRight=G("M447 398 Q486 435 527 394"),
            patchLeft=G("M280 410 Q295 362 347 375 L370 401 Q379 460 312 445 Q292 443 280 410Z"),
            patchRight=G("M443 376 Q470 335 524 369 L542 387 Q509 457 451 429Z");
        // Hair behind the sleeves is occluded in the supplied, arms-down pose.
        static readonly Geometry underLock=G("M260 531 Q247 581 167 605 Q86 645 152 723 L193 756 Q225 711 263 666 L301 636 L281 555Z"),
            streak=G("M202 601 Q125 647 179 722 Q91 652 202 601Z"),
            wisp=G("M250 571 Q174 648 203 683 Q145 654 250 571Z"),
            innerL=G("M294 569 L313 607 L302 622 Q275 612 261 672 L219 703 L226 623Z"),
            innerR=G("M556 561 L604 623 L598 700 Q555 686 529 642 L513 605Z");
        static readonly Brush strandFill=LockPaint(),shineHair=ColorOf("#7CA9E7"),innerHair=ColorOf("#263973");
        static Brush LockPaint(){
            var fill=new LinearGradientBrush(Color.FromRgb(103,155,211),Color.FromRgb(33,58,118),16);
            fill.Freeze();return fill;
        }
        static void HiddenHair(DrawingContext dc,bool right){
            if(right)dc.PushTransform(new MatrixTransform(-1,0,0,1,834,0));
            dc.DrawGeometry(strandFill,null,underLock);
            dc.DrawGeometry(shineHair,null,streak);
            dc.DrawGeometry(deepHair,null,wisp);
            if(right)dc.Pop();
        }
        static readonly Brush ankle=ColorOf("#E8D9DA"),floorShadow=ColorOf("#33424E97"),deepHair=ColorOf("#27468D"),puff=ColorOf("#232346"),
            warm=ColorOf("#FFEADB"),ribbon=ColorOf("#252340"),coral=ColorOf("#F78E87");
        static readonly Pen lid=InkPen(ColorOf("#30223B"),14),lipLine=InkPen(ColorOf("#AB595A"),7);
        static void Part(DrawingContext dc,Skin s,Geometry shape){
            dc.DrawGeometry(s.MemoInk,null,shape);
        }
        static void Sleeve(DrawingContext dc,Skin s,int side,double angle,double bend,double wrist){
            bool l=side<0;
            double x=l?291:535;
            double swing=(angle-24)*.79+(bend-8)*.25;
            dc.DrawEllipse(puff,null,new Point(x,605),39,39);
            dc.PushTransform(new RotateTransform(-side*swing,x,610));
            dc.DrawEllipse(puff,null,new Point(l?265:562,623),50,45);
            dc.PushTransform(new RotateTransform(-side*(bend-8)*.35+wrist*.19,l?243:584,635));
            Part(dc,s,l?cuffL:cuffR);dc.Pop();dc.Pop();
        }
        static void Shoe(DrawingContext dc,Skin s,int side,double up,double outward,double jump,double x){
            bool l=side<0;
            double footX=l?337:505;
            dc.PushTransform(new TranslateTransform((side*outward*.57-x*.33)/.077,-(jump+.55*up)/.077));
            dc.PushTransform(new RotateTransform(-side*(up*3.8+outward),footX,844));
            dc.DrawEllipse(ankle,null,new Point(footX,835),33,54);
            Part(dc,s,l?shoeL:shoeR);
            dc.Pop();dc.Pop();
        }
        static void Portrait(DrawingContext dc,Skin s,Stance p,double time){
            dc.PushTransform(new RotateTransform(p.Look*.85,417,490));
            dc.PushTransform(new RotateTransform(5*Sin(time,1.25)-.32*p.Look,428,94));
            Part(dc,s,fringe);dc.Pop();
            Part(dc,s,bonnet);
            if(p.Closed>.48){
                dc.DrawGeometry(warm,null,patchLeft);dc.DrawGeometry(warm,null,patchRight);
                dc.DrawGeometry(null,lid,p.Smile>.1?winkLeft:sleepyLeft);
                dc.DrawGeometry(null,lid,p.Smile>.1?winkRight:sleepyRight);
            }
            if(p.Yawn>.05){
                dc.DrawEllipse(coral,lipLine,new Point(414,463),22,16+9*p.Yawn);
            }
            dc.Pop();
        }
        public static void Stand(DrawingContext dc,Skin s,double t,bool celebrating){
            if(s.MemoInk==null){
                dc.DrawImage(s.Art,new Rect(13,4,74,74));return;
            }
            double time=t*MemoSeconds%10;
            var p=StandPose(t,celebrating);
            dc.PushTransform(new TranslateTransform(50,40));
            dc.DrawEllipse(floorShadow,null,new Point(0,37),18-.68*p.Jump,1.75);
            dc.PushTransform(new MatrixTransform(.077,0,0,.077,-.077*418,-.077*486));
            dc.PushTransform(new TranslateTransform(10*p.X,(p.Y*.5-p.Jump*.70)/.077));
            dc.PushTransform(new RotateTransform(p.Tail*.78+p.Lean*.3,607,839));
            Part(dc,s,train);dc.Pop();
            dc.PushTransform(new RotateTransform(p.Lean*.6+p.Look*.18,408,444));
            dc.DrawEllipse(deepHair,null,new Point(412,573),214,199);
            dc.PushTransform(new RotateTransform(p.Sway*.37,245,410));
            Part(dc,s,locksL);HiddenHair(dc,false);dc.Pop();
            dc.PushTransform(new RotateTransform(p.Sway*.37,623,412));
            Part(dc,s,locksR);HiddenHair(dc,true);dc.Pop();dc.Pop();
            dc.Pop();
            Shoe(dc,s,-1,p.LeftUp,p.LeftOut,p.Jump*.70,p.X);
            Shoe(dc,s,1,p.RightUp,p.RightOut,p.Jump*.70,p.X);
            dc.PushTransform(new TranslateTransform(10*p.X,(p.Y*.50-p.Jump*.70)/.077));
            dc.PushTransform(new RotateTransform(p.Lean*.59,410,689));
            dc.PushTransform(new RotateTransform(p.Sway*.42,414,637));
            dc.DrawEllipse(ribbon,null,new Point(414,727),209,96);
            Part(dc,s,skirtFront);dc.Pop();
            dc.DrawEllipse(deepHair,null,new Point(414,505),100,40);
            Part(dc,s,uniform);
            dc.DrawGeometry(innerHair,null,innerL);dc.DrawGeometry(innerHair,null,innerR);
            Part(dc,s,strandL);Part(dc,s,strandR);
            Portrait(dc,s,p,time);
            Sleeve(dc,s,-1,p.Left,p.LeftBend,p.LeftTurn);
            Sleeve(dc,s,1,p.Right,p.RightBend,p.RightTurn);
            dc.Pop();dc.Pop();dc.Pop();
            if(!celebrating){
                int scene=Scene(t);
                if(scene==0){
                    Symbol(dc,heart,new Point(-31,-19),52,0,.04*Sin(time,1),Pulse(time,.64,1.12,2.82,3.53));
                    Symbol(dc,heart,new Point(32,-17),50,0,.04*Sin(time,1),Pulse(time,4.61,5.15,6.26,6.9));
                }else if(scene==1){
                    Symbol(dc,gleam,new Point(-27,27),55,0,0,Math.Max(0,Sin(time,1.48))*Pulse(time,0,.4,6.9,7.7)+Hop(time,7.44,.78));
                    Symbol(dc,gleam,new Point(27,27),55,0,0,Math.Max(0,-Sin(time,1.48))*Pulse(time,0,.4,6.9,7.4)+Hop(time,8.34,.84));
                }else{
                    Symbol(dc,gleam,new Point(-32,-16),51,0,0,Pulse(time,2.6,3.64,4.32,5.1));
                    Symbol(dc,gleam,new Point(32,-16),51,0,0,Pulse(time,5.3,5.9,6.44,7.47));
                }
            }
            dc.Pop();
        }
    }
}
