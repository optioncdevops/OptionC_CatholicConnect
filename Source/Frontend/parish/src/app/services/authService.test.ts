import { describe, expect, it } from 'vitest'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { authService } from './authService'

/** The prototype sign-in (mock mode) refuses a short password the way the API refuses an unauthorised call. */
describe('authService (mock mode)', () => {
  it('signs in with any email and a password of 8 characters or more', async () => {
    const result = await authService.login('mary.jones@example.org', 'longenough')
    expect(result.data.token).toBe('mock-token')
    expect(result.data.user.name).toBe('Mary Jones')
  })

  it('refuses a short password with the backend "Unauthorized Access." text', async () => {
    await expect(authService.login('mary@example.org', 'short')).rejects.toSatisfy((error: unknown) => errorMessage(error) === 'Unauthorized Access.')
  })
})
