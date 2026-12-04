import type { Option } from '@app/components/formControls'
import { NAV_ACTIVE_FOR } from '@app/components/layout/nav'
import { findActiveNavPath } from '@app/components/layout/navActive'
import type { MenuEntry } from '@app/types/session'
import { toLoginResult } from '@app/services/authService'
import { idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type { DonorOrganization, DonorSignInAnswer, SelectOrganizationFormValues, SelectOrganizationInput, SignInFormValues, SignInOutcome } from '../types/SignIn.types'

/** The routes the sign-in page links to or lands on. */
export const SIGN_IN_PATHS = Object.freeze({
  home: '/',
  forgotPassword: '/forgot-password',
  signUp: '/sign-up',
} as const)

/** The public link landings that send a visitor to sign in and expect them back (`/share/{token}`, `/survey/{token}`); they are in no menu. */
const PUBLIC_LINK_PREFIXES = ['/share/', '/survey/'] as const

/** A new sign-in form. */
export const emptySignIn = (): SignInFormValues => ({ email: '', password: '' })

/** A new organisation chooser. */
export const emptySelectOrganization = (): SelectOrganizationFormValues => ({ organizationId: '' })

/** The answer of the API as the page uses it: the session (shared mapping, with the organisation of the token) and the organisation choice. */
export const toSignInOutcome = (answer: DonorSignInAnswer): SignInOutcome => ({
  session: toLoginResult(answer),
  organizations: answer.organizations ?? [],
  requiresOrganization: answer.requiresOrganization,
})

/** The organisations of the chooser as select options (value = the id as text). */
export const toOrganizationOptions = (organizations: readonly DonorOrganization[]): Option[] =>
  organizations.map((organization) => ({ value: idToText(organization.organizationId), label: organization.organizationName }))

/** The ids of the organisations of the chooser, as the select holds them. */
export const toOrganizationIds = (organizations: readonly DonorOrganization[]): string[] => organizations.map((organization) => idToText(organization.organizationId))

/** The call of `SelectOrganization`: the token of the sign-in and the chosen id. */
export const toSelectOrganizationInput = (token: string, values: SelectOrganizationFormValues): SelectOrganizationInput => ({
  token,
  organizationId: toPositiveInt(values.organizationId) ?? 0,
})

/**
 * Where to go after the sign-in: the page the visitor asked for before being sent to sign in (`RequireAuth`, or a public share / survey link),
 * but only a public link landing or a page that belongs to the menu of the new session (its own entry, an entry above it or the entry of the
 * same feature); else the dashboard. Signing out leaves the last page in that state, so without the check the next account (another role)
 * would land on a page its role may not open.
 */
export const returnPathOf = (state: unknown, menu: readonly MenuEntry[]): string => {
  const from = (state as { from?: unknown } | null)?.from
  if (typeof from !== 'string' || !from.startsWith('/')) return SIGN_IN_PATHS.home
  if (PUBLIC_LINK_PREFIXES.some((prefix) => from.startsWith(prefix))) return from
  const menuPaths = menu.flatMap((entry) => (entry.routePath ? [entry.routePath] : []))
  return findActiveNavPath(from, menuPaths, NAV_ACTIVE_FOR) ? from : SIGN_IN_PATHS.home
}
