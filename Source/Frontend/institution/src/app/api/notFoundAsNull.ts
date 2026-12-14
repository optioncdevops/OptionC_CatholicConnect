import { ApiError } from '@app/config/httpClient'

/**
 * The answer of a call whose 404 means "there is none" (an optional image such as a signature or a logo, fetched as a blob): the body, or `null` when the API
 * answers 404, so a page shows an empty image instead of an error. Every other failure is thrown as it is.
 */
export const notFoundAsNull = async <T>(request: Promise<T>): Promise<T | null> => {
  try {
    return await request
  } catch (error) {
    if (error instanceof ApiError && error.status === 404) return null
    throw error
  }
}
