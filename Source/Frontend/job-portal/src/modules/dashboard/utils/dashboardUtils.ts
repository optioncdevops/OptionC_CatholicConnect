import type { Datum } from '@app/components/charts'
import { formatDate, formatUtcDateTime, isoDatePart } from '@app/utilities/dateFormat'
import { idToText, intToText } from '@app/utilities/valueConvert'
import type {
  DashboardAccount, DashboardFact, DashboardJobsForYouQuery, MissingProfileItem, PosterApplicantCounts, SeekerApplicationCounts,
} from '../types/Dashboard.types'
import { DASHBOARD_HINTS, DASHBOARD_INTERVIEW_MODE_LABELS, DASHBOARD_INTERVIEW_STATUS_LABELS, DASHBOARD_LIMITS } from '../validators/Dashboard.validator'

/** The pages the dashboard tiles open (each tile links to its page). */
export const DASHBOARD_PATHS = Object.freeze({
  myJobs: '/my-jobs',
  jobDetails: '/job-details',
  applicants: '/applicants',
  applicantDetails: '/applicant-details',
  sentInvitations: '/sent-invitations',
  reports: '/reports',
  profile: '/profile',
  resumes: '/resumes',
  preferences: '/preferences',
  jobsForYou: '/jobs-for-you',
  jobAlerts: '/job-alerts',
  invitations: '/invitations',
  applications: '/applications',
  applicationDetails: '/application-details',
  job: '/job',
} as const)

/** The place of the account as facts of the account card: Diocese, Deanery (the vicariate), Parish, Organization (a fact without a value is left out by the card). */
export const accountFacts = (account: DashboardAccount | undefined): DashboardFact[] => [
  { label: 'Diocese', value: account?.dioceseName ?? null },
  { label: 'Deanery', value: account?.vicariateName ?? null },
  { label: 'Parish', value: account?.parishName ?? null },
  { label: 'Organization', value: account?.organizationName ?? null },
]

/** A count as tile text (`0` when the API sent none). */
export const countText = (value: number | null | undefined): string => intToText(value ?? 0)

/** True when a count is zero or missing (the tile is drawn quiet). */
export const isZero = (value: number | null | undefined): boolean => (value ?? 0) === 0

/** A UTC instant in the viewer's local time (`-` when empty). */
export const instantText = (value: string | null | undefined): string => formatUtcDateTime(value)

/** A date (`yyyy-MM-dd` or the start of a date-time) as display text (`-` when empty). */
export const dateText = (value: string | null | undefined): string => formatDate(isoDatePart(value))

/** The word of an interview status. */
export const interviewStatusName = (status: number): string => DASHBOARD_INTERVIEW_STATUS_LABELS[status] ?? ''

/** The badge tone of an interview status (as the applicant pages). */
export const interviewStatusTone = (status: number): 'info' | 'success' | 'warning' | 'neutral' => {
  if (status === 1) return 'info'
  if (status === 2) return 'success'
  return status === 3 ? 'warning' : 'neutral'
}

/** The word of an interview mode. */
export const interviewModeName = (mode: number): string => DASHBOARD_INTERVIEW_MODE_LABELS[mode] ?? ''

/** The chart bars of the applicants on the unit's Open and Scheduled jobs. */
export const posterApplicantChart = (counts: PosterApplicantCounts | undefined): Datum[] => [
  { name: 'Applied', value: counts?.applied ?? 0 },
  { name: 'Shortlisted', value: counts?.shortlisted ?? 0 },
  { name: 'Selected', value: counts?.selected ?? 0 },
  { name: 'Not Selected', value: counts?.notSelected ?? 0 },
  { name: 'Withdrawn', value: counts?.withdrawn ?? 0 },
]

/** The chart bars of the seeker's applications. */
export const seekerApplicationChart = (counts: SeekerApplicationCounts | undefined): Datum[] => [
  { name: 'Applied', value: counts?.applied ?? 0 },
  { name: 'Shortlisted', value: counts?.shortlisted ?? 0 },
  { name: 'Selected', value: counts?.selected ?? 0 },
  { name: 'Not Selected', value: counts?.notSelected ?? 0 },
  { name: 'Withdrawn', value: counts?.withdrawn ?? 0 },
  { name: 'Applied On A Website', value: counts?.websiteApplied ?? 0 },
  { name: 'Viewed By Employer', value: counts?.viewedByEmployer ?? 0 },
]

/** The words and page of each completeness code (D3-6, the codes of `GetMyProfile`). */
const MISSING_ITEMS: Readonly<Record<string, { label: string; to: string }>> = Object.freeze({
  headline: { label: 'Headline', to: DASHBOARD_PATHS.profile },
  about: { label: 'About', to: DASHBOARD_PATHS.profile },
  experience: { label: 'Experience', to: DASHBOARD_PATHS.profile },
  education: { label: 'Education', to: DASHBOARD_PATHS.profile },
  skills: { label: 'At Least 3 Skills', to: DASHBOARD_PATHS.profile },
  languages: { label: 'Language', to: DASHBOARD_PATHS.profile },
  resume: { label: 'Résumé', to: DASHBOARD_PATHS.resumes },
  preferences: { label: 'Job Preferences', to: DASHBOARD_PATHS.preferences },
})

/** The missing items as links: each code read without case or separators; an unknown code opens My Profile under its own text. */
export const missingProfileItems = (codes: readonly string[] | undefined): MissingProfileItem[] =>
  [...new Set(codes ?? [])].map((code) => {
    const item = MISSING_ITEMS[code.replace(/[^A-Za-z]/g, '').toLowerCase()]
    return { code, label: item?.label ?? code, to: item?.to ?? DASHBOARD_PATHS.profile }
  })

/** The tone of the completeness bar: success when complete, primary while on the way, warning while low. */
export const completenessTone = (percent: number): 'success' | 'primary' | 'warning' => {
  if (percent >= 100) return 'success'
  return percent >= 50 ? 'primary' : 'warning'
}

/** The query of Jobs For You on the dashboard: page 1, size 5 (D9-6). */
export const JOBS_FOR_YOU_QUERY: DashboardJobsForYouQuery = Object.freeze({ pageNumber: 1, pageSize: DASHBOARD_LIMITS.jobsForYouPageSize })

/** The address of a job page (`/job?id=12`, the JP4 shareable link). */
export const jobPagePath = (id: number): string => `${DASHBOARD_PATHS.job}?id=${idToText(id)}`

/** A control id from a code (`skills` -> `Skills`). */
export const idPart = (code: string): string => code.replace(/[^A-Za-z0-9]/g, '').replace(/^./, (first) => first.toUpperCase())

/** The Jobs For You count line, singular for one ("1 job matches you"), else "{n} jobs match you" with the formatted count. */
export const jobsForYouCountText = (count: number): string =>
  count === 1 ? DASHBOARD_HINTS.jobsForYouOne : DASHBOARD_HINTS.jobsForYouMany.replace('{count}', intToText(count))

/** The line of the welcome strip for the role: the poster's, the seeker's, else the account's. */
export const welcomeText = (isPoster: boolean, isSeeker: boolean): string => {
  if (isPoster) return DASHBOARD_HINTS.poster
  return isSeeker ? DASHBOARD_HINTS.seeker : DASHBOARD_HINTS.account
}
