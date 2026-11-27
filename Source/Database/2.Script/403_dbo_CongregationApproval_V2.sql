-- Religious Congregations, phase RC7: the approval CHECK of dbo.CongregationAssignment, version 2 (version 1 is in 390_dbo_CongregationApproval.sql, applied, not edited).
-- Found by the RC7 database test: version 1 (ApprovalStatus only on kinds 3, 4 and 5) refused, with error 547, an update of dbo.usp_CongregationAssignment_Manage that changes the
-- kind of a Pending row to a kind without approval, before the caller could clear the status; the Diocese page would have answered 500 for such an edit of a portal proposal.
-- Version 2 keeps only the value rule (NULL, or 1 to 3). The kind rule is kept by the writers: the portal procedure (script 396) sets the status only on kinds 3 to 5 and clears
-- it when the kind leaves them; a Diocese edit leaves the status as it is (RC8 decides what the inbox shows).
-- Depends on: 390_dbo_CongregationApproval.sql. Safe to run more than once. Run with sqlcmd -C -I -b.

IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_CongregationAssignment_ApprovalStatus' AND definition LIKE '%AssignmentKind%')
    ALTER TABLE dbo.CongregationAssignment DROP CONSTRAINT CK_CongregationAssignment_ApprovalStatus;
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_CongregationAssignment_ApprovalStatus')
    ALTER TABLE dbo.CongregationAssignment ADD CONSTRAINT CK_CongregationAssignment_ApprovalStatus CHECK (ApprovalStatus IS NULL OR ApprovalStatus BETWEEN 1 AND 3);
GO
