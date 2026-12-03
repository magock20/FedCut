using System;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

static class Engine {
    public static string Number(double n) { return n.ToString("0.######", CultureInfo.InvariantCulture); }
    static string Quote(string s) { return "\"" + s + "\""; }
    static Process Start(string args, bool binary) {
        var info = new ProcessStartInfo(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"ffmpeg.exe"),args);
        info.UseShellExecute=false; info.CreateNoWindow=true;
        info.RedirectStandardError=true; info.RedirectStandardOutput=binary;
        info.StandardErrorEncoding=Encoding.UTF8;
        return Process.Start(info);
    }
    public static double Duration(string file) {
        using(var p=Start("-hide_banner -nostdin -i "+Quote(file),false)) {
            string log=p.StandardError.ReadToEnd(); p.WaitForExit();
            var m=Regex.Match(log,@"Duration: (\d+):(\d+):([\d.]+)");
            if(!m.Success || !Regex.IsMatch(log,@"Stream #.*Video:")) throw new Exception(Ui.T("Could not read the video track or duration."));
            return int.Parse(m.Groups[1].Value)*3600+int.Parse(m.Groups[2].Value)*60+double.Parse(m.Groups[3].Value,CultureInfo.InvariantCulture);
        }
    }
    public static Bitmap Frame(string file,double at,bool thumbnail=false) {
        string size=thumbnail?"160:90":"800:450";
        using(var p=Start("-v error -nostdin -ss "+Number(at)+" -i "+Quote(file)+" -map 0:v:0 -frames:v 1 -vf \"scale="+size+":force_original_aspect_ratio=decrease\" -c:v mjpeg -f image2pipe pipe:1",true))
        using(var bytes=new MemoryStream()) {
            var error=p.StandardError.ReadToEndAsync();
            p.StandardOutput.BaseStream.CopyTo(bytes); p.WaitForExit(); error.Wait();
            if(bytes.Length==0) return null;
            bytes.Position=0; using(var img=Image.FromStream(bytes)) return new Bitmap(img);
        }
    }
    public static void Export(string file,string target,double start,double length,string format,int quality,string fps,int volume=100) {
        int size=new[]{480,720,1080,1440}[quality];
        string filter="fps="+fps+",scale=w='if(gte(dar,1),2*round("+size+"*dar/2),"+size+")':h='if(gte(dar,1),"+size+",2*round("+size+"/dar/2))',setsar=1";
        string options;
        if(format=="GIF") {
            options="-an -filter_complex \"[0:v:0]"+filter+",split[a][b];[a]palettegen[p];[b][p]paletteuse[out]\" -map \"[out]\" -loop 0";
        } else {
            bool web=format=="WebM";
            options="-map 0:v:0 -map 0:a:0? -af volume="+Number(volume/100.0)+" -vf \""+filter+"\" -pix_fmt yuv420p "+
                (web ? "-c:v libvpx-vp9 -row-mt 1 -deadline realtime -cpu-used 5 -b:v 0 -crf 33 -c:a libopus" :
                       "-c:v libx264 -preset veryfast -crf 23 -c:a aac -movflags +faststart");
        }
        string temp=Path.Combine(Path.GetDirectoryName(target),Guid.NewGuid().ToString("N")+Path.GetExtension(target));
        try {
            string time=Number(length);
            using(var p=Start("-v error -nostdin -ss "+Number(start)+" -t "+time+" -i "+Quote(file)+" -t "+time+" "+options+" "+Quote(temp),false)) {
                string log=p.StandardError.ReadToEnd(); p.WaitForExit();
                if(p.ExitCode!=0) throw new Exception(log.Trim());
            }
            File.Move(temp,target);
        } finally { if(File.Exists(temp)) File.Delete(temp); }
    }
}

