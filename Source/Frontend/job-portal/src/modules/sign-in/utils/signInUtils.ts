import { ApiError } from '@app/config/httpClient'
import type { SessionUser } from '@app/types/session'
import { emptyToUndefined, idToText, joinFilled, queryParam } from '@app/utilities/valueConvert'
import type { AccountPlace, AccountResult, AccountSession, AccountTokenAnswer, LaunchOutcome, LaunchSignInAnswer, LaunchSignInInput, PortalRole } from '../types/SignIn.types'
import { isLaunchCode } from '../validators/SignIn.validator'

/** The routes of the sign-in flow: the address CFR opens, the No Access page, the account chooser, the dashboard and the sign-in page. */
export const SIGN_IN_PATHS = Object.freeze({
  launch: '/sso/authorization',
  noAccess: '/no-access',
  chooseAccount: '/choose-account',
  home: '/',
  login: '/login',
} as const)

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

/** The session to keep from a token answer (a launch or a chosen account). */
export const toAccountSession = (answer: AccountTokenAnswer): AccountSession => ({ token: answer.token, user: toSessionUser(answer.account) })

/** A launch as the page uses it. */
export const toLaunchOutcome = (answer: LaunchSignInAnswer): LaunchOutcome => ({
  session: toAccountSession(answer),
  requiresChoice: answer.requiresChoice,
  cfr: { cfrUserId: answer.cfrUserId, cfrEmail: answer.cfrEmail, cfrLaunchToken: answer.cfrLaunchToken, cfrProductId: answer.cfrProductId },
})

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
