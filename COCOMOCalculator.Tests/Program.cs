using OcenkaPO;

// Рассчитывается номинальный проект размером 20 KSLOC.
var nominal = CocomoEngine.CalculateAll(Scenario.Nominal.Input(20));
// Проверяется наличие результатов всех пяти моделей.
Assert(nominal.Count == 5, "Должны рассчитываться пять моделей.");
// Проверяется физический смысл результатов.
Assert(nominal.All(x => x.Effort > 0 && x.Duration > 0), "Все результаты должны быть положительными.");

// Сравниваются проекты разного размера с одинаковыми прочими параметрами.
var small = CocomoEngine.CalculateAll(Scenario.Nominal.Input(10));
var large = CocomoEngine.CalculateAll(Scenario.Nominal.Input(100));
// Для каждой модели проверяется рост трудоёмкости и длительности.
for (var i = 0; i < small.Count; i++)
{
    Assert(large[i].Effort > small[i].Effort, $"{large[i].Model}: PM должен расти вместе с SIZE.");
    Assert(large[i].Duration > small[i].Duration, $"{large[i].Model}: TM должен расти вместе с SIZE.");
}

// Контрольное значение проверяет реализацию формулы Basic COCOMO.
var basicOrganic = CocomoEngine.CalculateAll(new CalculationInput(10, ProjectType.Organic, 1, 18.97, 1, 1))[0];
Assert(Math.Abs(basicOrganic.Effort - 26.928) < 0.01, "Проверка формулы Basic COCOMO.");

// Формируется модельный набор исходных данных из методического пособия.
var teoInput = new TeoInput(
    3.94, 2.46, new DateTime(2026, 1, 1), 19000, 7000, 19, 115, 21,
    0.4, 0.302, 0.6, 1200, 460, 20, 1,
    22500, 1, 6, 247, 247, 8, 0, 0, 0, 0, 0, 37300, 12000, 22500, 9000,
    69440, 112840, 480, 800, 0.2, 0.4, 2.6,
    0.05, 0.01, 0.2, 0.33, TeoEngine.DefaultWorks);
// Выполняется полный расчёт ТЭО.
var teo = TeoEngine.Calculate(teoInput);
// Проверяются ключевые зависимости и итоговые показатели.
Assert(Math.Abs(teo.Ktu - 1.60) < 0.01, "Проверка КТУ.");
Assert(teo.Schedule.First().Start == teoInput.StartDate, "План-график должен начинаться с введённой даты.");
Assert(teo.WorkPlan.Count == 17 && teo.Schedule.Count == 17, "Обе таблицы план-графика должны содержать 17 работ.");
Assert(teo.WorkPlan.First().Duration == 3 && Math.Abs(teo.WorkPlan.First().ManagerLoad - 33.33) < 0.1,
    "Длительность и загрузка должны рассчитываться по максимальным трудозатратам.");
Assert(teo.ProjectInvestment > teo.DevelopmentCost, "Внедрение должно входить в инвестиции проекта.");
Assert(Math.Abs(teo.ImplementationCost - 16875) < 0.01, "Проверка формулы капитальных вложений на реализацию.");
Assert(Math.Abs(teo.AnalogInvestment - 80800) < 0.01, "Проверка суммы затрат аналога.");
Assert(teo.AnnualEffect > 0 && teo.Payback > 0, "Модельный проект должен быть экономически эффективным.");

Console.WriteLine("Все проверки COCOMO и ТЭО успешно пройдены.");

// Вспомогательная функция прерывает тест при невыполнении условия.
static void Assert(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}
