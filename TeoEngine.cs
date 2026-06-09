namespace OcenkaPO;

// Запись содержит единый набор исходных данных для всех блоков расчёта ТЭО.
public sealed record TeoInput(
    // Показатель качества 1-го программного продукта (проекта).
    double ProjectQualityIndex,
    // Показатель качества 2-го программного продукта (аналога).
    double AnalogQualityIndex,
    // Единственная вводимая дата, от которой строится весь календарь.
    DateTime StartDate,
    // Месячный оклад руководителя проекта.
    double ManagerMonthlySalary,
    // Месячный оклад программиста.
    double DeveloperMonthlySalary,
    // Число дней работы руководителя.
    double ManagerDays,
    // Число дней работы программиста.
    double DeveloperDays,
    // Среднее количество рабочих дней в месяце.
    double WorkingDaysPerMonth,
    // Коэффициент дополнительной заработной платы.
    double AdditionalSalaryRate,
    // Коэффициент социальных отчислений.
    double SocialRate,
    // Коэффициент накладных расходов разработки.
    double DevelopmentOverheadRate,
    // Стоимость материалов для разработки.
    double DevelopmentMaterials,
    // Машинное время разработки в часах.
    double MachineHours,
    // Стоимость одного машинного часа.
    double MachineHourRate,
    // Доля машинного времени, относимая на проект.
    double MachineShare,
    // Балансовая стоимость единицы оборудования Cbj.
    double EquipmentBalanceCost,
    // Количество единиц оборудования Qj.
    double EquipmentQuantity,
    // Трудоёмкость однократной обработки информации tkj.
    double SingleProcessingHours,
    // Частота решения задачи Uk.
    double TaskFrequency,
    // Количество рабочих дней в году Dp.
    double WorkDaysPerYear,
    // Норматив среднесуточной загрузки оборудования Нэ.
    double EquipmentHoursPerDay,
    // Затраты на строительство и реконструкцию Кзд.
    double ConstructionCost,
    // Затраты на приобретение типовых разработок Кпп.
    double PackageCost,
    // Затраты на прокладку линий связи Ксв.
    double CommunicationCost,
    // Затраты на создание информационной базы Киб.
    double InformationBaseCost,
    // Затраты на подготовку и переподготовку кадров Кпк.
    double ProjectTrainingCost,
    // Стоимость программного продукта-аналога.
    double AnalogSoftwareCost,
    // Установка и сопровождение аналога.
    double AnalogInstallationCost,
    // Оборудование для аналога.
    double AnalogEquipmentCost,
    // Подготовка пользователя аналога.
    double AnalogTrainingCost,
    // Годовая зарплата персонала при эксплуатации проекта.
    double ProjectOperatingLabor,
    // Годовая зарплата персонала при эксплуатации аналога.
    double AnalogOperatingLabor,
    // Годовое время использования оборудования проектом.
    double ProjectEquipmentHours,
    // Годовое время использования оборудования аналогом.
    double AnalogEquipmentHours,
    // Норма амортизации оборудования.
    double DepreciationRate,
    // Потребляемая оборудованием мощность.
    double PowerKw,
    // Тариф на электроэнергию.
    double ElectricityRate,
    // Норматив расходов на ремонт.
    double RepairRate,
    // Доля затрат на эксплуатационные материалы.
    double OperatingMaterialsRate,
    // Доля накладных эксплуатационных расходов.
    double OperatingOverheadRate,
    // Нормативный коэффициент экономической эффективности.
    double NormativeEfficiency,
    // Введённый пользователем комплекс работ является источником план-графика.
    IReadOnlyList<WorkInput> Works);

// Пользователь вводит содержание работы и трудозатраты двух исполнителей.
public sealed record WorkInput(string Work, int ManagerDays, int DeveloperDays);

// Одна строка таблицы 1.2 с автоматически рассчитанными длительностью и загрузкой.
public sealed record WorkPlanRow(
    int Number,
    string Work,
    int ManagerDays,
    double ManagerLoad,
    int DeveloperDays,
    double DeveloperLoad,
    int Duration);

// Одна строка таблицы 1.3 календарного графика.
public sealed record ScheduleRow(
    int Number,
    string Work,
    string Executors,
    int Duration,
    DateTime Start,
    DateTime End);

