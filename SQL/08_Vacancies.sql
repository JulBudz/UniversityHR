
USE UniversityHR;
GO

-- 1. Расчёт занятых и свободных ставок

WITH EmploymentStatus AS
(
    SELECT
        EM.EmploymentID,
        EM.DepartmentID,
        EM.PositionID,
        EM.Rate,

        CASE
            WHEN EXISTS (
                SELECT 1
                FROM ChildcareLeaves CL
                WHERE CL.EmployeeID = EM.EmployeeID
                  AND CAST(GETDATE() AS DATE)
                      BETWEEN CL.StartDate AND CL.EndDate
            )
            THEN 1
            ELSE 0
        END AS IsOnLeave

    FROM Employment EM
    WHERE EM.StartDate <= CAST(GETDATE() AS DATE)
      AND (EM.EndDate IS NULL
           OR EM.EndDate >= CAST(GETDATE() AS DATE))
)

SELECT
    D.DepartmentName,
    P.PositionName,
    S.TotalRates,

    ISNULL(SUM(
        CASE WHEN ES.IsOnLeave = 0
             THEN ES.Rate ELSE 0 END
    ), 0) AS OccupiedRates,

    ISNULL(SUM(
        CASE WHEN ES.IsOnLeave = 1
             THEN ES.Rate ELSE 0 END
    ), 0) AS TemporaryFreeRates,

    S.TotalRates -
    ISNULL(SUM(ES.Rate), 0) AS PermanentFreeRates

FROM StaffingSchedule S

INNER JOIN Departments D
    ON S.DepartmentID = D.DepartmentID

INNER JOIN Positions P
    ON S.PositionID = P.PositionID

LEFT JOIN EmploymentStatus ES
    ON ES.DepartmentID = S.DepartmentID
    AND ES.PositionID = S.PositionID

WHERE S.StartDate <= CAST(GETDATE() AS DATE)
  AND (S.EndDate IS NULL
       OR S.EndDate >= CAST(GETDATE() AS DATE))

GROUP BY
    D.DepartmentName,
    P.PositionName,
    S.TotalRates;

GO


GO

-- 2. Список временно свободных ставок
-- с указанием сотрудников и даты окончания отпуска

SELECT
    E.LastName,
    E.FirstName,
    D.DepartmentName,
    P.PositionName,
    EM.Rate AS FreeRate,
    CL.StartDate,
    CL.EndDate AS FreeUntil

FROM ChildcareLeaves CL

INNER JOIN Employees E
    ON CL.EmployeeID = E.EmployeeID

INNER JOIN Employment EM
    ON E.EmployeeID = EM.EmployeeID

INNER JOIN Departments D
    ON EM.DepartmentID = D.DepartmentID

INNER JOIN Positions P
    ON EM.PositionID = P.PositionID

WHERE CAST(GETDATE() AS DATE)
      BETWEEN CL.StartDate AND CL.EndDate

  AND EM.StartDate <= CAST(GETDATE() AS DATE)
  AND (EM.EndDate IS NULL
       OR EM.EndDate >= CAST(GETDATE() AS DATE))

ORDER BY CL.EndDate;
GO
