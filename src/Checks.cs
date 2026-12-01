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
  Check(r.Variants.Select(v=>v.Length).SequenceEqual(new long[]{123,77,67}),"Варіанти НГ");
  for(int a=0;a<r.Operations.Length;a++)Check(r.Modules.Count(m=>m.Contains(r.Operations[a]))==1,"Покриття операцій");
  foreach(int n in new[]{1,3,7,14})
  {
   var x=TechnologyCalculator.Calculate(new(){Routes=ng.Routes.Take(n).ToArray()});
   Check(x.ModuleRoutes.Length==n&&x.Modules.Length>0,"Зміна кількості маршрутів");
   for(int i=0;i<n;i++)Check(x.ModuleRoutes[i].All(m=>m>=0&&m<x.Modules.Length),"Індекс ГВМ");
  }
  var custom=TechnologyCalculator.Calculate(new(){Routes=new[]{new[]{"A","B","A"},new[]{"B","C"}},Groups=new[]{new[]{1,2}},ModuleLimit=1});
  Check(custom.Modules.Length==3&&custom.ModuleRoutes[0].Length==3,"Довільні назви і повторні відвідування");
  var c=CapacityCalculator.Calculate(r);Check(c.Values["WarehouseCells"]==224,"Місткість АСД");
  Check(c.Values["MonthlySetups"]==6720,"Потік деталей з прийнятої місткості");
  Check(Math.Abs(c.Values["ToolBaseFlow"]-6100)<1e-8,"Інструментальна база без резерву");
  Check(Math.Abs(c.Values["ExtraToolChanges"]-8133.333333333333)<1e-8,"Норма інструментів на три ДУ");
  Check(c.Equipment.All(x=>x.Required<=x.Accepted&&x.Utilization<=1),"Округлення обладнання");
  File.WriteAllText("checks-passed.txt","НГ; 1/3/7/14 маршрутів; довільні операції та групи; повторні відвідування; місткість і округлення: OK");
 }
}
