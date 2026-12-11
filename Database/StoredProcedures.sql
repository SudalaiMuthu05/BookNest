CREATE OR ALTER PROCEDURE dbo.usp_GetDefaulterReport
    @Today date, @Role nvarchar(20) = NULL, @Department nvarchar(100) = NULL,
    @UserId nvarchar(450) = NULL, @From date = NULL, @To date = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT t.Id, t.UserId, COALESCE(s.Name, f.Name, u.UserName),
           CASE WHEN s.Id IS NULL THEN N'Teacher' ELSE N'Student' END,
           COALESCE(s.Code, f.Code), COALESCE(s.Department, f.Department), b.Title,
           t.BorrowDate, t.DueDate, DATEDIFF(day, t.DueDate, @Today), amounts.FineAmount
    FROM dbo.Transactions AS t
    JOIN dbo.Books AS b ON b.Id = t.BookId
    JOIN dbo.AspNetUsers AS u ON u.Id = t.UserId
    LEFT JOIN dbo.Students AS s ON s.UserId = u.Id
    LEFT JOIN dbo.Teachers AS f ON f.UserId = u.Id
    CROSS APPLY dbo.fn_CalculateReturn(DATEDIFF(day,t.DueDate,@Today),0) AS amounts
    WHERE t.ReturnDate IS NULL AND t.DueDate < @Today AND (s.Id IS NOT NULL OR f.Id IS NOT NULL)
      AND (@Role IS NULL OR (@Role = N'Student' AND s.Id IS NOT NULL) OR (@Role = N'Teacher' AND f.Id IS NOT NULL))
      AND (@Department IS NULL OR COALESCE(s.Department,f.Department) = @Department)
      AND (@UserId IS NULL OR t.UserId = @UserId)
      AND (@From IS NULL OR t.DueDate >= @From) AND (@To IS NULL OR t.DueDate <= @To)
    ORDER BY t.DueDate, t.Id;
END;
