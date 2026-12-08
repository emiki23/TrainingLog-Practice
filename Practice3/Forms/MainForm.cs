using TrainingLog.Models;
using TrainingLog.Services;

namespace TrainingLog.Forms;

public sealed class MainForm : Form
{
    private readonly BindingSource summarySource = new();
    private readonly BindingSource detailSource = new();
    private readonly DataGridView summary = NewGrid();
    private readonly DataGridView details = NewGrid();
    private readonly Label metric = new() { Dock = DockStyle.Fill, AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft };
    private readonly ToolStripStatusLabel status = new() { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
    private Workout? current;
    private List<Lap> currentRows = new();
    private readonly Service<Workout> workouts;
    private readonly Service<Lap> laps;
    private readonly Button save = new() { Text = "Сохранить в базу", AutoSize = true, Enabled = false };
    private readonly TextBox activity = new() { Width = 110, PlaceholderText = "Например, бег" };
    private readonly NumericUpDown threshold = new() { Width = 80, DecimalPlaces = 2,
        Minimum = -1000000, Maximum = 1000000, Value = Analysis.DefaultThreshold };
    private readonly NumericUpDown key = new() { Width = 75, Minimum = 1, Maximum = int.MaxValue };
    private readonly ComboBox keyType = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 115 };
    public MainForm(Service<Workout> workouts, Service<Lap> laps)
    {
        this.workouts = workouts;
        this.laps = laps;
        details.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex >= 0 && detailSource.Current is Lap { Id: > 0 } lap)
                status.Text = $"Код круга: {lap.Id}. Код тренировки: {lap.WorkoutId}.";
        };
        Text = "Дневник тренировок • Практическая работа 3";
        Font = new Font("Segoe UI", 10);
        MinimumSize = new Size(830, 580);
        Size = new Size(1180, 770);
        StartPosition = FormStartPosition.CenterScreen;
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(12) };
        Controls.Add(layout);

        var actions = Bar();
        actions.Controls.Add(Action("Открыть JSON", Import));
        save.Click += (_, _) => Run(SaveWorkout);
        actions.Controls.Add(save);
        actions.Controls.Add(Action("Список из базы", ListSaved));
        actions.Controls.Add(Action("Открыть выбранную", OpenSelected));
        summary.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) Run(OpenSelected); };
        Row(layout, actions);
        Row(layout, Caption("Тренировки"));
        var find = Bar();
        find.Controls.Add(Caption("Вид активности"));
        find.Controls.Add(activity);
        find.Controls.Add(Action("Найти тренировки", FilterWorkouts));
        keyType.Items.AddRange(new object[] { "Тренировка", "Круг" });
        keyType.SelectedIndex = 0;
        find.Controls.Add(keyType);
        find.Controls.Add(Caption("Код"));
        find.Controls.Add(key);
        find.Controls.Add(Action("Найти по коду", FindById));
        Row(layout, find);
        Row(layout, summary, 108);
        Row(layout, Caption(Analysis.Title));
        Row(layout, metric, 46);
        var filter = Bar();
        filter.Controls.Add(Caption(Analysis.FilterLabel));
        filter.Controls.Add(threshold);
        filter.Controls.Add(Action("Применить", FilterRows));
        filter.Controls.Add(Action("Все показатели", () => ShowRows(currentRows)));
        Row(layout, filter);
        Row(layout, details, -1);
        var strip = new StatusStrip();
        strip.Items.Add(status);
        Controls.Add(strip);
        BindGrids();
        summary.CellFormatting += FormatNumber;
        details.CellFormatting += FormatNumber;
        summary.DataSource = summarySource;
        details.DataSource = detailSource;
        status.Text = "Откройте JSON-файл тренировки.";
    }

    private static DataGridView NewGrid() => new()
    {
        Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
        MultiSelect = false, RowHeadersVisible = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        BackgroundColor = SystemColors.Window, AutoGenerateColumns = false, AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None
    };

    private static FlowLayoutPanel Bar() => new() { AutoSize = true, Dock = DockStyle.Fill };
    private static Label Caption(string text) => new() { Text = text, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 7, 6, 4) };

    private static void Row(TableLayoutPanel layout, Control control, int height = 0)
    {
        int row = layout.RowCount++;
        layout.RowStyles.Add(height < 0 ? new RowStyle(SizeType.Percent, 100) :
            height == 0 ? new RowStyle(SizeType.AutoSize) : new RowStyle(SizeType.Absolute, height));
        layout.Controls.Add(control, 0, row);
    }

    private Button Action(string caption, Action handler)
    {
        var button = new Button { Text = caption, AutoSize = true };
        button.Click += (_, _) => Run(handler);
        return button;
    }

    private void Run(Action operation)
    {
        try { operation(); }
        catch (Exception ex)
        {
            status.Text = "Ошибка: " + ex.GetBaseException().Message;
            MessageBox.Show(this, status.Text, "Дневник тренировок", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void Import()
    {
        using var dialog = new OpenFileDialog { Filter = "Файлы тренировок (*.json)|*.json", CheckFileExists = true };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        var loaded = WorkoutImporter.Read(dialog.FileName);
        summarySource.DataSource = new List<Workout> { loaded };
        Display(loaded, loaded.Laps);
    }

    private void Display(Workout workout, IEnumerable<Lap> rows)
    {
        current = workout;
        currentRows = rows.OrderBy(x => x.Sequence).ToList();
        save.Enabled = workout.Id == 0;
        ShowRows(currentRows);
    }

    private void ShowRows(List<Lap> rows)
    {
        detailSource.DataSource = rows;
        metric.Text = Analysis.Describe(rows);
        if (current == null) { status.Text = "Выберите тренировку."; return; }
        string name = current.Id > 0 ? $"{current.FileName} (код {current.Id})" : current.FileName;
        if (rows.Count == 0)
        {
            status.Text = name + (currentRows.Count == 0 ? " • Для этой тренировки нет данных по кругам." :
                " • По условию фильтра данных нет.");
            return;
        }
        bool incomplete = rows.Any(x => x.SpeedKmh == null || x.HeartRate == null || x.Cadence == null);
        status.Text = $"{name} • Кругов: {rows.Count}." + (incomplete ? " Часть измерений отсутствует." : "");
    }
    private void SaveWorkout()
    {
        if (current == null || current.Id != 0) return;
        var existing = workouts.GetAll().FirstOrDefault(w => w.FileHash == current.FileHash);
        if (existing != null)
        {
            OpenWorkout(existing.Id);
            status.Text = $"Этот файл уже сохранён. Код тренировки: {existing.Id}.";
            return;
        }
        workouts.Add(current);
        save.Enabled = false;
        summarySource.ResetBindings(false);
        detailSource.ResetBindings(false);
        status.Text = $"Тренировка сохранена. Код: {current.Id}. Строк: {currentRows.Count}.";
    }

    private void ListSaved() => ListWorkouts(workouts.GetAll());

    private void ListWorkouts(List<Workout> items)
    {
        current = null;
        currentRows.Clear();
        save.Enabled = false;
        summarySource.DataSource = items;
        ShowRows(new List<Lap>());
        status.Text = items.Count == 0 ? "В списке нет тренировок." : $"Тренировок: {items.Count}. Выберите строку и нажмите «Открыть выбранную».";
    }

    private void OpenSelected()
    {
        if (summarySource.Current is Workout { Id: > 0 } item) OpenWorkout(item.Id);
        else status.Text = "Выберите сохранённую тренировку.";
    }

    private void OpenWorkout(int id)
    {
        var item = workouts.GetById(id);
        if (item == null) { status.Text = "Тренировка с таким кодом не найдена."; return; }
        summarySource.DataSource = new List<Workout> { item };
        Display(item, laps.Get(x => x.WorkoutId == id));
    }
    private void FilterWorkouts()
    {
        string part = activity.Text.Trim();
        ListWorkouts(workouts.Get(x => x.Activity.Contains(part, StringComparison.OrdinalIgnoreCase)));
    }

    private void FilterRows()
    {
        if (current == null) { status.Text = "Сначала откройте тренировку."; return; }
        double limit = (double)threshold.Value;
        int id = current.Id;
        ShowRows(id == 0 ? currentRows.FindAll(x => Analysis.Pass(x, limit)) :
            laps.Get(x => x.WorkoutId == id && Analysis.Pass(x, limit)).OrderBy(x => x.Sequence).ToList());
    }

    private void FindById()
    {
        int id = (int)key.Value;
        if (keyType.SelectedIndex == 0) { OpenWorkout(id); return; }
        var found = laps.GetById(id);
        if (found == null) { status.Text = "Круг с таким кодом не найден."; return; }
        OpenWorkout(found.WorkoutId);
        ShowRows(new List<Lap> { found });
    }
    protected override void Dispose(bool disposing)
    {
        if (disposing) { summarySource.Dispose(); detailSource.Dispose(); }
        base.Dispose(disposing);
    }

    private static void FormatNumber(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.Value is double value)
        {
            e.Value = value.ToString("0.00");
            e.FormattingApplied = true;
        }
        else if (e.Value is null)
        {
            e.Value = "нет данных";
            e.FormattingApplied = true;
        }
    }

    private void BindGrids()
    {
        summary.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(Workout.FileName), HeaderText = "Файл", Width = 216 });
        summary.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(Workout.Activity), HeaderText = "Вид активности", Width = 115 });
        summary.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(Workout.Started), HeaderText = "Начало (местное время)", Width = 208 });
        summary.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(Workout.DurationSeconds), HeaderText = "Время, с", Width = 97 });
        summary.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(Workout.DistanceKm), HeaderText = "Дистанция, км", Width = 110 });
        summary.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(Workout.Steps), HeaderText = "Шаги", Width = 72 });
        details.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(Lap.Kind), HeaderText = "Тип круга", Width = 145 });
        details.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(Lap.Number), HeaderText = "№ в группе", Width = 95 });
        details.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(Lap.EndTime), HeaderText = "Окончание", Width = 102 });
        details.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(Lap.SpeedKmh), HeaderText = "Скорость, км/ч", Width = 142 });
        details.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(Lap.HeartRate), HeaderText = "Пульс, уд/мин", Width = 142 });
        details.Columns.Add(new DataGridViewTextBoxColumn { DataPropertyName = nameof(Lap.Cadence), HeaderText = "Каденс, цикл/мин", Width = 150 });
    }
}
