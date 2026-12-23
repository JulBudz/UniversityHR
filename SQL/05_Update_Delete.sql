

USE UniversityHR;

-- 1. UPDATE: изменение данных сотрудника

BEGIN TRANSACTION;

UPDATE Employees
SET FirstName = N'Александр-Тест'
WHERE EmployeeID = 1;

-- Проверяем результат изменения
SELECT *
FROM Employees
WHERE EmployeeID = 1;

-- Отменяем изменение
ROLLBACK TRANSACTION;


-- 2. DELETE: удаление записи об отпуске

BEGIN TRANSACTION;

DELETE FROM ChildcareLeaves
WHERE LeaveID = 1;

-- Проверяем результат удаления
SELECT *
FROM ChildcareLeaves;

-- Отменяем удаление
ROLLBACK TRANSACTION;


-- 3. Проверяем, что исходные данные сохранены

SELECT *
FROM Employees
WHERE EmployeeID = 1;

SELECT *
FROM ChildcareLeaves;
