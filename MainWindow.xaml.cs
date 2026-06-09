using System.Globalization;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace OcenkaPO;

// Главное окно связывает визуальный интерфейс с расчётными модулями ТЭО и COCOMO.
public partial class MainWindow : Window
{
    // Поле ввода размера программного продукта в KSLOC.
    private readonly TextBox _sizeBox = new() { Text = "20" };
    // Выпадающий список готовых сценариев COCOMO.
    private readonly ComboBox _scenarioCombo = new();
    // Выпадающий список типов проекта классической COCOMO.
    private readonly ComboBox _typeCombo = new();
    // Поле произведения факторов затрат EAF.
    private readonly TextBox _eafBox = new();
    // Поле суммы факторов масштаба COCOMO II.
    private readonly TextBox _sfBox = new();
    // Поле множителя трудоёмкости Early Design.
    private readonly TextBox _earlyEmBox = new();
    // Поле множителя трудоёмкости Post Architecture.
    private readonly TextBox _postEmBox = new();
    private readonly ComboBox _classicLevelCombo = new();
    private readonly ComboBox _scaleLevelCombo = new();
    private readonly ComboBox _earlyLevelCombo = new();
    private readonly ComboBox _postLevelCombo = new();
    // Словарь позволяет получить любое поле ТЭО по его уникальному ключу.
    private readonly Dictionary<string, TextBox> _teoBoxes = [];
    // Радиокнопки переключают способ получения показателей качества.
    private readonly RadioButton _readyQualityMode = new() { IsChecked = true };
    private readonly RadioButton _formulaQualityMode = new();
    // Коллекция является источником строк редактируемой таблицы КТУ.
    private readonly ObservableCollection<QualityCriterion> _qualityCriteria =
    [
        new("1. Удобство работы (пользовательский интерфейс)", 0.14, 4, 2),
        new("2. Новизна (соответствие современным требованиям)", 0.10, 4, 3),
        new("3. Соответствие профилю деятельности заказчика", 0.20, 4, 2),
        new("4. Ресурсная эффективность", 0.05, 4, 4),
        new("5. Надёжность (защита данных)", 0.13, 3, 3),
        new("6. Скорость доступа к данным", 0.10, 3, 3),
        new("7. Гибкость настройки", 0.06, 3, 3),
        new("8. Обучаемость персонала", 0.13, 5, 1),
        new("9. Соотношение стоимость/возможности", 0.09, 4, 2)
    ];
    // Редактируемый пользователем комплекс работ служит источником обеих таблиц план-графика.
    private readonly ObservableCollection<EditableWorkRow> _workRows = [];
    // Значения затрат вводятся пользователем непосредственно на вкладке «Затраты».
    private readonly ObservableCollection<CostInputRow> _costInputs = [];
    // Поля калькулятора показывают только переменные выбранной формулы.
    private readonly Dictionary<string, TextBox> _costCalculatorBoxes = [];
    private readonly Dictionary<string, TextBox> _operatingCalculatorBoxes = [];
    private readonly Dictionary<string, TextBox> _efficiencyCalculatorBoxes = [];
    private readonly Dictionary<string, double> _efficiencyValues = new()
    {
        ["C"] = 85836.72, ["K"] = 161798.09, ["En"] = 0.33,
        ["Z1"] = 166073.19, ["Z2"] = 139230.08, ["Ak"] = 1.60, ["N"] = 1,
        ["E"] = 126757.06, ["Tok"] = 1.28
    };
    private readonly Dictionary<string, double> _operatingValues = new()
    {
        ["t1"] = 40, ["Z1"] = 714.29, ["t2"] = 20, ["Z2"] = 476.19,
        ["Wd"] = 0.4, ["Wc"] = 0.302, ["Dp"] = 247, ["He"] = 8,
        ["Cbj"] = 22500, ["aj"] = 0.2, ["gj"] = 1, ["tj"] = 480,
        ["Fef"] = 1976, ["Nj"] = 0.4, ["Te"] = 2.6, ["Cpi"] = 0.05,
        ["Km"] = 0.01, ["Kn"] = 0.2, ["Szp"] = 69440, ["Sa"] = 1093.12,
        ["Ze"] = 499.2, ["Srem"] = 273.28, ["Zm"] = 225, ["Zn"] = 14306.12
    };
    // Выбор единственной начальной даты для автоматического календаря.
    private readonly DatePicker _teoStartDate = new() { SelectedDate = DateTime.Today };
    // Последние корректные исходные данные ТЭО нужны для параметрического анализа.
    private TeoInput? _lastTeoInput;
    // Последний результат ТЭО хранится для повторного отображения.
    private TeoResult? _lastTeoResult;
    // Текущие результаты пяти моделей используются таблицей и графиком COCOMO.
    private IReadOnlyList<CocomoResult> _currentResults = [];
    private bool _isBuildingCocomoInputs = true;

    // Палитра обеспечивает постоянный цвет каждой линии графика.
    private static readonly Brush[] SeriesBrushes =
    [
        BrushFrom("#7467F0"), BrushFrom("#FF8A65"), BrushFrom("#33B88A"),
        BrushFrom("#4D9DE0"), BrushFrom("#D45AA7")
    ];

    // Конструктор выполняется один раз при создании главного окна.
    public MainWindow()
    {
        // Загружает элементы интерфейса, описанные в MainWindow.xaml.
        InitializeComponent();
        // Таблица КТУ получает начальный список характеристик качества.
        QualityCriteriaGrid.ItemsSource = _qualityCriteria;
        // Начальный шаблон можно полностью редактировать, дополнять и удалять.
        foreach (var work in TeoEngine.DefaultWorks)
            _workRows.Add(new EditableWorkRow(work.Work, work.ManagerDays, work.DeveloperDays));
        _workRows.CollectionChanged += (_, _) => RefreshWorkPlan();
        _teoStartDate.SelectedDateChanged += (_, _) => RefreshWorkPlan();
        TeoWorkPlanGrid.ItemsSource = _workRows;
        BuildCostInputRows();
        CostTargetCombo.ItemsSource = CostCalculation.All;
        CostTargetCombo.DisplayMemberPath = nameof(CostCalculation.Name);
        CostTargetCombo.SelectedIndex = 0;
        OperatingTargetCombo.ItemsSource = OperatingCalculation.All;
        OperatingTargetCombo.DisplayMemberPath = nameof(OperatingCalculation.Name);
        OperatingTargetCombo.SelectedIndex = 0;
        EfficiencyTargetCombo.ItemsSource = EfficiencyCalculation.All;
        EfficiencyTargetCombo.DisplayMemberPath = nameof(EfficiencyCalculation.Name);
        EfficiencyTargetCombo.SelectedIndex = 0;
        TeoAnalysisMetricCombo.ItemsSource = AnalysisMetric.All;
        TeoAnalysisMetricCombo.DisplayMemberPath = nameof(AnalysisMetric.Name);
        TeoAnalysisMetricCombo.SelectedIndex = 2;
        // Создаёт поля ввода ТЭО программно.
        BuildTeoInputPanel();
        // Создаёт поля ввода COCOMO программно.
        BuildInputPanel();
        _isBuildingCocomoInputs = false;

        // Заполняет список доступных показателей графика.
        MetricCombo.ItemsSource = new[] { "Трудоёмкость PM", "Длительность TM" };
        // По умолчанию на графике показывается трудоёмкость.
        MetricCombo.SelectedIndex = 0;
        // При запуске устанавливается номинальный сценарий COCOMO.
        ApplyScenario(Scenario.Nominal);
        // При запуске выполняется расчёт ТЭО с исходными значениями по умолчанию.
        CalculateTeo();
    }

    // Метод формирует левую панель исходных данных ТЭО.
    private void BuildTeoInputPanel()
    {
        TeoInputPanel.Children.Add(new TextBlock { Text = "ТЭО проекта", FontSize = 22, FontWeight = FontWeights.Bold });
        TeoInputPanel.Children.Add(new TextBlock
        {
            Text = "Все исходные значения вводятся один раз и используются во всех пяти блоках.",
            Foreground = BrushFrom("#7B8096"), FontSize = 12, TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 4, 0, 14)
        });

        // Создаётся отдельная группа КТУ с двумя взаимоисключающими способами ввода.
        AddQualityGroup();
        // Дата начала работы вынесена в отдельную группу и вводится только один раз.
        AddTeoGroup("Календарный график", [], includeDate: true);
        // Значения эксплуатации редактируются на основном листе калькулятора, а не дублируются в боковой панели.
        AddHiddenTeoDefaults([
            ("ProjectLabor", "69440"), ("AnalogLabor", "112840"),
            ("ProjectHours", "480"), ("AnalogHours", "800"),
            ("Depreciation", "0,2"), ("Power", "0,4"), ("Electricity", "2,6"),
            ("Repair", "0,05"), ("OpMaterials", "0,01"), ("OpOverhead", "0,2"),
            ("NormEfficiency", "0,33")
        ]);

