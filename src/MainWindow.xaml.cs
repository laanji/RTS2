using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
namespace FlexibleManufacturing;
public partial class MainWindow : Window
{
 StudyInput input=new(); StudyResult? result; CapacityResult? capacity;
 public event Action? CalculationFinished;
 public MainWindow()
 {
  InitializeComponent();
  Topic.ItemsSource=new[]{"Розбиття множини ОВ на групи","Уточнення технологічних груп ОВ","Формування технологічних структур","Визначення складу ГВМ","Визначення остаточного складу ГВМ","Генерація варіантів ОТС ГВС","Оптимізація ОТС ГВС","Формування ОТС ГВС","СКС ГВС"};
  DiagramType.ItemsSource=new[]{"ОТС ГВС","СКС ГВС","Технологічна структура групи","Конденсація графа ГВМ"};
  var path=Path.Combine(AppContext.BaseDirectory,"Data","НГ.json");
  if(File.Exists(path)) input=JsonSerializer.Deserialize<StudyInput>(File.ReadAllText(path),App.Json)!;
  Fill(); Topic.SelectedIndex=0;DiagramType.SelectedIndex=0;Calculate(this,new RoutedEventArgs());
 }
 void Fill(){Routes.Text=string.Join(Environment.NewLine,input.Routes.Select(r=>string.Join(' ',r)));Groups.Text=string.Join(Environment.NewLine,input.Groups.Select(g=>string.Join(' ',g)));Limit.Text=input.ModuleLimit.ToString();}
 void EditProduction(object s,RoutedEventArgs e)
 {
  string[] labels={"Обробка ДУ, год","Місячна програма, шт.","Фонд одного ГВМ, год","Завантаження, хв","Розвантаження, хв","Проміжний контроль, хв","Остаточний контроль, хв","Контроль кожної n-ї ДУ","Команда, хв","Взяти/поставити, хв","Поворот, хв","Перевірка інструмента, хв","Середня відстань, м","Швидкість, м/хв","Робота інструмента, хв","Дублери, шт.","Крок інструментів, мм","Магазин одного ГВМ, шт.","Півмісячні партії, %","Інструментів поза магазином","Одночасних ДУ на ТО (припущення моделі)"};
  var props=typeof(ProductionInput).GetProperties();var fields=new List<TextBox>();var panel=new StackPanel{Margin=new Thickness(14)};
  for(int i=0;i<props.Length;i++){panel.Children.Add(new TextBlock{Text=labels[i],Margin=new Thickness(0,8,0,3)});var field=new TextBox{Text=((double)props[i].GetValue(input.Production)!).ToString()};fields.Add(field);panel.Children.Add(field);}
  var window=new Window{Title="Виробничі параметри",Owner=this,Width=500,Height=720,WindowStartupLocation=WindowStartupLocation.CenterOwner};
  var accept=new Button{Content="Застосувати"};panel.Children.Add(accept);
  accept.Click+=(_,_)=>{try{var updated=new ProductionInput();for(int i=0;i<props.Length;i++)props[i].SetValue(updated,double.Parse(fields[i].Text.Replace(',', '.'),System.Globalization.CultureInfo.InvariantCulture));var study=result??throw new ArgumentException("Спочатку виконайте розрахунок");var temp=new StudyResult{Input=new StudyInput{Production=updated},Modules=study.Modules,ModuleRoutes=study.ModuleRoutes};CapacityCalculator.Calculate(temp);input.Production=updated;window.DialogResult=true;}catch(Exception ex){MessageBox.Show(ex.Message,"Перевірте значення");}};
  window.Content=new ScrollViewer{Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};if(window.ShowDialog()==true)Calculate(s,e);
 }
 void Read()
 {
  input.Routes=Routes.Text.Split('\n',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries).Select(r=>r.Split(new[]{' ','\t',',',';','→'},StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries)).ToArray();
  input.Groups=Groups.Text.Split('\n',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries).Select(r=>r.Split(new[]{' ','\t',',',';'},StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToArray()).ToArray();input.ModuleLimit=int.Parse(Limit.Text);
 }
 async void Calculate(object sender,RoutedEventArgs e)
 {
  try
  {
   Read();TechnologyCalculator.Validate(input);Status.Text="Обчислення…";IsEnabled=false;
   var snapshot=JsonSerializer.Deserialize<StudyInput>(JsonSerializer.Serialize(input,App.Json),App.Json)!;
   result=await Task.Run(()=>TechnologyCalculator.Calculate(snapshot));capacity=CapacityCalculator.Calculate(result);
   Variant.ItemsSource=DiagramType.SelectedIndex==2?result.Groups.Select((g,i)=>$"Група {i+1}").ToArray():result.Variants.Select(v=>v.Name).ToArray();Variant.SelectedIndex=DiagramType.SelectedIndex==2?0:result.BestIndex;Variant.IsEnabled=DiagramType.SelectedIndex is 0 or 2;Status.Text=$"{result.Groups.Count} груп; {result.Modules.Length} ГВМ";ShowTopic();Draw();_ = Dispatcher.BeginInvoke(new Action(()=>CalculationFinished?.Invoke()));
  }
  catch(Exception ex){Status.Text="Перевірте дані";MessageBox.Show(ex.Message,"Вхідні дані");}
  finally{IsEnabled=true;}
 }
 void Open(object s,RoutedEventArgs e){var f=new OpenFileDialog{Filter="Дані JSON|*.json"};if(f.ShowDialog()!=true)return;try{var loaded=JsonSerializer.Deserialize<StudyInput>(File.ReadAllText(f.FileName),App.Json)!;TechnologyCalculator.Validate(loaded);input=loaded;Fill();Calculate(s,e);}catch(Exception ex){MessageBox.Show(ex.Message);}}
 void Save(object s,RoutedEventArgs e){try{Read();TechnologyCalculator.Validate(input);var f=new SaveFileDialog{Filter="Дані JSON|*.json",FileName=input.Name+".json"};if(f.ShowDialog()==true)File.WriteAllText(f.FileName,JsonSerializer.Serialize(input,App.Json));}catch(Exception ex){MessageBox.Show(ex.Message);}}
 void SaveResults(object s,RoutedEventArgs e){if(result is null)return;var f=new SaveFileDialog{Filter="JSON|*.json",FileName="Результати.json"};if(f.ShowDialog()==true)File.WriteAllText(f.FileName,JsonSerializer.Serialize(new{Study=result,Capacity=capacity},App.Json));}
 void SaveImage(object s,RoutedEventArgs e)
 {
  if(result is null)return;var f=new SaveFileDialog{Filter="PNG|*.png",FileName="Схема.png"};if(f.ShowDialog()!=true)return;
  var export=new Canvas{Width=1400,Height=900,Background=Brushes.White};
  DiagramRenderer.Draw(export,result,capacity!,DiagramType.SelectedIndex,Math.Max(0,Variant.SelectedIndex));
  int height=(int)Math.Ceiling(export.Height);export.Height=height;
  export.Measure(new Size(1400,height));export.Arrange(new Rect(0,0,1400,height));export.UpdateLayout();
  var image=new RenderTargetBitmap(1400,height,96,96,PixelFormats.Pbgra32);image.Render(export);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(image));using var stream=File.Create(f.FileName);encoder.Save(stream);
 }
 void SelectTopic(object s,SelectionChangedEventArgs e)=>ShowTopic();
 void SelectDiagram(object s,SelectionChangedEventArgs e)
 {
  if(result is null)return;
  if(ReferenceEquals(s,DiagramType))
  {
   Variant.ItemsSource=DiagramType.SelectedIndex==2?result.Groups.Select((g,i)=>$"Група {i+1}: {TechnologyCalculator.Ids(g.Members)}").ToArray():result.Variants.Select(v=>v.Name).ToArray();
   Variant.SelectedIndex=DiagramType.SelectedIndex==2?0:result.BestIndex;Variant.IsEnabled=DiagramType.SelectedIndex is 0 or 2;
  }
  Draw();
 }
 void ShowTopic(){if(result is not null)Details.Text=ResultsText.Get(result,capacity!,Topic.SelectedIndex);}
 void Draw(){if(result is not null)DiagramRenderer.Draw(Diagram,result,capacity!,DiagramType.SelectedIndex,Math.Max(0,Variant.SelectedIndex));}
}

