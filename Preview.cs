using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
partial class Workshop{
    public void PreviewPages(string dir){
        var child=(FrameworkElement)Content;
        for(int i=0;i<4;i++){
            if(i==1)expanded.Add(cat.Mods[0].Id);
            Go(i);child.Measure(new Size(1030,720));child.Arrange(new Rect(0,0,1030,720));child.UpdateLayout();
            var b=new RenderTargetBitmap(1030,720,96,96,PixelFormats.Pbgra32);
            b.Render(child);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(b));
            using var output=File.Create(Path.Combine(dir,i+".png"));encoder.Save(output);
        }
    }
}
