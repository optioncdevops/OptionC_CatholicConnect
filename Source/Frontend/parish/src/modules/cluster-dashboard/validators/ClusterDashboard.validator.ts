import { z } from 'zod'
import { shiftIsoDate } from '@app/utilities/dateFormat'

/** The longest period of the dashboard, in months; the API allows ClusterDashboardLimits.MaxPeriodDays (3,653 days) and is authoritative. */
export const CLUSTER_DASHBOARD_LIMITS = Object.freeze({ maxPeriodMonths: 120 } as const)

/** The messages of the Cluster Dashboard forms (the same texts as ParishMessages). */
export const CLUSTER_DASHBOARD_MESSAGES = Object.freeze({
  fromDateRequired: 'From Date Is Required.',
  toDateRequired: 'To Date Is Required.',
  toBeforeFrom: 'To Date Must Be On Or After From Date.',
  periodTooLong: 'The Period Must Be At Most Ten Years.',
  parishRequired: 'Parish Is Required.',
} as const)

/** The filter of the dashboard: both days required, in order, at most ten years apart; the parish is optional (all). */
export const clusterDashboardFilterSchema = z
  .object({
    parishId: z.string(),
    fromDate: z.string().min(1, CLUSTER_DASHBOARD_MESSAGES.fromDateRequired),
    toDate: z.string().min(1, CLUSTER_DASHBOARD_MESSAGES.toDateRequired),
  })
  .superRefine((v, ctx) => {
    if (v.fromDate === '' || v.toDate === '') return
    if (v.toDate < v.fromDate) ctx.addIssue({ code: 'custom', path: ['toDate'], message: CLUSTER_DASHBOARD_MESSAGES.toBeforeFrom })
    else if (v.toDate > shiftIsoDate(v.fromDate, CLUSTER_DASHBOARD_LIMITS.maxPeriodMonths)) ctx.addIssue({ code: 'custom', path: ['toDate'], message: CLUSTER_DASHBOARD_MESSAGES.periodTooLong })
  })

/** The parish switch: a parish of the cluster is required (whether the user may work there is the API's decision). */
export const clusterSwitchSchema = z.object({ parishId: z.string().min(1, CLUSTER_DASHBOARD_MESSAGES.parishRequired) })
