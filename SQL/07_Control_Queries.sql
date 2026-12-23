
USE UniversityHR;


SELECT LastName, FirstName, PlannedRetirementDate
FROM Employees
WHERE PlannedRetirementDate <= CAST(GETDATE() AS DATE);



SELECT LastName, FirstName, PlannedRetirementDate
FROM Employees
WHERE PlannedRetirementDate > CAST(GETDATE() AS DATE)
AND PlannedRetirementDate <= DATEADD(YEAR, 2, GETDATE());


SELECT E.LastName, E.FirstName
FROM Employees E
WHERE NOT EXISTS (
    SELECT 1
    FROM Children C
    WHERE C.EmployeeID = E.EmployeeID
);



SELECT
    LastName,
    FirstName,
    BirthDate,
    YEAR(GETDATE()) - YEAR(BirthDate) AS Age
FROM Employees
WHERE (YEAR(GETDATE()) - YEAR(BirthDate)) % 5 = 0;



SELECT
    E.LastName,
    E.FirstName,
    COUNT(C.ChildID) AS ChildrenCount
FROM Employees E
JOIN Children C ON E.EmployeeID = C.EmployeeID
GROUP BY E.EmployeeID, E.LastName, E.FirstName
HAVING COUNT(C.ChildID) >= 3;



SELECT
    LastName,
    FirstName,
    HireDate,
    DATEDIFF(YEAR, HireDate, GETDATE()) AS WorkExperience
FROM Employees
WHERE HireDate <= DATEADD(YEAR, -30, GETDATE())
AND DismissalDate IS NULL;



SELECT
    E.LastName,
    E.FirstName,
    SUM(EM.Rate) AS TotalRate
FROM Employees E
JOIN Employment EM ON E.EmployeeID = EM.EmployeeID
WHERE EM.EndDate IS NULL
GROUP BY E.EmployeeID, E.LastName, E.FirstName
HAVING SUM(EM.Rate) > 1;



SELECT
    D.DepartmentName,
    P.PositionName,
    S.TotalRates AS AvailableStaffRates,
    ISNULL(SUM(EM.Rate), 0) AS OccupiedRates,
    S.TotalRates - ISNULL(SUM(EM.Rate), 0) AS FreeRates
FROM StaffingSchedule S
JOIN Departments D ON S.DepartmentID = D.DepartmentID
JOIN Positions P ON S.PositionID = P.PositionID
LEFT JOIN Employment EM
    ON EM.DepartmentID = S.DepartmentID
    AND EM.PositionID = S.PositionID
    AND EM.StartDate <= CAST(GETDATE() AS DATE)
    AND (EM.EndDate IS NULL OR EM.EndDate >= CAST(GETDATE() AS DATE))
WHERE S.StartDate <= CAST(GETDATE() AS DATE)
AND (S.EndDate IS NULL OR S.EndDate >= CAST(GETDATE() AS DATE))
GROUP BY D.DepartmentName, P.PositionName, S.TotalRates
HAVING S.TotalRates - ISNULL(SUM(EM.Rate), 0) > 0;
