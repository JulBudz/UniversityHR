using System.Data;
using Microsoft.Data.SqlClient;
using UniversityHR.Data;

namespace UniversityHR.Forms;

public class MainForm : Form
{
    private readonly DataGridView grid = new();
    private readonly ComboBox tablePicker = new();
    private readonly Label status = new();
    private readonly TabControl tabs = new();

    private readonly Dictionary<string, string> tableQueries = new()
    {
        ["Сотрудники"] = "SELECT E.EmployeeID, E.LastName, E.FirstName, E.MiddleName, E.BirthDate, E.HireDate, E.DismissalDate, E.PlannedRetirementDate, D.DepartmentName, G.GroupName FROM dbo.Employees E JOIN dbo.Departments D ON D.DepartmentID=E.DepartmentID JOIN dbo.EmployeeGroups G ON G.GroupID=E.GroupID ORDER BY E.LastName, E.FirstName",
        ["Подразделения"] = "SELECT DepartmentID, DepartmentName, DepartmentType FROM dbo.Departments ORDER BY DepartmentName",
        ["Категории сотрудников"] = "SELECT GroupID, GroupName FROM dbo.EmployeeGroups ORDER BY GroupName",
        ["Должности"] = "SELECT PositionID, PositionName FROM dbo.Positions ORDER BY PositionName",
        ["Штатное расписание"] = "SELECT S.ScheduleID, D.DepartmentName, P.PositionName, S.TotalRates, S.StartDate, S.EndDate FROM dbo.StaffingSchedule S JOIN dbo.Departments D ON D.DepartmentID=S.DepartmentID JOIN dbo.Positions P ON P.PositionID=S.PositionID ORDER BY D.DepartmentName, P.PositionName",
        ["Занятость"] = "SELECT EM.EmploymentID, E.LastName, E.FirstName, P.PositionName, D.DepartmentName, EM.Rate, EM.StartDate, EM.EndDate FROM dbo.Employment EM JOIN dbo.Employees E ON E.EmployeeID=EM.EmployeeID JOIN dbo.Positions P ON P.PositionID=EM.PositionID JOIN dbo.Departments D ON D.DepartmentID=EM.DepartmentID ORDER BY E.LastName",
        ["Дети сотрудников"] = "SELECT C.ChildID, E.LastName, E.FirstName, C.ChildName, C.BirthDate FROM dbo.Children C JOIN dbo.Employees E ON E.EmployeeID=C.EmployeeID ORDER BY E.LastName",
        ["Отпуска по уходу"] = "SELECT CL.LeaveID, E.LastName, E.FirstName, CL.StartDate, CL.EndDate FROM dbo.ChildcareLeaves CL JOIN dbo.Employees E ON E.EmployeeID=CL.EmployeeID ORDER BY CL.StartDate DESC"
    };

    private readonly Dictionary<string, (string Proc, SqlParameter[] Args)> procedures = new()
    {
        ["Предпенсионеры (до 2 лет)"] = ("dbo.GetPreRetirementEmployees", Array.Empty<SqlParameter>()),
        ["Количество детей сотрудников"] = ("dbo.GetEmployeeChildrenCount", Array.Empty<SqlParameter>()),
        ["Ветераны (от 25 лет)"] = ("dbo.GetVeteranEmployees", new[] { new SqlParameter("@MinYears", SqlDbType.Int) { Value = 25 } })
    };

    public MainForm()
    {
        Text = "UniversityHR — информационная система управления кадрами";
        Width = 1250; Height = 780; MinimumSize = new Size(950, 600);
        StartPosition = FormStartPosition.CenterScreen;
        BuildUi();
        Load += (_, _) => TestConnection();
    }

