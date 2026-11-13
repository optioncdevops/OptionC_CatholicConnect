import { describe, expect, it } from 'vitest'
import { API_PREFIX, type ApiService } from '@app/config/apiRoutes'
import { accountPhotoPath } from './useAccountPhoto'

/** The one service key this app has (each app knows only its own API). */
const service = Object.keys(API_PREFIX)[0] as ApiService
const source = { controller: 'Authentication', action: 'GetMyPhoto' }

describe('accountPhotoPath', () => {
  it('builds the API path of the account photo from the sign-in API and the source', () => {
    expect(accountPhotoPath(service, source)).toBe(`/${API_PREFIX[service]}/api/v1/Authentication/GetMyPhoto`)
  })

  it('has no path when the app serves no photo or has no sign-in API', () => {
    expect(accountPhotoPath(service, null)).toBeUndefined()
    expect(accountPhotoPath(null, source)).toBeUndefined()
  })
})
