import { QueryClient } from '@tanstack/react-query'
import { ApiError } from '@app/config/httpClient'

/** Server state lives in TanStack Query: cached 30 s, no retry on a 4xx, one retry otherwise. */
export const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      staleTime: 30_000,
      refetchOnWindowFocus: false,
      retry: (count, error) => !(error instanceof ApiError && error.status >= 400 && error.status < 500) && count < 1,
    },
  },
})
