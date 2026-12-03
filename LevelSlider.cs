using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

sealed class LevelSlider : Control {
    readonly bool vertical;
    int level;
    public event EventHandler ValueChanged;
    public int Value {
        get{return level;}
        set{
            int next=Math.Max(0,Math.Min(100,value));
            if(level==next)return;
            level=next;Invalidate();
            if(ValueChanged!=null)ValueChanged(this,EventArgs.Empty);
        }
    }
    public LevelSlider(bool vertical,int value){
        this.vertical=vertical;level=value;DoubleBuffered=true;TabStop=true;Cursor=Cursors.Hand;
        AccessibleRole=AccessibleRole.Slider;Size=new Size(130,30);
        SetStyle(ControlStyles.ResizeRedraw|ControlStyles.Selectable,true);
    }
    int Span {get{return Math.Max(1,(vertical?Height:Width)-18);}}
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
        var start=vertical?new PointF(Width/2f,Height-9):new PointF(9,Height/2f);
        var end=vertical?new PointF(start.X,9):new PointF(Width-9,start.Y);
        float fraction=level/100f;
        var thumb=new PointF(start.X+(end.X-start.X)*fraction,start.Y+(end.Y-start.Y)*fraction);
        using(var rail=new Pen(Color.FromArgb(70,77,85),4))
        using(var fill=new Pen(Enabled?Color.FromArgb(52,208,198):Color.DimGray,4)){
            rail.StartCap=rail.EndCap=fill.StartCap=fill.EndCap=LineCap.Round;
            g.DrawLine(rail,start,end);g.DrawLine(fill,start,thumb);
            g.FillEllipse(Enabled?Brushes.WhiteSmoke:Brushes.Gray,thumb.X-5,thumb.Y-5,10,10);
        }
        if(Focused && ShowFocusCues)ControlPaint.DrawFocusRectangle(g,ClientRectangle);
    }
    void SetAt(Point p){Value=(int)Math.Round(100.0*(vertical?Height-9-p.Y:p.X-9)/Span);}
    protected override void OnMouseDown(MouseEventArgs e){if(e.Button==MouseButtons.Left){Focus();Capture=true;SetAt(e.Location);}}
    protected override void OnMouseMove(MouseEventArgs e){if(Capture)SetAt(e.Location);}
    protected override void OnMouseUp(MouseEventArgs e){Capture=false;}
    protected override bool IsInputKey(Keys k){return k==Keys.Left||k==Keys.Right||k==Keys.Up||k==Keys.Down||base.IsInputKey(k);}
    protected override void OnKeyDown(KeyEventArgs e){
        switch(e.KeyCode){case Keys.Left:case Keys.Down:Value--;break;case Keys.Right:case Keys.Up:Value++;break;
        case Keys.Home:Value=0;break;case Keys.End:Value=100;break;default:base.OnKeyDown(e);return;}e.Handled=true;
    }
}
