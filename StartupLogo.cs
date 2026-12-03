using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Forms.Integration;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Diagnostics;
using System.Threading;
using System.Windows.Threading;
using Forms=System.Windows.Forms;

sealed class StartupLogo : ElementHost {
    readonly Scene scene=new Scene();
    const int LogoDuration=2440, RevealDuration=440;
    readonly Forms.Control editor;
    [DllImport("winmm.dll")]static extern uint timeBeginPeriod(uint period);
    [DllImport("winmm.dll")]static extern uint timeEndPeriod(uint period);
    bool fineClock;
    public StartupLogo(Forms.Control editor){
        Dock=Forms.DockStyle.Fill;
        BackColor=System.Drawing.Color.FromArgb(25,28,33);
        Child=scene;this.editor=editor;
    }
    BitmapSource CaptureEditor(){
        editor.Visible=true;
        editor.PerformLayout();
        using(var bitmap=new System.Drawing.Bitmap(editor.Width,editor.Height,System.Drawing.Imaging.PixelFormat.Format32bppRgb)){
            var bounds=new System.Drawing.Rectangle(0,0,bitmap.Width,bitmap.Height);
            editor.DrawToBitmap(bitmap,bounds);
            var data=bitmap.LockBits(bounds,System.Drawing.Imaging.ImageLockMode.ReadOnly,bitmap.PixelFormat);
            try{
                var image=BitmapSource.Create(bitmap.Width,bitmap.Height,96,96,PixelFormats.Bgr32,null,data.Scan0,data.Stride*bitmap.Height,data.Stride);
                image.Freeze();return image;
            }finally{bitmap.UnlockBits(data);}
        }
    }
    public void Start(){
        fineClock=timeBeginPeriod(1)==0;
        var clock=Stopwatch.StartNew();
        double revealStart=0;
        var dispatcher=scene.Dispatcher;
        // Schedule absolute deadlines so rounding or a delayed frame never shifts the next one.
        var worker=new Thread(delegate(){
            long next=0;
            while(!stopped){
                double now=clock.Elapsed.TotalMilliseconds;
                double wait=next*1000.0/120-now;
                if(wait>0){Thread.Sleep(Math.Max(1,(int)Math.Ceiling(wait)));continue;}
                next=(long)(now*120/1000)+1;
                if(Interlocked.CompareExchange(ref queued,1,0)!=0)continue;
                dispatcher.BeginInvoke(DispatcherPriority.Render,(Action)delegate{
                    Interlocked.Exchange(ref queued,0);
                    if(stopped)return;
                    double time=clock.Elapsed.TotalMilliseconds;
                    if(time>=LogoDuration){
                        if(scene.EditorImage==null){
                            scene.EditorImage=CaptureEditor();
                            revealStart=clock.Elapsed.TotalMilliseconds;
                        }
                        time=LogoDuration+clock.Elapsed.TotalMilliseconds-revealStart;
                        if(time>=LogoDuration+RevealDuration){Dispose();return;}
                    }
                    scene.SetValue(Scene.TimeProperty,time);
                });
            }
        });
        worker.IsBackground=true;worker.Start();
    }
    volatile bool stopped;
    int queued;
    protected override void Dispose(bool disposing){
        stopped=true;
        if(fineClock){timeEndPeriod(1);fineClock=false;}
        base.Dispose(disposing);
    }
    sealed class Scene : FrameworkElement {
        public BitmapSource EditorImage;
        internal static readonly DependencyProperty TimeProperty=DependencyProperty.Register("Time",typeof(double),typeof(Scene),
            new FrameworkPropertyMetadata(0d,FrameworkPropertyMetadataOptions.AffectsRender));
        readonly DrawingGroup full=BrandArtwork.Vector(),icon=BrandArtwork.Vector(true);
        readonly SolidColorBrush background=new SolidColorBrush(Color.FromRgb(25,28,33));
        readonly SolidColorBrush accent=new SolidColorBrush(Color.FromRgb(52,208,198));
        readonly Pen outline;
        public Scene(){background.Freeze();accent.Freeze();outline=new Pen(accent,4);outline.Freeze();}
        static double Progress(double time,int start,int end){
            double t=Math.Max(0,Math.Min(1,(time-start)/(end-start)));
            return t*t*t*(t*(6*t-15)+10);
        }
        protected override void OnRender(DrawingContext dc){
            dc.DrawRectangle(background,null,new Rect(RenderSize));
            double scale=Math.Min(ActualWidth*.6,360)/1080;
            if(scale<=0 || ActualHeight<=0)return;
            dc.PushTransform(new MatrixTransform(scale,0,0,scale,ActualWidth/2-540*scale,ActualHeight/2-183*scale));
            double ms=(double)GetValue(TimeProperty);
            double left=322+368*Progress(ms,425,910),right=1053-363*Progress(ms,960,1430);
            if(right>left){
                dc.PushClip(new RectangleGeometry(new Rect(left,0,right-left,366)));
                dc.DrawDrawing(full);dc.Pop();
            }
            double overlay=Progress(ms,190,400)*(1-Progress(ms,1370,1480));
            if(overlay>0){
                dc.PushOpacity(overlay);
                dc.DrawRectangle(null,outline,new Rect(left,78,right-left,218));
                dc.DrawRectangle(accent,null,new Rect(left-6,78,12,218));
                dc.DrawRectangle(accent,null,new Rect(right-6,78,12,218));
                for(int x=345;x<=1035;x+=30){
                    int tick=(x-345)%150==0?18:9;
                    dc.DrawLine(outline,new Point(x,59-tick),new Point(x,59));
                }
                dc.Pop();
            }
            double finish=Progress(ms,1550,2300),zoom=1+156*finish/263;
            dc.PushTransform(new MatrixTransform(zoom,0,0,zoom,173+367*finish-173*zoom,183.5*(1-zoom)));
            dc.DrawDrawing(icon);dc.Pop();dc.Pop();
            if(EditorImage!=null){
                var bounds=new Rect(RenderSize);
                dc.PushOpacity(Progress(ms,LogoDuration,LogoDuration+130));
                dc.DrawImage(EditorImage,bounds);
                dc.PushOpacity(.78*(1-Progress(ms,LogoDuration+45,LogoDuration+RevealDuration)));
                dc.DrawRectangle(Brushes.Black,null,bounds);
                dc.Pop();dc.Pop();
            }
        }
    }
}
