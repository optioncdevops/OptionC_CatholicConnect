/** The routes the page uses: itself (the address the Acutis portal opens), the dashboard it leads to and the sign-in page it falls back to. */
export const AUTO_LOGIN_PATHS = Object.freeze({
  autoLogin: '/auto-login',
  dashboard: '/',
  login: '/login',
} as const)

/** The name of the query parameter that carries the single-use transfer id. */
export const TRANSFER_ID_PARAM = 'transferId'

/** The transfer id of the address (`location.search`), or `''` when there is none. It is read once and kept in memory only: never logged, never stored. */
export const transferIdFromSearch = (search: string): string => new URLSearchParams(search).get(TRANSFER_ID_PARAM)?.trim() ?? ''
