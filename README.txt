Дополнительные формы UniversityHR (.NET 9 Windows Forms)

1. Скопируйте EmploymentManagementForm.cs и ReportsForm.cs в папку Forms проекта.
2. В Visual Studio: правой кнопкой по проекту -> Добавить -> Существующий элемент...
   выберите оба файла (если они не появились автоматически).
3. В MainForm.cs добавьте пункты меню в BuildUi() после создания dataMenu:
   dataMenu.DropDownItems.Add("Кадровые операции", null, (_, _) =>
   {
       using var form = new EmploymentManagementForm();
       form.ShowDialog(this);
   });
   dataMenu.DropDownItems.Add("Отчёты и экспорт", null, (_, _) =>
   {
       using var form = new ReportsForm();
       form.ShowDialog(this);
   });
4. Закройте работающее окно приложения перед сборкой, затем Build -> Rebuild Solution.

Формы используют существующий UniversityHR.Data.Db и реальные имена таблиц/полей из
предоставленных SQL-файлов:
Employment(EmployeeID, PositionID, DepartmentID, Rate, StartDate, EndDate),
StaffingSchedule(TotalRates...), ChildcareLeaves(StartDate, EndDate).
AddEmploymentWithVacancyCheck вызывается с фактическими параметрами из процедуры.

Важно: "Завершить выбранную запись" ставит EndDate = текущая дата.
Печатный FastReport пока не подключён; ReportsForm умеет просматривать и экспортировать CSV.
