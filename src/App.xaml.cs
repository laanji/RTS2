using System.IO;
using System.Text.Json;
using System.Windows;
namespace FlexibleManufacturing;
public partial class App : Application
{
 public static readonly JsonSerializerOptions Json = new() { WriteIndented=true, PropertyNameCaseInsensitive=true };
 protected override void OnStartup(StartupEventArgs e)
 {
  base.OnStartup(e);
  if(e.Args.Length==2 && e.Args[0]=="--ui-check")
  {
   Directory.CreateDirectory(e.Args[1]);var window=new MainWindow();
   var timeout=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromSeconds(30)};timeout.Tick+=(_,_)=>Shutdown(2);timeout.Start();
   window.CalculationFinished+=()=>
   {
    for(int i=0;i<3;i++)
    {
     window.Tabs.SelectedIndex=i;window.Topic.SelectedIndex=6;window.DiagramType.SelectedIndex=1;window.UpdateLayout();
     var bitmap=new System.Windows.Media.Imaging.RenderTargetBitmap((int)window.ActualWidth,(int)window.ActualHeight,96,96,System.Windows.Media.PixelFormats.Pbgra32);bitmap.Render(window);
     var png=new System.Windows.Media.Imaging.PngBitmapEncoder();png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));using var stream=File.Create(Path.Combine(e.Args[1],"window"+i+".png"));png.Save(stream);
    }
    timeout.Stop();window.Close();Shutdown(0);
   };
   window.Show();return;
  }
  if(e.Args.Length>0)
  {
   try
   {
    if(e.Args[0]=="--self-test") { Checks.Run(); Shutdown(0); return; }
    if(e.Args.Length!=3 || (e.Args[0]!="--export"&&e.Args[0]!="--figures")) throw new ArgumentException("--export/--figures input.json output");
    var input=JsonSerializer.Deserialize<StudyInput>(File.ReadAllText(e.Args[1]),Json)!;
    var study=TechnologyCalculator.Calculate(input);
    var capacity=CapacityCalculator.Calculate(study);
    if(e.Args[0]=="--figures")
    {
     Directory.CreateDirectory(e.Args[2]);
     void Save(int kind,int variant,string name)
     {
      var canvas=new System.Windows.Controls.Canvas{Width=1400,Height=900,Background=System.Windows.Media.Brushes.White};
      DiagramRenderer.Draw(canvas,study,capacity,kind,variant);
      int height=(int)Math.Ceiling(canvas.Height);
      canvas.Height=height;canvas.Measure(new Size(1400,height));canvas.Arrange(new Rect(0,0,1400,height));canvas.UpdateLayout();
      var bitmap=new System.Windows.Media.Imaging.RenderTargetBitmap(1400,height,96,96,System.Windows.Media.PixelFormats.Pbgra32);bitmap.Render(canvas);
      var png=new System.Windows.Media.Imaging.PngBitmapEncoder();png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));using var stream=File.Create(Path.Combine(e.Args[2],name+".png"));png.Save(stream);
     }
     for(int i=0;i<study.Variants.Count;i++)Save(0,i,"ots"+i);
     Save(1,0,"sks");Save(3,0,"condensation");for(int i=0;i<study.Groups.Count;i++)Save(2,i,"group"+i);
    }
    else File.WriteAllText(e.Args[2],JsonSerializer.Serialize(new { Study=study, Capacity=capacity },Json));
    Shutdown(0);
   }
   catch(Exception ex) { File.WriteAllText("error.txt",ex.ToString());Shutdown(1); }
   return;
  }
  new MainWindow().Show();
 }
}
