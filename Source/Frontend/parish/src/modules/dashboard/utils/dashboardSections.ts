/** The sections of the Home Dashboard in the order they are drawn (an application-defined order; a section draws nothing when the role, the parish or the content leaves it empty). */
export const DASHBOARD_SECTION_ORDER = Object.freeze(['spiritual', 'parishLife', 'administration', 'quickAccess'] as const)

/** The key of one dashboard section. */
export type DashboardSectionKey = (typeof DASHBOARD_SECTION_ORDER)[number]
