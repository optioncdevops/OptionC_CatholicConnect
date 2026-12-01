import { useQuery } from '@tanstack/react-query'
import { ourPastorsService } from '../services/ourPastorsService'

/** Query keys of the Our Pastors module. */
export const ourPastorsKeys = {
  all: ['our-pastors'] as const,
  list: ['our-pastors', 'list'] as const,
}

/** The current pastor and clergy of the parish (a bounded list, shown in client mode). */
export const useOurPastors = () => useQuery({ queryKey: ourPastorsKeys.list, queryFn: () => ourPastorsService.list(), select: (result) => result.data })
