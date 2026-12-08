import { isPosterRole, isSeekerRole } from '@app/config/app.config'
import { ApiError } from '@app/config/httpClient'
import type { MenuEntry, SessionUser } from '@app/types/session'
import { emptyToUndefined, idToText, joinFilled, queryParam } from '@app/utilities/valueConvert'
import type {
  AccountPlace, AccountResult, AccountSession, AccountTokenAnswer, ForgotPasswordFormValues, ForgotPasswordInput, LaunchOutcome, LaunchSignInAnswer, LaunchSignInInput, PasswordSignInAnswer, PasswordSignInInput,
  PasswordSignInOutcome, PortalRole, ResetPasswordFormValues, ResetPasswordInput, SignInFormValues,
} from '../types/SignIn.types'
import { isLaunchCode } from '../validators/SignIn.validator'

/** The routes of the sign-in flow: the address CFR opens, the No Access page, the account chooser, the dashboard and the sign-in page. */
export const SIGN_IN_PATHS = Object.freeze({
  launch: '/sso/authorization',
  noAccess: '/no-access',
  chooseAccount: '/choose-account',
  home: '/',
  login: '/login',
  forgotPassword: '/forgot-password',
  resetPassword: '/reset-password',
} as const)

/** The fragment parameter of the reset link the mail carries (`/reset-password#token=...`): a fragment never reaches a server log, a proxy or a Referer. */
const RESET_TOKEN_PARAM = 'token'

