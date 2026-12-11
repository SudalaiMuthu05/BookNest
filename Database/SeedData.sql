-- Development sample accounts require Identity password hashing. The API initializer creates them,
-- catalogue records and circulation examples together in one SQL Server transaction.
-- From the solution directory, select the Development launch profile or set these environment variables:
-- ASPNETCORE_ENVIRONMENT=Development
-- Database__DemoData=true
-- Then run: dotnet run --project BookNest.API -- --init-db
SELECT COUNT(*) AS StudentCount FROM dbo.Students;
SELECT COUNT(*) AS TeacherCount FROM dbo.Teachers;
SELECT COUNT(*) AS BookCount FROM dbo.Books;
