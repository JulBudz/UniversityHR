USE UniversityHR;
GO


CREATE OR ALTER PROCEDURE GetPreRetirementEmployees
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Today DATE = CAST(GETDATE() AS DATE);

    SELECT
        EmployeeID,
        LastName,
        FirstName,
        MiddleName,
        BirthDate,
        HireDate,
        PlannedRetirementDate,
        DATEDIFF(DAY, @Today, PlannedRetirementDate)
            AS DaysUntilRetirement
    FROM Employees
    WHERE PlannedRetirementDate >= @Today
      AND PlannedRetirementDate <= DATEADD(YEAR, 2, @Today)
      AND (DismissalDate IS NULL OR DismissalDate >= @Today)
    ORDER BY PlannedRetirementDate;
END;
GO

EXEC GetPreRetirementEmployees;
GO


-- =============================================
-- ЛР 5. Задание 2
-- Список сотрудников с количеством детей
-- =============================================

CREATE OR ALTER PROCEDURE GetEmployeeChildrenCount
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        E.EmployeeID,
        E.LastName,
        E.FirstName,
        E.MiddleName,
        COUNT(C.ChildID) AS ChildrenCount
    FROM Employees E
    LEFT JOIN Children C
        ON E.EmployeeID = C.EmployeeID
    GROUP BY
        E.EmployeeID,
        E.LastName,
        E.FirstName,
        E.MiddleName
    ORDER BY
        E.LastName,
        E.FirstName;
END;
GO

EXEC GetEmployeeChildrenCount;
GO



-- =============================================
-- ЛР 5. Задание 3
-- Список ветеранов университета
-- =============================================

CREATE OR ALTER PROCEDURE GetVeteranEmployees
    @MinYears INT = 30
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Today DATE = CAST(GETDATE() AS DATE);

    ;WITH EmployeeExperience AS
    (
        SELECT
            EmployeeID,
            LastName,
            FirstName,
            MiddleName,
            HireDate,
            DATEDIFF(YEAR, HireDate, @Today)
            - CASE
                WHEN DATEADD(
                    YEAR,
                    DATEDIFF(YEAR, HireDate, @Today),
                    HireDate
                ) > @Today THEN 1
                ELSE 0
              END AS YearsOfService
        FROM Employees
        WHERE DismissalDate IS NULL
           OR DismissalDate >= @Today
    )
    SELECT
        EmployeeID,
        LastName,
        FirstName,
        MiddleName,
        HireDate,
        YearsOfService,
        CASE
            WHEN YearsOfService % 5 = 0
                THEN N'Юбиляр'
            ELSE N'Нет'
        END AS JubileeStatus
    FROM EmployeeExperience
    WHERE YearsOfService >= @MinYears
    ORDER BY YearsOfService DESC;
END;
GO

EXEC GetVeteranEmployees @MinYears = 25;
GO



-- =============================================
-- ЛР 5. Задание 4
-- Ввод данных с проверкой свободных ставок
-- =============================================

CREATE OR ALTER PROCEDURE AddEmploymentWithVacancyCheck
    @EmployeeID INT,
    @PositionID INT,
    @DepartmentID INT,
    @Rate DECIMAL(4,2),
    @StartDate DATE,
    @EndDate DATE = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        -- Проверка корректности количества ставок
        IF @Rate <= 0
        BEGIN
            THROW 50001, N'Количество ставок должно быть больше нуля.', 1;
        END;

        -- Проверка дат
        IF @EndDate IS NOT NULL AND @EndDate < @StartDate
        BEGIN
            THROW 50002, N'Дата окончания не может быть раньше даты начала.', 1;
        END;

        DECLARE @TotalRates DECIMAL(5,2);
        DECLARE @OccupiedRates DECIMAL(10,2);

        -- Получение общего количества ставок
        SELECT @TotalRates = TotalRates
        FROM StaffingSchedule WITH (UPDLOCK, HOLDLOCK)
        WHERE DepartmentID = @DepartmentID
          AND PositionID = @PositionID
          AND StartDate <= @StartDate
          AND (EndDate IS NULL OR EndDate >= @StartDate);

        IF @TotalRates IS NULL
        BEGIN
            THROW 50003, N'Штатное расписание для указанной должности не найдено.', 1;
        END;

        -- Подсчёт занятых ставок на дату начала работы
        SELECT @OccupiedRates = ISNULL(SUM(Rate), 0)
        FROM Employment
        WHERE DepartmentID = @DepartmentID
          AND PositionID = @PositionID
          AND StartDate <= @StartDate
          AND (EndDate IS NULL OR EndDate >= @StartDate);

        -- Проверка наличия свободных ставок
        IF @OccupiedRates + @Rate > @TotalRates
        BEGIN
            THROW 50004, N'Недостаточно свободных ставок!', 1;
        END;

        -- Добавление записи о занятости
        INSERT INTO Employment
        (
            EmployeeID,
            PositionID,
            DepartmentID,
            Rate,
            StartDate,
            EndDate
        )
        VALUES
        (
            @EmployeeID,
            @PositionID,
            @DepartmentID,
            @Rate,
            @StartDate,
            @EndDate
        );

        COMMIT TRANSACTION;

        SELECT
            N'Запись успешно добавлена.' AS Result,
            @TotalRates AS TotalRates,
            @OccupiedRates AS PreviouslyOccupied,
            @TotalRates - @OccupiedRates - @Rate AS RemainingRates;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        THROW;
    END CATCH;
END;
GO

SELECT * FROM StaffingSchedule;
GO

SELECT * FROM Employment;
GO

EXEC AddEmploymentWithVacancyCheck
    @EmployeeID = 8,
    @PositionID = 3,
    @DepartmentID = 2,
    @Rate = 1.00,
    @StartDate = '2026-12-22';
GO

EXEC AddEmploymentWithVacancyCheck
    @EmployeeID = 9,
    @PositionID = 3,
    @DepartmentID = 2,
    @Rate = 99.00,
    @StartDate = '2026-12-22';
GO