// Запись объединяет все итоговые показатели ТЭО.
public sealed record TeoResult(
    // Коэффициент технического уровня проекта относительно аналога.
    double Ktu,
    // Сформированный календарный график.
    IReadOnlyList<ScheduleRow> Schedule,
    // Комплекс работ с трудозатратами и загрузкой исполнителей.
    IReadOnlyList<WorkPlanRow> WorkPlan,
    // Стоимость разработки без внедрения.
    double DevelopmentCost,
    // Основная заработная плата разработчиков.
    double BaseSalary,
    // Дополнительная заработная плата.
    double AdditionalSalary,
    // Социальные отчисления.
    double SocialContributions,
    // Затраты машинного времени.
    double MachineCost,
    // Накладные расходы разработки.
    double DevelopmentOverhead,
    // Эффективный годовой фонд времени Фэф.
    double EffectiveEquipmentHours,
    // Время работы технического средства Tj.
    double EquipmentTaskHours,
    // Коэффициент загрузки оборудования Yj.
    double EquipmentLoad,
    // Капитальные вложения на реализацию Кр.
    double ImplementationCost,
    // Полные инвестиции в проект.
    double ProjectInvestment,
    // Инвестиции в аналог.
    double AnalogInvestment,
    // Годовые эксплуатационные затраты проекта.
    double ProjectOperatingCost,
    // Годовые эксплуатационные затраты аналога.
    double AnalogOperatingCost,
    // Приведённые затраты проекта.
    double ProjectReducedCost,
    // Приведённые затраты аналога.
    double AnalogReducedCost,
    // Годовой экономический эффект.
    double AnnualEffect,
    // Срок окупаемости.
    double Payback,
    // Фактический коэффициент эффективности.
    double Efficiency);

// Статический расчётный модуль технико-экономического обоснования.
public static class TeoEngine
{
    // Массив переносит 17 работ и трудозатраты исполнителей из таблицы 1.2 методички.
    public static IReadOnlyList<WorkInput> DefaultWorks { get; } =
    [
        new("Постановка задачи", 1, 3),
        new("Сбор исходных данных", 5, 14),
        new("Анализ существующих методов решения задачи и программных средств", 0, 6),
        new("Обоснование принципиальной необходимости разработки", 1, 2),
        new("Определение и анализ требований к программе", 1, 3),
        new("Определение структуры входных и выходных данных", 1, 5),
        new("Выбор технических и программных средств реализации", 1, 3),
        new("Согласование и утверждение технического задания", 1, 3),
        new("Проектирование программной архитектуры", 0, 3),
        new("Техническое проектирование компонентов программы", 0, 7),
        new("Программирование модулей в выбранной среде программирования", 0, 13),
        new("Тестирование программных модулей", 0, 21),
        new("Сборка и испытание программы", 2, 5),
        new("Анализ результатов испытаний", 1, 5),
        new("Проведение расчётов показателей безопасности жизнедеятельности", 0, 3),
        new("Проведение экономических расчётов", 0, 4),
        new("Оформление пояснительной записки", 5, 15)
    ];

    // Главный метод последовательно выполняет все пять блоков ТЭО.
    public static TeoResult Calculate(TeoInput i)
    {
        // Проверяются критичные исходные значения.
        Validate(i);
        // КТУ равен отношению качества проекта к качеству аналога.
        var ktu = i.ProjectQualityIndex / i.AnalogQualityIndex;
        // Основная зарплата определяется по дневным ставкам и трудозатратам.
        var baseSalary = i.ManagerMonthlySalary / i.WorkingDaysPerMonth * i.ManagerDays
                       + i.DeveloperMonthlySalary / i.WorkingDaysPerMonth * i.DeveloperDays;
        var additionalSalary = baseSalary * i.AdditionalSalaryRate;
        var socialContributions = (baseSalary + additionalSalary) * i.SocialRate;
        var developmentOverhead = baseSalary * i.DevelopmentOverheadRate;
        var machineCost = i.MachineHours * i.MachineHourRate * i.MachineShare;
        // Затраты разработки включают зарплату, начисления, накладные расходы, материалы и машинное время.
        var development = baseSalary + additionalSalary + socialContributions
                          + developmentOverhead + i.DevelopmentMaterials + machineCost;
        var effectiveEquipmentHours = i.WorkDaysPerYear * i.EquipmentHoursPerDay;
        var equipmentTaskHours = i.SingleProcessingHours * i.TaskFrequency;
        var equipmentLoad = equipmentTaskHours / effectiveEquipmentHours;
        var equipmentImplementationCost = i.EquipmentBalanceCost * i.EquipmentQuantity * equipmentLoad;
        var implementationCost = equipmentImplementationCost + i.ConstructionCost + i.PackageCost
                                 + i.CommunicationCost + i.InformationBaseCost + i.ProjectTrainingCost;
        var analogInvestment = i.AnalogSoftwareCost + i.AnalogInstallationCost
                               + i.AnalogEquipmentCost + i.AnalogTrainingCost;
        // Полные инвестиции складываются из разработки и внедрения.
        var projectInvestment = development + implementationCost;

        // Рассчитываются годовые расходы эксплуатации проекта.
        var projectOperating = Operating(i, i.ProjectOperatingLabor, i.ProjectEquipmentHours);
        // Аналогичная формула применяется к продукту-аналогу.
        var analogOperating = Operating(i, i.AnalogOperatingLabor, i.AnalogEquipmentHours);
        // Приведённые затраты проекта учитывают нормативную эффективность инвестиций.
        var projectReduced = projectOperating + i.NormativeEfficiency * projectInvestment;
        // Рассчитываются приведённые затраты аналога.
        var analogReduced = analogOperating + i.NormativeEfficiency * analogInvestment;
        // Эффект равен скорректированным затратам аналога минус затраты проекта.
        var effect = analogReduced * ktu - projectReduced;
        // При положительном эффекте определяется окупаемость; иначе используется бесконечность.
        var payback = effect > 0 ? projectInvestment / effect : double.PositiveInfinity;
        // Фактическая эффективность показывает эффект на один рубль инвестиций.
        var efficiency = projectInvestment > 0 ? effect / projectInvestment : 0;

        // Все рассчитанные показатели и календарь объединяются в один результат.
        var workPlan = BuildWorkPlan(i.Works);
        return new TeoResult(
            ktu, BuildSchedule(i.StartDate, workPlan), workPlan, development,
            baseSalary, additionalSalary, socialContributions, machineCost, developmentOverhead,
            effectiveEquipmentHours, equipmentTaskHours, equipmentLoad, implementationCost,
            projectInvestment, analogInvestment,
            projectOperating, analogOperating, projectReduced, analogReduced, effect, payback, efficiency);
    }

