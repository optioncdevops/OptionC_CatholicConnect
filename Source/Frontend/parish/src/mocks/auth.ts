import type { ApiResponse } from '@app/api/unwrapEnvelope'
import { ApiError } from '@app/config/httpClient'
import type { LoginResult } from '@app/services/authService'
import { API_MESSAGES, mockAnswer } from './messages'

const delay = (ms: number) => new Promise<void>((resolve) => { globalThis.setTimeout(resolve, ms) })

/**
 * Prototype sign-in (`VITE_DATA_SOURCE=mock`): any email and a password of 8 characters or more. A shorter password is refused the way
 * the API refuses an unauthorised call (401 with the catalog text). The prototype sends no roles and no menu, so the app shows its static
 * menu with full access. Delete this file when every app signs in through its API.
 */
export const mockLogin = async (email: string, password: string): Promise<ApiResponse<LoginResult>> => {
  await delay(400)
  if (password.length < 8) throw new ApiError(401, API_MESSAGES.unauthorized, mockAnswer(null, API_MESSAGES.unauthorized, 401))
  const name = email.split('@')[0]?.replace(/[._]/g, ' ') ?? 'Demo User'
  const user = { id: 'u1', name: name.replace(/\b\w/g, (c) => c.toUpperCase()), email, role: 'Administrator' }
  return mockAnswer({ token: 'mock-token', user, roles: [], menu: [] }, API_MESSAGES.dataRetrieved)
}
