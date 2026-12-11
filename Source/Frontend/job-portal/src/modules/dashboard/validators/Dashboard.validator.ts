/**
 * The limits and fixed words of the dashboard (PHASE.md JP9 D9-1 to D9-8). The dashboard takes no input: the API reads the account from the token and checks
 * the role again on every call; these are display constants only.
 */
export const DASHBOARD_LIMITS = Object.freeze({
  /** Jobs For You on the seeker dashboard: page 1, size 5 (D9-6). */
  jobsForYouPageSize: 5,
  /** The dashboard figures are kept for 60 seconds. */
  staleTimeMs: 60_000,
} as const)

/** The interview status words (`InterviewStatus` 1 to 4, US spelling, F-31). */
export const DASHBOARD_INTERVIEW_STATUS_LABELS: Readonly<Record<number, string>> = Object.freeze({
  1: 'Proposed',
  2: 'Accepted',
  3: 'Another Time Asked',
  4: 'Canceled',
})

/** The interview mode words (`mode` 1 to 3). */
export const DASHBOARD_INTERVIEW_MODE_LABELS: Readonly<Record<number, string>> = Object.freeze({
  1: 'In Person',
  2: 'Online',
  3: 'Phone',
})

/** Body texts of the dashboard (sentence case). */
export const DASHBOARD_HINTS = Object.freeze({
  poster: 'Your hiring at a glance.',
  seeker: 'Your job search at a glance.',
  account: 'Your Job Portal account.',
  noSignals: 'Add your skills in My Profile and the kinds of work and places you want in Job Preferences, and the jobs that match them will show here.',
  profileComplete: 'Your profile is complete.',
  profileMissing: 'Still missing:',
  openToWorkOn: 'Employers of your places can find you in Talent Search.',
  openToWorkOff: 'Employers cannot find you in Talent Search.',
  reports: 'Job, applicant and interview reports of your hiring team, with Export To Excel.',
  applicantsOnOpenJobs: 'Applications to your Open and Scheduled jobs.',
  interviewsThisWeek: 'Interviews in the next 7 days, in your local time.',
  closingSoon: 'Open jobs that close in the next 7 days.',
  /** The Jobs For You count when exactly one job matches (the API's `totalCount` is 1). */
  jobsForYouOne: '1 job matches you',
  /** The Jobs For You count for any other number: `{count}` is replaced by the formatted count. */
  jobsForYouMany: '{count} jobs match you',
} as const)