/** The one-time token of the reset link (`location.hash`), or `''` when there is none. Read once and kept in memory only: never logged, never stored. */
export const resetTokenFromHash = (hash: string): string => queryParam(hash.replace(/^#/, ''), RESET_TOKEN_PARAM)?.trim() ?? ''

/** A new sign-in form. */
export const emptySignIn = (): SignInFormValues => ({ email: '', password: '' })

/** A new Forgot Password form. */
export const emptyForgotPassword = (): ForgotPasswordFormValues => ({ email: '' })

/** A new Reset Password form. */
export const emptyResetPassword = (): ResetPasswordFormValues => ({ newPassword: '', confirmPassword: '' })

/** The body of a sign-in: the e-mail trimmed, the password exactly as typed. */
export const toSignInInput = (values: SignInFormValues): PasswordSignInInput => ({ email: values.email.trim(), password: values.password })

/** The body of a Forgot Password call: the e-mail trimmed. */
export const toForgotPasswordInput = (values: ForgotPasswordFormValues): ForgotPasswordInput => ({ email: values.email.trim() })

/** The body of a reset: the token of the link and the new password (the confirmation stays in the form). */
export const toResetPasswordInput = (token: string, values: ResetPasswordFormValues): ResetPasswordInput => ({ token, newPassword: values.newPassword })

/** The query parameter CFR puts in the launch address. */
const LAUNCH_CODE_PARAM = 'code'

/** The label of each portal role (the `portalRole` of an account). */
export const PORTAL_ROLE_LABELS: Readonly<Record<PortalRole, string>> = Object.freeze({
  1: 'Job Seeker',
  2: 'Diocese Poster',
  3: 'Parish Poster',
  4: 'Organization Poster',
})

/** The launch input read from the address (`location.search`), or `null` when there is no code. */
export const launchInputFromSearch = (search: string): LaunchSignInInput | null => {
  const code = queryParam(search, LAUNCH_CODE_PARAM)?.trim() ?? null
  return isLaunchCode(code) ? { code } : null
}

/** The shared session user of an account: the header shows the name, the role label and the parish, else the diocese. */
export const toSessionUser = (account: AccountResult): SessionUser => ({
  id: idToText(account.accountId),
  name: joinFilled([account.firstName, account.lastName], ' '),
  email: account.email,
  role: PORTAL_ROLE_LABELS[account.portalRole],
  roleId: account.portalRole,
  dioceseId: account.dioceseId ?? undefined,
  dioceseName: emptyToUndefined(account.dioceseName),
  parishId: account.parishId ?? undefined,
  parishName: emptyToUndefined(account.parishName),
})

/** The menu entries of every portal role: the Overview section with the dashboard and, since JP5, Notices. */
const COMMON_MENU: readonly MenuEntry[] = Object.freeze([
  { featureId: 1, parentId: null, title: 'Overview', kind: 0, routePath: null, icon: null, sortOrder: 1, accessRight: 1 },
  { featureId: 2, parentId: null, title: 'Dashboard', kind: 1, routePath: '/', icon: 'LayoutDashboard', sortOrder: 2, accessRight: 1 },
  { featureId: 16, parentId: null, title: 'Notices', kind: 1, routePath: '/notices', icon: 'Megaphone', sortOrder: 3, accessRight: 1 },
])

/** The menu entries of a poster: the Hiring section with My Jobs, Applicants (JP5), Talent Search and Sent Invitations (JP7), Reports (JP9), Form Templates and Employer Profile (the API refuses a Job Seeker with a 403 on these pages anyway). */
const POSTER_MENU: readonly MenuEntry[] = Object.freeze([
  { featureId: 3, parentId: null, title: 'Hiring', kind: 0, routePath: null, icon: null, sortOrder: 4, accessRight: 1 },
  { featureId: 4, parentId: null, title: 'My Jobs', kind: 1, routePath: '/my-jobs', icon: 'Briefcase', sortOrder: 5, accessRight: 1 },
  { featureId: 15, parentId: null, title: 'Applicants', kind: 1, routePath: '/applicants', icon: 'Users', sortOrder: 6, accessRight: 1 },
  { featureId: 19, parentId: null, title: 'Talent Search', kind: 1, routePath: '/talent-search', icon: 'UserCheck', sortOrder: 7, accessRight: 1 },
  { featureId: 20, parentId: null, title: 'Sent Invitations', kind: 1, routePath: '/sent-invitations', icon: 'UserPlus', sortOrder: 8, accessRight: 1 },
  { featureId: 22, parentId: null, title: 'Reports', kind: 1, routePath: '/reports', icon: 'Activity', sortOrder: 9, accessRight: 1 },
  { featureId: 6, parentId: null, title: 'Form Templates', kind: 1, routePath: '/form-templates', icon: 'ClipboardList', sortOrder: 10, accessRight: 1 },
  { featureId: 5, parentId: null, title: 'Employer Profile', kind: 1, routePath: '/employer-profile', icon: 'Building', sortOrder: 11, accessRight: 1 },
])

/**
 * The menu entries of a Job Seeker: the Seeker section with My Profile, My Résumés and Job Preferences (JP3), Find Jobs, Saved Jobs, Recently Viewed and My
 * Applications (JP4), Jobs For You and Job Alerts (JP6), My Invitations (JP7); the API refuses a poster with a 403 on these pages anyway.
 */
const SEEKER_MENU: readonly MenuEntry[] = Object.freeze([
  { featureId: 7, parentId: null, title: 'Seeker', kind: 0, routePath: null, icon: null, sortOrder: 4, accessRight: 1 },
  { featureId: 8, parentId: null, title: 'My Profile', kind: 1, routePath: '/profile', icon: 'IdCard', sortOrder: 5, accessRight: 1 },
  { featureId: 9, parentId: null, title: 'My Résumés', kind: 1, routePath: '/resumes', icon: 'FileText', sortOrder: 6, accessRight: 1 },
  { featureId: 10, parentId: null, title: 'Job Preferences', kind: 1, routePath: '/preferences', icon: 'MapPin', sortOrder: 7, accessRight: 1 },
  { featureId: 11, parentId: null, title: 'Find Jobs', kind: 1, routePath: '/jobs', icon: 'Briefcase', sortOrder: 8, accessRight: 1 },
  { featureId: 17, parentId: null, title: 'Jobs For You', kind: 1, routePath: '/jobs-for-you', icon: 'HeartHandshake', sortOrder: 9, accessRight: 1 },
  { featureId: 18, parentId: null, title: 'Job Alerts', kind: 1, routePath: '/job-alerts', icon: 'ListChecks', sortOrder: 10, accessRight: 1 },
  { featureId: 12, parentId: null, title: 'Saved Jobs', kind: 1, routePath: '/saved-jobs', icon: 'BookMarked', sortOrder: 11, accessRight: 1 },
  { featureId: 13, parentId: null, title: 'Recently Viewed', kind: 1, routePath: '/recently-viewed', icon: 'CalendarClock', sortOrder: 12, accessRight: 1 },
  { featureId: 14, parentId: null, title: 'My Applications', kind: 1, routePath: '/applications', icon: 'ClipboardCheck', sortOrder: 13, accessRight: 1 },
  { featureId: 21, parentId: null, title: 'My Invitations', kind: 1, routePath: '/invitations', icon: 'Handshake', sortOrder: 14, accessRight: 1 },
])

/**
 * The sidebar of a portal role, kept in the shared session store like the menu other APIs send with the session (the Job Portal API sends none, PHASES
 * open item 7): every role sees the dashboard, a poster also sees My Jobs, Form Templates and Employer Profile, a Job Seeker My Profile, My Résumés, Job
 * Preferences, Find Jobs, Jobs For You, Job Alerts (JP6), Saved Jobs, Recently Viewed and My Applications. It only hides pages; the API checks the role on every call.
 */
export const menuForRole = (portalRole: PortalRole): MenuEntry[] => {
  if (isPosterRole(portalRole)) return [...COMMON_MENU, ...POSTER_MENU]
  return isSeekerRole(portalRole) ? [...COMMON_MENU, ...SEEKER_MENU] : [...COMMON_MENU]
}

/** The session to keep from a token answer (a launch or a chosen account). */
export const toAccountSession = (answer: AccountTokenAnswer): AccountSession => ({ token: answer.token, user: toSessionUser(answer.account), menu: menuForRole(answer.account.portalRole) })

/** A launch as the page uses it. */
export const toLaunchOutcome = (answer: LaunchSignInAnswer): LaunchOutcome => ({
  session: toAccountSession(answer),
  requiresChoice: answer.requiresChoice,
  cfr: { cfrUserId: answer.cfrUserId, cfrEmail: answer.cfrEmail, cfrLaunchToken: answer.cfrLaunchToken, cfrProductId: answer.cfrProductId },
})

/** A password sign-in as the page uses it: the same session as a launch, without the CFR widget values. */
export const toPasswordSignInOutcome = (answer: PasswordSignInAnswer): PasswordSignInOutcome => ({ session: toAccountSession(answer), requiresChoice: answer.requiresChoice })

/** The places of an account that have a value, in the order Diocese, Deanery (the vicariate), Parish, Organization. */
export const accountPlaces = (account: AccountResult): AccountPlace[] =>
  [
    { key: 'diocese', label: 'Diocese', value: account.dioceseName },
    { key: 'deanery', label: 'Deanery', value: account.vicariateName },
    { key: 'parish', label: 'Parish', value: account.parishName },
    { key: 'organization', label: 'Organization', value: account.organizationName },
  ].flatMap((place) => {
    const value = emptyToUndefined(place.value)
    return value ? [{ key: place.key, label: place.label, value }] : []
  })

/** True when the account is the one the session is signed in with. */
export const isCurrentAccount = (account: AccountResult, user: SessionUser | null): boolean => user?.id === idToText(account.accountId)

/** The HTTP status of a refused launch of a person who has no account in Catholic Connect. */
const NO_ACCESS_STATUS = 403

/** True when the launch was refused because the person has no account in Catholic Connect (the No Access page shows the API's message). */
export const isNoAccess = (error: unknown): boolean => error instanceof ApiError && error.status === NO_ACCESS_STATUS
