
USE UniversityHR;

-- 1. Подразделения университета
CREATE TABLE Departments (
    DepartmentID INT IDENTITY(1,1) PRIMARY KEY,
    DepartmentName NVARCHAR(100) NOT NULL UNIQUE,
    DepartmentType NVARCHAR(30) NOT NULL
        CHECK (DepartmentType IN (
            N'Администрация',
            N'Кафедра',
            N'Технический отдел'
        ))
);

-- 2. Категории сотрудников
CREATE TABLE EmployeeGroups (
    GroupID INT IDENTITY(1,1) PRIMARY KEY,
    GroupName NVARCHAR(100) NOT NULL UNIQUE
);

-- 3. Должности
CREATE TABLE Positions (
    PositionID INT IDENTITY(1,1) PRIMARY KEY,
    PositionName NVARCHAR(100) NOT NULL UNIQUE
);

-- 4. Сотрудники
CREATE TABLE Employees (
    EmployeeID INT IDENTITY(1,1) PRIMARY KEY,
    LastName NVARCHAR(50) NOT NULL,
    FirstName NVARCHAR(50) NOT NULL,
    MiddleName NVARCHAR(50),
    BirthDate DATE NOT NULL,
    HireDate DATE NOT NULL,
    DismissalDate DATE,
    GroupID INT NOT NULL,
    DepartmentID INT NOT NULL,

    FOREIGN KEY (GroupID) REFERENCES EmployeeGroups(GroupID),
    FOREIGN KEY (DepartmentID) REFERENCES Departments(DepartmentID),

    CHECK (DismissalDate IS NULL OR DismissalDate >= HireDate),
    CHECK (BirthDate < HireDate)
);

-- 5. Штатное расписание
CREATE TABLE StaffingSchedule (
    ScheduleID INT IDENTITY(1,1) PRIMARY KEY,
    DepartmentID INT NOT NULL,
    PositionID INT NOT NULL,
    TotalRates DECIMAL(5,2) NOT NULL
        CHECK (TotalRates > 0),
    StartDate DATE NOT NULL,
    EndDate DATE,

    FOREIGN KEY (DepartmentID) REFERENCES Departments(DepartmentID),
    FOREIGN KEY (PositionID) REFERENCES Positions(PositionID),

    CHECK (EndDate IS NULL OR EndDate >= StartDate)
);

-- 6. Занятость сотрудников
CREATE TABLE Employment (
    EmploymentID INT IDENTITY(1,1) PRIMARY KEY,
    EmployeeID INT NOT NULL,
    PositionID INT NOT NULL,
    DepartmentID INT NOT NULL,
    Rate DECIMAL(4,2) NOT NULL CHECK (Rate > 0 AND Rate <= 2),
    StartDate DATE NOT NULL,
    EndDate DATE,

    FOREIGN KEY (EmployeeID) REFERENCES Employees(EmployeeID),
    FOREIGN KEY (PositionID) REFERENCES Positions(PositionID),
    FOREIGN KEY (DepartmentID) REFERENCES Departments(DepartmentID),

    CHECK (EndDate IS NULL OR EndDate >= StartDate)
);

-- 7. Дети сотрудников
CREATE TABLE Children (
    ChildID INT IDENTITY(1,1) PRIMARY KEY,
    EmployeeID INT NOT NULL,
    ChildName NVARCHAR(100) NOT NULL,
    BirthDate DATE NOT NULL,

    FOREIGN KEY (EmployeeID) REFERENCES Employees(EmployeeID)
);

-- 8. Отпуска по уходу за ребёнком
CREATE TABLE ChildcareLeaves (
    LeaveID INT IDENTITY(1,1) PRIMARY KEY,
    EmployeeID INT NOT NULL,
    StartDate DATE NOT NULL,
    EndDate DATE NOT NULL,

    FOREIGN KEY (EmployeeID) REFERENCES Employees(EmployeeID),
    CHECK (EndDate >= StartDate)
);
