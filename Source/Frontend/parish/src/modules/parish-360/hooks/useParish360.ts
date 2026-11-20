import { useQuery } from '@tanstack/react-query'
import { parish360Service } from '../services/parish360Service'

/** Query keys of the Parish 360 View module. */
export const parish360Keys = {
  all: ['parish360'] as const,
  view: ['parish360', 'view'] as const,
}

/** The 360 View of the parish (the sections with names follow the role's rights on the server). */
export const useParish360 = () =>
  useQuery({ queryKey: parish360Keys.view, queryFn: () => parish360Service.get(), select: (result) => result.data })
