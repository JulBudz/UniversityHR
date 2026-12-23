using System.Data;
using Microsoft.Data.SqlClient;
using UniversityHR.Data;

namespace UniversityHR.Forms;

public sealed class EmploymentManagementForm : Form
{
    private readonly DataGridView grid = new();
    private readonly ComboBox employee = new();
    private readonly ComboBox department = new();
    private readonly ComboBox position = new();
    private readonly NumericUpDown rate = new();
    private readonly DateTimePicker startDate = new();
    private readonly DateTimePicker endDate = new();
    private readonly CheckBox noEndDate = new();
    private readonly Label info = new();

    public EmploymentManagementForm()
    {
        Text = "Кадровые операции — занятость сотрудников";
        Width = 1200;
        Height = 760;
        StartPosition = FormStartPosition.CenterParent;
        BuildUi();
        Load += (_, _) => LoadAll();
    }

    private void BuildUi()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(12)
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 190));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));

        var editor = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 4 };
        for (int i = 0; i < 4; i++) editor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        editor.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        editor.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        editor.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        editor.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));

        employee.DropDownStyle = department.DropDownStyle = position.DropDownStyle = ComboBoxStyle.DropDownList;
        rate.DecimalPlaces = 2; rate.Minimum = 0.01M; rate.Maximum = 2.00M; rate.Increment = 0.25M; rate.Value = 1.00M;
        foreach (var picker in new[] { startDate, endDate }) { picker.Format = DateTimePickerFormat.Short; picker.Dock = DockStyle.Fill; }
        noEndDate.Text = "Бессрочно"; noEndDate.Checked = true;
        noEndDate.CheckedChanged += (_, _) => endDate.Enabled = !noEndDate.Checked;

        AddControl(editor, "Сотрудник:", employee, 0, 0);
        AddControl(editor, "Подразделение:", department, 1, 0);
        AddControl(editor, "Должность:", position, 2, 0);
        AddControl(editor, "Ставка:", rate, 3, 0);
        AddControl(editor, "Дата начала:", startDate, 0, 1);
        AddControl(editor, "Дата окончания:", endDate, 1, 1);
        editor.Controls.Add(noEndDate, 3, 1);

        var add = new Button { Text = "Оформить занятость", AutoSize = true, Height = 32 };
        add.Click += (_, _) => AddEmployment();
        var finish = new Button { Text = "Завершить выбранную запись", AutoSize = true, Height = 32 };
        finish.Click += (_, _) => FinishEmployment();
        var refresh = new Button { Text = "Обновить", AutoSize = true, Height = 32 };
        refresh.Click += (_, _) => LoadEmployment();
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true };
        buttons.Controls.AddRange(new Control[] { add, finish, refresh });
        editor.Controls.Add(buttons, 0, 3);
        editor.SetColumnSpan(buttons, 4);

        grid.Dock = DockStyle.Fill;
        grid.ReadOnly = true; grid.AllowUserToAddRows = false; grid.AllowUserToDeleteRows = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect; grid.MultiSelect = false;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells;

        info.Dock = DockStyle.Fill; info.TextAlign = ContentAlignment.MiddleLeft;
        root.Controls.Add(editor, 0, 0);
        root.Controls.Add(grid, 0, 1);
        root.Controls.Add(info, 0, 2);
        Controls.Add(root);
    }

    private static void AddControl(TableLayoutPanel panel, string caption, Control control, int column, int row)
    {
        var cell = new Panel { Dock = DockStyle.Fill, Padding = new Padding(4) };
        var label = new Label { Text = caption, Dock = DockStyle.Left, Width = 115, TextAlign = ContentAlignment.MiddleLeft };
        control.Dock = DockStyle.Fill;
        cell.Controls.Add(control);
        cell.Controls.Add(label);
        panel.Controls.Add(cell, column, row);
    }

    private void LoadAll()
    {
        try
        {
            employee.DataSource = Db.Query(@"
                SELECT EmployeeID,
                       LastName + N' ' + FirstName + COALESCE(N' ' + MiddleName,N'') AS FullName
                FROM dbo.Employees
                WHERE DismissalDate IS NULL
                ORDER BY LastName, FirstName");
            employee.DisplayMember = "FullName"; employee.ValueMember = "EmployeeID";

            department.DataSource = Db.Query("SELECT DepartmentID, DepartmentName FROM dbo.Departments ORDER BY DepartmentName");
            department.DisplayMember = "DepartmentName"; department.ValueMember = "DepartmentID";

            position.DataSource = Db.Query("SELECT PositionID, PositionName FROM dbo.Positions ORDER BY PositionName");
            position.DisplayMember = "PositionName"; position.ValueMember = "PositionID";

            LoadEmployment();
        }
        catch (Exception ex) { ShowError(ex); }
    }

    private void LoadEmployment()
    {
        try
        {
            grid.DataSource = Db.Query(@"
                SELECT EM.EmploymentID,
                       E.LastName, E.FirstName, E.MiddleName,
                       D.DepartmentName, P.PositionName,
                       EM.Rate, EM.StartDate, EM.EndDate
                FROM dbo.Employment EM
                JOIN dbo.Employees E ON E.EmployeeID=EM.EmployeeID
                JOIN dbo.Departments D ON D.DepartmentID=EM.DepartmentID
                JOIN dbo.Positions P ON P.PositionID=EM.PositionID
                ORDER BY EM.StartDate DESC, E.LastName");
            info.Text = $"Записей о занятости: {grid.Rows.Count}";
        }
        catch (Exception ex) { ShowError(ex); }
    }

    private void AddEmployment()
    {
        if (employee.SelectedValue == null || department.SelectedValue == null || position.SelectedValue == null)
        {
            MessageBox.Show("Выберите сотрудника, подразделение и должность.");
            return;
        }
        if (!noEndDate.Checked && endDate.Value.Date < startDate.Value.Date)
        {
            MessageBox.Show("Дата окончания не может быть раньше даты начала.");
            return;
        }

        try
        {
            var result = Db.Procedure("dbo.AddEmploymentWithVacancyCheck",
                new SqlParameter("@EmployeeID", SqlDbType.Int) { Value = Convert.ToInt32(employee.SelectedValue) },
                new SqlParameter("@PositionID", SqlDbType.Int) { Value = Convert.ToInt32(position.SelectedValue) },
                new SqlParameter("@DepartmentID", SqlDbType.Int) { Value = Convert.ToInt32(department.SelectedValue) },
                new SqlParameter("@Rate", SqlDbType.Decimal) { Precision = 4, Scale = 2, Value = rate.Value },
                new SqlParameter("@StartDate", SqlDbType.Date) { Value = startDate.Value.Date },
                new SqlParameter("@EndDate", SqlDbType.Date) { Value = noEndDate.Checked ? DBNull.Value : endDate.Value.Date });

            LoadEmployment();
            if (result.Rows.Count > 0)
                MessageBox.Show(Convert.ToString(result.Rows[0]["Result"]) + Environment.NewLine +
                    $"Остаток ставок: {result.Rows[0]["RemainingRates"]}", "Результат");
            else
                MessageBox.Show("Запись добавлена.");
        }
        catch (Exception ex) { ShowError(ex); }
    }

    private void FinishEmployment()
    {
        if (grid.CurrentRow == null)
        {
            MessageBox.Show("Выберите запись о занятости в таблице.");
            return;
        }

        int id = Convert.ToInt32(grid.CurrentRow.Cells["EmploymentID"].Value);
        if (MessageBox.Show("Завершить выбранную запись датой сегодня?", "Подтверждение",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

        try
        {
            int changed = Db.Execute(@"
                UPDATE dbo.Employment
                SET EndDate = CAST(GETDATE() AS date)
                WHERE EmploymentID = @ID
                  AND StartDate <= CAST(GETDATE() AS date)
                  AND (EndDate IS NULL OR EndDate > CAST(GETDATE() AS date))",
                new SqlParameter("@ID", SqlDbType.Int) { Value = id });

            MessageBox.Show(changed > 0 ? "Кадровая запись завершена." :
                "Запись не изменена: возможно, она уже завершена или ещё не началась.");
            LoadEmployment();
        }
        catch (Exception ex) { ShowError(ex); }
    }

    private void ShowError(Exception ex) =>
        MessageBox.Show(ex.Message, "UniversityHR — ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
}
