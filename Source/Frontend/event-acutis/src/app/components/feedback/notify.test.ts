import type { ReactElement } from 'react'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { toast } from 'sonner'
import { ApiError } from '@app/config/httpClient'
import { notify, toastTypeOf } from './notify'
import type { ToastCardProps } from './ToastCard'

vi.mock('sonner', () => ({ toast: { custom: vi.fn() } }))

/** The card the last `toast.custom` call draws, and the options it was given. */
const lastToast = () => {
  const [render, options] = vi.mocked(toast.custom).mock.lastCall as [(id: string | number) => ReactElement<ToastCardProps>, { duration: number }]
  return { card: render('t1').props, options }
}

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
    const { card, options } = lastToast()
    expect(card).toMatchObject({ id: 't1', type: 'success', title: 'Parish Details', messages: ['Saved Successfully.'], duration: 4000 })
    expect(options.duration).toBe(4000)
  })

  it('types a failure by the HTTP status and shows the API message', () => {
    notify.failure('Parishes', new ApiError(404, 'transport text', { statusMessage: 'No Record Found.' }))
    const { card, options } = lastToast()
    expect(card).toMatchObject({ type: 'warning', title: 'Parishes', messages: ['No Record Found.'], duration: 6000 })
    expect(options.duration).toBe(6000)
  })

  it('shows a server error as an error toast that stays longer', () => {
    notify.failure('Parishes', new ApiError(500, 'The server failed.'))
    const { card, options } = lastToast()
    expect(card).toMatchObject({ type: 'error', messages: ['The server failed.'], duration: 8000 })
    expect(options.duration).toBe(8000)
  })

  it('shows each message of a refused submit on its own line', () => {
    notify.error('Parish Details', ['Name Is Required.', 'Zip Code Is Required.'])
    expect(lastToast().card.messages).toEqual(['Name Is Required.', 'Zip Code Is Required.'])
  })
})
