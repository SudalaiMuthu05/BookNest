CREATE OR ALTER FUNCTION dbo.fn_CalculateReturn(@OverdueDays int, @PriorOnTimeReturns int)
RETURNS TABLE
AS RETURN
(
    SELECT CAST(CASE WHEN @OverdueDays > 0 THEN @OverdueDays * 15.00 ELSE 0 END AS decimal(18,2)) FineAmount,
           CAST(CASE WHEN @OverdueDays = 0 AND @PriorOnTimeReturns >= 5 THEN 100 ELSE 0 END AS decimal(18,2)) LoyaltyCredit
);
