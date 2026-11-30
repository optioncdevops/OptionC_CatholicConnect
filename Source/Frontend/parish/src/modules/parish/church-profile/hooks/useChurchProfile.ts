import { useQuery } from '@tanstack/react-query'
import { churchProfileService } from '../services/churchProfileService'

/** Query keys of the Church Profile module (the diocese and the vicariate of the parish). */
export const churchProfileKeys = {
  all: ['church-profile'] as const,
  diocese: ['church-profile', 'diocese'] as const,
  vicariate: ['church-profile', 'vicariate'] as const,
}

/** The diocese of the parish with its counts. */
export const useDiocese = () => useQuery({ queryKey: churchProfileKeys.diocese, queryFn: () => churchProfileService.diocese(), select: (result) => result.data })

/** The vicariate of the parish; a parish without one gets the API's 404, which the page shows as the empty state. */
export const useVicariate = () => useQuery({ queryKey: churchProfileKeys.vicariate, queryFn: () => churchProfileService.vicariate(), select: (result) => result.data })
