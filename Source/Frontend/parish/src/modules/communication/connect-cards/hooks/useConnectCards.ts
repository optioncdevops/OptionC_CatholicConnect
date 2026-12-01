import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { connectCardService } from '../services/connectCardService'
import type { ConnectCardInput, ConnectCardQuery } from '../types/ConnectCard.types'

/** Query keys of the Connect Cards module; the list key holds the whole query. */
export const connectCardKeys = {
  all: ['connect-cards'] as const,
  list: (query: ConnectCardQuery) => ['connect-cards', 'list', query] as const,
  detail: (id: number) => ['connect-cards', 'detail', id] as const,
  options: ['connect-cards', 'options'] as const,
  background: (id: number) => ['connect-cards', 'background', id] as const,
  image: (cardId: number, id: number) => ['connect-cards', 'image', cardId, id] as const,
}

export const useConnectCards = (query: ConnectCardQuery) =>
  useQuery({ queryKey: connectCardKeys.list(query), queryFn: () => connectCardService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One card, read every time the form or the view opens. */
export const useConnectCard = (id: number | undefined) =>
  useQuery({ queryKey: connectCardKeys.detail(id ?? 0), queryFn: () => connectCardService.get(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

export const useConnectCardOptions = () =>
  useQuery({ queryKey: connectCardKeys.options, queryFn: () => connectCardService.options(), select: (result) => result.data })

/** The background image of a card as a `Blob` (only when it has one). */
export const useConnectCardBackground = (id: number, enabled: boolean) =>
  useQuery({ queryKey: connectCardKeys.background(id), queryFn: () => connectCardService.background(id), enabled })

/** One gallery image as a `Blob`. */
export const useConnectCardImage = (cardId: number, id: number) =>
  useQuery({ queryKey: connectCardKeys.image(cardId, id), queryFn: () => connectCardService.image(cardId, id) })

/** An add (no id) or an update answers with the `ApiResult`; everything refetches. */
export function useSaveConnectCard() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: ConnectCardInput): Promise<ApiResult<number | null>> => (input.id === undefined ? connectCardService.create(input) : connectCardService.update(input)),
    onSuccess: () => client.invalidateQueries({ queryKey: connectCardKeys.all }),
  })
}

export function useDeleteConnectCard() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (id: number): Promise<ApiResult<null>> => connectCardService.remove(id), onSuccess: () => client.invalidateQueries({ queryKey: connectCardKeys.all }) })
}

export function useAddConnectCardImage() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ cardId, file }: { cardId: number; file: File }): Promise<ApiResult<number>> => connectCardService.addImage(cardId, file),
    onSuccess: () => client.invalidateQueries({ queryKey: connectCardKeys.all }),
  })
}

export function useRemoveConnectCardImage() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ cardId, id }: { cardId: number; id: number }): Promise<ApiResult<null>> => connectCardService.removeImage(cardId, id),
    onSuccess: () => client.invalidateQueries({ queryKey: connectCardKeys.all }),
  })
}