class Timeline : Control {
    public double Total, LeftTime, RightTime;
    public event Action<double> Changed;
    public double Position;
    public Bitmap[] Stills=new Bitmap[12];
    readonly double[] stillStarts=new double[12];
    public event Action ViewChanged;
    public event Action<double> Seek;
    static readonly Color green=Color.FromArgb(52,208,198);
    int drag,downX; bool moved; double offset,span;
    double viewStart,zoom=1;
    double VisibleSeconds {get{return Total/zoom;}}
    public double StillTime(int index){return viewStart+index*VisibleSeconds/Stills.Length;}
    public void SetStill(int index,double at,Bitmap image){
        if(Stills[index]!=null)Stills[index].Dispose();
        Stills[index]=image;stillStarts[index]=at;Invalidate();
    }
    public void ResetView(){viewStart=0;zoom=1;Invalidate();}
    public Timeline(){DoubleBuffered=true; Cursor=Cursors.Hand; Dock=DockStyle.Fill;}
    int X(double t){return 12+(int)Math.Round((t-viewStart)/VisibleSeconds*Math.Max(1,Width-24));}
    double Fraction(int x){return Math.Max(0,Math.Min(1,(x-12.0)/Math.Max(1,Width-24)));}
    double T(int x){return Math.Min(Total,viewStart+Fraction(x)*VisibleSeconds);}
    public void Wheel(int x,int delta,bool resize){
        if(Total<=0 || drag!=0)return;
        double previousStart=viewStart,previousZoom=zoom;
        if(resize){
            double anchor=T(x);
            zoom=Math.Max(1,Math.Min(Math.Min(128,Math.Max(1,Total*4)),zoom*Math.Pow(1.4,delta/120.0)));
            viewStart=anchor-Fraction(x)*VisibleSeconds;
        }else viewStart-=VisibleSeconds*delta/960.0;
        viewStart=Math.Max(0,Math.Min(Total-VisibleSeconds,viewStart));Invalidate();
        if((zoom!=previousZoom || viewStart!=previousStart) && ViewChanged!=null)ViewChanged();
    }
    protected override void OnPaint(PaintEventArgs e){
        base.OnPaint(e); var g=e.Graphics;
        g.FillRectangle(Brushes.DimGray,12,28,Math.Max(1,Width-24),48);
        if(Total<=0)return;
        int a=X(LeftTime),b=X(RightTime);
        using(var brush=new SolidBrush(green)) {
            for(int i=0;i<Stills.Length;i++)if(Stills[i]!=null){
                int x=X(stillStarts[i]);
                if(x>=11 && x<Width-12)
                    g.DrawImage(Stills[i],x,30,Math.Min(Width-12-x,X(stillStarts[i]+VisibleSeconds/Stills.Length)-x),44);
            }
            using(var shade=new SolidBrush(Color.FromArgb(170,0,0,0))){
                g.FillRectangle(shade,12,28,Math.Max(0,a-12),48);
                g.FillRectangle(shade,b,28,Math.Max(0,X(Total)-b),48);
            }
            g.FillRectangle(brush,a,28,b-a,2);g.FillRectangle(brush,a,74,b-a,2);
            g.FillRectangle(brush,a-4,27,8,50); g.FillRectangle(brush,b-4,27,8,50);
        }
        for(int i=0;i<=4;i++){
            double tick=viewStart+i*VisibleSeconds/4;
            string pattern=tick>=3600?@"h\:mm\:ss":@"m\:ss";
            if(VisibleSeconds<10)pattern+=@"\.ff";
            string s=TimeSpan.FromSeconds(tick).ToString(pattern);
            float w=g.MeasureString(s,Font).Width;
            g.DrawString(s,Font,Brushes.Silver,Math.Max(0,Math.Min(Width-w,X(tick)-w/2)),2);
        }
        g.DrawLine(Pens.White,X(Position),20,X(Position),82);
    }
    protected override void OnMouseDown(MouseEventArgs e){
        if(Total<=0 || e.Button!=MouseButtons.Left)return;
        int a=X(LeftTime),b=X(RightTime);
        drag=e.Y<26 ? 4 : e.X>a+6 && e.X<b-6 ? 3 : (Math.Abs(e.X-a)<Math.Abs(e.X-b)?1:2);
        downX=e.X;moved=false;span=RightTime-LeftTime; offset=T(e.X)-LeftTime; Capture=true;
        if(drag!=3)OnMouseMove(e);
    }
    protected override void OnMouseMove(MouseEventArgs e){
        if(drag==0)return;
        double t=T(e.X), min=Math.Min(0.01,Total);
        if(drag==4){if(Seek!=null)Seek(t);return;}
        if(drag==1)LeftTime=Math.Min(t,RightTime-min);
        if(drag==2)RightTime=Math.Max(t,LeftTime+min);
        if(drag==3){
            if(!moved && Math.Abs(e.X-downX)<3)return;
            moved=true;LeftTime=Math.Max(0,Math.Min(Total-span,t-offset));RightTime=Math.Min(Total,LeftTime+span);
        }
        Invalidate(); if(Changed!=null)Changed(drag==2?RightTime:LeftTime);
    }
    protected override void OnMouseCaptureChanged(EventArgs e){drag=0;base.OnMouseCaptureChanged(e);}
    protected override void OnMouseUp(MouseEventArgs e){if(drag==3 && !moved && Seek!=null)Seek(T(e.X));Capture=false;}
}

