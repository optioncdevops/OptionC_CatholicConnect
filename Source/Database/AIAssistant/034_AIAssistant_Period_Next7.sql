-- AIAssistant script 034: the period "next7" (today and the 6 days after it) for the data tools (QC finding IMP-63, 2026-12-16).
-- Why: the data tools knew only today, week (Monday to Sunday of the CURRENT calendar week), month and next30. A question such as "birthdays in the next 7 days" had no period of its own, so the model chose
-- week: on Wednesday 16 December the answer covered 14 to 20 December and listed 15 December, a day that had already passed. "next7" is counted from the local day of the diocese, like next30.
-- What it holds: AIAssistant.fn_DataTool_Period re-created (CREATE OR ALTER) with the extra code. today, week, month and next30 give the same first and last day as before; an unknown or empty period still uses
-- the default of the tool, and an unknown default is still next30. No procedure changes: every data tool reads the period through this function, the window stays at most 31 days.
-- Depends on: 010 (the function it replaces). Safe to run more than once. Run with sqlcmd -C -I -b -d optionccom_parish (see README.md).
SET NOCOUNT ON;
GO

-- AIAssistant.fn_DataTool_Period: the first and last day of a period for a given local day. Codes: today, week (Monday to Sunday of the week that holds @Today), month (the calendar month of @Today), next7 (@Today and
-- the 6 days after it), next30 (@Today and the 29 days after it). An unknown or empty @Period uses @DefaultPeriod, and an unknown default is next30. Returns PeriodCode, PeriodStart, PeriodEnd (the window is at most 31 days).
CREATE OR ALTER FUNCTION AIAssistant.fn_DataTool_Period (@Today date, @Period varchar(10), @DefaultPeriod varchar(10))
RETURNS TABLE
AS
RETURN
(
    SELECT x.PeriodCode,
           CASE x.PeriodCode WHEN 'today' THEN @Today WHEN 'week' THEN w.WeekStart WHEN 'month' THEN DATEFROMPARTS(YEAR(@Today), MONTH(@Today), 1) ELSE @Today END AS PeriodStart,
           CASE x.PeriodCode WHEN 'today' THEN @Today WHEN 'week' THEN DATEADD(DAY, 6, w.WeekStart) WHEN 'month' THEN EOMONTH(@Today) WHEN 'next7' THEN DATEADD(DAY, 6, @Today) ELSE DATEADD(DAY, 29, @Today) END AS PeriodEnd
    FROM (SELECT CASE WHEN @Period IN ('today', 'week', 'month', 'next7', 'next30') THEN @Period WHEN @DefaultPeriod IN ('today', 'week', 'month', 'next7', 'next30') THEN @DefaultPeriod ELSE 'next30' END AS PeriodCode) AS x
    CROSS APPLY (SELECT DATEADD(DAY, -(DATEDIFF(DAY, CONVERT(date, '19000101'), @Today) % 7), @Today) AS WeekStart) AS w
);
GO
