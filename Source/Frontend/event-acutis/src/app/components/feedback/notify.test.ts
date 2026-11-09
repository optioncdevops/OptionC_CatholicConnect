import { beforeEach, describe, expect, it, vi } from 'vitest'
import { toast } from 'sonner'
import { ApiError } from '@app/config/httpClient'
import { notify, toastTypeOf } from './notify'

vi.mock('sonner', () => ({ toast: { success: vi.fn(), error: vi.fn(), info: vi.fn(), warning: vi.fn() } }))

describe('toastTypeOf', () => {
  it.each([
    [200, 'success'],
    [201, 'success'],
    [205, 'success'],
    [400, 'warning'],
    [404, 'warning'],
    [500, 'error'],
    [0, 'error'],
    [102, 'info'],
  ] as const)('status %i is %s', (status, type) => {
    expect(toastTypeOf(status)).toBe(type)
  })
})

describe('notify', () => {
  beforeEach(() => {
    vi.clearAllMocks()
  })

  it('shows the page title and the API message unchanged', () => {
    notify.result('Parish Details', { statusCode: 201, statusMessage: 'Saved Successfully.' })
    expect(toast.success).toHaveBeenCalledWith('Parish Details', { description: 'Saved Successfully.' })
  })

  it('types a failure by the HTTP status and shows the API message', () => {
    notify.failure('Parishes', new ApiError(404, 'transport text', { statusMessage: 'No Record Found.' }))
    expect(toast.warning).toHaveBeenCalledWith('Parishes', { description: 'No Record Found.' })
  })

  it('shows a server error as an error toast that stays longer', () => {
    notify.failure('Parishes', new ApiError(500, 'The server failed.'))
    expect(toast.error).toHaveBeenCalledWith('Parishes', { description: 'The server failed.', duration: 8000 })
  })
})
