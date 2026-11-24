import type { CfrLaunchInput } from '../types/CfrLaunch.types'

/** The routes the page uses: itself (the address CFR opens from the app hub), the dashboard it leads to and the sign-in page it falls back to. */
export const CFR_LAUNCH_PATHS = Object.freeze({
  launch: '/sso/authorization',
  dashboard: '/',
  login: '/login',
} as const)

/** The query parameters CFR puts in the launch address: the one-time code and the chosen kind of entity. */
export const CFR_LAUNCH_PARAMS = Object.freeze({
  code: 'code',
  entityType: 'entityType',
} as const)

/**
 * The launch input read from the address (`location.search`), or `null` when there is no code. The entity type is only a hint for the API (CFR's answer to the
 * code decides who the person is); it is left out when it is blank.
 */
export const launchInputFromSearch = (search: string): CfrLaunchInput | null => {
  const params = new URLSearchParams(search)
  const code = params.get(CFR_LAUNCH_PARAMS.code)?.trim() ?? ''
  if (code === '') return null
  const entityType = params.get(CFR_LAUNCH_PARAMS.entityType)?.trim() ?? ''
  return entityType === '' ? { code } : { code, entityType }
}
