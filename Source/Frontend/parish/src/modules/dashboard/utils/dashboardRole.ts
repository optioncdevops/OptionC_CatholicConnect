/** The system role the Member dashboard is drawn for (`dbo.Role` Id 10, seeded by database script 004). The Parish app has no shared role constants, so the id is named once here; every other role keeps the Pastor dashboard. */
export const SYSTEM_ROLE_MEMBER = 10

/** Whether the signed-in (active) role is the system Member role. Decided from the session's role id, never from the menu. */
export const isMemberRole = (roleId: number | null | undefined): boolean => roleId === SYSTEM_ROLE_MEMBER
