using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

sealed class IconButton : Button {
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;
        var state=g.Save();
        base.OnPaint(e);
        g.Restore(state);
        if(Parent==null || Width<2 || Height<2)return;

        float diameter=Math.Min(Width,Height)*0.25f;
        using(var corners=new GraphicsPath(FillMode.Alternate))
        using(var background=new SolidBrush(Parent.BackColor)){
            corners.AddRectangle(Rectangle.Inflate(ClientRectangle,2,2));
            corners.StartFigure();
            corners.AddArc(0,0,diameter,diameter,180,90);
            corners.AddArc(Width-diameter,0,diameter,diameter,270,90);
            corners.AddArc(Width-diameter,Height-diameter,diameter,diameter,0,90);
            corners.AddArc(0,Height-diameter,diameter,diameter,90,90);
            corners.CloseFigure();
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.FillPath(background,corners);
        }
    }
}
