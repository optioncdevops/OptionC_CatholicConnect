import { useQuery } from '@tanstack/react-query'
import { myParishProfileService } from '../services/myParishProfileService'

/** Query keys of the My Parish Profile module. */
export const myParishProfileKeys = {
  all: ['my-parish-profile'] as const,
}

/** The signed-in member's parish with its clergy, mass schedule, ministries and staff. */
export const useMyParishProfile = () =>
  useQuery({ queryKey: myParishProfileKeys.all, queryFn: () => myParishProfileService.get(), select: (result) => result.data })
