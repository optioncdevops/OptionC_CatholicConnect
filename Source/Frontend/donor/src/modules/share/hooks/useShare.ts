import { useMutation, useQuery } from '@tanstack/react-query'
import { shareService } from '../services/shareService'
import { toTokenInput } from '../utils/shareUtils'

/** The names of a share link; only before sign-in (a signed-in visitor accepts at once). The token is part of the key in memory only. */
export const useShareLink = (token: string, enabled: boolean) =>
  useQuery({ queryKey: ['share-link', token], queryFn: () => shareService.resolve(toTokenInput(token)), select: (result) => result.data, enabled, retry: false })

/** Accepts a share link for the signed-in donor. */
export const useAcceptShareLink = () => useMutation({ mutationFn: (token: string) => shareService.accept(toTokenInput(token)) })