class Editor : Form,IMessageFilter {
    readonly Timeline line=new Timeline();
    readonly PictureBox frame=new PictureBox();
    readonly Label caption=new Label(),status=new Label();
    readonly ComboBox format=new ComboBox(),quality=new ComboBox(),fps=new ComboBox();
    readonly Button open=new IconButton(),save=new IconButton(),play=new IconButton();
    readonly Button reset=new IconButton();
    readonly StyledSelect languages=new StyledSelect{ItemHeight=15};
    readonly Label volumeLabel=new Label{AutoSize=true,Margin=new Padding(8,9,0,0)};
    readonly Label timelineLabel=new Label{AutoSize=true,Font=new Font("Segoe UI",11,FontStyle.Bold)};
    readonly Panel video=new Panel{Dock=DockStyle.Fill,BackColor=Color.Black};
    readonly Player player=new Player();
    readonly LevelSlider volume=new LevelSlider(false,Preferences.Number("PreviewVolume",80,100));
    readonly LevelSlider exportVolume=new LevelSlider(true,Preferences.Number("ExportVolume",100,100)){Dock=DockStyle.Right,Width=40};
    readonly Label exportLabel=new Label{Dock=DockStyle.Right,AutoSize=true};
    readonly Button levelLock=new IconButton{Dock=DockStyle.Right,Width=40,FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand};
    bool linked=Preferences.Number("LinkedVolumes",0,1)==1;
    string saveFolder=Preferences.Read("Folder","") as string;
    readonly Label counter=new Label{AutoSize=true,Margin=new Padding(8,9,16,0)};
    readonly Timer clock=new Timer{Interval=80};
    int stripVersion;
    readonly Timer stripDelay=new Timer{Interval=90};
    readonly Panel stage=new Panel();
    Panel exportLayer;
    readonly ToolTip hints=new ToolTip();
    string file; bool fetching,busy; int version;
    double wanted;
    static readonly Color lime=Color.FromArgb(52,208,198);
    static void ButtonStyle(Button b,string title,bool primary){
        b.Text=title;b.AutoSize=true;b.Height=34;b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderSize=0;
        b.BackColor=primary?lime:Color.FromArgb(52,57,65);b.ForeColor=primary?Color.Black:Color.White;b.Cursor=Cursors.Hand;
    }
    static void Options(ComboBox b,params string[] items){
        b.DropDownStyle=ComboBoxStyle.DropDownList;b.Width=125;b.Items.AddRange(items);b.SelectedIndex=0;
    }
    void ToolbarIcon(Button b,string name,bool export){
        ButtonStyle(b,"",export);b.AccessibleName=name;hints.SetToolTip(b,name);
        b.AutoSize=false;b.Size=new Size(40,40);b.Margin=new Padding(8,3,0,0);
        b.Paint+=delegate(object sender,PaintEventArgs e){
            var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.TranslateTransform(b.ClientSize.Width/2f,b.ClientSize.Height/2f);
            using(var pen=new Pen(b.Enabled?b.ForeColor:Color.DimGray,2)){
                pen.LineJoin=System.Drawing.Drawing2D.LineJoin.Round;
                if(export){g.DrawLine(pen,0,8,0,-8);g.DrawLines(pen,new[]{new Point(-7,-1),new Point(0,-8),new Point(7,-1)});}
                else if(b==reset){
                    g.DrawArc(pen,-8,-8,16,16,-90,250);
                    g.DrawLine(pen,0,-8,-4,-8);
                    g.DrawLines(pen,new[]{new Point(0,-12),new Point(-4,-8),new Point(0,-4)});
                }else {
                    g.DrawLines(pen,new[]{new Point(-10,6),new Point(-10,-8),new Point(-3,-8),new Point(0,-5),new Point(8,-5),new Point(8,-2)});
                    g.DrawPolygon(pen,new[]{new Point(-10,7),new Point(-7,-2),new Point(11,-2),new Point(8,7)});
                }
            }
        };
    }
    public bool PreFilterMessage(ref Message msg){
        if(msg.Msg!=0x020A || !line.Enabled || exportLayer!=null)return false;
        var recipient=Control.FromChildHandle(msg.HWnd);
        if(recipient==null || recipient.FindForm()!=this)return false;
        int coords=unchecked((int)msg.LParam.ToInt64());
        var point=line.PointToClient(new Point((short)coords,(short)(coords>>16)));
        if(!line.ClientRectangle.Contains(point))return false;
        long wheel=msg.WParam.ToInt64();
        line.Wheel(point.X,(short)(wheel>>16),(wheel&8)!=0);return true;
    }
    public Editor(){
        Text="FedCut"; MinimumSize=new Size(770,630);Size=new Size(980,740);StartPosition=FormStartPosition.CenterScreen;
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        BackColor=Color.FromArgb(25,28,33);ForeColor=Color.White;Font=new Font("Segoe UI",10);AllowDrop=true;
        var layout=new TableLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(24,12,24,12),ColumnCount=1,RowCount=6};
        foreach(int h in new[]{54,0,46,28,90,28})layout.RowStyles.Add(h==0?new RowStyle(SizeType.Percent,100):new RowStyle(SizeType.Absolute,h));
        Controls.Add(layout);
        var header=new Panel{Dock=DockStyle.Fill};layout.Controls.Add(header);
        var brand=new PictureBox{Dock=DockStyle.Left,Width=144,SizeMode=PictureBoxSizeMode.Zoom,AccessibleName="FedCut"};
        Action renderBrand=delegate{
            if(brand.Width<1 || brand.Height<1)return;
            var previous=brand.Image;brand.Image=BrandArtwork.Render(brand.Width,brand.Height);
            if(previous!=null)previous.Dispose();
        };
        brand.SizeChanged+=delegate{renderBrand();};renderBrand();
        brand.Disposed+=delegate{brand.Image.Dispose();};
        var head=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.RightToLeft};
        header.Controls.Add(head);header.Controls.Add(brand);
        ToolbarIcon(save,Ui.T("Export"),true);head.Controls.Add(save);
        ToolbarIcon(open,Ui.T("Open video"),false);head.Controls.Add(open);
        ToolbarIcon(reset,Ui.T("Clear editor"),false);head.Controls.Add(reset);
        Options(languages,Ui.Languages);
        languages.Font=new Font(Font.FontFamily,8.5f);
        languages.SelectedIndex=Ui.Language;
        languages.Margin=new Padding(5,12,2,0);
        head.Controls.Add(languages);
        languages.SelectedIndexChanged+=delegate{Ui.Select(languages.SelectedIndex);ApplyLanguage();};
        reset.Click+=delegate{ClearClip();};
        line.ViewChanged+=QueueStrip;
        stripDelay.Tick+=delegate{stripDelay.Stop();FillStrip(file,stripVersion);};
        stage.Dock=DockStyle.Fill;stage.BackColor=Color.FromArgb(15,17,20);layout.Controls.Add(stage);
        stage.Controls.Add(video);frame.Dock=DockStyle.Fill;frame.SizeMode=PictureBoxSizeMode.Zoom;stage.Controls.Add(frame);frame.BringToFront();
        caption.Text=Ui.T("Drop a video here");caption.Dock=DockStyle.Fill;caption.TextAlign=ContentAlignment.MiddleCenter;
        caption.Font=new Font("Segoe UI",17);stage.Controls.Add(caption);caption.BringToFront();
        var playback=new FlowLayoutPanel{Dock=DockStyle.Fill};layout.Controls.Add(playback);
        ButtonStyle(play,"▶",false);play.AutoSize=false;play.Width=42;play.AccessibleName=Ui.T("Play");playback.Controls.Add(play);playback.Controls.Add(counter);
        playback.Controls.Add(volumeLabel);playback.Controls.Add(volume);
        var trackHeading=new Panel{Dock=DockStyle.Fill};
        trackHeading.Controls.Add(timelineLabel);trackHeading.Controls.Add(exportLabel);layout.Controls.Add(trackHeading);
        var trackRow=new Panel{Dock=DockStyle.Fill};trackRow.Controls.Add(line);trackRow.Controls.Add(exportVolume);layout.Controls.Add(trackRow);
        Options(format,"MP4","WebM","GIF"); Options(quality,"480p (SD)","720p (HD)","1080p (Full HD)","1440p (2K / QHD)");quality.SelectedIndex=2;
        Options(fps,"15","24","30","60","120");fps.SelectedIndex=2;
        format.SelectedIndex=Preferences.Number("Format",0,2);
        quality.SelectedIndex=Preferences.Number("Quality",2,3);
        fps.SelectedIndex=Preferences.Number("FrameRate",2,4);
        status.TextAlign=ContentAlignment.MiddleLeft;status.Dock=DockStyle.Fill;status.AutoEllipsis=true;
        var footer=new Panel{Dock=DockStyle.Fill};footer.Controls.Add(status);footer.Controls.Add(levelLock);layout.Controls.Add(footer);
        levelLock.FlatAppearance.BorderSize=0;
        levelLock.Paint+=DrawLevelLock;
        if(linked)volume.Value=exportVolume.Value;
        levelLock.Click+=delegate{
            linked=!linked;
            if(linked)volume.Value=exportVolume.Value;
            Preferences.Set("LinkedVolumes",linked?1:0);
            UpdateLock();
        };
        ApplyLanguage();EnableEdit(false);
        open.Click+=delegate{Choose();};caption.Click+=delegate{Choose();};
        foreach(Control target in new Control[]{this,stage,caption,frame,video,line}){
            target.AllowDrop=true;
            target.DragEnter+=delegate(object s,DragEventArgs e){if(!busy && exportLayer==null && e.Data.GetDataPresent(DataFormats.FileDrop))e.Effect=DragDropEffects.Copy;};
            target.DragDrop+=delegate(object s,DragEventArgs e){var paths=e.Data.GetData(DataFormats.FileDrop) as string[];if(!busy && exportLayer==null && paths!=null && paths.Length>0)LoadFile(paths[0]);};
        }
        play.Click+=delegate{TogglePlay();};
        volume.ValueChanged+=delegate{
            if(linked && exportVolume.Value!=volume.Value)exportVolume.Value=volume.Value;
            player.Volume(volume.Value);Preferences.Set("PreviewVolume",volume.Value);UpdateLevels();
        };
        exportVolume.ValueChanged+=delegate{
            if(linked && volume.Value!=exportVolume.Value)volume.Value=exportVolume.Value;
            Preferences.Set("ExportVolume",exportVolume.Value);UpdateLevels();
        };
        clock.Tick+=delegate{
            int state=player.State;double t=player.Time;
            if(state>=5 || t>=line.RightTime){PauseAt(state==7?line.LeftTime:line.RightTime);if(state==7)status.Text=Ui.T("Could not play this file.");return;}
            if(t>=0)ShowPosition(t);
        };
        line.Seek+=PauseAt;line.Changed+=UpdateTimes;save.Click+=delegate{ExportDialog();};
        Application.AddMessageFilter(this);
        layout.Visible=false;
        var intro=new StartupLogo(layout);
        Controls.Add(intro);intro.BringToFront();
        Shown+=delegate{intro.Start();};
        FormClosed+=delegate{stripVersion++;stripDelay.Dispose();foreach(var img in line.Stills)if(img!=null)img.Dispose();Application.RemoveMessageFilter(this);hints.Dispose();clock.Stop();player.Dispose();};
        FormClosing+=delegate(object s,FormClosingEventArgs e){if(busy){e.Cancel=true;status.Text=Ui.T("Please wait for the operation to finish.");}}; 
    }
    void ApplyLanguage(){
        int chrome=SystemInformation.VerticalScrollBarWidth+8;
        int widest=0;
        foreach(string label in Ui.Languages){
            int width=TextRenderer.MeasureText(label,languages.Font,Size.Empty,TextFormatFlags.NoPadding).Width+chrome;
            if(label==languages.Text)languages.Width=width;
            widest=Math.Max(widest,width);
        }
        languages.DropDownWidth=widest;
        caption.Text=Ui.T("Drop a video here");
        UpdateLevels();UpdateLock();
        timelineLabel.Text=line.AccessibleName=Ui.T("Timeline");
        languages.AccessibleName=Ui.T("Language");hints.SetToolTip(languages,languages.AccessibleName);
        play.AccessibleName=Ui.T(player.Active?"Pause":"Play");
        foreach(var b in new[]{reset,open,save}){
            b.AccessibleName=Ui.T(b==reset?"Clear editor":b==open?"Open video":"Export");
            hints.SetToolTip(b,b.AccessibleName);
        }
        status.Text=file==null?"":SelectionLabel();
    }
    void UpdateLevels(){
        volume.AccessibleName=Ui.T("Volume");exportVolume.AccessibleName=Ui.T("Export volume");
        volumeLabel.Text=volume.AccessibleName+"  "+volume.Value+"%";
        exportLabel.Text=exportVolume.AccessibleName+"  "+exportVolume.Value+"%";
    }
    void UpdateLock(){
        levelLock.AccessibleName=Ui.T(linked?"Unlink volumes":"Link volumes");
        hints.SetToolTip(levelLock,levelLock.AccessibleName);levelLock.Invalidate();
    }
    void DrawLevelLock(object sender,PaintEventArgs e){
        var g=e.Graphics;
        g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.TranslateTransform(levelLock.Width/2f,levelLock.Height/2f);
        using(var pen=new Pen(!levelLock.Enabled?Color.Gray:linked?lime:Color.WhiteSmoke,1.7f)){
            int x=linked?-4:1;
            g.DrawArc(pen,x,-9,8,8,180,180);
            g.DrawLine(pen,x,-5,x,-1);
            g.DrawLine(pen,x+8,-5,x+8,linked?-1:-4);
            g.DrawRectangle(pen,-6,-1,12,8);g.DrawLine(pen,0,2,0,4);
        }
    }
    void ClearClip(){
        file=null;version++;stripVersion++;stripDelay.Stop();clock.Stop();player.Stop();
        line.Capture=false;line.Total=line.LeftTime=line.RightTime=line.Position=0;line.ResetView();
        for(int i=0;i<line.Stills.Length;i++)line.SetStill(i,0,null);
        var old=frame.Image;frame.Image=null;if(old!=null)old.Dispose();
        caption.Visible=true;caption.BringToFront();counter.Text=status.Text="";Text="FedCut";
        play.Text="▶";play.AccessibleName=Ui.T("Play");EnableEdit(false);
    }
    void EnableEdit(bool enabled){languages.Enabled=!busy;foreach(Control c in new Control[]{line,play,volume,exportVolume,levelLock,save,reset})c.Enabled=enabled;}
    static string Stamp(double seconds){return TimeSpan.FromSeconds(seconds).ToString(@"hh\:mm\:ss\.ff");}
    void ShowPosition(double t){line.Position=t;counter.Text=Stamp(t)+"  /  "+Stamp(line.Total);line.Invalidate();}
    void PauseAt(double t){
        clock.Stop();player.Stop();play.Text="▶";play.AccessibleName=Ui.T("Play");frame.BringToFront();ShowPosition(t);
        Preview(Math.Max(0,Math.Min(line.Total-.05,t)));
    }
    void TogglePlay(){
        if(player.Active){PauseAt(line.Position);return;}
        double start=line.Position;
        if(start<line.LeftTime || start>=line.RightTime-.01)start=line.LeftTime;
        try{video.BringToFront();player.Play(file,video.Handle,start,line.RightTime,volume.Value);play.Text="Ⅱ";play.AccessibleName=Ui.T("Pause");clock.Start();}
        catch(Exception ex){PauseAt(start);MessageBox.Show(ex.Message,"FedCut");}
    }
    void QueueStrip(){
        stripVersion++;stripDelay.Stop();stripDelay.Start();
    }
    async void FillStrip(string path,int version){
        try{
            for(int i=0;i<line.Stills.Length;i++){
                double at=line.StillTime(i);
                var img=await Task.Run(()=>Engine.Frame(path,at,true));
                if(IsDisposed || version!=stripVersion){if(img!=null)img.Dispose();return;}
                line.SetStill(i,at,img);
            }
        }catch(Exception){/* The timeline remains usable without thumbnails. */}
    }
    void Choose(){if(busy)return;using(var d=new OpenFileDialog{Title=Ui.T("Open video"),Filter=Ui.T("Videos")+"|*.mp4;*.mov;*.mkv;*.webm;*.avi;*.m4v;*.ts;*.gif|"+Ui.T("All files")+"|*.*"})if(d.ShowDialog(this)==DialogResult.OK)LoadFile(d.FileName);}
    async void LoadFile(string path){
        if(busy)return;if(player.Active)PauseAt(line.Position);busy=true;open.Enabled=false;EnableEdit(false);status.Text=Ui.T("Opening video…");
        try {
            double duration=await Task.Run(()=>Engine.Duration(path));
            if(duration<=0)throw new Exception(Ui.T("The video is too short."));
            ClearClip();file=path;line.Total=duration;line.ResetView();
            line.LeftTime=0;line.RightTime=duration;caption.Visible=false;Text="FedCut  ·  "+Path.GetFileName(file);
            UpdateTimes(0);QueueStrip();
        }catch(Exception e){MessageBox.Show(e.Message,"FedCut");status.Text=Ui.T("Could not open the file.");}
        finally{busy=false;open.Enabled=true;EnableEdit(file!=null);}
    }
    public static string DurationLabel(double seconds){
        if(seconds>0 && seconds<1)return seconds.ToString("0.##",CultureInfo.GetCultureInfo(Ui.Codes[Ui.Language]))+Ui.T(" s");
        var time=TimeSpan.FromSeconds(Math.Round(seconds,MidpointRounding.AwayFromZero));
        var parts=new System.Collections.Generic.List<string>();
        if(time.TotalHours>=1)parts.Add((int)time.TotalHours+Ui.T(" h"));
        if(time.Minutes>0)parts.Add(time.Minutes+Ui.T(" min"));
        if(time.Seconds>0 || parts.Count==0)parts.Add(time.Seconds+Ui.T(" s"));
        return String.Join(" ",parts);
    }
    string SelectionLabel(){return String.Format(Ui.T("Selected {0} of {1}"),DurationLabel(line.RightTime-line.LeftTime),DurationLabel(line.Total));}
    void UpdateTimes(double at){
        line.Invalidate();status.Text=SelectionLabel();
        PauseAt(at);
    }
    async void Preview(double at){
        wanted=at;version++;if(fetching)return;fetching=true;
        try{
            while(!IsDisposed && file!=null){
                int id=version;double pos=wanted;string path=file;
                var img=await Task.Run(()=>Engine.Frame(path,pos));
                if(IsDisposed || id!=version){if(img!=null)img.Dispose();if(IsDisposed)break;continue;}
                var old=frame.Image;frame.Image=img;if(old!=null)old.Dispose();break;
            }
        }catch(Exception e){if(!IsDisposed)status.Text=Ui.T("Preview error: ")+e.Message;}
        finally{fetching=false;}
    }
    void ExportDialog(){
        if(player.Active)PauseAt(line.Position);
        if(exportLayer!=null || busy || file==null)return;
        var editorLayout=Controls[0];
        var backdrop=new Bitmap(editorLayout.Width,editorLayout.Height);
        editorLayout.DrawToBitmap(backdrop,new Rectangle(Point.Empty,backdrop.Size));
        using(var g=Graphics.FromImage(backdrop)){
            if(frame.Image!=null){
                var area=new Rectangle(editorLayout.PointToClient(frame.PointToScreen(Point.Empty)),frame.ClientSize);
                var image=frame.Image;
                float scale=Math.Min(area.Width/(float)image.Width,area.Height/(float)image.Height);
                float w=image.Width*scale,h=image.Height*scale;
                g.FillRectangle(Brushes.Black,area);
                g.DrawImage(image,area.X+(area.Width-w)/2,area.Y+(area.Height-h)/2,w,h);
            }
            using(var shade=new SolidBrush(Color.FromArgb(140,0,0,0)))g.FillRectangle(shade,0,0,backdrop.Width,backdrop.Height);
        }
        var layer=new Panel{Dock=DockStyle.Fill,BackgroundImage=backdrop,BackgroundImageLayout=ImageLayout.Stretch};
        layer.Disposed+=delegate{backdrop.Dispose();};
        var card=new Panel{Size=new Size(670,470),BackColor=Color.FromArgb(30,34,40)};
        card.Paint+=delegate(object sender,PaintEventArgs e){
            using(var edge=new Pen(Color.FromArgb(64,72,81))){
                e.Graphics.DrawRectangle(edge,0,0,card.Width-1,card.Height-1);
                e.Graphics.DrawLine(edge,22,57,648,57);e.Graphics.DrawLine(edge,22,406,648,406);
            }
        };
        exportLayer=layer;editorLayout.Enabled=false;AllowDrop=false;
        Controls.Add(layer);layer.BringToFront();layer.Controls.Add(card);
        Action center=delegate{card.Location=new Point((layer.Width-card.Width)/2,(layer.Height-card.Height)/2);};
        layer.Resize+=delegate{center();};center();
        var title=new Label{Text=Ui.T("Export clip"),Font=new Font(Font.FontFamily,16,FontStyle.Bold),Location=new Point(19,15),AutoSize=true};
        card.Controls.Add(title);
        var still=new PictureBox{Bounds=new Rectangle(22,74,332,184),BackColor=Color.FromArgb(15,18,21),SizeMode=PictureBoxSizeMode.Zoom,Image=frame.Image==null?null:new Bitmap(frame.Image)};
        card.Controls.Add(still);
        card.Controls.Add(new Label{Text=Ui.T("Duration   ")+DurationLabel(line.RightTime-line.LeftTime),ForeColor=Color.Silver,AutoSize=true,Location=new Point(21,265)});
        ComboBox[] originals={format,quality,fps};
        ComboBox[] choices=new ComboBox[3];
        string[] labels={Ui.T("File type"),Ui.T("Quality"),Ui.T("Frame rate")};
        for(int i=0;i<choices.Length;i++){
            var box=new StyledSelect{Bounds=new Rectangle(378,94+62*i,270,30),AccessibleName=labels[i]};
            foreach(var item in originals[i].Items)box.Items.Add(item);
            box.SelectedIndex=originals[i].SelectedIndex;choices[i]=box;
            card.Controls.Add(new Label{Text=labels[i],ForeColor=Color.Silver,Location=new Point(377,71+62*i),AutoSize=true});card.Controls.Add(box);
        }
        var name=ExportField(card,22,311,626,Ui.T("File name"),false);
        var folder=ExportField(card,22,366,582,Ui.T("Save folder"),true);
        folder.Text=Directory.Exists(saveFolder)?saveFolder:Path.GetDirectoryName(file);
        var browse=new IconButton();ToolbarIcon(browse,Ui.T("Choose folder"),false);browse.Bounds=new Rectangle(612,366,36,31);
        string stem=Path.GetFileNameWithoutExtension(file)+"-clip";
        string extension="."+choices[0].Text.ToLowerInvariant();
        name.Text=stem;
        for(int i=2;File.Exists(Path.Combine(folder.Text,name.Text+extension));i++)name.Text=stem+"-"+i;
        card.Controls.Add(new Label{Text=Ui.T("File name"),ForeColor=Color.Silver,Location=new Point(21,289),AutoSize=true});
        card.Controls.Add(new Label{Text=Ui.T("Save folder"),ForeColor=Color.Silver,Location=new Point(21,344),AutoSize=true});card.Controls.Add(browse);
        Action updateRates=delegate{
            var rate=choices[2];
            if(choices[0].Text=="GIF"){
                if(rate.Text=="120")rate.SelectedItem="60";
                rate.Items.Remove("120");
            }else if(!rate.Items.Contains("120"))rate.Items.Add("120");
        };
        choices[0].SelectedIndexChanged+=delegate{updateRates();};updateRates();
        string[] keys={"Format","Quality","FrameRate"};
        for(int i=0;i<choices.Length;i++){
            int index=i;
            choices[i].SelectedIndexChanged+=delegate{
                if(choices[index].SelectedIndex<0)return;
                originals[index].SelectedItem=choices[index].SelectedItem;
                Preferences.Set(keys[index],originals[index].SelectedIndex);
            };
        }
        var cancel=new Button{Location=new Point(433,422)};
        var confirm=new Button{Location=new Point(544,422)};
        var feedback=new Label{Bounds=new Rectangle(22,414,399,48),ForeColor=Color.Salmon};
        browse.Click+=delegate{
            try{
                string selected=FolderPicker.Choose(Handle,folder.Text);
                if(selected!=null){folder.Text=saveFolder=selected;Preferences.Set("Folder",selected);feedback.Text="";}
            }catch(Exception ex){feedback.Text=ex.Message;}
        };
        ButtonStyle(cancel,Ui.T("Cancel"),false);ButtonStyle(confirm,Ui.T("Export"),true);
        cancel.AutoSize=confirm.AutoSize=false;cancel.Size=confirm.Size=new Size(104,32);
        card.Controls.Add(cancel);card.Controls.Add(confirm);card.Controls.Add(feedback);
        Action close=delegate{
            CancelButton=null;AcceptButton=null;
            if(still.Image!=null)still.Image.Dispose();
            exportLayer=null;layer.Dispose();editorLayout.Enabled=true;AllowDrop=true;save.Focus();
        };
        cancel.Click+=delegate{close();};
        confirm.Click+=delegate{
            string target;
            try{
                string ext="."+choices[0].Text.ToLowerInvariant();
                string filename=name.Text.Trim();
                if(filename.EndsWith(ext,StringComparison.OrdinalIgnoreCase))filename=filename.Substring(0,filename.Length-ext.Length);
                if(filename.Length==0 || filename.EndsWith(".") || filename.IndexOfAny(Path.GetInvalidFileNameChars())>=0 ||
                    Regex.IsMatch(filename,@"^(CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])(\.|$)",RegexOptions.IgnoreCase))
                    throw new IOException(Ui.T("Enter a valid file name."));
                target=Path.Combine(folder.Text,filename+ext);
                if(!Directory.Exists(folder.Text))throw new IOException(Ui.T("Choose an existing folder."));
                if(File.Exists(target))throw new IOException(Ui.T("A file with this name exists. Choose another name."));
            }catch(Exception ex){feedback.Text=ex.Message;return;}
            for(int i=0;i<choices.Length;i++)originals[i].SelectedIndex=choices[i].SelectedIndex;
            saveFolder=folder.Text;Preferences.Set("Folder",saveFolder);close();SaveClip(target);
        };
        CancelButton=cancel;AcceptButton=confirm;choices[0].Focus();
    }
    static TextBox ExportField(Control parent,int x,int y,int width,string label,bool readOnly){
        var shell=new Panel{Bounds=new Rectangle(x,y,width,31),BackColor=StyledSelect.Surface};
        var field=new TextBox{BorderStyle=BorderStyle.None,ReadOnly=readOnly,AccessibleName=label,BackColor=StyledSelect.Surface,
            ForeColor=Color.WhiteSmoke,Location=new Point(9,6),Width=width-18};
        shell.Paint+=delegate(object sender,PaintEventArgs e){
            using(var pen=new Pen(field.Focused?StyledSelect.Accent:Color.FromArgb(74,82,91)))e.Graphics.DrawRectangle(pen,0,0,width-1,30);
        };
        field.GotFocus+=delegate{shell.Invalidate();};field.LostFocus+=delegate{shell.Invalidate();};
        shell.Controls.Add(field);parent.Controls.Add(shell);return field;
    }
    async void SaveClip(string dest){
        string fmt=format.Text,rate=fps.Text;int q=quality.SelectedIndex,gain=exportVolume.Value;
        double start=line.LeftTime,len=line.RightTime-start;
        busy=true;EnableEdit(false);open.Enabled=false;status.Text=Ui.T("Saving clip…");
        try{await Task.Run(()=>Engine.Export(file,dest,start,len,fmt,q,rate,gain));status.Text=Ui.T("Saved: ")+dest;}
        catch(Exception e){status.Text=Ui.T("Export error: ")+e.Message;}
        finally{busy=false;EnableEdit(true);open.Enabled=true;}
    }
}
