using System.Data;
using UniversityHR.Data;

namespace UniversityHR.Forms;

public sealed class ReportsForm : Form
{
    private readonly DataGridView grid = new();
    private readonly ComboBox reportPicker = new();
    private readonly Label description = new();

    private readonly Dictionary<string, (string Sql, string Description)> reports = new()
    {
        ["Предпенсионеры (до 2 лет)"] = ("EXEC dbo.GetPreRetirementEmployees;", "Сотрудники, у которых плановая дата выхода на пенсию наступит в ближайшие два года."),
        ["Сотрудники с детьми"] = ("EXEC dbo.GetEmployeeChildrenCount;", "Количество детей по каждому сотруднику."),
        ["Ветераны (от 25 лет)"] = ("EXEC dbo.GetVeteranEmployees @MinYears = 25;", "Действующие сотрудники со стажем не менее 25 лет."),
        ["Занятые и свободные ставки"] = (@"
SELECT D.DepartmentName, P.PositionName, S.TotalRates,
       ISNULL(SUM(CASE WHEN EM.EmploymentID IS NOT NULL THEN EM.Rate ELSE 0 END),0) AS OccupiedRates,
       S.TotalRates-ISNULL(SUM(CASE WHEN EM.EmploymentID IS NOT NULL THEN EM.Rate ELSE 0 END),0) AS FreeRates
FROM dbo.StaffingSchedule S
JOIN dbo.Departments D ON D.DepartmentID=S.DepartmentID
JOIN dbo.Positions P ON P.PositionID=S.PositionID
LEFT JOIN dbo.Employment EM
 ON EM.DepartmentID=S.DepartmentID AND EM.PositionID=S.PositionID
 AND EM.StartDate<=CAST(GETDATE() AS date)
 AND (EM.EndDate IS NULL OR EM.EndDate>=CAST(GETDATE() AS date))
WHERE S.StartDate<=CAST(GETDATE() AS date)
 AND (S.EndDate IS NULL OR S.EndDate>=CAST(GETDATE() AS date))
GROUP BY D.DepartmentName,P.PositionName,S.TotalRates
ORDER BY D.DepartmentName,P.PositionName;", "Сравнение штатного количества ставок с действующей занятостью."),
        ["Временно свободные ставки (отпуска)"] = (@"
SELECT E.LastName,E.FirstName,D.DepartmentName,P.PositionName,
       EM.Rate AS TemporarilyFreeRate, CL.StartDate,CL.EndDate AS FreeUntil
FROM dbo.ChildcareLeaves CL
JOIN dbo.Employees E ON E.EmployeeID=CL.EmployeeID
JOIN dbo.Employment EM ON EM.EmployeeID=E.EmployeeID
JOIN dbo.Departments D ON D.DepartmentID=EM.DepartmentID
JOIN dbo.Positions P ON P.PositionID=EM.PositionID
WHERE CAST(GETDATE() AS date) BETWEEN CL.StartDate AND CL.EndDate
 AND EM.StartDate<=CAST(GETDATE() AS date)
 AND (EM.EndDate IS NULL OR EM.EndDate>=CAST(GETDATE() AS date))
ORDER BY CL.EndDate;", "Ставки сотрудников, временно отсутствующих в связи с отпуском по уходу за ребёнком."),
        ["Сотрудники по подразделениям"] = (@"
SELECT D.DepartmentName,E.LastName,E.FirstName,E.MiddleName,
       P.PositionName,EM.Rate,EM.StartDate,EM.EndDate
FROM dbo.Employees E
JOIN dbo.Departments D ON D.DepartmentID=E.DepartmentID
LEFT JOIN dbo.Employment EM ON EM.EmployeeID=E.EmployeeID
LEFT JOIN dbo.Positions P ON P.PositionID=EM.PositionID
ORDER BY D.DepartmentName,E.LastName,E.FirstName;", "Список сотрудников с подразделениями и кадровой занятостью."),
        ["Сотрудники без детей"] = (@"
SELECT E.EmployeeID,E.LastName,E.FirstName,E.MiddleName
FROM dbo.Employees E
WHERE NOT EXISTS (SELECT 1 FROM dbo.Children C WHERE C.EmployeeID=E.EmployeeID)
ORDER BY E.LastName,E.FirstName;", "Сотрудники, для которых в базе не зарегистрированы дети."),
        ["Многодетные сотрудники"] = (@"
SELECT E.EmployeeID,E.LastName,E.FirstName,COUNT(C.ChildID) AS ChildrenCount
FROM dbo.Employees E
JOIN dbo.Children C ON C.EmployeeID=E.EmployeeID
GROUP BY E.EmployeeID,E.LastName,E.FirstName
HAVING COUNT(C.ChildID)>=3
ORDER BY ChildrenCount DESC;", "Сотрудники, у которых зарегистрировано три и более ребёнка.")
    };

    public ReportsForm()
    {
        Text = "UniversityHR — отчёты";
        Width = 1150; Height = 720;
        StartPosition = FormStartPosition.CenterParent;
        BuildUi();
        Load += (_, _) => RunSelected();
    }

    private void BuildUi()
    {
        var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 54, Padding = new Padding(10), WrapContents = false };
        top.Controls.Add(new Label { Text = "Отчёт:", AutoSize = true, Padding = new Padding(0, 8, 0, 0) });
        reportPicker.DropDownStyle = ComboBoxStyle.DropDownList;
        reportPicker.Width = 330;
        reportPicker.Items.AddRange(reports.Keys.Cast<object>().ToArray());
        reportPicker.SelectedIndex = 0;
        top.Controls.Add(reportPicker);

        var run = new Button { Text = "Сформировать", AutoSize = true };
        run.Click += (_, _) => RunSelected();
        top.Controls.Add(run);

        var export = new Button { Text = "Экспорт в CSV", AutoSize = true };
        export.Click += (_, _) => ExportCsv();
        top.Controls.Add(export);


        var exportPdf = new Button
        {
            Text = "Сохранить в PDF",
            AutoSize = true
        };

        exportPdf.Click += (_, _) => ExportPdf();

        top.Controls.Add(exportPdf);

        description.Dock = DockStyle.Top;
        description.Height = 48;
        description.Padding = new Padding(12, 8, 12, 4);
        description.ForeColor = Color.DimGray;

        grid.Dock = DockStyle.Fill;
        grid.ReadOnly = true; grid.AllowUserToAddRows = false; grid.AllowUserToDeleteRows = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells;

        Controls.Add(grid);
        Controls.Add(description);
        Controls.Add(top);
    }

    private void RunSelected()
    {
        if (reportPicker.SelectedItem is not string name) return;
        try
        {
            var item = reports[name];
            grid.DataSource = Db.Query(item.Sql);
            description.Text = item.Description + $"  Строк: {grid.Rows.Count}.";
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Ошибка формирования отчёта", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ExportCsv()
    {
        if (grid.DataSource == null || grid.Rows.Count == 0)
        {
            MessageBox.Show("Сначала сформируйте отчёт.");
            return;
        }

        using var dialog = new SaveFileDialog
        {
            Filter = "CSV-файл (*.csv)|*.csv",
            FileName = "UniversityHR_Report.csv"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            using var writer = new StreamWriter(dialog.FileName, false, new System.Text.UTF8Encoding(true));
            var columns = grid.Columns.Cast<DataGridViewColumn>().Where(c => c.Visible).ToList();
            writer.WriteLine(string.Join(";", columns.Select(c => Escape(c.HeaderText))));
            foreach (DataGridViewRow row in grid.Rows)
            {
                if (row.IsNewRow) continue;
                writer.WriteLine(string.Join(";", columns.Select(c => Escape(Convert.ToString(row.Cells[c.Index].Value) ?? ""))));
            }
            MessageBox.Show("Отчёт экспортирован.");
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Ошибка экспорта", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static string Escape(string value) =>
        "\"" + value.Replace("\"", "\"\"") + "\"";


    private void ExportPdf()
    {
        if (grid.DataSource is not DataTable data || data.Rows.Count == 0)
        {
            MessageBox.Show("Сначала сформируйте отчёт с данными.");
            return;
        }

        using var dialog = new SaveFileDialog
        {
            Filter = "PDF-файл (*.pdf)|*.pdf",
            FileName = "UniversityHR_Report.pdf",
            Title = "Сохранение отчёта в PDF"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        try
        {
            string title = reportPicker.SelectedItem?.ToString() ?? "Отчёт";

            PdfReportExporter.Export(data, title, dialog.FileName);

            MessageBox.Show(
                "PDF-отчёт успешно создан!\n" + dialog.FileName,
                "UniversityHR",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                ex.Message,
                "Ошибка создания PDF",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

}
