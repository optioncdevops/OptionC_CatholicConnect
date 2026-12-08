/** The limits of Find Jobs (PHASE.md JP4 D4-2): the search text, the page size and the multi-select filters; the API validator is authoritative. */
export const JOB_SEARCH_LIMITS = Object.freeze({ search: 100, pageSizeMax: 50, employmentTypesMax: 6, workplaceTypesMax: 3, similarJobsMax: 4 } as const)

/** The sort choices of Find Jobs (`sortBy` of the contract). */
export const JOB_SORT_OPTIONS = Object.freeze([
  { value: '1', label: 'Newest' },
  { value: '2', label: 'Closing Soon' },
  { value: '3', label: 'Title A To Z' },
] as const)

/** The default sort: newest first. */
export const DEFAULT_JOB_SORT = '1'

/** The Hiring For filter (`hiringKind`): 1 diocese, 2 parish, 3 organization, 4 institution. */
export const HIRING_KIND_OPTIONS = Object.freeze([
  { value: '1', label: 'Diocese' },
  { value: '2', label: 'Parish' },
  { value: '3', label: 'Organization' },
  { value: '4', label: 'Institution' },
] as const)

/** The Posted Within filter (`postedWithinDays`: 1, 7 or 30). */
export const POSTED_WITHIN_OPTIONS = Object.freeze([
  { value: '1', label: 'Past Day' },
  { value: '7', label: 'Past Week' },
  { value: '30', label: 'Past Month' },
] as const)

/** The days of the Closing Soon filter (`closingWithinDays`). */
export const CLOSING_SOON_DAYS = 7

/** The apply methods of a job (`apply.method`). */
export const JOB_APPLY_METHOD = Object.freeze({ jobPortal: 1, website: 2 } as const)

/** The status of an application (`ApplicationStatus`, D4-12) the job page names: 1 Applied to 5 Withdrawn. */
export const APPLICATION_STATUS_OPTIONS = Object.freeze([
  { value: '1', label: 'Applied' },
  { value: '2', label: 'Shortlisted' },
  { value: '3', label: 'Selected' },
  { value: '4', label: 'Not Selected' },
  { value: '5', label: 'Withdrawn' },
] as const)

/** The help texts of the job pages (body text, sentence case). */
export const JOB_SEARCH_HINTS = Object.freeze({
  leaving: 'This job takes applications on the employer\'s website. It opens in a new tab at:',
  appliedOnWebsite: 'Once you have applied on the employer\'s website, mark it here so it shows in My Applications.',
  /** Shown above Apply when the job is limited to groups (PHASE.md JP8 D8-12): applying tells the employer the person belongs to one of them. */
  limitedToGroups: 'This job is shown only to people in certain groups. If you apply, the employer will know you belong to one of them.',
} as const)

/** The messages of the job pages written by the UI (Title Case, F-17): only a rule the page checks itself. */
export const JOB_SEARCH_MESSAGES = Object.freeze({
  externalLinkRefused: 'The Link Of This Employer Cannot Be Opened Safely.',
} as const)

/**
 * The employer's link of Apply On Website may be opened only when it parses as an absolute address whose protocol is exactly `https:` (D4-9; the API stores and
 * checks an https link, this check keeps a stored or altered value such as `javascript:` or `http:` from being opened).
 */
export const isSafeExternalLink = (url: string): boolean => {
  try {
    return new URL(url).protocol === 'https:'
  } catch {
    return false
  }
}

/** The place match of a Jobs for You row (`reasons.place`, PHASE.md JP6 D6-11): 0 none, 1 own parish, 2 own deanery (vicariate), 3 own diocese, 4 a place the seeker would work. */
export const JOB_PLACE_MATCH = Object.freeze({ none: 0, parish: 1, deanery: 2, diocese: 3, placeYouWouldWork: 4 } as const)

/** The chip words of the reasons of Jobs for You (the codes come from the API, the words from here; Title Case, F-12). */
export const JOB_REASON_LABELS = Object.freeze({
  skills: 'Of Your Skills',
  place: Object.freeze({ 1: 'Your Parish', 2: 'Your Deanery', 3: 'Your Diocese', 4: 'A Place You Would Work' } as Readonly<Record<number, string>>),
  isNew: 'New',
} as const)

/** The texts of Jobs for You (body text, sentence case). */
export const JOBS_FOR_YOU_HINTS = Object.freeze({
  intro: 'Open jobs posted in the last 60 days that match your skills, the kinds of work you want and your places. Jobs you applied to are left out.',
  noSignals: 'Add your skills in My Profile and the kinds of work and places you want in Job Preferences, and the jobs that match them will show here.',
} as const)
