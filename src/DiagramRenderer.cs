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
  if(kind==3){Condensation(r);return;}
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
 static void Condensation(StudyResult r)
 {
  Text(35,20,"Конденсація графа ГВМ A*",27);
  Text(35,65,"Кожен блок відповідає сильному компоненту; внутрішні зв’язки згорнуто.",20);
  var comps=r.ModuleComponents;int count=comps.Count;
  var owner=new int[r.Modules.Length];for(int i=0;i<count;i++)foreach(int m in comps[i])owner[m]=i;
  var edges=(from a in Enumerable.Range(0,r.Modules.Length) from b in Enumerable.Range(0,r.Modules.Length) where r.Adjacency[a][b]>0&&owner[a]!=owner[b] select (a:owner[a],b:owner[b])).Distinct().ToArray();
  var remaining=Enumerable.Range(0,count).ToList();var order=new List<int>();
  while(remaining.Count>0){int next=remaining.First(x=>!edges.Any(e=>e.b==x&&remaining.Contains(e.a)));order.Add(next);remaining.Remove(next);}
  double boxY=Math.Max(350,180+24*edges.Length);canvas.Height=boxY+300;
  var position=order.Select((c,i)=>(c,i)).ToDictionary(x=>x.c,x=>x.i);
  double step=1280.0/count,w=Math.Min(185,step-20);double X(int c)=>60+position[c]*step;
  int lane=0;foreach(var e in edges){double a=X(e.a)+w*.7,b=X(e.b)+w*.3,y=135+lane++*24;Line(a,boxY,a,y);Line(a,y,b,y);Line(b,y,b,boxY,arrow:true);}
  foreach(int c in order)Box(X(c),boxY,w,100,string.Join(" ",comps[c].Select(m=>$"M{m+1}")),comps[c].Length>1?"#DCEEDC":"#E5EEF8");
  var blocks=comps.Where(c=>c.Length>1).Select(c=>"{"+string.Join(", ",c.Select(m=>$"M{m+1}"))+"}");
  Text(35,boxY+160,"Групи взаємопов’язаних ГВМ для спільного компонування: "+string.Join("; ",blocks),20);
  Text(35,boxY+205,"Згортання використано для аналізу розміщення; склад і кількість окремих ГВМ зберігаються.",20);
 }
 static void Layout(StudyResult r,CapacityResult c)
 {
  int count(string name)=>c.Equipment.First(e=>e.Name==name).Accepted;
  var blue=(Brush)new BrushConverter().ConvertFromString("#28739A")!;
  var gold=(Brush)new BrushConverter().ConvertFromString("#B67B16")!;
  var ink=(Brush)new BrushConverter().ConvertFromString("#243447")!;
  int rows=(r.Modules.Length+1)/2, zr=count("Суміщені позиції З/Р"), checks=count("Позиції контролю");
  double top=200, bottom=Math.Max(790,top+Math.Max(rows*145,(zr+checks)*88));
  canvas.Height=bottom+190;
  void Label(double x,double y,string value,double size=18,bool bold=false){Text(x,y,value,size,ink);((TextBlock)canvas.Children[^1]).FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal;}
  void Rect(double x,double y,double w,double h,string fill,string border="#D9E2EA",double radius=8){var v=new Rectangle{Width=w,Height=h,Fill=(Brush)new BrushConverter().ConvertFromString(fill)!,Stroke=(Brush)new BrushConverter().ConvertFromString(border)!,RadiusX=radius,RadiusY=radius};Canvas.SetLeft(v,x);Canvas.SetTop(v,y);canvas.Children.Add(v);}
  void Dot(double x,double y,Brush color){var v=new Ellipse{Width=8,Height=8,Fill=color,Stroke=Brushes.White,StrokeThickness=1};Canvas.SetLeft(v,x-4);Canvas.SetTop(v,y-4);canvas.Children.Add(v);}
  void Loop(double x,double xx,double y,double yy,Brush color){Line(x,y,xx,y,color);Line(xx,y,xx,yy,color);Line(xx,yy,x,yy,color);Line(x,yy,x,y,color);if(color==gold){Line(x,y+205,x,y+140,color,arrow:true);Line(xx,yy-205,xx,yy-140,color,arrow:true);}else{Line(x,y+140,x,y+205,color,arrow:true);Line(xx,yy-140,xx,yy-205,color,arrow:true);}}
  void Device(double x,double y,string label,bool robot){var color=robot?gold:blue;Rect(x-15,y-14,30,28,robot?"#FFF3D5":"#E5F1F8",robot?"#B67B16":"#28739A",4);if(robot){Line(x-6,y+6,x,y-4,color);Line(x,y-4,x+9,y+1,color);Dot(x,y-4,color);}else{Line(x-8,y-4,x+8,y-4,color);Line(x-8,y+4,x+8,y+4,color);}Label(robot && x==1145?x-90:x+21,y-10,x==555?label.Replace(" №","\n№"):label,x==555?12:14,true);((TextBlock)canvas.Children[^1]).Background=Brushes.White;if(x==555)((TextBlock)canvas.Children[^1]).MaxWidth=60;}
  Label(35,20,"Структурно-компонувальна схема ГВС",30,true);
  Label(35,65,"Потоки деталей та інструментів",19);
  // External tool input/output uses the lifting device; RA-1 serves the ASI internally.
  Box(740,18,180,66,"Зовнішня касета\nінструментів","#FFF5DE");
  string liftRate=(Math.Ceiling(c.Values["LiftThroughput"]*100)/100).ToString("0.00",System.Globalization.CultureInfo.GetCultureInfo("uk-UA"));
  Box(965,18,225,66,$"Підйомний пристрій\n≥ {liftRate} інстр./год","#FFF0CA");
  Line(920,51,965,51,gold,arrow:true,dash:true);Line(938,51,920,51,gold,arrow:true,dash:true);
  Rect(25,112,300,bottom-82,"#F6F9FC");Rect(345,112,160,bottom-82,"#F5F7F9");Rect(525,112,650,bottom-82,"#F8FAFC");Rect(1195,112,180,bottom-82,"#FFFBF1");
  Label(45,130,"ЗАВАНТАЖЕННЯ / КОНТРОЛЬ",16,true);Label(365,130,"СКЛАД ДЕТАЛЕЙ",16,true);Label(550,130,"ОБРОБНА ЗОНА",16,true);Label(1210,130,"ІНСТРУМЕНТИ",16,true);
  Loop(245,290,top-15,bottom,blue);Loop(555,1035,top-15,bottom,blue);
  // The tool loop connects the service points of both module rows and the tool store.
  Loop(835,1145,top-35,bottom+15,gold);
  Rect(370,top,110,bottom-top,"#E9EEF2");Label(391,top+18,"АСД",26,true);Label(382,top+60,$"{c.Values["WarehouseCells"]:0} комірки",17);
  Rect(1220,top,130,bottom-top,"#FFF0CA","#DAC48F");Label(1244,top+18,"АСІ",26,true);Label(1233,top+60,$"{c.Values["ToolStock"]:0} місця",17);
  Line(1190,51,1370,51,gold,dash:true);Line(1370,51,1370,top-15,gold,dash:true);
  Line(1370,top-15,1285,top-15,gold,dash:true);Line(1285,top-15,1285,top,gold,arrow:true,dash:true);
  Line(1208,51,1190,51,gold,arrow:true,dash:true);Dot(1285,top,gold);
  double exchange=top+(bottom-top)*.5;
  Line(290,exchange,370,exchange,blue);Line(480,exchange,555,exchange,blue);
  Line(1145,exchange,1220,exchange,gold,dash:true);Dot(1145,exchange,gold);Dot(1220,exchange,gold);
  for(int i=0;i<zr+checks;i++){double y=top+20+i*(bottom-top-90)/Math.Max(1,zr+checks-1);Rect(45,y,150,54,i<zr?"#EAE5F3":"#E5F0E8");Label(62,y+15,i<zr?$"З/Р {i+1}":$"Контроль {i-zr+1}",19,true);Line(195,y+27,245,y+27,blue);Dot(245,y+27,blue);}
  var order=r.Variants[r.BestIndex].Order;
  for(int i=0;i<order.Length;i++){int m=order[i];bool left=i<rows;double x=left?640:875,y=top+15+(left?i:order.Length-1-i)*(bottom-top-125)/Math.Max(1,rows-1),tx=left?835:1145;Rect(x,y,155,88,"#FFFFFF");Label(x+13,y+10,$"ГВМ {m+1}",23,true);Text(x+13,y+44,string.Join(" ",r.Modules[m]),17,ink);((TextBlock)canvas.Children[^1]).MaxWidth=130;Line(left?555:x+155,y+28,left?x:1035,y+28,blue);Line(x+155,y+63,tx,y+63,gold,dash:true);Dot(tx,y+63,gold);}
  void Fleet(int n,double x,double y,double spacing,string type,bool robot){for(int i=0;i<n;i++)Device(x,y+i*spacing,$"{type} №{i+1}",robot);}
  Fleet(count("АТМ з боку З/Р і К"),245,bottom-50,-48,"АТМ З/Р",false);
  Fleet(count("АТМ з боку ГВМ"),555,bottom-30,-48,"АТМ ГВМ",false);
  Fleet(count("РА-2 з боку ГВМ"),1145,bottom-30,-48,"РА-2",true);
  Fleet(count("РА-1 усередині АСІ"),1240,bottom-45,-48,"РА-1",true);
  double legend=bottom+55;
  Line(40,legend+10,95,legend+10,blue,arrow:true);Label(110,legend,"Рух АТМ з деталями",17);
  Line(440,legend+10,495,legend+10,gold,arrow:true);Label(510,legend,"Рух РА-2 з інструментами",17);
  Line(940,legend+10,995,legend+10,gold,dash:true);Dot(995,legend+10,gold);Label(1010,legend,"Передача інструментів",17);
  Label(40,legend+38,$"ГВМ: {r.Modules.Length}     З/Р: {zr}     Контроль: {checks}     АТМ: {count("АТМ з боку З/Р і К")} + {count("АТМ з боку ГВМ")}     РА-2: {count("РА-2 з боку ГВМ")}     РА-1: {count("РА-1 усередині АСІ")}",18,true);
  Label(40,legend+75,"Точки позначають місця обміну; перетини без точок не є з’єднаннями. Позиції транспорту умовні. Без масштабу.",16);
 }
}
