
-- Лабораторная работа №3
-- Вариант №2
-- Файл: 04_Select_Queries.sql
-- Выборка данных из базы UniversityHR

USE UniversityHR;

-- 1. Полный список сотрудников
SELECT *
FROM Employees;


-- 2. Список сотрудников с подразделениями и категориями
SELECT
    E.EmployeeID,
    E.LastName,
    E.FirstName,
    E.MiddleName,
    D.DepartmentName,
    G.GroupName
FROM Employees E
INNER JOIN Departments D
    ON E.DepartmentID = D.DepartmentID
INNER JOIN EmployeeGroups G
    ON E.GroupID = G.GroupID;


-- 3. Список действующих сотрудников
SELECT *
FROM Employees
WHERE DismissalDate IS NULL;


-- 4. Список сотрудников без детей
SELECT
    E.EmployeeID,
    E.LastName,
    E.FirstName
FROM Employees E
WHERE NOT EXISTS (
    SELECT 1
    FROM Children C
    WHERE C.EmployeeID = E.EmployeeID
);


-- 5. Список многодетных сотрудников (3 и более детей)
SELECT
    E.EmployeeID,
    E.LastName,
    E.FirstName,
    COUNT(C.ChildID) AS ChildrenCount
FROM Employees E
INNER JOIN Children C
    ON E.EmployeeID = C.EmployeeID
GROUP BY
    E.EmployeeID,
    E.LastName,
    E.FirstName
HAVING COUNT(C.ChildID) >= 3;


-- 6. Список сотрудников, работающих 30 лет и более
SELECT
    EmployeeID,
    LastName,
    FirstName,
    HireDate,
    DATEDIFF(YEAR, HireDate, GETDATE()) AS WorkExperience
FROM Employees
WHERE HireDate <= DATEADD(YEAR, -30, CAST(GETDATE() AS DATE))
  AND DismissalDate IS NULL;


-- 7. Сотрудники, работающие более чем на одной ставке
SELECT
    E.EmployeeID,
    E.LastName,
    E.FirstName,
    SUM(EM.Rate) AS TotalRate
FROM Employees E
INNER JOIN Employment EM
    ON E.EmployeeID = EM.EmployeeID
WHERE EM.EndDate IS NULL
GROUP BY
    E.EmployeeID,
    E.LastName,
    E.FirstName
HAVING SUM(EM.Rate) > 1;


-- 8. Сотрудники в отпуске по уходу за ребёнком на текущую дату
SELECT
    E.LastName,
    E.FirstName,
    CL.StartDate,
    CL.EndDate
FROM Employees E
INNER JOIN ChildcareLeaves CL
    ON E.EmployeeID = CL.EmployeeID
WHERE CAST(GETDATE() AS DATE)
    BETWEEN CL.StartDate AND CL.EndDate;


-- 9. Юбиляры текущего календарного года
-- Условие: возраст на день рождения в текущем году кратен 5
SELECT
    LastName,
    FirstName,
    BirthDate,
    YEAR(GETDATE()) - YEAR(BirthDate) AS AgeInCurrentYear
FROM Employees
WHERE (YEAR(GETDATE()) - YEAR(BirthDate)) % 5 = 0;


-- 10. Свободные ставки по штатному расписанию
SELECT
    D.DepartmentName,
    P.PositionName,
    S.TotalRates,
    ISNULL(SUM(EM.Rate), 0) AS OccupiedRates,
    S.TotalRates - ISNULL(SUM(EM.Rate), 0) AS FreeRates
FROM StaffingSchedule S
INNER JOIN Departments D
    ON S.DepartmentID = D.DepartmentID
INNER JOIN Positions P
    ON S.PositionID = P.PositionID
LEFT JOIN Employment EM
    ON EM.DepartmentID = S.DepartmentID
    AND EM.PositionID = S.PositionID
    AND EM.StartDate <= CAST(GETDATE() AS DATE)
    AND (EM.EndDate IS NULL OR EM.EndDate >= CAST(GETDATE() AS DATE))
WHERE S.StartDate <= CAST(GETDATE() AS DATE)
    AND (S.EndDate IS NULL OR S.EndDate >= CAST(GETDATE() AS DATE))
GROUP BY
    D.DepartmentName,
    P.PositionName,
    S.TotalRates
HAVING S.TotalRates - ISNULL(SUM(EM.Rate), 0) > 0;


-- 11. Архив уволенных сотрудников
SELECT
    LastName,
    FirstName,
    MiddleName,
    HireDate,
    DismissalDate
FROM Employees
WHERE DismissalDate IS NOT NULL;
