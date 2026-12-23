
using System.Data;
using Microsoft.Data.SqlClient;
using UniversityHR.Data;

namespace UniversityHR.Forms;

public class EmployeeEditForm : Form
{
    private readonly DataGridView grid = new();
    private readonly TextBox lastName = new();
    private readonly TextBox firstName = new();
    private readonly TextBox middleName = new();

    private readonly DateTimePicker birthDate = new();
    private readonly DateTimePicker hireDate = new();
    private readonly DateTimePicker dismissalDate = new();
    private readonly DateTimePicker retirementDate = new();

    private readonly CheckBox noDismissal = new();
    private readonly CheckBox noRetirement = new();

    private readonly ComboBox department = new();
    private readonly ComboBox group = new();

    private int? selectedId;

    public EmployeeEditForm()
    {
        Text = "Управление сотрудниками";
        Width = 1150;
        Height = 750;
        StartPosition = FormStartPosition.CenterParent;

        BuildInterface();

        Load += (_, _) =>
        {
            LoadDirectories();
            LoadEmployees();
        };
    }

    private void BuildInterface()
    {
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(12)
        };

        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));

        grid.Dock = DockStyle.Fill;
        grid.ReadOnly = true;
        grid.AllowUserToAddRows = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.MultiSelect = false;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells;
        grid.SelectionChanged += (_, _) => SelectEmployee();

        layout.Controls.Add(grid, 0, 0);

        var editor = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            Padding = new Padding(15),
            AutoScroll = true
        };

        editor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
        editor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));

        int row = 0;

        AddField(editor, ref row, "Фамилия:", lastName);
        AddField(editor, ref row, "Имя:", firstName);
        AddField(editor, ref row, "Отчество:", middleName);
        AddField(editor, ref row, "Дата рождения:", birthDate);
        AddField(editor, ref row, "Дата приёма:", hireDate);
        AddField(editor, ref row, "Дата увольнения:", dismissalDate);
        AddField(editor, ref row, "Дата выхода на пенсию:", retirementDate);
        AddField(editor, ref row, "Подразделение:", department);
        AddField(editor, ref row, "Категория:", group);

        noDismissal.Text = "Не уволен";
        noDismissal.Checked = true;
        noDismissal.CheckedChanged += (_, _) =>
            dismissalDate.Enabled = !noDismissal.Checked;

        noRetirement.Text = "Не указана";
        noRetirement.Checked = false;
        noRetirement.CheckedChanged += (_, _) =>
            retirementDate.Enabled = !noRetirement.Checked;

        editor.Controls.Add(noDismissal, 1, row++);
        editor.Controls.Add(noRetirement, 1, row++);

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true
        };

        var add = new Button { Text = "Добавить", AutoSize = true };
        var update = new Button { Text = "Изменить", AutoSize = true };
        var delete = new Button { Text = "Удалить", AutoSize = true };
        var clear = new Button { Text = "Очистить", AutoSize = true };

        add.Click += (_, _) => AddEmployee();
        update.Click += (_, _) => UpdateEmployee();
        delete.Click += (_, _) => DeleteEmployee();
        clear.Click += (_, _) => ClearFields();

        buttons.Controls.AddRange(new Control[]
        {
            add, update, delete, clear
        });

        editor.Controls.Add(buttons, 0, row);
        editor.SetColumnSpan(buttons, 2);

        layout.Controls.Add(editor, 1, 0);
        Controls.Add(layout);

        ConfigureDatePicker(birthDate);
        ConfigureDatePicker(hireDate);
        ConfigureDatePicker(dismissalDate);
        ConfigureDatePicker(retirementDate);

        noDismissal.Checked = true;
        dismissalDate.Enabled = false;
    }

    private static void ConfigureDatePicker(DateTimePicker picker)
    {
        picker.Format = DateTimePickerFormat.Short;
        picker.Dock = DockStyle.Fill;
    }

    private static void AddField(
        TableLayoutPanel panel,
        ref int row,
        string title,
        Control control)
    {
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        panel.Controls.Add(new Label
        {
            Text = title,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Padding = new Padding(0, 7, 0, 7)
        }, 0, row);

        control.Dock = DockStyle.Fill;

        if (control is ComboBox combo)
            combo.DropDownStyle = ComboBoxStyle.DropDownList;

        panel.Controls.Add(control, 1, row);
        row++;
    }

    private void LoadDirectories()
    {
        department.DataSource = Db.Query(
            "SELECT DepartmentID, DepartmentName " +
            "FROM dbo.Departments ORDER BY DepartmentName");

        department.DisplayMember = "DepartmentName";
        department.ValueMember = "DepartmentID";

        group.DataSource = Db.Query(
            "SELECT GroupID, GroupName " +
            "FROM dbo.EmployeeGroups ORDER BY GroupName");

        group.DisplayMember = "GroupName";
        group.ValueMember = "GroupID";
    }

    private void LoadEmployees()
    {
        grid.DataSource = Db.Query(@"
            SELECT
                EmployeeID,
                LastName,
                FirstName,
                MiddleName,
                BirthDate,
                HireDate,
                DismissalDate,
                PlannedRetirementDate,
                GroupID,
                DepartmentID
            FROM dbo.Employees
            ORDER BY LastName, FirstName");

        if (grid.Columns.Contains("GroupID"))
            grid.Columns["GroupID"]!.Visible = false;

        if (grid.Columns.Contains("DepartmentID"))
            grid.Columns["DepartmentID"]!.Visible = false;
    }

    private void SelectEmployee()
    {
        if (grid.CurrentRow == null ||
            grid.CurrentRow.IsNewRow)
            return;

        var row = grid.CurrentRow;

        selectedId = Convert.ToInt32(row.Cells["EmployeeID"].Value);

        lastName.Text = row.Cells["LastName"].Value?.ToString();
        firstName.Text = row.Cells["FirstName"].Value?.ToString();
        middleName.Text = row.Cells["MiddleName"].Value?.ToString();

        birthDate.Value = Convert.ToDateTime(row.Cells["BirthDate"].Value);
        hireDate.Value = Convert.ToDateTime(row.Cells["HireDate"].Value);

        bool dismissed = row.Cells["DismissalDate"].Value != DBNull.Value;

        noDismissal.Checked = !dismissed;
        dismissalDate.Enabled = dismissed;

        if (dismissed)
            dismissalDate.Value = Convert.ToDateTime(
                row.Cells["DismissalDate"].Value);

        bool hasRetirement = row.Cells["PlannedRetirementDate"].Value != DBNull.Value;

        noRetirement.Checked = !hasRetirement;
        retirementDate.Enabled = hasRetirement;

        if (hasRetirement)
            retirementDate.Value = Convert.ToDateTime(
                row.Cells["PlannedRetirementDate"].Value);

        department.SelectedValue = Convert.ToInt32(
            row.Cells["DepartmentID"].Value);

        group.SelectedValue = Convert.ToInt32(
            row.Cells["GroupID"].Value);
    }

    private bool ValidateFields()
    {
        if (string.IsNullOrWhiteSpace(lastName.Text) ||
            string.IsNullOrWhiteSpace(firstName.Text))
        {
            MessageBox.Show("Заполните фамилию и имя сотрудника.");
            return false;
        }

        if (birthDate.Value.Date >= hireDate.Value.Date)
        {
            MessageBox.Show("Дата рождения должна быть раньше даты приёма.");
            return false;
        }

        if (!noDismissal.Checked &&
            dismissalDate.Value.Date < hireDate.Value.Date)
        {
            MessageBox.Show("Дата увольнения не может быть раньше даты приёма.");
            return false;
        }

        return true;
    }

    private SqlParameter[] EmployeeParameters()
    {
        return new[]
        {
            new SqlParameter("@LastName", SqlDbType.NVarChar, 50)
                { Value = lastName.Text.Trim() },

            new SqlParameter("@FirstName", SqlDbType.NVarChar, 50)
                { Value = firstName.Text.Trim() },

            new SqlParameter("@MiddleName", SqlDbType.NVarChar, 50)
                { Value = string.IsNullOrWhiteSpace(middleName.Text)
                    ? DBNull.Value : middleName.Text.Trim() },

            new SqlParameter("@BirthDate", SqlDbType.Date)
                { Value = birthDate.Value.Date },

            new SqlParameter("@HireDate", SqlDbType.Date)
                { Value = hireDate.Value.Date },

            new SqlParameter("@DismissalDate", SqlDbType.Date)
                { Value = noDismissal.Checked
                    ? DBNull.Value : dismissalDate.Value.Date },

            new SqlParameter("@RetirementDate", SqlDbType.Date)
                { Value = noRetirement.Checked
                    ? DBNull.Value : retirementDate.Value.Date },

            new SqlParameter("@GroupID", SqlDbType.Int)
                { Value = group.SelectedValue! },

            new SqlParameter("@DepartmentID", SqlDbType.Int)
                { Value = department.SelectedValue! }
        };
    }

    private void AddEmployee()
    {
        if (!ValidateFields()) return;

        try
        {
            Db.Execute(@"
                INSERT INTO dbo.Employees
                (LastName, FirstName, MiddleName, BirthDate,
                 HireDate, DismissalDate, PlannedRetirementDate,
                 GroupID, DepartmentID)
                VALUES
                (@LastName, @FirstName, @MiddleName, @BirthDate,
                 @HireDate, @DismissalDate, @RetirementDate,
                 @GroupID, @DepartmentID)",
                EmployeeParameters());

            MessageBox.Show("Сотрудник успешно добавлен.");

            LoadEmployees();
            ClearFields();
        }
        catch (Exception ex)
        {
            ShowError(ex);
        }
    }

    private void UpdateEmployee()
    {
        if (selectedId == null)
        {
            MessageBox.Show("Выберите сотрудника.");
            return;
        }

        if (!ValidateFields()) return;

        try
        {
            var parameters = EmployeeParameters().ToList();

            parameters.Add(new SqlParameter("@EmployeeID", SqlDbType.Int)
            {
                Value = selectedId.Value
            });

            Db.Execute(@"
                UPDATE dbo.Employees
                SET LastName = @LastName,
                    FirstName = @FirstName,
                    MiddleName = @MiddleName,
                    BirthDate = @BirthDate,
                    HireDate = @HireDate,
                    DismissalDate = @DismissalDate,
                    PlannedRetirementDate = @RetirementDate,
                    GroupID = @GroupID,
                    DepartmentID = @DepartmentID
                WHERE EmployeeID = @EmployeeID",
                parameters.ToArray());

            MessageBox.Show("Данные сотрудника обновлены.");

            LoadEmployees();
            ClearFields();
        }
        catch (Exception ex)
        {
            ShowError(ex);
        }
    }

    private void DeleteEmployee()
    {
        if (selectedId == null)
        {
            MessageBox.Show("Выберите сотрудника.");
            return;
        }

        if (MessageBox.Show(
            "Удалить выбранного сотрудника?",
            "Подтверждение",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning) != DialogResult.Yes)
            return;

        try
        {
            Db.Execute(
                "DELETE FROM dbo.Employees WHERE EmployeeID = @ID",
                new SqlParameter("@ID", SqlDbType.Int)
                {
                    Value = selectedId.Value
                });

            MessageBox.Show("Сотрудник удалён.");

            LoadEmployees();
            ClearFields();
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            MessageBox.Show(
                "Нельзя удалить сотрудника: с ним связаны записи " +
                "о занятости, детях или отпусках.\n" +
                "Для сохранения истории рекомендуется оформить увольнение.");
        }
        catch (Exception ex)
        {
            ShowError(ex);
        }
    }

    private void ClearFields()
    {
        selectedId = null;

        lastName.Clear();
        firstName.Clear();
        middleName.Clear();

        noDismissal.Checked = true;
        noRetirement.Checked = true;

        if (department.Items.Count > 0)
            department.SelectedIndex = 0;

        if (group.Items.Count > 0)
            group.SelectedIndex = 0;

        grid.ClearSelection();
    }

    private void ShowError(Exception ex)
    {
        MessageBox.Show(
            ex.Message,
            "Ошибка",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error);
    }
}
