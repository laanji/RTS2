using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
namespace FlexibleManufacturing;
public static class DiagramRenderer
{
 static Canvas canvas=null!;
 static void Text(double x,double y,string text,double size=18,Brush? color=null){var t=new TextBlock{Text=text,FontSize=size,Foreground=color??Brushes.Black,TextWrapping=TextWrapping.Wrap,MaxWidth=1320};Canvas.SetLeft(t,x);Canvas.SetTop(t,y);canvas.Children.Add(t);}
 static void Box(double x,double y,double w,double h,string text,string fill="#E5EEF8") {var r=new Rectangle{Width=w,Height=h,Stroke=Brushes.SlateGray,Fill=(Brush)new BrushConverter().ConvertFromString(fill)!,RadiusX=4,RadiusY=4};Canvas.SetLeft(r,x);Canvas.SetTop(r,y);canvas.Children.Add(r);Text(x+8,y+6,text,18);((TextBlock)canvas.Children[^1]).MaxWidth=w-16;}
 static void Line(double x,double y,double xx,double yy,Brush? color=null,bool arrow=false,bool dash=false)
 {
  color??=Brushes.SteelBlue;var l=new Line{X1=x,Y1=y,X2=xx,Y2=yy,Stroke=color,StrokeThickness=2};if(dash)l.StrokeDashArray=new DoubleCollection{4,3};canvas.Children.Add(l);
  if(arrow){double a=Math.Atan2(yy-y,xx-x);var p=new Polygon{Fill=color,Points=new PointCollection{new(xx,yy),new(xx-12*Math.Cos(a-.45),yy-12*Math.Sin(a-.45)),new(xx-12*Math.Cos(a+.45),yy-12*Math.Sin(a+.45))}};canvas.Children.Add(p);}
 }
 public static void Draw(Canvas target,StudyResult r,CapacityResult capacity,int kind,int variant)
 {
  canvas=target;canvas.Children.Clear();canvas.Height=900;
  if(kind==1){Layout(r,capacity);return;}
  if(kind==2){Group(r,variant%r.Groups.Count);return;}
  var v=r.Variants[Math.Min(variant,r.Variants.Count-1)];int n=r.Modules.Length;double step=1280.0/n,w=Math.Min(135,step-14);
  Text(35,20,$"ОТС ГВС — варіант {variant+1}; L = {v.Length}",26);Text(35,62,"Номери біля стрілок — деталі. Прямі зв’язки — зверху, зворотні — знизу.",19);
  var pos=new int[n];for(int i=0;i<n;i++)pos[v.Order[i]]=i;
  var edges=(from a in Enumerable.Range(0,n) from b in Enumerable.Range(0,n) where r.Adjacency[a][b]>0 select (a,b)).ToArray();
  var topCount=new int[n];var bottomCount=new int[n];var topUsed=new int[n];var bottomUsed=new int[n];
  foreach(var (a,b) in edges){var count=pos[a]<pos[b]?topCount:bottomCount;count[a]++;count[b]++;}
  double X(int m)=>60+pos[m]*step;
  double Port(int m,bool below){var used=below?bottomUsed:topUsed;var count=below?bottomCount:topCount;return X(m)+10+(++used[m])*(w-20)/(count[m]+1);}
  int forward=0,back=0;double lane=Math.Min(28,270.0/Math.Max(1,edges.Count(e=>pos[e.a]<pos[e.b])));
  foreach(var (a,b) in edges)
  {
   bool rev=pos[a]>pos[b];double ax=Port(a,rev),bx=Port(b,rev),y=rev?555+(back++)*28:112+(forward++)*lane,anchor=rev?510:430;Brush color=rev?Brushes.Firebrick:Brushes.SteelBlue;
   Line(ax,anchor,ax,y,color);Line(ax,y,bx,y,color);Line(bx,y,bx,anchor,color,true);
   string ids=string.Join(",",Enumerable.Range(0,r.ModuleRoutes.Length).Where(i=>r.ModuleRoutes[i].Zip(r.ModuleRoutes[i].Skip(1)).Any(p=>p.First==a&&p.Second==b)).Select(i=>i+1));
   var label=new TextBlock{Text=ids,FontSize=19,Background=Brushes.White,Padding=new Thickness(5,0,5,0),Foreground=Brushes.Black};label.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));Canvas.SetLeft(label,(ax+bx-label.DesiredSize.Width)/2);Canvas.SetTop(label,y-label.DesiredSize.Height/2);canvas.Children.Add(label);
  }
  for(int i=0;i<n;i++)
  {
   double x=60+i*step;var rect=new Rectangle{Width=w,Height=80,Fill=Brushes.White,Stroke=Brushes.Black,StrokeThickness=2};Canvas.SetLeft(rect,x);Canvas.SetTop(rect,430);canvas.Children.Add(rect);
   Text(x+8,434,$"M{v.Order[i]+1}",21);((TextBlock)canvas.Children[^1]).FontWeight=FontWeights.Bold;
   Text(x+8,462,string.Join(' ',r.Modules[v.Order[i]]),18);((TextBlock)canvas.Children[^1]).MaxWidth=w-16;
  }
  Brush green=new SolidColorBrush(Color.FromRgb(75,112,48));double baseY=back==0?560:555+(back-1)*28+65;int entry=0;
  foreach(int m in v.Order)
  {
   int[] details=Enumerable.Range(0,r.ModuleRoutes.Length).Where(i=>r.ModuleRoutes[i][0]==m).Select(i=>i+1).ToArray();if(details.Length==0)continue;
   double y=baseY+entry++*33,x=X(m)+12;Line(15,y,x,y,green);Line(x,y,x,510,green,true);Text(20,y+3,"Вхід: "+string.Join(',',details),18);
  }
  double exitBase=baseY+entry*33+40;int exit=0;
  foreach(int m in v.Order.Reverse())
  {
   int[] details=Enumerable.Range(0,r.ModuleRoutes.Length).Where(i=>r.ModuleRoutes[i][^1]==m).Select(i=>i+1).ToArray();if(details.Length==0)continue;
   double y=exitBase+exit++*33,x=X(m)+w-12;Line(x,510,x,y,green);Line(x,y,1360,y,green,true);Text(1000,y+3,"Вихід: "+string.Join(',',details),18);var label=(TextBlock)canvas.Children[^1];label.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));Canvas.SetLeft(label,1360-label.DesiredSize.Width);
  }
  double footer=exitBase+exit*33+30;canvas.Height=footer+55;Text(35,footer,$"Зворотних дуг: {v.BackLinks}; переходів по них: {v.BackMoves}. Перетини без вузла не є з’єднаннями.",18);
 }
 static void Group(StudyResult r,int index)
 {
  var g=r.Groups[index];Text(35,25,$"Технологічна структура групи {index+1}: {TechnologyCalculator.Ids(g.Members)}",26);
  Text(35,70,"Операції — зліва направо за першою появою. Переходи зберігають усі маршрути групи.",21);
  int n=g.Operations.Length;int upCount=g.Links.Count(e=>e.To<e.From),downCount=g.Links.Count(e=>e.To>e.From+1);
  double step=1240.0/Math.Max(1,n-1),radius=Math.Min(36,step*.27),laneStep=Math.Min(31,200.0/Math.Max(1,Math.Max(upCount,downCount)-1));
  double cy=upCount>0?240+(upCount-1)*laneStep:205;
  double X(int i)=>80+i*step;
  int upper=0,lower=0;
  var palette=new[]{Brushes.SteelBlue,Brushes.DarkCyan,Brushes.DarkSlateBlue,Brushes.DarkGreen};
  foreach(var e in g.Links.OrderBy(e=>Math.Abs(e.To-e.From)))
  {
   if(e.To==e.From+1){Line(X(e.From)+radius,cy,X(e.To)-radius,cy,Brushes.Black,true);continue;}
   bool reverse=e.To<e.From;int lane=reverse?upper++:lower++;double y=reverse?cy-90-lane*laneStep:cy+90+lane*laneStep;
   double offset=((e.From*3+e.To)%5-2)*7;double ax=X(e.From)+offset,bx=X(e.To)-offset;
   double anchor=cy+(reverse?-radius:radius);Brush color=reverse?Brushes.Firebrick:palette[lane%palette.Length];
   Line(ax,anchor,ax,y,color);Line(ax,y,bx,y,color);Line(bx,y,bx,anchor,color,true);
  }
  for(int i=0;i<n;i++)
  {
   var node=new Ellipse{Width=2*radius,Height=2*radius,Fill=Brushes.White,Stroke=Brushes.Black,StrokeThickness=2};Canvas.SetLeft(node,X(i)-radius);Canvas.SetTop(node,cy-radius);canvas.Children.Add(node);
   var label=new TextBlock{Text=g.Operations[i],FontFamily=new FontFamily("Times New Roman"),FontSize=25,FontWeight=FontWeights.Bold};label.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));Canvas.SetLeft(label,X(i)-label.DesiredSize.Width/2);Canvas.SetTop(label,cy-label.DesiredSize.Height/2);canvas.Children.Add(label);
  }
  double footer=cy+(downCount>0?90+(downCount-1)*laneStep:radius)+65;canvas.Height=footer+65;
  Text(35,footer,"Червоні лінії над рядом — повернення до попередніх операцій; інші обходи — під рядом.",20);
 }
 static void Layout(StudyResult r,CapacityResult c)
 {
  int count(string name)=>c.Equipment.First(e=>e.Name==name).Accepted;
  Text(35,20,"Структурно-компонувальна схема ГВС",28);Text(35,62,"З/Р і К ← транспорт → АСД ← транспорт → ГВМ ← РА-2 → АСІ",20);
  Box(400,160,95,590,$"АСД\n{c.Values["WarehouseCells"]:0}\nкомірок","#EEEEEE");
  Box(1200,160,95,590,$"АСІ\n{c.Values["ToolStock"]:0}\nмісць","#FFF3CF");
  foreach(var pair in new[]{(235.0,285.0),(550.0,1050.0)}){double x=pair.Item1,xx=pair.Item2;Line(x,150,x,750);Line(x,750,xx,750);Line(xx,750,xx,150);Line(xx,150,x,150);Line(x,360,x,440,arrow:true);Line(xx,550,xx,470,arrow:true);}
  var tool=Brushes.DarkGoldenrod;
  Line(845,130,1140,130,tool);Line(1140,130,1140,770,tool);
  Line(1140,770,845,770,tool);Line(845,770,845,130,tool);
  Line(1140,350,1140,430,tool,arrow:true);Line(845,550,845,470,tool,arrow:true);
  void Transfer(double x,double y){var mark=new Ellipse{Width=9,Height=9,Fill=tool,Stroke=Brushes.White,StrokeThickness=1};Canvas.SetLeft(mark,x-4.5);Canvas.SetTop(mark,y-4.5);canvas.Children.Add(mark);}
  Line(285,470,400,470);Line(495,470,550,470);Line(1140,470,1200,470,Brushes.DarkGoldenrod,dash:true);
  int zr=count("Суміщені позиції З/Р"),k=count("Позиції контролю");int stations=zr+k;
  for(int i=0;i<stations;i++){double y=175+i*555.0/Math.Max(1,stations);Box(35,y,155,Math.Min(62,500.0/stations),i<zr?$"З/Р {i+1}":$"К {i-zr+1}",i<zr?"#E8E0F0":"#DCECD7");Line(190,y+20,235,y+20);}
  int rows=(r.Modules.Length+1)/2;var order=r.Variants[r.BestIndex].Order;
  for(int i=0;i<order.Length;i++){int m=order[i];bool left=i<rows;double x=left?670:875,y=180+(i%rows)*550.0/Math.Max(1,rows);Box(x,y,150,Math.Min(72,500.0/rows),$"ГВМ {m+1}\n{string.Join(' ',r.Modules[m])}");Line(left?550:x+150,y+25,left?x:1050,y+25);double tx=left?845:1140;Line(x+150,y+45,tx,y+45,tool,dash:true);Transfer(tx,y+45);}
  Transfer(1140,470);Transfer(1200,470);
  void Vehicles(string label,int number,double x,double y,double gap,string fill){for(int i=0;i<number;i++){Box(x,y+i*gap,105,32,$"{label} №{i+1}",fill);((TextBlock)canvas.Children[^1]).FontSize=13;}}
  Vehicles("АТМ З/Р",count("АТМ з боку З/Р і К"),210,610,38,"#D8CBEB");
  Vehicles("АТМ ГВМ",count("АТМ з боку ГВМ"),510,590,80,"#D8CBEB");
  Vehicles("РА-2",count("РА-2 з боку ГВМ"),1090,590,80,"#FFE6A6");
  Vehicles("РА-1",count("РА-1 усередині АСІ"),1190,590,40,"#FFE6A6");
  Text(40,790,$"АТМ З/Р–К: {count("АТМ з боку З/Р і К")}; АТМ ГВМ: {count("АТМ з боку ГВМ")}; РА-1: {count("РА-1 усередині АСІ")}; РА-2: {count("РА-2 з боку ГВМ")}",19);
  Text(40,820,"Сині траси — АТМ; золотисті суцільні — рух РА-2; золотистий пунктир — передача інструментів.",18);
  Text(40,850,"Золотисті точки — місця передачі. Перетин без точки не є з’єднанням. Компонування без масштабу.",18);
 }
}