    private void BuildUi()
    {
        var menu = new MenuStrip();
        var dataMenu = new ToolStripMenuItem("Данные");
        dataMenu.DropDownItems.Add("Обновить", null, (_, _) => LoadSelectedTable());
        dataMenu.DropDownItems.Add("Проверить подключение", null, (_, _) => TestConnection());
        dataMenu.DropDownItems.Add(new ToolStripSeparator());

        dataMenu.DropDownItems.Add(
            "Управление сотрудниками",
            null,
            (_, _) =>
            {
                using var form = new EmployeeEditForm();
                form.ShowDialog(this);
                LoadSelectedTable();
            });
        dataMenu.DropDownItems.Add(
            "Кадровые операции",
            null,
            (_, _) =>
            {
                using var form = new EmploymentManagementForm();
                form.ShowDialog(this);
            });
        var reportsMenu = new ToolStripMenuItem("Отчёты");
        foreach (var name in procedures.Keys)
            reportsMenu.DropDownItems.Add(name, null, (_, _) => LoadProcedure(name));
        reportsMenu.DropDownItems.Add(new ToolStripSeparator());
        reportsMenu.DropDownItems.Add("Свободные ставки", null, (_, _) => LoadFreeRates());
        reportsMenu.DropDownItems.Add("Список сотрудников по подразделениям", null, (_, _) => LoadDepartmentReport());
        reportsMenu.DropDownItems.Add(new ToolStripSeparator());
        reportsMenu.DropDownItems.Add(
            "Отчёты и экспорт",
            null,
            (_, _) =>
            {
                using var form = new ReportsForm();
                form.ShowDialog(this);
            });
        menu.Items.Add(dataMenu); menu.Items.Add(reportsMenu);
        MainMenuStrip = menu; Controls.Add(menu);

        var header = new Panel { Dock = DockStyle.Top, Height = 92, Padding = new Padding(18, 12, 18, 8) };
        var title = new Label { Text = "UniversityHR", Font = new Font("Segoe UI", 22, FontStyle.Bold), AutoSize = true, Location = new Point(15, 5) };
        var subtitle = new Label { Text = "Управление кадровыми данными университета", Font = new Font("Segoe UI", 10), AutoSize = true, Location = new Point(18, 48), ForeColor = Color.DimGray };
        header.Controls.Add(title); header.Controls.Add(subtitle);
        Controls.Add(header);

        tabs.Dock = DockStyle.Fill;
        var dataTab = new TabPage("Таблицы базы данных");
        var reportTab = new TabPage("Отчёты");
        tabs.TabPages.Add(dataTab); tabs.TabPages.Add(reportTab);
        Controls.Add(tabs); tabs.BringToFront();

        var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 52, Padding = new Padding(10), WrapContents = false };
        tablePicker.DropDownStyle = ComboBoxStyle.DropDownList; tablePicker.Width = 245;
        tablePicker.Items.AddRange(tableQueries.Keys.Cast<object>().ToArray());
        tablePicker.SelectedIndex = 0;
        var refresh = new Button { Text = "Показать данные", AutoSize = true };
        refresh.Click += (_, _) => LoadSelectedTable();
        toolbar.Controls.Add(new Label { Text = "Раздел:", AutoSize = true, Padding = new Padding(0, 8, 0, 0) });
        toolbar.Controls.Add(tablePicker); toolbar.Controls.Add(refresh);
        grid.Dock = DockStyle.Fill; grid.ReadOnly = true; grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false; grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect; grid.MultiSelect = false;
        dataTab.Controls.Add(grid); dataTab.Controls.Add(toolbar);