        // Кнопка запускает расчёт после изменения пользователем параметров.
        var button = new Button { Content = "Рассчитать ТЭО  →", Margin = new Thickness(0, 18, 0, 0) };
        // Лямбда связывает событие нажатия с методом расчёта.
        button.Click += (_, _) => CalculateTeo();
        // Кнопка добавляется в конец панели.
        TeoInputPanel.Children.Add(button);
    }

    private void AddHiddenTeoDefaults((string Key, string Value)[] values)
    {
        foreach (var value in values)
            _teoBoxes[value.Key] = new TextBox { Text = value.Value };
    }

    // Формирует редактируемую таблицу исходных переменных затрат в порядке методички.
    private void BuildCostInputRows()
    {
        AddCostInput("ManagerSalary", "Оклад руководителя", 19000, "руб./мес.", "Среднедневная ставка и основная зарплата");
        AddCostInput("DeveloperSalary", "Оклад программиста", 7000, "руб./мес.", "Среднедневная ставка и основная зарплата");
        AddCostInput("WorkingDays", "Рабочих дней в месяце", 21, "дней", "Среднедневная ставка Зднi");
        AddCostInput("ManagerWorkDays", "Отработанные дни работника ti", 19, "дней", "Основная заработная плата Зоi");
        AddCostInput("AdditionalRate", "Коэффициент дополнительной зарплаты Wd", 0.4, "доля", "Дополнительная зарплата");
        AddCostInput("SocialRate", "Коэффициент социальных отчислений Wc", 0.302, "доля", "Социальные отчисления");
        AddCostInput("DevOverhead", "Коэффициент накладных расходов Wн", 0.6, "доля", "Накладные расходы разработки");
        AddCostInput("DevMaterials", "Затраты на материалы CM", 1200, "руб.", "Капитальные вложения на проектирование Кп");
        AddCostInput("MachineHours", "Машинное время tмв", 460, "час.", "Затраты машинного времени Мв");
        AddCostInput("MachineRate", "Стоимость машинного часа Sмч", 20, "руб./час.", "Затраты машинного времени Мв");
        AddCostInput("MachineShare", "Коэффициент мультипрограммности Км", 1, "доля", "Затраты машинного времени Мв");
        AddCostInput("EquipmentBalanceCost", "Балансовая стоимость оборудования Cbj", 22500, "руб.", "Затраты на оборудование Ко");
        AddCostInput("EquipmentQuantity", "Количество оборудования Qj", 1, "шт.", "Затраты на оборудование Ко");
        AddCostInput("SingleProcessingHours", "Трудоёмкость обработки tkj", 6, "час.", "Время работы технического средства Tj");
        AddCostInput("TaskFrequency", "Частота решения задачи Uk", 247, "раз/год", "Время работы технического средства Tj");
        AddCostInput("WorkDaysPerYear", "Количество рабочих дней Dp", 247, "дней/год", "Эффективный фонд времени Фэф");
        AddCostInput("EquipmentHoursPerDay", "Среднесуточная загрузка Нэ", 8, "час./день", "Эффективный фонд времени Фэф");
        AddCostInput("ConstructionCost", "Строительство и реконструкция Кзд", 0, "руб.", "Капитальные вложения на реализацию Кр");
        AddCostInput("PackageCost", "Типовые разработки и пакеты Кпп", 0, "руб.", "Капитальные вложения на реализацию Кр");
        AddCostInput("CommunicationCost", "Прокладка линий связи Ксв", 0, "руб.", "Капитальные вложения на реализацию Кр");
        AddCostInput("InformationBaseCost", "Создание информационной базы Киб", 0, "руб.", "Капитальные вложения на реализацию Кр");
        AddCostInput("ProjectTrainingCost", "Подготовка и переподготовка кадров Кпк", 0, "руб.", "Капитальные вложения на реализацию Кр");
        AddCostInput("EquipmentTaskHoursCalc", "Время работы технического средства Tj", 1482, "час.", "Коэффициент загрузки Yj");
        AddCostInput("EffectiveHoursCalc", "Эффективный фонд времени Фэф", 1976, "час.", "Коэффициент загрузки Yj");
        AddCostInput("EquipmentLoadCalc", "Коэффициент загрузки Yj", 0.75, "доля", "Затраты на оборудование Ко");
        AddCostInput("EquipmentCostCalc", "Затраты на оборудование Ко", 16875, "руб.", "Капитальные вложения на реализацию Кр");
        AddCostInput("DevelopmentCostCalc", "Капитальные вложения на проектирование Кп", 144923.09, "руб.", "Суммарные затраты проекта К");
        AddCostInput("ImplementationCostCalc", "Капитальные вложения на реализацию Кр", 16875, "руб.", "Суммарные затраты проекта К");
        AddCostInput("AnalogSoftware", "Приобретение программы-аналога", 37300, "руб.", "Суммарные затраты аналога");
        AddCostInput("AnalogInstallation", "Установка и сопровождение аналога", 12000, "руб.", "Суммарные затраты аналога");
        AddCostInput("AnalogEquipment", "Оборудование для аналога", 22500, "руб.", "Суммарные затраты аналога");
        AddCostInput("AnalogTraining", "Подготовка пользователя аналога", 9000, "руб.", "Суммарные затраты аналога");
    }

    private void AddCostInput(string key, string name, double value, string unit, string purpose) =>
        _costInputs.Add(new CostInputRow(key, name, Format(value), unit, purpose));

    // Метод создаёт переключатель режима КТУ и поля готовых показателей качества.
    private void AddQualityGroup()
    {
        var panel = new StackPanel { Margin = new Thickness(2, 6, 2, 8) };
        _readyQualityMode.GroupName = "QualityInputMode";
        _formulaQualityMode.GroupName = "QualityInputMode";
        // TextBlock внутри RadioButton переносит длинную подпись на следующую строку.
        _readyQualityMode.Content = CreateWrappedLabel("Ввести готовые показатели качества");
        _formulaQualityMode.Content = CreateWrappedLabel("Рассчитать по коэффициентам весомости и экспертным оценкам");
        _readyQualityMode.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        _formulaQualityMode.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        _readyQualityMode.Margin = new Thickness(0, 4, 0, 5);
        _formulaQualityMode.Margin = new Thickness(0, 5, 0, 8);
        _readyQualityMode.Checked += QualityModeChanged;
        _formulaQualityMode.Checked += QualityModeChanged;
        panel.Children.Add(_readyQualityMode);
        panel.Children.Add(_formulaQualityMode);

        AddTeoField(panel, "ProjectQuality",
            "Показатель качества 1-го программного продукта (проекта)", "3,94");
        AddTeoField(panel, "AnalogQuality",
            "Показатель качества 2-го программного продукта (аналога)", "2,46");

        TeoInputPanel.Children.Add(new Expander
        {
            Header = "КТУ: показатели качества", IsExpanded = true,
            FontWeight = FontWeights.SemiBold, Content = panel, Margin = new Thickness(0, 3, 0, 3)
        });
        UpdateQualityMode();
    }

    // Создаёт многострочную подпись, ограниченную шириной боковой панели.
    private static TextBlock CreateWrappedLabel(string text) => new()
    {
        Text = text,
        TextWrapping = TextWrapping.Wrap,
        MaxWidth = 285,
        LineHeight = 18,
        Margin = new Thickness(3, 0, 0, 0)
    };

    // Метод добавляет одно поле ТЭО в заданную панель и сохраняет его по ключу.
    private void AddTeoField(Panel panel, string key, string label, string defaultValue)
    {
        panel.Children.Add(new TextBlock
        {
            Text = label, FontSize = 11, FontWeight = FontWeights.SemiBold,
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0)
        });
        var box = new TextBox { Text = defaultValue };
        _teoBoxes[key] = box;
        panel.Children.Add(box);
    }

    // Обработчик переключателя сразу блокирует поля неактивного режима.
    private void QualityModeChanged(object sender, RoutedEventArgs e) => UpdateQualityMode();

    // В каждый момент времени разрешён только один способ ввода показателей качества.
    private void UpdateQualityMode()
    {
        var useReadyValues = _readyQualityMode.IsChecked == true;
        if (_teoBoxes.TryGetValue("ProjectQuality", out var projectBox))
            projectBox.IsEnabled = useReadyValues;
        if (_teoBoxes.TryGetValue("AnalogQuality", out var analogBox))
            analogBox.IsEnabled = useReadyValues;
        QualityCriteriaGrid.IsReadOnly = useReadyValues;
        QualityCriteriaGrid.IsEnabled = !useReadyValues;
    }

    // Метод создаёт раскрывающуюся группу полей ТЭО из переданного массива описаний.
    private void AddTeoGroup(string header, (string Key, string Label, string Default)[] fields, bool includeDate = false)
    {
        // Внутренняя вертикальная панель содержит подписи и поля группы.
        var panel = new StackPanel { Margin = new Thickness(2, 4, 2, 8) };
        // Дата добавляется только в специально предназначенную группу.
        if (includeDate)
        {
            panel.Children.Add(new TextBlock { Text = "Дата начала работ", FontSize = 11, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 8, 0, 0) });
            _teoStartDate.Margin = new Thickness(0, 5, 0, 4);
            panel.Children.Add(_teoStartDate);
        }
        // Для каждого описания создаётся подпись и поле ввода.
        foreach (var field in fields)
        {
            AddTeoField(panel, field.Key, field.Label, field.Default);
        }
        // Готовая группа помещается в раскрывающийся элемент интерфейса.
        TeoInputPanel.Children.Add(new Expander
        {
            Header = header, IsExpanded = header == "КТУ и календарь",
            FontWeight = FontWeights.SemiBold, Content = panel, Margin = new Thickness(0, 3, 0, 3)
        });
    }

    // Метод читает поля, вызывает TeoEngine и обновляет все пять блоков интерфейса.
    private void CalculateTeo()
    {
        // Ошибки пользовательского ввода перехватываются для показа понятного сообщения.
        try
        {
            // Поля интерфейса преобразуются в типизированную запись.
            _lastTeoInput = ReadTeoInput();
            // В режиме формулы рассчитанные показатели показываются в заблокированных итоговых полях.
            if (_formulaQualityMode.IsChecked == true)
            {
                _teoBoxes["ProjectQuality"].Text = Format(_lastTeoInput.ProjectQualityIndex);
                _teoBoxes["AnalogQuality"].Text = Format(_lastTeoInput.AnalogQualityIndex);
            }
            // Расчётный модуль выполняет все формулы ТЭО.
            _lastTeoResult = TeoEngine.Calculate(_lastTeoInput);
            // Короткое имя упрощает обращения к результату.
            var r = _lastTeoResult;
            // Формируется текстовое объяснение расчёта КТУ.
            var qualityModeText = _formulaQualityMode.IsChecked == true
                ? $"Обобщённый показатель качества проекта: {_lastTeoInput.ProjectQualityIndex:N2}\n" +
                  $"Обобщённый показатель качества аналога: {_lastTeoInput.AnalogQualityIndex:N2}\n" +
                  "Показатели рассчитаны как суммы: Σ(Вj × Xj)."
                : "Использованы готовые показатели качества, введённые пользователем.";
            TeoKtuDetails.Text = $"{qualityModeText}\n" +
                                 $"Показатель качества 1-го программного продукта (проекта): {_lastTeoInput.ProjectQualityIndex:N2}\n" +
                                 $"Показатель качества 2-го программного продукта (аналога): {_lastTeoInput.AnalogQualityIndex:N2}\n\n" +
                                 $"КТУ = {_lastTeoInput.ProjectQualityIndex:N2} / {_lastTeoInput.AnalogQualityIndex:N2} = {r.Ktu:N2}.\n" +
                                 (r.Ktu > 1 ? "Проект превосходит аналог по выбранным характеристикам." : "Проект уступает аналогу по выбранным характеристикам.");
            // Автоматический календарь передаётся таблице план-графика.
            RefreshWorkPlan();
            TeoScheduleGrid.ItemsSource = r.Schedule;
            // Таблица третьего блока получает показатели разработки и внедрения.
            UpdateCostTables(_lastTeoInput, r);
            // Таблица четвёртого блока получает эксплуатационные показатели.
            TeoOperatingGrid.ItemsSource = new[]
            {
                new ValueRow("Эксплуатационные затраты проекта", r.ProjectOperatingCost),
                new ValueRow("Эксплуатационные затраты аналога", r.AnalogOperatingCost),
                new ValueRow("Экономия эксплуатационных затрат", r.AnalogOperatingCost - r.ProjectOperatingCost)
            };
            // Таблица пятого блока получает итоговые показатели эффективности.
            TeoEfficiencyGrid.ItemsSource = new[]
            {
                new DisplayRow("Затраты на разработку и внедрение проекта", $"{r.ProjectInvestment:N2} руб."),
                new DisplayRow("Общие эксплуатационные затраты", $"{r.ProjectOperatingCost:N2} руб."),
                new DisplayRow("Экономический эффект", $"{r.AnnualEffect:N2} руб."),
                new DisplayRow("Коэффициент экономической эффективности", r.Efficiency.ToString("N2")),
                new DisplayRow("Срок окупаемости", double.IsInfinity(r.Payback) ? "Проект не окупается" : $"{r.Payback:N2} года")
            };
            EconomicEffectGrid.ItemsSource = new[]
            {
                new ComparisonRow("Себестоимость (текущие эксплуатационные затраты), руб.", $"{r.AnalogOperatingCost:N2}", $"{r.ProjectOperatingCost:N2}"),
                new ComparisonRow("Суммарные затраты, связанные с внедрением проекта, руб.", $"{r.AnalogInvestment:N2}", $"{r.ProjectInvestment:N2}"),
                new ComparisonRow("Приведённые затраты на единицу работ, руб.", $"{r.AnalogReducedCost:N2}", $"{r.ProjectReducedCost:N2}"),
                new ComparisonRow("Экономический эффект от использования разрабатываемой системы, руб.", "", $"{r.AnnualEffect:N2}")
            };
            // График перестраивается по новым исходным данным.
            DrawSensitivityChart();
        }
        catch (Exception ex)
        {
            // Вместо завершения приложения пользователю показывается причина ошибки.
            MessageBox.Show(ex.Message, "Проверьте данные ТЭО", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    // Метод собирает все поля ТЭО в одну запись; каждое значение читается только один раз.
    private TeoInput ReadTeoInput()
    {
        var (projectQuality, analogQuality) = ReadQualityIndicators();
        var works = ReadWorks();
        var managerDays = works.Sum(x => x.ManagerDays);
        var developerDays = works.Sum(x => x.DeveloperDays);
        return new(
        projectQuality, analogQuality, _teoStartDate.SelectedDate ?? DateTime.Today,
        C("ManagerSalary"), C("DeveloperSalary"), managerDays, developerDays, C("WorkingDays"),
        C("AdditionalRate"), C("SocialRate"), C("DevOverhead"), C("DevMaterials"), C("MachineHours"),
        C("MachineRate"), C("MachineShare"), C("EquipmentBalanceCost"), C("EquipmentQuantity"),
        C("SingleProcessingHours"), C("TaskFrequency"), C("WorkDaysPerYear"), C("EquipmentHoursPerDay"),
        C("ConstructionCost"), C("PackageCost"), C("CommunicationCost"), C("InformationBaseCost"), C("ProjectTrainingCost"),
        C("AnalogSoftware"), C("AnalogInstallation"), C("AnalogEquipment"), C("AnalogTraining"),
        T("ProjectLabor"), T("AnalogLabor"), T("ProjectHours"), T("AnalogHours"),
        T("Depreciation"), T("Power"), T("Electricity"), T("Repair"), T("OpMaterials"), T("OpOverhead"),
        T("NormEfficiency"), works);
    }

    // Получает введённое пользователем значение переменной затрат.
    private double C(string key)
    {
        var row = _costInputs.First(x => x.Key == key);
        return ParseNonNegative(row.Value, row.Name);
    }

    // При выборе рассчитываемого значения формирует только необходимые поля ввода.
    private void CostTargetChanged(object sender, SelectionChangedEventArgs e)
    {
        if (CostTargetCombo.SelectedItem is not CostCalculation calculation)
            return;
        CostCalculatorInputPanel.Children.Clear();
        _costCalculatorBoxes.Clear();
        foreach (var key in calculation.InputKeys)
        {
            var source = _costInputs.First(x => x.Key == key);
            CostCalculatorInputPanel.Children.Add(new TextBlock
            {
                Text = $"{source.Symbol} — {source.Name}, {source.Unit}",
                FontWeight = FontWeights.SemiBold,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 8, 0, 0)
            });
            var box = new TextBox { Text = source.Value };
            _costCalculatorBoxes[key] = box;
            CostCalculatorInputPanel.Children.Add(box);
        }
        CostFormulaText.Text = $"Формула: {calculation.Formula}";
        CostAnswerText.Text = "—";
    }

    // Рассчитывает выбранный показатель и выводит формулу с подставленными числами.
    private void CalculateSelectedCost(object sender, RoutedEventArgs e)
    {
        try
        {
            if (CostTargetCombo.SelectedItem is not CostCalculation calculation)
                return;
            var values = calculation.InputKeys.ToDictionary(
                key => key,
                key => ParseNonNegative(_costCalculatorBoxes[key].Text, _costInputs.First(x => x.Key == key).Name));
            foreach (var pair in values)
                _costInputs.First(x => x.Key == pair.Key).Value = Format(pair.Value);
            var result = calculation.Calculate(values);
            CostFormulaText.Text = $"Формула: {calculation.Formula}\n\nПодстановка: {calculation.Substitution(values)}";
            CostAnswerText.Text = $"{result:N2} {calculation.ResultUnit}";
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Проверьте значения калькулятора", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void OperatingTargetChanged(object sender, SelectionChangedEventArgs e)
    {
        if (OperatingTargetCombo.SelectedItem is not OperatingCalculation calculation)
            return;
        OperatingCalculatorInputPanel.Children.Clear();
        _operatingCalculatorBoxes.Clear();
        foreach (var input in calculation.Inputs)
        {
            OperatingCalculatorInputPanel.Children.Add(new TextBlock
            {
                Text = $"{input.Symbol} — {input.Name}, {input.Unit}",
                FontWeight = FontWeights.SemiBold,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 8, 0, 0)
            });
            var box = new TextBox { Text = Format(_operatingValues[input.Key]) };
            _operatingCalculatorBoxes[input.Key] = box;
            OperatingCalculatorInputPanel.Children.Add(box);
        }
        OperatingFormulaText.Text = $"Формула: {calculation.Formula}";
        OperatingAnswerText.Text = "—";
    }

    private void CalculateSelectedOperating(object sender, RoutedEventArgs e)
    {
        try
        {
            if (OperatingTargetCombo.SelectedItem is not OperatingCalculation calculation)
                return;
            var values = calculation.Inputs.ToDictionary(
                input => input.Key,
                input => ParseNonNegative(_operatingCalculatorBoxes[input.Key].Text, input.Name));
            foreach (var pair in values)
                _operatingValues[pair.Key] = pair.Value;
            var result = calculation.Calculate(values);
            OperatingFormulaText.Text = $"Формула: {calculation.Formula}\n\nПодстановка: {calculation.Substitution(values)}";
            OperatingAnswerText.Text = $"{result:N2} {calculation.ResultUnit}";
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Проверьте значения калькулятора", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void EfficiencyTargetChanged(object sender, SelectionChangedEventArgs e)
    {
        if (EfficiencyTargetCombo.SelectedItem is not EfficiencyCalculation calculation)
            return;
        EfficiencyCalculatorInputPanel.Children.Clear();
        _efficiencyCalculatorBoxes.Clear();
        foreach (var input in calculation.Inputs)
        {
            EfficiencyCalculatorInputPanel.Children.Add(new TextBlock
            {
                Text = $"{input.Symbol} — {input.Name}, {input.Unit}",
                FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 8, 0, 0)
            });
            var box = new TextBox { Text = Format(_efficiencyValues[input.Key]) };
            _efficiencyCalculatorBoxes[input.Key] = box;
            EfficiencyCalculatorInputPanel.Children.Add(box);
        }
        EfficiencyFormulaText.Text = $"Формула: {calculation.Formula}";
        EfficiencyAnswerText.Text = "—";
    }

    private void CalculateSelectedEfficiency(object sender, RoutedEventArgs e)
    {
        try
        {
            if (EfficiencyTargetCombo.SelectedItem is not EfficiencyCalculation calculation)
                return;
            var values = calculation.Inputs.ToDictionary(
                input => input.Key,
                input => ParseNonNegative(_efficiencyCalculatorBoxes[input.Key].Text, input.Name));
            foreach (var pair in values)
                _efficiencyValues[pair.Key] = pair.Value;
            var result = calculation.Calculate(values);
            EfficiencyFormulaText.Text = $"Формула: {calculation.Formula}\n\nПодстановка: {calculation.Substitution(values)}";
            EfficiencyAnswerText.Text = $"{result:N2} {calculation.ResultUnit}";
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Проверьте значения калькулятора", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    // Заполняет вкладку затрат переменными и промежуточными результатами в порядке методички.
    private void UpdateCostTables(TeoInput i, TeoResult r)
    {
        CostCalculationGrid.ItemsSource = new[]
        {
            new CostVariableRow("Зо", "Основная заработная плата", $"{r.BaseSalary:N2} руб.", $"({i.ManagerMonthlySalary:N2} / {i.WorkingDaysPerMonth:N0} × {i.ManagerDays:N0}) + ({i.DeveloperMonthlySalary:N2} / {i.WorkingDaysPerMonth:N0} × {i.DeveloperDays:N0}) = {r.BaseSalary:N2}"),
            new CostVariableRow("Мв", "Затраты машинного времени", $"{r.MachineCost:N2} руб.", $"{i.MachineHours:N2} × {i.MachineHourRate:N2} × {i.MachineShare:N2} = {r.MachineCost:N2}"),
            new CostVariableRow("Кп", "Капитальные вложения на проектирование", $"{r.DevelopmentCost:N2} руб.", "Зарплата + начисления + материалы + машинное время + накладные"),
            new CostVariableRow("Фэф", "Эффективный фонд времени оборудования", $"{r.EffectiveEquipmentHours:N2} ч.", $"{i.WorkDaysPerYear:N0} × {i.EquipmentHoursPerDay:N2} = {r.EffectiveEquipmentHours:N2}"),
            new CostVariableRow("Tj", "Время работы технического средства", $"{r.EquipmentTaskHours:N2} ч.", $"{i.SingleProcessingHours:N2} × {i.TaskFrequency:N0} = {r.EquipmentTaskHours:N2}"),
            new CostVariableRow("Yj", "Коэффициент загрузки оборудования", $"{r.EquipmentLoad:N4}", $"{r.EquipmentTaskHours:N2} / {r.EffectiveEquipmentHours:N2} = {r.EquipmentLoad:N4}"),
            new CostVariableRow("Кр", "Капитальные вложения на реализацию", $"{r.ImplementationCost:N2} руб.", "Cbj × Qj × Yj"),
            new CostVariableRow("К", "Суммарные затраты проекта", $"{r.ProjectInvestment:N2} руб.", "Кп + Кр"),
            new CostVariableRow("К аналог", "Суммарные затраты внедрения аналога", $"{r.AnalogInvestment:N2} руб.", "Программа + установка + оборудование + подготовка")
        };
        TeoCostGrid.ItemsSource = new[]
        {
            new ValueRow("Основная заработная плата", r.BaseSalary),
            new ValueRow("Дополнительная заработная плата", r.AdditionalSalary),
            new ValueRow("Отчисления на социальные нужды", r.SocialContributions),
            new ValueRow("Затраты на материалы", i.DevelopmentMaterials),
            new ValueRow("Затраты на машинное время", r.MachineCost),
            new ValueRow("Накладные расходы организации", r.DevelopmentOverhead),
            new ValueRow("ИТОГО Кп", r.DevelopmentCost)
        };
    }

    // Преобразует редактируемые строки таблицы в расчётные исходные данные.
    private IReadOnlyList<WorkInput> ReadWorks()
    {
        TeoWorkPlanGrid.CommitEdit(DataGridEditingUnit.Cell, true);
        TeoWorkPlanGrid.CommitEdit(DataGridEditingUnit.Row, true);
        var works = _workRows
            .Where(x => !string.IsNullOrWhiteSpace(x.Work))
            .Select(x => new WorkInput(x.Work.Trim(), x.ManagerDays, x.DeveloperDays))
            .ToList();
        if (works.Count == 0)
            throw new InvalidOperationException("Добавьте хотя бы одну работу в комплекс работ.");
        if (works.Any(x => x.ManagerDays < 0 || x.DeveloperDays < 0))
            throw new InvalidOperationException("Количество дней исполнителей не может быть отрицательным.");
        if (works.Any(x => Math.Max(x.ManagerDays, x.DeveloperDays) == 0))
            throw new InvalidOperationException("Для каждой работы укажите дни хотя бы одного исполнителя.");
        return works;
    }

    // После завершения редактирования ячейки сразу обновляются расчёты и вторая таблица.
    private void WorkPlanCellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
    {
        // Пересчёт выполняется только после полного завершения транзакции редактирования DataGrid.
        Dispatcher.BeginInvoke(RefreshWorkPlan, DispatcherPriority.ContextIdle);
    }

    // Пересчитывает номера, длительность, загрузку и календарный график.
    private void RefreshWorkPlan()
    {
        for (var index = 0; index < _workRows.Count; index++)
        {
            _workRows[index].Number = index + 1;
            _workRows[index].RefreshCalculated();
        }
        var inputs = _workRows.Where(x => !string.IsNullOrWhiteSpace(x.Work) && x.Duration > 0)
            .Select(x => new WorkInput(x.Work, x.ManagerDays, x.DeveloperDays)).ToList();
        var plan = TeoEngine.BuildWorkPlan(inputs);
        TeoScheduleGrid.ItemsSource = TeoEngine.BuildSchedule(_teoStartDate.SelectedDate ?? DateTime.Today, plan);
    }

    // Метод получает готовые показатели или рассчитывает их по таблице в зависимости от переключателя.
    private (double ProjectQuality, double AnalogQuality) ReadQualityIndicators()
    {
        if (_readyQualityMode.IsChecked == true)
            return (T("ProjectQuality"), T("AnalogQuality"));

        QualityCriteriaGrid.CommitEdit(DataGridEditingUnit.Cell, true);
        QualityCriteriaGrid.CommitEdit(DataGridEditingUnit.Row, true);
        if (_qualityCriteria.Count == 0)
            throw new InvalidOperationException("Добавьте хотя бы одну характеристику качества.");
        if (_qualityCriteria.Any(x => x.Weight < 0 || x.ProjectScore < 0 || x.AnalogScore < 0))
            throw new InvalidOperationException("Коэффициенты весомости и экспертные оценки не могут быть отрицательными.");
        if (_qualityCriteria.Sum(x => x.Weight) <= 0)
            throw new InvalidOperationException("Сумма коэффициентов весомости должна быть больше нуля.");

        var projectQuality = _qualityCriteria.Sum(x => x.Weight * x.ProjectScore);
        var analogQuality = _qualityCriteria.Sum(x => x.Weight * x.AnalogScore);
        // Обновляет вычисляемые колонки Вj × Xj после редактирования исходных ячеек.
        QualityCriteriaGrid.Items.Refresh();
        return (projectQuality, analogQuality);
    }

    // Сокращённый метод получает поле ТЭО по ключу и проверяет его числовое значение.
    private double T(string key) => ParseNonNegative(_teoBoxes[key].Text, key);

    // Метод формирует левую панель исходных данных COCOMO.
    private void BuildInputPanel()
    {
        InputPanel.Children.Add(new TextBlock
        {
            Text = "Параметры проекта",
            FontSize = 21,
            FontWeight = FontWeights.Bold,
            Margin = new Thickness(0, 0, 0, 3)
        });
        InputPanel.Children.Add(new TextBlock
        {
            Text = "Настройте сценарий или введите значения вручную",
            Foreground = BrushFrom("#7B8096"),
            FontSize = 12,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 16)
        });

        // В список передаются три сценария из расчётного модуля.
        _scenarioCombo.ItemsSource = Scenario.All;
        // В интерфейсе отображается название сценария, а не вся запись.
        _scenarioCombo.DisplayMemberPath = nameof(Scenario.Name);
        // При выборе сценария его параметры автоматически применяются.
        _scenarioCombo.SelectionChanged += (_, _) =>
        {
            if (_scenarioCombo.SelectedItem is Scenario scenario)
                ApplyScenario(scenario);
        };
        AddField("Готовый сценарий", _scenarioCombo,
            "Настраивает параметры для простого, номинального или инновационного проекта.");
        AddField("SIZE, тысяч строк кода (KSLOC)", _sizeBox,
            "Например, 20 означает примерно 20 000 строк исходного кода.");

        // Список типов проекта связывает русские подписи со значениями перечисления.
        _typeCombo.ItemsSource = new[]
        {
            new TypeItem("Распространённый (Organic)", ProjectType.Organic),
            new TypeItem("Полунезависимый (Semidetached)", ProjectType.Semidetached),
            new TypeItem("Встроенный (Embedded)", ProjectType.Embedded)
        };
        _typeCombo.DisplayMemberPath = nameof(TypeItem.Name);
        AddField("Тип классической COCOMO", _typeCombo,
            "Определяет сложность и жёсткость требований проекта.");
        ConfigureLevelSelector(_classicLevelCombo, "EAF классической COCOMO", _eafBox,
            [("Простой уровень", 0.80), ("Номинальный уровень", 1.00), ("Высокая новизна", 1.40)]);
        ConfigureLevelSelector(_scaleLevelCombo, "Факторы масштаба COCOMO II", _sfBox,
            [("Простой уровень", 6.32), ("Номинальный уровень", 18.97), ("Высокая новизна", 28.11)]);
        ConfigureLevelSelector(_earlyLevelCombo, "Множители Early Design", _earlyEmBox,
            [("Простой уровень", 0.75), ("Номинальный уровень", 1.00), ("Высокая новизна", 1.35)]);
        ConfigureLevelSelector(_postLevelCombo, "Множители Post Architecture", _postEmBox,
            [("Простой уровень", 0.75), ("Номинальный уровень", 1.00), ("Высокая новизна", 1.45)]);

        // Кнопка запускает ручной пересчёт COCOMO.
        var calculate = new Button
        {
            Content = "Рассчитать проект  →",
            Margin = new Thickness(0, 20, 0, 0),
            HorizontalContentAlignment = HorizontalAlignment.Center
        };
        // Обработчик кнопки вызывает основной метод расчёта.
        calculate.Click += (_, _) => Calculate();
        InputPanel.Children.Add(calculate);
        InputPanel.Children.Add(new TextBlock
        {
            Text = "Все значения можно изменять вручную.",
            Foreground = BrushFrom("#8B8FA2"),
            FontSize = 11,
            TextWrapping = TextWrapping.Wrap,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 10, 0, 0)
        });
    }

    // Метод добавляет в панель COCOMO подпись, элемент ввода и пояснение.
    private void AddField(string label, Control control, string hint)
    {
        InputPanel.Children.Add(new TextBlock
        {
            Text = label,
            FontWeight = FontWeights.SemiBold,
            FontSize = 12,
            Margin = new Thickness(0, 10, 0, 0)
        });
        InputPanel.Children.Add(control);
        InputPanel.Children.Add(new TextBlock
        {
            Text = hint,
            Foreground = BrushFrom("#9094A8"),
            FontSize = 10,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(1, 4, 1, 1)
        });
    }

    private void ConfigureLevelSelector(ComboBox combo, string label, TextBox result, (string Name, double Value)[] values)
    {
        combo.ItemsSource = values.Select(x => new LevelChoice(x.Name, x.Value)).ToArray();
        combo.DisplayMemberPath = nameof(LevelChoice.Name);
        combo.SelectionChanged += (_, _) =>
        {
            if (combo.SelectedItem is LevelChoice choice)
            {
                result.Text = Format(choice.Value);
                if (!_isBuildingCocomoInputs && _typeCombo.SelectedItem is not null)
                    Calculate();
            }
        };
        combo.SelectedIndex = 1;
        AddField(label, combo, "Выберите уровень: итоговый коэффициент рассчитывается автоматически.");
        result.IsReadOnly = true;
        AddField("Рассчитанное значение", result, "Используется в формулах выбранной модели.");
    }

    // Метод переносит параметры готового сценария в поля интерфейса.
    private void ApplyScenario(Scenario scenario)
    {
        // В списке отмечается переданный сценарий.
        _scenarioCombo.SelectedItem = scenario;
        // Выбирается визуальный элемент соответствующего типа проекта.
        _typeCombo.SelectedItem = ((IEnumerable<TypeItem>)_typeCombo.ItemsSource)
            .First(item => item.Value == scenario.Type);
        // Числовые параметры форматируются с учётом текущей локали.
        _eafBox.Text = Format(scenario.Eaf);
        _sfBox.Text = Format(scenario.ScaleFactors);
        _earlyEmBox.Text = Format(scenario.EarlyEm);
        _postEmBox.Text = Format(scenario.PostEm);
        // После заполнения полей сразу выполняется расчёт.
        Calculate();
    }

    // Основной метод расчёта COCOMO и обновления карточек результатов.
    private void Calculate()
    {
        try
        {
            // Интерфейсные поля преобразуются в исходные данные.
            var input = ReadInput();
            // Расчётный модуль возвращает результаты пяти моделей.
            _currentResults = CocomoEngine.CalculateAll(input);
            // Результаты передаются основной таблице.
            ResultsGrid.ItemsSource = _currentResults;

            // Определяются минимальная и максимальная оценки трудоёмкости.
            var min = _currentResults.MinBy(x => x.Effort)!;
            var max = _currentResults.MaxBy(x => x.Effort)!;
            MinEffortText.Text = $"{min.Effort:N1}";
            MinModelText.Text = $"{min.Model} · чел.-мес.";
            AverageDurationText.Text = $"{_currentResults.Average(x => x.Duration):N1}";
            SizeSummaryText.Text = $"{input.Size:N1}";
            // Формируется краткий автоматический вывод исследования.
            SummaryText.Text =
                $"Вывод: при размере {input.Size:N1} KSLOC минимальную оценку даёт {min.Model} " +
                $"({min.Effort:N1} чел.-мес.), а наиболее осторожную — {max.Model} ({max.Effort:N1} чел.-мес.).";

            // Сравнительная таблица и график обновляются теми же данными.
            RefreshResearchCore();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Проверьте исходные данные",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    // Метод читает и проверяет поля COCOMO.
    private CalculationInput ReadInput()
    {
        if (_typeCombo.SelectedItem is not TypeItem type)
            throw new InvalidOperationException("Выберите тип проекта.");

        // Возвращается типизированный набор исходных данных.
        return new CalculationInput(
            ParsePositive(_sizeBox.Text, "SIZE"),
            type.Value,
            ParsePositive(_eafBox.Text, "EAF"),
            ParseNonNegative(_sfBox.Text, "Сумма факторов масштаба"),
            ParsePositive(_earlyEmBox.Text, "Множитель Early Design"),
            ParsePositive(_postEmBox.Text, "Множитель Post Architecture"));
    }

    // Метод разбирает число и дополнительно требует значение больше нуля.
    private static double ParsePositive(string text, string name)
    {
        var value = Parse(text, name);
        if (value <= 0) throw new FormatException($"{name} должен быть больше нуля.");
        return value;
    }

    // Метод разбирает число и запрещает отрицательные значения.
    private static double ParseNonNegative(string text, string name)
    {
        var value = Parse(text, name);
        if (value < 0) throw new FormatException($"{name} не может быть отрицательным.");
        return value;
    }

    // Базовый метод преобразования текста с точкой или запятой в double.
    private static double Parse(string text, string name)
    {
        // Запятая заменяется точкой для независимости от языка системы.
        var normalized = text.Trim().Replace(',', '.');
        // TryParse безопасно проверяет пользовательский ввод без аварийного завершения.
        if (!double.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
            throw new FormatException($"{name}: введите корректное число.");
        return value;
    }

    // Форматирует число для вывода в поля с локальным десятичным разделителем.
    private static string Format(double value) => value.ToString("0.##", CultureInfo.CurrentCulture);

    // Обработчики событий перенаправляют управление методам обновления графиков.
    private void RefreshResearch(object sender, RoutedEventArgs e) => RefreshResearchCore();
    private void ResearchChanged(object sender, RoutedEventArgs e) => RefreshResearchCore();
    private void OpenCocomoResearch(object sender, RoutedEventArgs e) => Tabs.SelectedItem = CocomoResearchTab;
    private void OpenCocomoCalculator(object sender, RoutedEventArgs e) => Tabs.SelectedItem = CocomoCalculatorTab;
    private void ChartSizeChanged(object sender, SizeChangedEventArgs e) => DrawChart();
    private void TeoChartSizeChanged(object sender, SizeChangedEventArgs e) => DrawSensitivityChart();
    private void TeoAnalysisChanged(object sender, SelectionChangedEventArgs e) => DrawSensitivityChart();
    private void CalculateSensitivity(object sender, RoutedEventArgs e) => DrawSensitivityChart();

    // Метод обновляет сравнительную таблицу трёх сценариев и график COCOMO.
    private void RefreshResearchCore()
    {
        if (!IsLoaded || MetricCombo.SelectedIndex < 0)
            return;

        try
        {
            // Для всех сценариев используется один и тот же SIZE.
            var size = ParsePositive(_sizeBox.Text, "SIZE");
            // SelectMany превращает результаты трёх сценариев в единую таблицу.
            ScenarioGrid.ItemsSource = Scenario.All.SelectMany(scenario =>
                CocomoEngine.CalculateAll(scenario.Input(size))
                    .Select(result => new ScenarioRow(scenario.Name, result.Model, result.Effort, result.Duration)))
                .ToList();
            // График перестраивается после таблицы.
            DrawChart();
        }
        catch
        {
            // Во время незавершённого ввода сохраняется последний корректный график.
        }
    }

    // Метод программно рисует линии зависимости PM или TM от SIZE.
    private void DrawChart()
    {
        if (!IsLoaded || ChartCanvas.ActualWidth < 200 || ChartCanvas.ActualHeight < 150)
            return;

        double maxSize;
        try { maxSize = ParsePositive(MaxSizeBox.Text, "Максимальный SIZE"); }
        catch { return; }

        // Перед перерисовкой удаляются старые линии и подписи.
        ChartCanvas.Children.Clear();
        var width = ChartCanvas.ActualWidth;
        var height = ChartCanvas.ActualHeight;
        const double left = 62, right = 170, top = 28, bottom = 48;
        var plotWidth = Math.Max(10, width - left - right);
        var plotHeight = Math.Max(10, height - top - bottom);
        var useEffort = MetricCombo.SelectedIndex == 0;
        // Каждая линия строится по 36 точкам.
        const int pointCount = 36;

        // Для каждой модели рассчитывается набор координат во всём диапазоне SIZE.
        (string Name, List<Point> Values)[] series = _currentResults.Count == 0
            ? []
            : _currentResults.Select((model, modelIndex) =>
            {
                var values = Enumerable.Range(1, pointCount).Select(i =>
                {
                    var size = maxSize * i / pointCount;
                    var result = CocomoEngine.CalculateAll(ReadInput() with { Size = size })[modelIndex];
                    return new Point(size, useEffort ? result.Effort : result.Duration);
                }).ToList();
                return (Name: model.Model, Values: values);
            }).ToArray();

        if (series.Length == 0) return;
        // Максимум оси Y включает небольшой верхний отступ.
        var maxY = series.SelectMany(s => s.Values).Max(p => p.Y) * 1.08;

        // Сначала рисуются координатные оси и сетка.
        DrawAxes(left, top, plotWidth, plotHeight, maxSize, maxY, useEffort);

        // Затем каждая модель выводится отдельной цветной линией.
        for (var index = 0; index < series.Length; index++)
        {
            var polyline = new Polyline
            {
                Stroke = SeriesBrushes[index],
                StrokeThickness = index == 2 ? 2 : 2.5
            };
            foreach (var point in series[index].Values)
            {
                polyline.Points.Add(new Point(
                    left + point.X / maxSize * plotWidth,
                    top + plotHeight - point.Y / maxY * plotHeight));
            }
            ChartCanvas.Children.Add(polyline);
            AddText(series[index].Name, width - right + 18, top + index * 25,
                SeriesBrushes[index], 12, FontWeights.SemiBold);
        }
    }

    // Метод рисует сетку, числовые деления и подписи осей графика COCOMO.
    private void DrawAxes(double left, double top, double plotWidth, double plotHeight,
        double maxX, double maxY, bool effort)
    {
        for (var i = 0; i <= 5; i++)
        {
            var y = top + plotHeight * i / 5;
            AddLine(left, y, left + plotWidth, y, i == 5 ? Brushes.DimGray : Brushes.Gainsboro, 1);
            AddText($"{maxY * (5 - i) / 5:N0}", 4, y - 9, Brushes.DimGray, 11);

            var x = left + plotWidth * i / 5;
            AddLine(x, top, x, top + plotHeight, Brushes.Gainsboro, 1);
            AddText($"{maxX * i / 5:N0}", x - 10, top + plotHeight + 8, Brushes.DimGray, 11);
        }

        AddText("SIZE, KSLOC", left + plotWidth / 2 - 35, top + plotHeight + 28,
            Brushes.DimGray, 12, FontWeights.SemiBold);
        AddText(effort ? "PM, чел.-мес." : "TM, мес.", left, 2,
            Brushes.DimGray, 12, FontWeights.SemiBold);
    }

    // Вспомогательный метод добавляет линию на Canvas графика COCOMO.
    private void AddLine(double x1, double y1, double x2, double y2, Brush brush, double thickness) =>
        ChartCanvas.Children.Add(new Line { X1 = x1, Y1 = y1, X2 = x2, Y2 = y2, Stroke = brush, StrokeThickness = thickness });

    // Вспомогательный метод добавляет текстовую подпись на график COCOMO.
    private void AddText(string text, double left, double top, Brush brush, double size, FontWeight? weight = null)
    {
        var block = new TextBlock { Text = text, Foreground = brush, FontSize = size, FontWeight = weight ?? FontWeights.Normal };
        Canvas.SetLeft(block, left);
        Canvas.SetTop(block, top);
        ChartCanvas.Children.Add(block);
    }

    // Метод строит параметрический график влияния зарплаты программиста на ТЭО.
    private void DrawTeoChart()
    {
        if (_lastTeoInput is null || TeoChartCanvas.ActualWidth < 250 || TeoChartCanvas.ActualHeight < 170)
            return;

        TeoChartCanvas.Children.Clear();
        var width = TeoChartCanvas.ActualWidth;
        var height = TeoChartCanvas.ActualHeight;
        const double left = 68, right = 165, top = 25, bottom = 45;
        var plotWidth = width - left - right;
        var plotHeight = height - top - bottom;
        // Формируется диапазон изменений от −30% до +30% с шагом 5%.
        var changes = Enumerable.Range(0, 13).Select(x => -30 + x * 5).ToArray();
        // Для каждого изменения выполняется полный повторный расчёт ТЭО.
        var results = changes.Select(change =>
        {
            var input = _lastTeoInput with { DeveloperMonthlySalary = _lastTeoInput.DeveloperMonthlySalary * (1 + change / 100d) };
            return TeoEngine.Calculate(input);
        }).ToArray();
        var maxY = results.Max(x => Math.Max(x.ProjectInvestment, Math.Max(0, x.AnnualEffect))) * 1.08;

        for (var i = 0; i <= 5; i++)
        {
            var y = top + plotHeight * i / 5;
            AddTeoLine(left, y, left + plotWidth, y, BrushFrom("#ECECF3"), 1);
            AddTeoText($"{maxY * (5 - i) / 5 / 1000:N0} тыс.", 2, y - 8, BrushFrom("#777B91"), 10);
        }
        for (var i = 0; i < changes.Length; i += 2)
        {
            var x = left + plotWidth * i / (changes.Length - 1);
            AddTeoText($"{changes[i]:+0;-0;0}%", x - 13, top + plotHeight + 9, BrushFrom("#777B91"), 10);
        }

        // Фиолетовая линия показывает изменение инвестиций проекта.
        DrawTeoSeries(results.Select(x => x.ProjectInvestment).ToArray(), maxY, left, top, plotWidth, plotHeight, BrushFrom("#7467F0"));
        // Зелёная линия показывает изменение экономического эффекта.
        DrawTeoSeries(results.Select(x => Math.Max(0, x.AnnualEffect)).ToArray(), maxY, left, top, plotWidth, plotHeight, BrushFrom("#33B88A"));
        AddTeoText("●  Затраты проекта", width - right + 20, top + 8, BrushFrom("#7467F0"), 12, FontWeights.SemiBold);
        AddTeoText("●  Экономический эффект", width - right + 20, top + 34, BrushFrom("#33B88A"), 12, FontWeights.SemiBold);
    }

    private void DrawSensitivityChart()
    {
        if (TeoAnalysisMetricCombo.SelectedItem is not AnalysisMetric metric)
            return;
        double investment, operating, effect, efficiency, payback;
        try
        {
            investment = ParseNonNegative(AnalysisInvestmentBox.Text, "Затраты проекта");
            operating = ParseNonNegative(AnalysisOperatingBox.Text, "Эксплуатационные затраты");
            effect = ParseNonNegative(AnalysisEffectBox.Text, "Экономический эффект");
            efficiency = ParseNonNegative(AnalysisEfficiencyBox.Text, "Коэффициент эффективности");
            payback = ParseNonNegative(AnalysisPaybackBox.Text, "Срок окупаемости");
        }
        catch { return; }
        var changes = Enumerable.Range(0, 7).Select(x => -30 + x * 10).ToArray();
        var rows = changes.Select(change =>
        {
            var factor = 1 + change / 100d;
            return new AnalysisValues(investment * factor, operating * factor, effect * factor, efficiency * factor, payback * factor);
        }).ToArray();
        TeoAnalysisGrid.ItemsSource = changes.Zip(rows, (change, r) => new AnalysisRow(
            $"{change:+0;-0;0}%", $"{r.Investment:N2}", $"{r.Operating:N2}",
            $"{r.Effect:N2}", $"{r.Efficiency:N2}", $"{r.Payback:N2}")).ToArray();
        if (TeoChartCanvas.ActualWidth < 250 || TeoChartCanvas.ActualHeight < 170)
            return;
        TeoChartCanvas.Children.Clear();
        var width = TeoChartCanvas.ActualWidth;
        var height = TeoChartCanvas.ActualHeight;
        const double left = 72, right = 25, top = 40, bottom = 45;
        var plotWidth = width - left - right;
        var plotHeight = height - top - bottom;
        var values = rows.Select(metric.Value).ToArray();
        var maxY = Math.Max(values.Max(), 0.01) * 1.08;
        for (var i = 0; i <= 5; i++)
        {
            var y = top + plotHeight * i / 5;
            AddTeoLine(left, y, left + plotWidth, y, BrushFrom("#ECECF3"), 1);
            AddTeoText($"{maxY * (5 - i) / 5:N2}", 2, y - 8, BrushFrom("#777B91"), 10);
        }
        for (var i = 0; i < changes.Length; i++)
        {
            var x = left + plotWidth * i / (changes.Length - 1);
            AddTeoText($"{changes[i]:+0;-0;0}%", x - 13, top + plotHeight + 9, BrushFrom("#777B91"), 10);
        }
        DrawTeoSeries(values, maxY, left, top, plotWidth, plotHeight, BrushFrom("#7467F0"));
        AddTeoText(metric.Name, left, 5, BrushFrom("#20243A"), 12, FontWeights.SemiBold);
    }

    // Метод преобразует массив значений в ломаную линию графика ТЭО.
    private void DrawTeoSeries(double[] values, double maxY, double left, double top, double plotWidth, double plotHeight, Brush brush)
    {
        var line = new Polyline { Stroke = brush, StrokeThickness = 3 };
        for (var i = 0; i < values.Length; i++)
            line.Points.Add(new Point(left + plotWidth * i / (values.Length - 1), top + plotHeight - values[i] / maxY * plotHeight));
        TeoChartCanvas.Children.Add(line);
    }

    // Добавляет линию сетки на Canvas графика ТЭО.
    private void AddTeoLine(double x1, double y1, double x2, double y2, Brush brush, double thickness) =>
        TeoChartCanvas.Children.Add(new Line { X1 = x1, Y1 = y1, X2 = x2, Y2 = y2, Stroke = brush, StrokeThickness = thickness });

    // Добавляет текстовую подпись на Canvas графика ТЭО.
    private void AddTeoText(string text, double left, double top, Brush brush, double size, FontWeight? weight = null)
    {
        var block = new TextBlock { Text = text, Foreground = brush, FontSize = size, FontWeight = weight ?? FontWeights.Normal };
        Canvas.SetLeft(block, left);
        Canvas.SetTop(block, top);
        TeoChartCanvas.Children.Add(block);
    }

    // Преобразует шестнадцатеричную строку цвета в WPF-кисть.
    private static Brush BrushFrom(string color) =>
        new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));

    // Небольшие записи адаптируют расчётные данные к строкам элементов интерфейса.
    private sealed record TypeItem(string Name, ProjectType Value);
    private sealed record LevelChoice(string Name, double Value);
    private sealed record ScenarioRow(string Scenario, string Model, double Effort, double Duration);
    private sealed record ValueRow(string Name, double Value);
    private sealed record AnalysisRow(string Change, string Investment, string Operating, string Effect, string Efficiency, string Payback);
    private sealed record AnalysisValues(double Investment, double Operating, double Effect, double Efficiency, double Payback);
    private sealed record AnalysisMetric(string Name, Func<AnalysisValues, double> Value)
    {
        public static IReadOnlyList<AnalysisMetric> All { get; } =
        [
            new("Затраты на разработку и внедрение", r => r.Investment),
            new("Общие эксплуатационные затраты", r => r.Operating),
            new("Экономический эффект", r => r.Effect),
            new("Коэффициент экономической эффективности", r => r.Efficiency),
            new("Срок окупаемости", r => r.Payback)
        ];
    }
    private sealed record DisplayRow(string Name, string DisplayValue);
    private sealed record CostVariableRow(string Symbol, string Name, string Value, string Calculation);
    private sealed class CostInputRow(string key, string name, string value, string unit, string purpose)
    {
        public string Key { get; } = key;
        public string Symbol => Key switch
        {
            "ManagerSalary" => "Оклад рук.",
            "DeveloperSalary" => "Оклад прог.",
            "WorkingDays" => "Др.мес.",
            "ManagerWorkDays" => "ti",
            "AdditionalRate" => "Wd",
            "SocialRate" => "Wc",
            "DevOverhead" => "Wн",
            "DevMaterials" => "CM",
            "MachineHours" => "tмв",
            "MachineRate" => "Sмч",
            "MachineShare" => "Км",
            "EquipmentBalanceCost" => "Cbj",
            "EquipmentQuantity" => "Qj",
            "SingleProcessingHours" => "tkj",
            "TaskFrequency" => "Uk",
            "WorkDaysPerYear" => "Dp",
            "EquipmentHoursPerDay" => "Нэ",
            "ConstructionCost" => "Кзд",
            "PackageCost" => "Кпп",
            "CommunicationCost" => "Ксв",
            "InformationBaseCost" => "Киб",
            "ProjectTrainingCost" => "Кпк",
            "EquipmentTaskHoursCalc" => "Tj",
            "EffectiveHoursCalc" => "Фэф",
            "EquipmentLoadCalc" => "Yj",
            "EquipmentCostCalc" => "Ко",
            "DevelopmentCostCalc" => "Кп",
            "ImplementationCostCalc" => "Кр",
            _ => "—"
        };
        public string Name { get; } = name;
        public string Value { get; set; } = value;
        public string Unit { get; } = unit;
        public string Purpose { get; } = purpose;
    }

    // Описание одного режима калькулятора затрат.
    private sealed record CostCalculation(
        string Name,
        string Formula,
        string ResultUnit,
        string[] InputKeys,
        Func<IReadOnlyDictionary<string, double>, double> Calculate,
        Func<IReadOnlyDictionary<string, double>, string> Substitution)
    {
        private static double V(IReadOnlyDictionary<string, double> v, string key) => v[key];

        public static IReadOnlyList<CostCalculation> All { get; } =
        [
            new("Основная заработная плата работника Зоi", "Зоi = оклад / рабочие дни × отработанные дни", "руб.",
                ["ManagerSalary", "WorkingDays", "ManagerWorkDays"],
                v => V(v, "ManagerSalary") / V(v, "WorkingDays") * V(v, "ManagerWorkDays"),
                v => $"{V(v, "ManagerSalary")} / {V(v, "WorkingDays")} × {V(v, "ManagerWorkDays")}"),
            new("Затраты машинного времени Мв", "Мв = tмв × Sмч × Км", "руб.",
                ["MachineHours", "MachineRate", "MachineShare"],
                v => V(v, "MachineHours") * V(v, "MachineRate") * V(v, "MachineShare"),
                v => $"{V(v, "MachineHours")} × {V(v, "MachineRate")} × {V(v, "MachineShare")}"),
            new("Эффективный фонд времени Фэф", "Фэф = Dp × Нэ", "час.",
                ["WorkDaysPerYear", "EquipmentHoursPerDay"],
                v => V(v, "WorkDaysPerYear") * V(v, "EquipmentHoursPerDay"),
                v => $"{V(v, "WorkDaysPerYear")} × {V(v, "EquipmentHoursPerDay")}"),
            new("Время работы технического средства Tj", "Tj = tkj × Uk", "час.",
                ["SingleProcessingHours", "TaskFrequency"],
                v => V(v, "SingleProcessingHours") * V(v, "TaskFrequency"),
                v => $"{V(v, "SingleProcessingHours")} × {V(v, "TaskFrequency")}"),
            new("Коэффициент загрузки оборудования Yj", "Yj = Tj / Фэф", "",
                ["EquipmentTaskHoursCalc", "EffectiveHoursCalc"],
                v => V(v, "EquipmentTaskHoursCalc") / V(v, "EffectiveHoursCalc"),
                v => $"{V(v, "EquipmentTaskHoursCalc")} / {V(v, "EffectiveHoursCalc")}"),
            new("Затраты на оборудование Ко", "Ко = Cbj × Qj × Yj", "руб.",
                ["EquipmentBalanceCost", "EquipmentQuantity", "EquipmentLoadCalc"],
                v => V(v, "EquipmentBalanceCost") * V(v, "EquipmentQuantity") * V(v, "EquipmentLoadCalc"),
                v => $"{V(v, "EquipmentBalanceCost")} × {V(v, "EquipmentQuantity")} × {V(v, "EquipmentLoadCalc")}"),
            new("Капитальные вложения на реализацию Кр", "Кр = Ко + Кзд + Кпп + Ксв + Киб + Кпк", "руб.",
                ["EquipmentCostCalc", "ConstructionCost", "PackageCost", "CommunicationCost", "InformationBaseCost", "ProjectTrainingCost"],
                v => V(v, "EquipmentCostCalc") + V(v, "ConstructionCost") + V(v, "PackageCost") + V(v, "CommunicationCost") + V(v, "InformationBaseCost") + V(v, "ProjectTrainingCost"),
                v => string.Join(" + ", new[] { "EquipmentCostCalc", "ConstructionCost", "PackageCost", "CommunicationCost", "InformationBaseCost", "ProjectTrainingCost" }.Select(k => V(v, k)))),
            new("Суммарные затраты проекта К", "К = Кп + Кр", "руб.",
                ["DevelopmentCostCalc", "ImplementationCostCalc"],
                v => V(v, "DevelopmentCostCalc") + V(v, "ImplementationCostCalc"),
                v => $"{V(v, "DevelopmentCostCalc")} + {V(v, "ImplementationCostCalc")}"),
            new("Суммарные затраты аналога", "Каналог = программа + установка + оборудование + подготовка", "руб.",
                ["AnalogSoftware", "AnalogInstallation", "AnalogEquipment", "AnalogTraining"],
                v => V(v, "AnalogSoftware") + V(v, "AnalogInstallation") + V(v, "AnalogEquipment") + V(v, "AnalogTraining"),
                v => $"{V(v, "AnalogSoftware")} + {V(v, "AnalogInstallation")} + {V(v, "AnalogEquipment")} + {V(v, "AnalogTraining")}")
        ];
    }

    private sealed record OperatingInput(string Key, string Symbol, string Name, string Unit);

    private sealed record OperatingCalculation(
        string Name, string Formula, string ResultUnit, OperatingInput[] Inputs,
        Func<IReadOnlyDictionary<string, double>, double> Calculate,
        Func<IReadOnlyDictionary<string, double>, string> Substitution)
    {
        private static double V(IReadOnlyDictionary<string, double> v, string key) => v[key];
        private static OperatingInput I(string key, string symbol, string name, string unit) => new(key, symbol, name, unit);
        private static string Sum(IReadOnlyDictionary<string, double> v, params string[] keys) => string.Join(" + ", keys.Select(k => V(v, k)));

        public static IReadOnlyList<OperatingCalculation> All { get; } =
        [
            new("Заработная плата эксплуатационного персонала Сзп",
                "Сзп = Σ ti × Зi × (1 + Wд) × (1 + Wс)", "руб.",
                [I("t1","t1","Дни работы специалиста 1","дн."), I("Z1","З1","Дневная ставка специалиста 1","руб./дн."),
                 I("t2","t2","Дни работы специалиста 2","дн."), I("Z2","З2","Дневная ставка специалиста 2","руб./дн."),
                 I("Wd","Wд","Дополнительная заработная плата","доля"), I("Wc","Wс","Социальные отчисления","доля")],
                v => (V(v,"t1")*V(v,"Z1")+V(v,"t2")*V(v,"Z2"))*(1+V(v,"Wd"))*(1+V(v,"Wc")),
                v => $"({V(v,"t1")} × {V(v,"Z1")} + {V(v,"t2")} × {V(v,"Z2")}) × (1 + {V(v,"Wd")}) × (1 + {V(v,"Wc")})"),
            new("Эффективный фонд времени Фэф", "Фэф = Dp × Нэ", "час.",
                [I("Dp","Dp","Рабочие дни в году","дн."), I("He","Нэ","Часов работы оборудования в день","час.")],
                v => V(v,"Dp")*V(v,"He"), v => $"{V(v,"Dp")} × {V(v,"He")}"),
            new("Амортизационные отчисления Са", "Са = Cbj × aj × gj × tj / Фэф", "руб.",
                [I("Cbj","Cbj","Балансовая стоимость оборудования","руб."), I("aj","aj","Норма амортизации","доля"),
                 I("gj","gj","Количество оборудования","шт."), I("tj","tj","Время работы оборудования","час."), I("Fef","Фэф","Эффективный фонд времени","час.")],
                v => V(v,"Cbj")*V(v,"aj")*V(v,"gj")*V(v,"tj")/V(v,"Fef"),
                v => $"{V(v,"Cbj")} × {V(v,"aj")} × {V(v,"gj")} × {V(v,"tj")} / {V(v,"Fef")}"),
            new("Затраты на электроэнергию Зэ", "Зэ = Nj × tj × gj × Тэ", "руб.",
                [I("Nj","Nj","Мощность оборудования","кВт"), I("tj","tj","Время работы оборудования","час."),
                 I("gj","gj","Количество оборудования","шт."), I("Te","Тэ","Тариф электроэнергии","руб./кВт·ч")],
                v => V(v,"Nj")*V(v,"tj")*V(v,"gj")*V(v,"Te"),
                v => $"{V(v,"Nj")} × {V(v,"tj")} × {V(v,"gj")} × {V(v,"Te")}"),
            new("Затраты на текущий ремонт Зрем", "Зрем = Cpi × Cbj × tj / Фэф", "руб.",
                [I("Cpi","Cpi","Норматив текущего ремонта","доля"), I("Cbj","Cbj","Балансовая стоимость оборудования","руб."),
                 I("tj","tj","Время работы оборудования","час."), I("Fef","Фэф","Эффективный фонд времени","час.")],
                v => V(v,"Cpi")*V(v,"Cbj")*V(v,"tj")/V(v,"Fef"),
                v => $"{V(v,"Cpi")} × {V(v,"Cbj")} × {V(v,"tj")} / {V(v,"Fef")}"),
            new("Затраты на материалы Зм", "Зм = Cbj × Км", "руб.",
                [I("Cbj","Cbj","Балансовая стоимость оборудования","руб."), I("Km","Км","Норматив затрат на материалы","доля")],
                v => V(v,"Cbj")*V(v,"Km"), v => $"{V(v,"Cbj")} × {V(v,"Km")}"),
            new("Накладные расходы Зн", "Зн = (Сзп + Са + Зэ + Зрем + Зм) × Кн", "руб.",
                [I("Szp","Сзп","Заработная плата персонала","руб."), I("Sa","Са","Амортизация","руб."), I("Ze","Зэ","Электроэнергия","руб."),
                 I("Srem","Зрем","Текущий ремонт","руб."), I("Zm","Зм","Материалы","руб."), I("Kn","Кн","Норматив накладных расходов","доля")],
                v => (V(v,"Szp")+V(v,"Sa")+V(v,"Ze")+V(v,"Srem")+V(v,"Zm"))*V(v,"Kn"),
                v => $"({Sum(v,"Szp","Sa","Ze","Srem","Zm")}) × {V(v,"Kn")}"),
            new("Общие текущие эксплуатационные затраты Зтек", "Зтек = Сзп + Са + Зэ + Зрем + Зм + Зн", "руб./год",
                [I("Szp","Сзп","Заработная плата персонала","руб."), I("Sa","Са","Амортизация","руб."), I("Ze","Зэ","Электроэнергия","руб."),
                 I("Srem","Зрем","Текущий ремонт","руб."), I("Zm","Зм","Материалы","руб."), I("Zn","Зн","Накладные расходы","руб.")],
                v => V(v,"Szp")+V(v,"Sa")+V(v,"Ze")+V(v,"Srem")+V(v,"Zm")+V(v,"Zn"),
                v => Sum(v,"Szp","Sa","Ze","Srem","Zm","Zn"))
        ];
    }

    private sealed record EfficiencyCalculation(
        string Name, string Formula, string ResultUnit, OperatingInput[] Inputs,
        Func<IReadOnlyDictionary<string, double>, double> Calculate,
        Func<IReadOnlyDictionary<string, double>, string> Substitution)
    {
        private static double V(IReadOnlyDictionary<string, double> v, string key) => v[key];
        private static OperatingInput I(string key, string symbol, string name, string unit) => new(key, symbol, name, unit);

        public static IReadOnlyList<EfficiencyCalculation> All { get; } =
        [
            new("Приведённые затраты продукта-аналога З1", "З1 = C1 + Ен × К1", "руб.",
                [I("C","C1","Эксплуатационные затраты аналога","руб."), I("En","Ен","Нормативный коэффициент эффективности","доля"), I("K","К1","Затраты на внедрение аналога","руб.")],
                v => V(v,"C")+V(v,"En")*V(v,"K"), v => $"{V(v,"C")} + {V(v,"En")} × {V(v,"K")}"),
            new("Приведённые затраты разрабатываемого продукта З2", "З2 = C2 + Ен × К2", "руб.",
                [I("C","C2","Эксплуатационные затраты проекта","руб."), I("En","Ен","Нормативный коэффициент эффективности","доля"), I("K","К2","Затраты на разработку и внедрение проекта","руб.")],
                v => V(v,"C")+V(v,"En")*V(v,"K"), v => $"{V(v,"C")} + {V(v,"En")} × {V(v,"K")}"),
            new("Приведённые затраты на единицу работ Зi", "Зi = Ci + Ен × Ki", "руб.",
                [I("C","Ci","Себестоимость, текущие эксплуатационные затраты","руб."), I("En","Ен","Нормативный коэффициент эффективности","доля"), I("K","Ki","Суммарные затраты на внедрение","руб.")],
                v => V(v,"C")+V(v,"En")*V(v,"K"), v => $"{V(v,"C")} + {V(v,"En")} × {V(v,"K")}"),
            new("Годовой экономический эффект Э", "Э = (З1 × Ak − З2) × N", "руб.",
                [I("Z1","З1","Приведённые затраты аналога","руб."), I("Ak","Ak","Коэффициент технического уровня",""), I("Z2","З2","Приведённые затраты проекта","руб."), I("N","N","Годовой объём работ","ед.")],
                v => (V(v,"Z1")*V(v,"Ak")-V(v,"Z2"))*V(v,"N"), v => $"({V(v,"Z1")} × {V(v,"Ak")} − {V(v,"Z2")}) × {V(v,"N")}"),
            new("Срок окупаемости Ток", "Ток = К / Э", "года",
                [I("K","К","Затраты на разработку и внедрение проекта","руб."), I("E","Э","Годовой экономический эффект","руб.")],
                v => V(v,"K")/V(v,"E"), v => $"{V(v,"K")} / {V(v,"E")}"),
            new("Фактический коэффициент экономической эффективности Еф", "Еф = 1 / Ток", "",
                [I("Tok","Ток","Срок окупаемости","года")],
                v => 1/V(v,"Tok"), v => $"1 / {V(v,"Tok")}"),
            new("Отклонение фактической эффективности от нормативной", "ΔЕ = Еф − Ен", "",
                [I("E","Еф","Фактический коэффициент эффективности",""), I("En","Ен","Нормативный коэффициент эффективности","")],
                v => V(v,"E")-V(v,"En"), v => $"{V(v,"E")} − {V(v,"En")}")
        ];
    }

    private sealed record ComparisonRow(string Name, string Analog, string Project);
    // Строка таблицы КТУ: одна характеристика, общий вес и оценки двух продуктов.
    private sealed class QualityCriterion(string name, double weight, double projectScore, double analogScore)
    {
        // Название показателя фиксировано материалами лабораторной работы.
        public string Name { get; set; } = name;
        public double Weight { get; set; } = weight;
        public double ProjectScore { get; set; } = projectScore;
        public double AnalogScore { get; set; } = analogScore;
        // Произведение коэффициента весомости и оценки проекта.
        public double ProjectWeighted => Weight * ProjectScore;
        // Произведение коэффициента весомости и оценки аналога.
        public double AnalogWeighted => Weight * AnalogScore;
    }

    // Редактируемая строка первой таблицы автоматически вычисляет длительность и загрузку.
    private sealed class EditableWorkRow : INotifyPropertyChanged
    {
        private int _number;
        private string _work;
        private int _managerDays;
        private int _developerDays;

        public EditableWorkRow() : this("", 0, 0) { }
        public EditableWorkRow(string work, int managerDays, int developerDays)
        {
            _work = work;
            _managerDays = managerDays;
            _developerDays = developerDays;
        }

        public int Number { get => _number; set { _number = value; OnPropertyChanged(); } }
        public string Work { get => _work; set { _work = value; OnPropertyChanged(); } }
        public int ManagerDays { get => _managerDays; set { _managerDays = value; OnPropertyChanged(); RefreshCalculated(); } }
        public int DeveloperDays { get => _developerDays; set { _developerDays = value; OnPropertyChanged(); RefreshCalculated(); } }
        public int Duration => Math.Max(ManagerDays, DeveloperDays);
        public double ManagerLoad => Duration == 0 ? 0 : ManagerDays * 100d / Duration;
        public double DeveloperLoad => Duration == 0 ? 0 : DeveloperDays * 100d / Duration;

        public void RefreshCalculated()
        {
            OnPropertyChanged(nameof(Duration));
            OnPropertyChanged(nameof(ManagerLoad));
            OnPropertyChanged(nameof(DeveloperLoad));
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
