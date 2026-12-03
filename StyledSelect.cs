using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

sealed class StyledSelect : ComboBox {
    public static readonly Color Surface=Color.FromArgb(43,48,55);
    public static readonly Color Accent=Color.FromArgb(52,208,198);
    public StyledSelect(){
        DropDownStyle=ComboBoxStyle.DropDownList;DrawMode=DrawMode.OwnerDrawFixed;
        FlatStyle=FlatStyle.Flat;BackColor=Surface;ForeColor=Color.WhiteSmoke;ItemHeight=23;
    }
    protected override void OnDrawItem(DrawItemEventArgs e){
        if(e.Index<0)return;
        bool selected=(e.State&DrawItemState.Selected)!=0;
        using(var fill=new SolidBrush(selected?Color.FromArgb(39,77,77):Surface))e.Graphics.FillRectangle(fill,e.Bounds);
        var area=e.Bounds;area.X+=6;area.Width-=8;
        TextRenderer.DrawText(e.Graphics,GetItemText(Items[e.Index]),Font,area,selected?Accent:ForeColor,
            TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPadding);
    }
    protected override void WndProc(ref Message m){
        base.WndProc(ref m);
        bool print=m.Msg==0x0317 || m.Msg==0x0318;
        if(m.Msg!=0x000F && !print)return;
        using(var g=print && m.WParam!=IntPtr.Zero?Graphics.FromHdc(m.WParam):Graphics.FromHwnd(Handle)){
            g.Clear(Surface);
            TextRenderer.DrawText(g,Text,Font,new Rectangle(7,0,Math.Max(1,Width-25),Height),Enabled?ForeColor:Color.Gray,
                TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPadding);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            using(var border=new Pen(Focused?Accent:Color.FromArgb(74,82,91)))g.DrawRectangle(border,0,0,Width-1,Height-1);
            int x=Width-12,y=Height/2;
            using(var pen=new Pen(Focused?Accent:Color.Silver,1.5f))g.DrawLines(pen,new[]{new Point(x-3,y-1),new Point(x,y+2),new Point(x+3,y-1)});
        }
    }
}
