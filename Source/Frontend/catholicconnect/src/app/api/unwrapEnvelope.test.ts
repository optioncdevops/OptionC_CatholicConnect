import { describe, expect, it } from 'vitest'
import { ApiError } from '@app/config/httpClient'
import { errorMessage, unwrapEnvelope } from './unwrapEnvelope'

describe('unwrapEnvelope', () => {
  it('returns resultData', () => {
    expect(unwrapEnvelope({ statusCode: 200, statusMessage: 'OK', resultData: { id: 1 } })).toEqual({ id: 1 })
  })
  it('treats an empty body as a missing record', () => {
    expect(() => unwrapEnvelope(undefined)).toThrow(ApiError)
  })
})

describe('errorMessage', () => {
  it('joins the field errors of a 400', () => {
    const error = new ApiError(400, 'bad', { errors: [{ field: 'a', message: 'A is required' }, { field: 'b', message: 'B is too long' }] })
    expect(errorMessage(error, 'fallback')).toBe('A is required\nB is too long')
  })
  it('falls back for an unknown error', () => {
    expect(errorMessage('boom', 'fallback')).toBe('fallback')
  })
})