        var reportPanel = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 100, Padding = new Padding(12), WrapContents = true };
        foreach (var name in procedures.Keys)
        {
            var b = new Button { Text = name, AutoSize = true, Height = 36, Margin = new Padding(5) };
            b.Click += (_, _) => LoadProcedure(name);
            reportPanel.Controls.Add(b);
        }
        var free = new Button { Text = "Свободные ставки", AutoSize = true, Height = 36, Margin = new Padding(5) };
        free.Click += (_, _) => LoadFreeRates(); reportPanel.Controls.Add(free);
        var dept = new Button { Text = "Сотрудники по подразделениям", AutoSize = true, Height = 36, Margin = new Padding(5) };
        dept.Click += (_, _) => LoadDepartmentReport(); reportPanel.Controls.Add(dept);
        var reportGrid = new DataGridView { Name = "reportGrid", Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells, SelectionMode = DataGridViewSelectionMode.FullRowSelect };
        reportTab.Controls.Add(reportGrid); reportTab.Controls.Add(reportPanel);

        status.Dock = DockStyle.Bottom; status.Height = 28; status.Padding = new Padding(10, 5, 0, 0);
        status.Text = "Готово"; status.BackColor = Color.FromArgb(240, 243, 247);
        Controls.Add(status);
    }

    private DataGridView ReportGrid => (DataGridView)tabs.TabPages[1].Controls["reportGrid"]!;

    private void TestConnection()
    {
        try
        {
            using var c = Db.OpenConnection();
            status.Text = $"Подключено к {c.DataSource}; база: {c.Database}";
        }
        catch (Exception ex) { status.Text = "Ошибка подключения"; ShowError(ex); }
    }

    private void LoadSelectedTable()
    {
        if (tablePicker.SelectedItem is not string name) return;
        try { grid.DataSource = Db.Query(tableQueries[name]); status.Text = $"Загружен раздел: {name}"; }
        catch (Exception ex) { ShowError(ex); }
    }

    private void LoadProcedure(string name)
    {
        try
        {
            var item = procedures[name];

            // Создаём новые экземпляры параметров
            var parameters = item.Args
                .Select(p => (SqlParameter)((ICloneable)p).Clone())
                .ToArray();

            ReportGrid.DataSource = Db.Procedure(
                item.Proc,
                parameters
            );

            tabs.SelectedIndex = 1;
            status.Text = $"Выполнена процедура: {item.Proc}";
        }
        catch (Exception ex)
        {
            ShowError(ex);
        }
    }

    private void LoadFreeRates()
    {
        const string sql = @"SELECT D.DepartmentName, P.PositionName, S.TotalRates,
ISNULL(X.OccupiedRates,0) AS OccupiedRates,
S.TotalRates-ISNULL(X.OccupiedRates,0) AS FreeRates
FROM dbo.StaffingSchedule S
JOIN dbo.Departments D ON D.DepartmentID=S.DepartmentID
JOIN dbo.Positions P ON P.PositionID=S.PositionID
OUTER APPLY (SELECT SUM(E.Rate) OccupiedRates FROM dbo.Employment E
 WHERE E.DepartmentID=S.DepartmentID AND E.PositionID=S.PositionID
 AND E.StartDate<=CAST(GETDATE() AS date) AND (E.EndDate IS NULL OR E.EndDate>=CAST(GETDATE() AS date))) X
WHERE S.StartDate<=CAST(GETDATE() AS date) AND (S.EndDate IS NULL OR S.EndDate>=CAST(GETDATE() AS date))
ORDER BY D.DepartmentName,P.PositionName";
        try { ReportGrid.DataSource = Db.Query(sql); tabs.SelectedIndex = 1; status.Text = "Отчёт: свободные ставки"; }
        catch (Exception ex) { ShowError(ex); }
    }

    private void LoadDepartmentReport()
    {
        const string sql = @"SELECT D.DepartmentName, E.LastName, E.FirstName, E.MiddleName, P.PositionName, EM.Rate
FROM dbo.Employees E JOIN dbo.Departments D ON D.DepartmentID=E.DepartmentID
LEFT JOIN dbo.Employment EM ON EM.EmployeeID=E.EmployeeID AND (EM.EndDate IS NULL OR EM.EndDate>=CAST(GETDATE() AS date))
LEFT JOIN dbo.Positions P ON P.PositionID=EM.PositionID
ORDER BY D.DepartmentName,E.LastName,E.FirstName";
        try { ReportGrid.DataSource = Db.Query(sql); tabs.SelectedIndex = 1; status.Text = "Отчёт: сотрудники по подразделениям"; }
        catch (Exception ex) { ShowError(ex); }
    }

    private void ShowError(Exception ex) =>
        MessageBox.Show(ex.Message, "UniversityHR — ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
}
