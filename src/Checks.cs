using System.IO;
using System.Text.Json;
namespace FlexibleManufacturing;
public static class Checks
{
 public static void Run()
 {
  void Check(bool test,string msg){if(!test)throw new Exception(msg);}
  var ng=JsonSerializer.Deserialize<StudyInput>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"Data","НГ.json")),App.Json)!;
  var r=TechnologyCalculator.Calculate(ng);
  Check(r.Groups.Count==4&&r.Modules.Length==8,"Групи / модулі НГ");
  Check(r.ModuleRoutes.Sum(x=>x.Length)==44&&r.Frequencies.Sum(x=>x.Sum())==30,"Переходи НГ");
  Check(r.Variants.Select(v=>v.Length).SequenceEqual(new long[]{123,77,67,50,65}),"Варіанти НГ");
  Check(r.ExaminedOrders==40320 && r.Variants[r.BestIndex].Length==65,"Повний перебір і вибір НГ");
  Check(r.Variants[r.BestIndex].BackMoves==2 && r.Variants[r.BestIndex].BackLinks==2,"Зворотні переходи НГ");
  for(int a=0;a<r.Operations.Length;a++)Check(r.Modules.Count(m=>m.Contains(r.Operations[a]))==1,"Покриття операцій");
  foreach(int n in new[]{1,3,7,14})
  {
   var x=TechnologyCalculator.Calculate(new(){Routes=ng.Routes.Take(n).ToArray()});
   Check(x.ModuleRoutes.Length==n&&x.Modules.Length>0,"Зміна кількості маршрутів");
   for(int i=0;i<n;i++)Check(x.ModuleRoutes[i].All(m=>m>=0&&m<x.Modules.Length),"Індекс ГВМ");
  }
  var custom=TechnologyCalculator.Calculate(new(){Routes=new[]{new[]{"A","B","A"},new[]{"B","C"}},Groups=new[]{new[]{1,2}},ModuleLimit=1});
  Check(custom.Modules.Length==3&&custom.ModuleRoutes[0].Length==3,"Довільні назви і повторні відвідування");
  var large=TechnologyCalculator.Calculate(new(){Routes=new[]{Enumerable.Range(0,10).Select(i=>"O"+i).ToArray()},ModuleLimit=1});
  Check(large.Modules.Length==10&&large.ExaminedOrders==0,"Евристика для понад дев’яти модулів");
  Check(large.Variants.All(v=>v.Order.Distinct().Count()==10),"Повнота евристичних порядків");
  var c=CapacityCalculator.Calculate(r);Check(c.Values["WarehouseCells"]==224,"Місткість АСД");
  Check(c.Values["MonthlySetups"]==6720,"Потік деталей з прийнятої місткості");
  Check(Math.Abs(c.Values["ToolBaseFlow"]-6100)<1e-8,"Інструментальна база без резерву");
  Check(Math.Abs(c.Values["ExtraToolChanges"]-24400)<1e-8,"Одноустановочна модель інструментів");
  Check(Math.Abs(c.Values["AtmModuleHours"]-586.264)<1e-8,"Односторонні рейси біля ГВМ");
  Check(c.Equipment.Single(e=>e.Name=="АТМ з боку З/Р і К").Accepted==2,"АТМ біля З/Р");
  Check(c.Equipment.Single(e=>e.Name=="РА-2 з боку ГВМ").Accepted==4 && c.Equipment.Single(e=>e.Name=="РА-1 усередині АСІ").Accepted==2,"Роботи основного сценарію d=1");
  Check(r.AdmissibleOrders==4320,"Допустимі блокові порядки");
  var alternate=System.Text.Json.JsonSerializer.Deserialize<StudyInput>(System.Text.Json.JsonSerializer.Serialize(ng))!;alternate.Production.SimultaneousSetups=3;
  var ca=CapacityCalculator.Calculate(TechnologyCalculator.Calculate(alternate));Check(Math.Abs(ca.Values["ExtraToolChanges"]-8133.333333333333)<1e-8,"Чутливість до паралельності ТО");
  Check(ca.Equipment.Single(e=>e.Name=="РА-2 з боку ГВМ").Accepted==2 && ca.Equipment.Single(e=>e.Name=="РА-1 усередині АСІ").Accepted==1,"Роботи сценарію d=3");
  Check(c.Equipment.All(x=>x.Required<=x.Accepted&&x.Utilization<=1),"Округлення обладнання");
  File.WriteAllText("checks-passed.txt","НГ; 1/3/7/14 маршрутів; довільні операції та групи; повторні відвідування; місткість і округлення: OK");
 }
}
