
-- ЛР3. Вариант №2
-- Доработка таблицы Employees

USE UniversityHR;
GO

-- Проверяем, существует ли столбец
IF COL_LENGTH('dbo.Employees', 'PlannedRetirementDate') IS NULL
BEGIN
    ALTER TABLE dbo.Employees
    ADD PlannedRetirementDate DATE NULL;
END;
GO

-- Заполняем даты выхода на пенсию
UPDATE dbo.Employees
SET PlannedRetirementDate = CASE EmployeeID
    WHEN 1 THEN '20200315'
    WHEN 2 THEN '20450620'
    WHEN 3 THEN '20301110'
    WHEN 4 THEN '20520412'
    WHEN 5 THEN '20480925'
    WHEN 6 THEN '20251205'
    WHEN 7 THEN '20630718'
    WHEN 8 THEN '20270214'
END;
GO

-- Проверяем результат
SELECT
    EmployeeID,
    LastName,
    FirstName,
    PlannedRetirementDate
FROM dbo.Employees;
GO
