
USE UniversityHR;

SELECT 'Departments' AS TableName, COUNT(*) AS Records FROM Departments
UNION ALL
SELECT 'EmployeeGroups', COUNT(*) FROM EmployeeGroups
UNION ALL
SELECT 'Positions', COUNT(*) FROM Positions
UNION ALL
SELECT 'Employees', COUNT(*) FROM Employees
UNION ALL
SELECT 'StaffingSchedule', COUNT(*) FROM StaffingSchedule
UNION ALL
SELECT 'Employment', COUNT(*) FROM Employment
UNION ALL
SELECT 'Children', COUNT(*) FROM Children
UNION ALL
SELECT 'ChildcareLeaves', COUNT(*) FROM ChildcareLeaves;
