namespace FlexibleManufacturing;

public sealed class StudyInput
{
    public string Name { get; set; } = "Новий варіант";
    public string[][] Routes { get; set; } = [];
    // Порожній список означає автоматичне групування. Номери ОВ починаються з 1.
    public int[][] Groups { get; set; } = [];
    public int ModuleLimit { get; set; } = 5;
    public ProductionInput Production { get; set; } = new();
}

public sealed class ProductionInput
{
    public double ProcessingHours { get; set; } = 0.4;
    public double MonthlyBatch { get; set; } = 30;
    public double FundHours { get; set; } = 305;
    public double LoadingMinutes { get; set; } = 5;
    public double UnloadingMinutes { get; set; } = 3;
    public double IntermediateControlMinutes { get; set; } = 5;
    public double FinalControlMinutes { get; set; } = 25;
    public double ControlEvery { get; set; } = 7;
    public double CommandMinutes { get; set; } = 0.03;
    public double PickPlaceMinutes { get; set; } = 0.15;
    public double TurnMinutes { get; set; } = 0.04;
    public double ToolCheckMinutes { get; set; } = 0.1;
    public double TravelMetres { get; set; } = 20;
    public double SpeedMetresPerMinute { get; set; } = 50;
    public double ToolWorkMinutes { get; set; } = 2;
    public double ToolDuplicates { get; set; } = 1;
    public double ToolPitchMillimetres { get; set; } = 125;
    public double MagazineTools { get; set; } = 60;
    public double HalfMonthlyPercent { get; set; } = 50;
    public double ExtraTools { get; set; } = 2;
    // Baseline scenario, not a supplied variant value.
    public double SimultaneousSetups { get; set; } = 1;
}

public sealed record Equipment(string Name, double Required, int Accepted, double Utilization);
public sealed class CapacityResult
{
    public Dictionary<string, double> Values { get; set; } = [];
    public List<Equipment> Equipment { get; set; } = [];
}

public sealed record Link(int From, int To);
public sealed record GroupStep(int[] Members, int Similarity);
public sealed record BuildStep(int Object, string[] NewOperations, string[] NewLinks);
public sealed record RankedModule(int Group, string[] Operations, string Decision);
public sealed record OrderVariant(string Name, int[] Order, long Length, int BackLinks, long BackMoves);

public sealed class TechnologyGroup
{
    public int[] Members { get; set; } = [];
    public string[] Operations { get; set; } = [];
    public List<Link> Links { get; set; } = [];
    public List<BuildStep> Steps { get; set; } = [];
    public List<int[]> Components { get; set; } = [];
    public List<string[]> Modules { get; set; } = [];
}

public sealed class StudyResult
{
    public StudyInput Input { get; set; } = new();
    public string[] Operations { get; set; } = [];
    public int[][] Incidence { get; set; } = [];
    public int[][] Differences { get; set; } = [];
    public int[][] Similarity { get; set; } = [];
    public List<GroupStep> PrimaryGroups { get; set; } = [];
    public List<string> Refinement { get; set; } = [];
    public List<TechnologyGroup> Groups { get; set; } = [];
    public List<RankedModule> Ranking { get; set; } = [];
    public string[][] Modules { get; set; } = [];
    public int[][] ModuleRoutes { get; set; } = [];
    public int[][] Frequencies { get; set; } = [];
    public int[][] Adjacency { get; set; } = [];
    public List<OrderVariant> Variants { get; set; } = [];
    public int BestIndex { get; set; }
    public long ExaminedOrders { get; set; }
    public long AdmissibleOrders { get; set; }
    public List<int[]> ModuleComponents { get; set; } = [];
}
