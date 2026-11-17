import { describe, expect, it, vi } from 'vitest'
import { errorMessage } from '@app/api/unwrapEnvelope'
import type * as EnvModule from '@app/config/env'
import { authService, toLoginResult } from './authService'

/** The data source defaults to the API; these cases run the prototype sign-in (`VITE_DATA_SOURCE=mock`). */
vi.mock('@app/config/env', async (importOriginal) => {
  const actual = await importOriginal<typeof EnvModule>()
  return { ...actual, env: { ...actual.env, useMockApi: true } }
})

/** The prototype sign-in (mock mode) refuses a short password the way the API refuses an unauthorised call. */
describe('authService (mock mode)', () => {
  it('signs in with any email and a password of 8 characters or more', async () => {
    const result = await authService.login('mary.jones@example.org', 'longenough')
    expect(result.data.token).toBe('mock-token')
    expect(result.data.user.name).toBe('Mary Jones')
    expect(result.data.menu).toEqual([])
  })

  it('refuses a short password with the backend "Unauthorized Access." text', async () => {
    await expect(authService.login('mary@example.org', 'short')).rejects.toSatisfy((error: unknown) => errorMessage(error) === 'Unauthorized Access.')
  })
})

/** The answer of the sign-in API becomes the session the app keeps. */
describe('toLoginResult', () => {
  it('keeps the token, the ids from the API, the roles and the menu', () => {
    const result = toLoginResult({
      token: 't',
      expiresAt: '2026-11-10T00:00:00Z',
      user: { userId: 7, dioceseId: 3, dioceseName: 'Diocese', email: 'a@example.org', firstName: 'Ann', lastName: 'Lee', roleId: 4, roleName: 'Bishop' },
      roles: [{ roleId: 4, roleName: 'Bishop' }],
      menu: [{ featureId: 9, parentId: null, title: 'Vicariate', kind: 1, routePath: '/vicariates', icon: 'Map', sortOrder: 10, accessRight: 1 }],
    })
    expect(result.user).toEqual({ id: '7', name: 'Ann Lee', email: 'a@example.org', role: 'Bishop', roleId: 4, dioceseId: 3, dioceseName: 'Diocese' })
    expect(result.roles).toHaveLength(1)
    expect(result.menu[0]?.routePath).toBe('/vicariates')
  })

  it('keeps the parish of a parish-portal user', () => {
    const result = toLoginResult({
      token: 't',
      expiresAt: '2026-11-11T00:00:00Z',
      user: { userId: 7, dioceseId: 3, dioceseName: 'Diocese', parishId: 12, parishName: 'Saint Test', email: 'a@example.org', firstName: 'Ann', lastName: 'Lee', roleId: 7, roleName: 'Staff' },
      roles: [],
      menu: [],
    })
    expect(result.user.parishId).toBe(12)
    expect(result.user.parishName).toBe('Saint Test')
  })

  it('keeps the organisation of an organisation-scoped user', () => {
    const result = toLoginResult({
      token: 't',
      expiresAt: '2026-11-14T00:00:00Z',
      user: { userId: 9, organizationId: 21, organizationName: 'Saint Mary', email: 'd@example.org', firstName: 'Dan', lastName: 'Roe', roleId: 2, roleName: 'Admin' },
      roles: [],
      menu: [],
    })
    expect(result.user.organizationId).toBe(21)
    expect(result.user.organizationName).toBe('Saint Mary')
    expect(result.user.dioceseId).toBeUndefined()
  })
})