    // Метод рассчитывает эксплуатационные затраты для проекта или аналога.
    private static double Operating(TeoInput i, double labor, double hours)
    {
        // Амортизация пропорциональна времени фактического использования оборудования.
        var effectiveHours = i.WorkDaysPerYear * i.EquipmentHoursPerDay;
        var depreciation = i.EquipmentBalanceCost * i.DepreciationRate * hours / effectiveHours;
        // Электроэнергия рассчитывается по мощности, времени и тарифу.
        var energy = i.PowerKw * hours * i.ElectricityRate;
        // Стоимость ремонта зависит от норматива и времени работы.
        var repair = i.RepairRate * i.EquipmentBalanceCost * hours / effectiveHours;
        // Материалы определяются как доля стоимости оборудования.
        var materials = i.EquipmentBalanceCost * i.OperatingMaterialsRate;
        // Прямые затраты являются суммой первых пяти статей.
        var direct = labor + depreciation + energy + repair + materials;
        // К прямым затратам добавляются накладные расходы.
        return direct * (1 + i.OperatingOverheadRate);
    }

    // Метод рассчитывает длительность и загрузку исполнителей для каждой из 17 работ.
    public static IReadOnlyList<WorkPlanRow> BuildWorkPlan(IReadOnlyList<WorkInput> works)
    {
        return works.Select((work, index) =>
        {
            // Длительность равна максимальному количеству дней среди двух исполнителей.
            var duration = Math.Max(work.ManagerDays, work.DeveloperDays);
            // Загрузка показывает долю участия исполнителя в общей длительности работы.
            var managerLoad = duration == 0 ? 0 : work.ManagerDays * 100d / duration;
            var developerLoad = duration == 0 ? 0 : work.DeveloperDays * 100d / duration;
            return new WorkPlanRow(index + 1, work.Work, work.ManagerDays, managerLoad,
                work.DeveloperDays, developerLoad, duration);
        }).ToList();
    }

    // Метод автоматически строит последовательный календарь 17 работ только от даты начала.
    public static IReadOnlyList<ScheduleRow> BuildSchedule(DateTime start, IReadOnlyList<WorkPlanRow> workPlan)
    {
        // Создаётся изменяемый список будущих строк плана.
        var result = new List<ScheduleRow>();
        // Время отбрасывается, чтобы работать только с календарной датой.
        var current = start.Date;
        // Каждый этап последовательно добавляется после предыдущего.
        foreach (var work in workPlan)
        {
            // Последний день включается в продолжительность этапа.
            var end = current.AddDays(work.Duration - 1);
            var executors = work.ManagerDays > 0 && work.DeveloperDays > 0
                ? "Руководитель, программист"
                : work.ManagerDays > 0 ? "Руководитель" : "Программист";
            // Готовая строка этапа добавляется в список.
            result.Add(new ScheduleRow(work.Number, work.Work, executors, work.Duration, current, end));
            // Следующий этап начинается на следующий день.
            current = end.AddDays(1);
        }
        // Возвращается полностью сформированный календарь.
        return result;
    }

    // Метод защищает формулы от деления на ноль и некорректных индексов.
    private static void Validate(TeoInput i)
    {
        // Индексы качества должны быть положительными.
        if (i.ProjectQualityIndex <= 0 || i.AnalogQualityIndex <= 0)
            throw new ArgumentOutOfRangeException(nameof(i.ProjectQualityIndex), "Индексы качества должны быть больше нуля.");
        // Фонды времени используются как делители, поэтому ноль недопустим.
        if (i.WorkingDaysPerMonth <= 0 || i.WorkDaysPerYear <= 0 || i.EquipmentHoursPerDay <= 0)
            throw new ArgumentOutOfRangeException(nameof(i.WorkingDaysPerMonth), "Фонды времени должны быть больше нуля.");
    }
}
