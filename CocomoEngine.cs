namespace OcenkaPO;

// Перечисление задаёт три предусмотренных классической моделью COCOMO типа проекта.
public enum ProjectType
{
    // Organic: небольшой проект, знакомая предметная область и опытная команда.
    Organic,
    // Semidetached: проект средней сложности с частично знакомой предметной областью.
    Semidetached,
    // Embedded: сложный проект с жёсткими требованиями и ограничениями.
    Embedded
}

// Запись объединяет все исходные данные, необходимые для расчёта моделей COCOMO.
public sealed record CalculationInput(
    // Объём исходного кода в тысячах строк, KSLOC.
    double Size,
    // Тип проекта для выбора коэффициентов классической COCOMO.
    ProjectType ProjectType,
    // EAF: произведение факторов затрат классической COCOMO.
    double ClassicEaf,
    // Сумма пяти факторов масштаба COCOMO II.
    double ScaleFactorSum,
    // Произведение множителей трудоёмкости для стадии Early Design.
    double EarlyEffortMultiplier,
    // Произведение множителей трудоёмкости для стадии Post Architecture.
    double PostEffortMultiplier);

// Запись хранит результат расчёта одной модели COCOMO.
public sealed record CocomoResult(string Model, double Effort, double Duration)
{
    // Средний размер команды равен трудоёмкости, поделённой на длительность проекта.
    public double Team => Effort / Duration;
}

// Статический класс содержит формулы и не требует создания экземпляра.
public static class CocomoEngine
{
    // Метод рассчитывает результаты сразу для всех пяти поддерживаемых моделей.
    public static IReadOnlyList<CocomoResult> CalculateAll(CalculationInput input)
    {
        // Размер проекта должен быть положительным, иначе степенные формулы не имеют смысла.
        if (input.Size <= 0)
            throw new ArgumentOutOfRangeException(nameof(input.Size), "SIZE должен быть больше нуля.");

        // По типу проекта выбираются коэффициенты базовой модели: a, b, c и d.
        var (basicA, basicB, c, d) = input.ProjectType switch
        {
            // Коэффициенты для распространённого проекта.
            ProjectType.Organic => (2.4, 1.05, 2.5, 0.38),
            // Коэффициенты для полунезависимого проекта.
            ProjectType.Semidetached => (3.0, 1.12, 2.5, 0.35),
            // Оставшийся вариант соответствует встроенному проекту.
            _ => (3.6, 1.20, 2.5, 0.32)
        };
        // Для промежуточной модели выбирается отдельный коэффициент a.
        var intermediateA = input.ProjectType switch
        {
            ProjectType.Organic => 3.2,
            ProjectType.Semidetached => 3.0,
            _ => 2.8
        };

        // Формула трудоёмкости базовой COCOMO: PM = a × SIZE^b.
        var basicPm = basicA * Math.Pow(input.Size, basicB);
        // Промежуточная COCOMO дополнительно умножает результат на EAF.
        var intermediatePm = intermediateA * Math.Pow(input.Size, basicB) * input.ClassicEaf;

        // Возвращается неизменяемый список результатов всех моделей.
        return
        [
            // Длительность классических моделей вычисляется как TM = c × PM^d.
            Result("Basic COCOMO", basicPm, c * Math.Pow(basicPm, d)),
            Result("Intermediate COCOMO", intermediatePm, c * Math.Pow(intermediatePm, d)),
            // В учебной реализации Advanced использует итоговую оценку Intermediate.
            Result("Advanced COCOMO", intermediatePm, c * Math.Pow(intermediatePm, d)),
            // A = 2,94 используется для предварительной оценки COCOMO II.
            Cocomo2("COCOMO II Early Design", input.Size, 2.94, input.ScaleFactorSum, input.EarlyEffortMultiplier),
            // A = 2,45 используется для оценки после проработки архитектуры.
            Cocomo2("COCOMO II Post Architecture", input.Size, 2.45, input.ScaleFactorSum, input.PostEffortMultiplier)
        ];
    }

    // Вспомогательный метод выполняет общую формулу двух вариантов COCOMO II.
    private static CocomoResult Cocomo2(string name, double size, double a, double sfSum, double effortMultiplier)
    {
        // B — базовый показатель степени модели COCOMO II.
        const double b = 0.91;
        // Итоговый показатель степени корректируется суммой факторов масштаба.
        var exponent = b + 0.01 * sfSum;
        // Рассчитывается трудоёмкость COCOMO II: PM = A × SIZE^E × EM.
        var pm = a * Math.Pow(size, exponent) * effortMultiplier;
        // Рассчитывается календарная длительность разработки.
        var tm = 3.67 * Math.Pow(pm, 0.28 + 0.2 * (exponent - b));
        // Результат передаётся в метод округления.
        return Result(name, pm, tm);
    }

    // Метод создаёт результат и округляет числа до четырёх знаков.
    private static CocomoResult Result(string name, double pm, double tm) =>
        new(name, Math.Round(pm, 4), Math.Round(tm, 4));
}

// Сценарий объединяет готовый набор параметров для сравнительного исследования.
public sealed record Scenario(string Name, ProjectType Type, double Eaf, double ScaleFactors, double EarlyEm, double PostEm)
{
    // Набор параметров простого проекта.
    public static readonly Scenario Simple = new("Простой проект", ProjectType.Organic, 0.80, 6.32, 0.75, 0.75);
    // Набор параметров проекта средней сложности.
    public static readonly Scenario Nominal = new("Номинальный проект", ProjectType.Semidetached, 1.00, 18.97, 1.00, 1.00);
    // Набор параметров сложного проекта с высокой новизной.
    public static readonly Scenario Novel = new("Высокая новизна", ProjectType.Embedded, 1.40, 28.11, 1.35, 1.45);

    // Свойство возвращает сценарии для отображения в интерфейсе.
    public static IReadOnlyList<Scenario> All => [Simple, Nominal, Novel];
    // Метод превращает сценарий и выбранный SIZE в исходные данные расчёта.
    public CalculationInput Input(double size) => new(size, Type, Eaf, ScaleFactors, EarlyEm, PostEm);
}
