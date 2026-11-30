-- Virtual Store, phase E follow-up: Parish.usp_StoreDelivery_Report, the delivery report of the store of the signed-in parish (Doc/Backend/VirtualStoreV5.md section 1, "Reports: delivery").
-- Depends on 583 (Parish.StoreOrder), 588 (Parish.StoreDelivery, Parish.StoreDeliveryZone) and the order statuses of 588 and 594. Safe to run more than once. Run with sqlcmd -I.
--
-- One action, so no @ActionId (rule 0.25: a procedure that serves one purpose is named {Schema}.usp_{Feature}_{Purpose}). @ParishId is the token's and every row is scoped to it.
-- The range is the UTC days of the CreatedAt of the order (the same rule as the order queue); the default is the last 30 days up to the UTC today (not the parish-local day, which can be the day before), and a longer range is cut to the last 366 days.
-- Only delivery orders (FulfilmentType 2) are counted. Three result sets:
--   1 totals (one row): OrdersCount, OpenCount (New, Confirmed, Packed, Awaiting Payment, Shipped, Out For Delivery), DeliveredCount, FailedCount, ReturnedCount, CancelledCount,
--     DeliveredAmount (the totals of the delivered orders), DeliveryFeeAmount (their delivery fees), AverageHoursToDeliver (shipped to delivered, delivered orders that have both times; NULL when none), DateFrom, DateTo.
--   2 by zone: ZoneId (NULL for an order without a zone), ZoneName, OrdersCount, DeliveredCount, FailedCount, ReturnedCount, DeliveryFeeAmount (delivered orders); most orders first.
--   3 by carrier: Carrier (NULL while no carrier is set), ShippedCount (orders with a ShippedAt), DeliveredCount, FailedCount; most shipped first.
-- Order statuses: 1 New, 2 Confirmed, 3 Packed, 6 Cancelled, 7 Shipped, 8 Out For Delivery, 9 Delivered, 10 Delivery Failed, 11 Returned To Parish, 12 Awaiting Payment.
-- Plan check: the range filter is the one of the order queue (Parish.StoreOrder by ParishId and CreatedAt), the joins are on the primary key of Parish.StoreDelivery and the key of Parish.StoreDeliveryZone.

CREATE OR ALTER PROCEDURE Parish.usp_StoreDelivery_Report
    @ParishId int,
    @DateFrom date = NULL,
    @DateTo   date = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SET @DateTo = ISNULL(@DateTo, CAST(SYSUTCDATETIME() AS date));
    SET @DateFrom = ISNULL(@DateFrom, DATEADD(DAY, -29, @DateTo));
    IF DATEDIFF(DAY, @DateFrom, @DateTo) > 365
        SET @DateFrom = DATEADD(DAY, -365, @DateTo);

    DECLARE @FromUtc datetime2(3) = CAST(@DateFrom AS datetime2(3));
    DECLARE @ToUtc datetime2(3) = CAST(DATEADD(DAY, 1, @DateTo) AS datetime2(3));

    CREATE TABLE #Deliveries (OrderId bigint NOT NULL PRIMARY KEY, Status tinyint NOT NULL, Total decimal(18, 2) NOT NULL, DeliveryFee decimal(10, 2) NOT NULL, ZoneId int NULL,
                              Carrier nvarchar(60) NULL, ShippedAt datetime2(3) NULL, DeliveredAt datetime2(3) NULL);

    INSERT INTO #Deliveries (OrderId, Status, Total, DeliveryFee, ZoneId, Carrier, ShippedAt, DeliveredAt)
    SELECT o.Id, o.Status, o.Total, o.DeliveryFee, o.ZoneId, d.Carrier, d.ShippedAt, d.DeliveredAt
    FROM Parish.StoreOrder AS o
    INNER JOIN Parish.StoreDelivery AS d ON d.OrderId = o.Id
    WHERE o.ParishId = @ParishId AND o.FulfilmentType = 2 AND o.CreatedAt >= @FromUtc AND o.CreatedAt < @ToUtc;

    SELECT COUNT(1) AS OrdersCount,
           ISNULL(SUM(CASE WHEN Status IN (1, 2, 3, 7, 8, 12) THEN 1 ELSE 0 END), 0) AS OpenCount,
           ISNULL(SUM(CASE WHEN Status = 9 THEN 1 ELSE 0 END), 0) AS DeliveredCount,
           ISNULL(SUM(CASE WHEN Status = 10 THEN 1 ELSE 0 END), 0) AS FailedCount,
           ISNULL(SUM(CASE WHEN Status = 11 THEN 1 ELSE 0 END), 0) AS ReturnedCount,
           ISNULL(SUM(CASE WHEN Status = 6 THEN 1 ELSE 0 END), 0) AS CancelledCount,
           ISNULL(SUM(CASE WHEN Status = 9 THEN Total ELSE 0 END), 0) AS DeliveredAmount,
           ISNULL(SUM(CASE WHEN Status = 9 THEN DeliveryFee ELSE 0 END), 0) AS DeliveryFeeAmount,
           CAST(AVG(CASE WHEN Status = 9 AND ShippedAt IS NOT NULL AND DeliveredAt IS NOT NULL THEN CAST(DATEDIFF(MINUTE, ShippedAt, DeliveredAt) AS decimal(18, 2)) END) / 60.0 AS decimal(18, 1)) AS AverageHoursToDeliver,
           @DateFrom AS DateFrom, @DateTo AS DateTo
    FROM #Deliveries;

    SELECT x.ZoneId, ISNULL(z.Name, N'No Zone') AS ZoneName, x.OrdersCount, x.DeliveredCount, x.FailedCount, x.ReturnedCount, x.DeliveryFeeAmount
    FROM (SELECT ZoneId, COUNT(1) AS OrdersCount, SUM(CASE WHEN Status = 9 THEN 1 ELSE 0 END) AS DeliveredCount, SUM(CASE WHEN Status = 10 THEN 1 ELSE 0 END) AS FailedCount,
                 SUM(CASE WHEN Status = 11 THEN 1 ELSE 0 END) AS ReturnedCount, SUM(CASE WHEN Status = 9 THEN DeliveryFee ELSE 0 END) AS DeliveryFeeAmount
          FROM #Deliveries GROUP BY ZoneId) AS x
    LEFT JOIN Parish.StoreDeliveryZone AS z ON z.Id = x.ZoneId AND z.ParishId = @ParishId
    ORDER BY x.OrdersCount DESC, ZoneName;

    SELECT Carrier, SUM(CASE WHEN ShippedAt IS NOT NULL THEN 1 ELSE 0 END) AS ShippedCount, SUM(CASE WHEN Status = 9 THEN 1 ELSE 0 END) AS DeliveredCount,
           SUM(CASE WHEN Status = 10 THEN 1 ELSE 0 END) AS FailedCount
    FROM #Deliveries
    GROUP BY Carrier
    ORDER BY ShippedCount DESC, Carrier;
END
GO
