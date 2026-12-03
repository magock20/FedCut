using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Xml.Linq;

static class BrandArtwork {
    static double Number(XElement e,string attribute){
        return double.Parse(e.Attribute(attribute).Value,CultureInfo.InvariantCulture);
    }
    // The supplied artwork consists of a rounded tile and filled SVG paths.
    public static DrawingGroup Vector(bool icon=false){
        XElement root;
        using(var stream=typeof(BrandArtwork).Assembly.GetManifestResourceStream("FedCut.Logo"))
            root=XElement.Load(stream);
        var ns=root.Name.Namespace;
        var tile=root.Element(ns+"rect");
        var tileBounds=new Rect(Number(tile,"x"),Number(tile,"y"),Number(tile,"width"),Number(tile,"height"));
        var drawing=new DrawingGroup();
        using(var dc=drawing.Open()){
            dc.DrawRoundedRectangle(Fill(tile),null,tileBounds,Number(tile,"rx"),Number(tile,"rx"));
            var groups=root.Elements(ns+"g");
            foreach(var group in icon?groups.Take(1):groups){
                var brush=Fill(group);
                foreach(var path in group.Elements(ns+"path"))
                    dc.DrawGeometry(brush,null,Geometry.Parse(path.Attribute("d").Value));
            }
        }
        drawing.Freeze();return drawing;
    }
    public static Bitmap Render(int width,int height,bool icon=false){
        var art=Vector(icon);
        var bounds=icon?art.Bounds:new Rect(0,0,1080,366);
        double scale=Math.Min(width/bounds.Width,height/bounds.Height);
        var drawing=new DrawingVisual();
        using(var dc=drawing.RenderOpen()){
            dc.PushTransform(new MatrixTransform(scale,0,0,scale,(width-bounds.Width*scale)/2-bounds.X*scale,(height-bounds.Height*scale)/2-bounds.Y*scale));
            dc.DrawDrawing(art);dc.Pop();
        }
        var target=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
        target.Render(drawing);
        var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(target));
        using(var bytes=new MemoryStream()){
            encoder.Save(bytes);bytes.Position=0;
            using(var bitmap=new Bitmap(bytes))return new Bitmap(bitmap);
        }
    }
    static System.Windows.Media.Brush Fill(XElement e){
        return (System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFromString(e.Attribute("fill").Value);
    }
}
