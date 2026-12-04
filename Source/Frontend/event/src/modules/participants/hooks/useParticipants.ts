import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { participantService } from '../services/participantService'
import type { ParticipantQuery } from '../types/Participant.types'

/** Query keys of the participants module: one place. The list key holds the whole query. */
export const participantKeys = {
  list: (query: ParticipantQuery) => ['participants', 'list', query] as const,
}

/** One page of the participants of the organization; the previous rows stay on screen while the next page loads. */
export const useParticipantList = (query: ParticipantQuery) =>
  useQuery({ queryKey: participantKeys.list(query), queryFn: () => participantService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })
