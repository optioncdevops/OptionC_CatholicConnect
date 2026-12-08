/** The sections of the Member Dashboard in the order they are drawn after the welcome (an application-defined order; a section draws nothing when the role, the parish or the content leaves it empty). Parish Administration is not a member section. */
export const DASHBOARD_SECTION_ORDER = Object.freeze(['spiritual', 'parishLife', 'quickAccess'] as const)

/** The key of one member dashboard section. */
export type DashboardSectionKey = (typeof DASHBOARD_SECTION_ORDER)[number]
