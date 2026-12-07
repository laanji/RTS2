namespace FlexibleManufacturing;

public static class CapacityCalculator
{
    // Укрупнена оцінка для повного фонду визначених ГВМ за методикою зразка РГР.
    // Потік деталей: прийняті комірки × партія (п. 2.2 зразка).
    // Інструментальна частина використовує базу без резерву (п. 3.1).
    public static CapacityResult Calculate(StudyResult study)
    {
        var p = study.Input.Production;
        var numbers = typeof(ProductionInput).GetProperties().Select(x => (double)x.GetValue(p)!).ToArray();
        if (numbers.Any(x => !double.IsFinite(x) || x < 0) || p.ProcessingHours <= 0 || p.MonthlyBatch <= 0 || p.FundHours <= 0 || p.ControlEvery < 1 || p.SpeedMetresPerMinute <= 0 || p.ToolWorkMinutes <= 0 || p.HalfMonthlyPercent > 100 || p.SimultaneousSetups < 1 || p.SimultaneousSetups != Math.Truncate(p.SimultaneousSetups))
            throw new ArgumentException("Перевірте виробничі параметри. Часи обробки й роботи інструмента, програма, фонд і швидкість мають бути додатними; відсоток — від 0 до 100; одночасні ДУ — додатне ціле число.");
        var r = new CapacityResult(); var v = r.Values;
        v["Modules"] = study.Modules.Length;
        v["MeanVisits"] = study.ModuleRoutes.Average(x => x.Length);
        v["IntermediateVisits"] = v["MeanVisits"] - 1;
        v["BaseSetups"] = p.FundHours * study.Modules.Length / (p.ProcessingHours * p.MonthlyBatch);
        v["WarehouseRequired"] = 1.1 * v["BaseSetups"];
        v["WarehouseCells"] = Math.Ceiling(v["WarehouseRequired"]);
        v["ToolBaseFlow"] = v["BaseSetups"] * p.MonthlyBatch;
        v["MonthlySetups"] = v["WarehouseCells"] * p.MonthlyBatch;
        v["EffectiveControlEvery"] = p.ControlEvery / (1.15 * 1.05);
        v["ControlFraction"] = Math.Min(1, 1 / v["EffectiveControlEvery"]);
        v["ControlledSetups"] = v["MonthlySetups"] * v["ControlFraction"];
        v["ControlMinutes"] = p.FinalControlMinutes + v["IntermediateVisits"] * p.IntermediateControlMinutes;
        double q = v["MonthlySetups"], qc = v["ControlledSetups"], k = v["IntermediateVisits"];
        Add("Завантаження окремо", p.LoadingMinutes * q / 60);
        Add("Розвантаження окремо", p.UnloadingMinutes * q / 60);
        Add("Суміщені позиції З/Р", (p.LoadingMinutes + p.UnloadingMinutes) * q / 60);
        Add("Позиції контролю", v["ControlMinutes"] * qc / 60);
        v["TravelMinutes"] = p.TravelMetres / p.SpeedMetresPerMinute;
        v["TransferMinutes"] = 2 * (v["TravelMinutes"] + p.CommandMinutes + p.PickPlaceMinutes);
        // One-way pallet transfers: to a module and back, including intermediate controls.
        v["K1"] = 2 * (q + k * qc);
        v["K2"] = k * (q - qc);
        v["K3"] = v["K1"]; v["K4"] = qc;
        v["AtmModuleHours"] = (v["K1"] + v["K2"]) * v["TransferMinutes"] / 60;
        v["AtmStationHours"] = (v["K3"] + v["K4"]) * v["TransferMinutes"] / 60;
        Add("АТМ з боку ГВМ", v["AtmModuleHours"]);
        Add("АТМ з боку З/Р і К", v["AtmStationHours"]);
        // Обидва часи приведено до хвилин. У зразку множник 60 пропущено.
        v["WorkingTools"] = v["BaseSetups"] * p.ProcessingHours * 60 / p.ToolWorkMinutes;
        v["DuplicateTools"] = v["BaseSetups"] * p.ToolDuplicates;
        v["ToolStockRequired"] = v["WorkingTools"] + v["DuplicateTools"];
        v["ToolStock"] = Math.Ceiling(v["ToolStockRequired"]);
        v["BatchFactor"] = 1 + p.HalfMonthlyPercent / 100;
        v["LiftThroughput"] = v["ToolStock"] * v["BatchFactor"] / p.FundHours;
        v["ToolStorageLength"] = v["ToolStock"] * p.ToolPitchMillimetres / 1000;
        v["MagazineTotal"] = study.Modules.Length * p.MagazineTools;
        v["InputOutputTools"] = v["ToolStock"] * v["BatchFactor"];
        // n_д.у. is simultaneous setups on the equipment, not tool duplicates.
        v["ExtraToolChanges"] = 2 * p.ExtraTools * v["ToolBaseFlow"] / p.SimultaneousSetups;
        v["ToolChanges"] = v["InputOutputTools"] + v["ExtraToolChanges"];
        v["ToolChangeMinutes"] = 4 * p.CommandMinutes + 3 * v["TravelMinutes"] + p.TurnMinutes + 4 * p.PickPlaceMinutes;
        v["RobotModuleHours"] = v["ToolChanges"] * v["ToolChangeMinutes"] / 60;
        Add("РА-2 з боку ГВМ", v["RobotModuleHours"]);
        v["ToolInputMinutes"] = 6 * p.CommandMinutes + 4 * v["TravelMinutes"] + 3 * p.TurnMinutes + 6 * p.PickPlaceMinutes + p.ToolCheckMinutes;
        v["ToolExchangeCount"] = v["InputOutputTools"] * p.ExtraTools / p.SimultaneousSetups;
        v["ToolInputHours"] = v["InputOutputTools"] * v["ToolInputMinutes"] / 60;
        v["ToolExchangeHours"] = v["ToolExchangeCount"] * v["ToolChangeMinutes"] / 60;
        v["RobotStorageHours"] = v["ToolInputHours"] + v["ToolExchangeHours"];
        Add("РА-1 усередині АСІ", v["RobotStorageHours"]);
        return r;

        void Add(string name, double hours)
        {
            double required = hours / p.FundHours;
            int accepted = Math.Max(1, checked((int)Math.Ceiling(required - 1e-12)));
            r.Equipment.Add(new(name, required, accepted, required / accepted));
        }
    }
}
