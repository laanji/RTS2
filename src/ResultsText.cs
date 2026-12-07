using System.Text;
namespace FlexibleManufacturing;
public static class ResultsText
{
 public static string Get(StudyResult r,CapacityResult c,int topic)
 {
  var b=new StringBuilder();void Line(string s)=>b.AppendLine(s);
  void Matrix(string title,int[][] m){Line(title);foreach(var row in m)Line(string.Join("\t",row));Line("");}
  switch(topic)
  {
   case 0:Line("Операції: "+string.Join(' ',r.Operations));Matrix("Наявність операцій",r.Incidence);Matrix("Незбіжні операції",r.Differences);Matrix("Близькість",r.Similarity);foreach(var g in r.PrimaryGroups)Line($"{TechnologyCalculator.Ids(g.Members)}; K = {g.Similarity}");break;
   case 1:foreach(var s in r.Refinement)Line(s);foreach(var g in r.Groups)Line($"{TechnologyCalculator.Ids(g.Members)}: {string.Join(' ',g.Operations)}");break;
   case 2:foreach(var g in r.Groups){Line("Група "+TechnologyCalculator.Ids(g.Members));foreach(var s in g.Steps)Line($"ОВ {s.Object}: нові операції {string.Join(' ',s.NewOperations)}; нові дуги {string.Join(", ",s.NewLinks)}");}break;
   case 3:foreach(var g in r.Groups)Line($"{TechnologyCalculator.Ids(g.Members)}: "+string.Join(", ",g.Modules.Select(m=>"{"+string.Join(' ',m)+"}")));break;
   case 4:foreach(var m in r.Ranking)Line($"Гр {m.Group}: {{{string.Join(' ',m.Operations)}}} — {m.Decision}");for(int i=0;i<r.Modules.Length;i++)Line($"M{i+1} = {{{string.Join(' ',r.Modules[i])}}}");break;
   case 5:for(int i=0;i<r.ModuleRoutes.Length;i++)Line($"ОВ {i+1}: "+string.Join(" → ",r.ModuleRoutes[i].Select(m=>$"M{m+1}")));break;
   case 6:Line("Структурні вимоги: покриття операцій, порядок усіх маршрутів, зв’язки між потрібними ГВМ. L — додаткова оцінка умовного розміщення, а не критерій гнучкості з методички.");Line(r.ExaminedOrders>0?$"Повний перебір: {r.ExaminedOrders} порядків; допустимих блокових: {r.AdmissibleOrders}. Пріоритет вибору: зворотні переходи, зворотні дуги, L.":"Для понад 9 модулів використано попарні перестановки; глобальність результату не доведена.");Matrix("Матриця зв’язків 0/1",r.Adjacency);Matrix("Кількість переходів",r.Frequencies);foreach(var v in r.Variants)Line($"{v.Name}: {string.Join(' ',v.Order.Select(i=>$"M{i+1}"))}; L={v.Length}; зворотні дуги={v.BackLinks}; переходи={v.BackMoves}");Line("Обрано: "+r.Variants[r.BestIndex].Name);break;
   case 7:for(int a=0;a<r.Modules.Length;a++)for(int z=0;z<r.Modules.Length;z++)if(r.Adjacency[a][z]>0)Line($"M{a+1} → M{z+1}: "+string.Join(", ",Enumerable.Range(0,r.ModuleRoutes.Length).Where(i=>r.ModuleRoutes[i].Zip(r.ModuleRoutes[i].Skip(1)).Any(p=>p.First==a&&p.Second==z)).Select(i=>i+1)));break;
   case 8:
    foreach(var (key,label) in new[]{("WarehouseCells","Комірок АСД"),("MonthlySetups","Потік деталей з резервом, ДУ/місяць"),("ToolBaseFlow","База інструментів без резерву, ДУ/місяць"),("MeanVisits","Середня кількість відвідувань ГВМ"),("ControlledSetups","ДУ на контроль"),("TransferMinutes","Передача супутника, хв"),("ToolStock","Місць АСІ"),("ToolStorageLength","Сумарна довжина місць, м"),("LiftThroughput","Підйомний пристрій, інстр./год"),("RobotModuleHours","Час РА-2, год"),("RobotStorageHours","Час РА-1, год")} )Line($"{label}: {c.Values[key]:F4}");
    Line("");foreach(var x in c.Equipment)Line($"{x.Name}: {x.Required:F4} → {x.Accepted}; завантаження {x.Utilization:P1}");break;
  }
  return b.ToString();
 }
}
