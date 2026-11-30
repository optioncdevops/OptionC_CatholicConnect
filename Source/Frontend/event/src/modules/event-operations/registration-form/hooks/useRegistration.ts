import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { registrationService } from '../services/registrationService'
import type { RegistrationEventPickQuery, RegistrationFormInput, RegistrationSettingsInput } from '../types/Registration.types'

/** Query keys of the registration module: one place, so a mutation invalidates exactly what it changed. */
export const registrationKeys = {
  settings: (eventId: number) => ['registration', 'settings', eventId] as const,
  form: (eventId: number) => ['registration', 'form', eventId] as const,
  events: (query: RegistrationEventPickQuery) => ['registration', 'events', query] as const,
}

/** The registration settings of the event, read every time the page opens. No event, no call. */
export const useRegistrationSettings = (eventId: number | undefined) =>
  useQuery({
    queryKey: registrationKeys.settings(eventId ?? 0),
    queryFn: () => registrationService.settings(eventId ?? 0),
    select: (result) => result.data,
    enabled: eventId !== undefined,
    gcTime: 0,
    refetchOnWindowFocus: false,
  })

/** The registration form of the event, read every time the page opens. No event, no call. */
export const useRegistrationForm = (eventId: number | undefined) =>
  useQuery({
    queryKey: registrationKeys.form(eventId ?? 0),
    queryFn: () => registrationService.form(eventId ?? 0),
    select: (result) => result.data,
    enabled: eventId !== undefined,
    gcTime: 0,
    refetchOnWindowFocus: false,
  })

/** The first page of the events that match the typed text, for the event picker; the previous page stays while the next one loads. */
export const useRegistrationEventPicks = (query: RegistrationEventPickQuery) =>
  useQuery({ queryKey: registrationKeys.events(query), queryFn: () => registrationService.events(query), select: (result) => result.data.items, placeholderData: keepPreviousData })

/** A save of the settings answers with the `ApiResult` for the page's toast; the settings refetch. */
export function useSaveRegistrationSettings() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, input }: { eventId: number; input: RegistrationSettingsInput }): Promise<ApiResult<null>> => registrationService.saveSettings(eventId, input),
    onSuccess: (_result, { eventId }) => client.invalidateQueries({ queryKey: registrationKeys.settings(eventId) }),
  })
}

/** A save of the whole form answers with the `ApiResult` for the page's toast; the form refetches (the new questions get their ids). */
export function useSaveRegistrationForm() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, input }: { eventId: number; input: RegistrationFormInput }): Promise<ApiResult<null>> => registrationService.saveForm(eventId, input),
    onSuccess: (_result, { eventId }) => client.invalidateQueries({ queryKey: registrationKeys.form(eventId) }),
  })
}

/** A delete of one saved question answers with the `ApiResult` for the page's toast; the editor removes the row itself (unsaved edits stay). */
export function useDeleteRegistrationQuestion() {
  return useMutation({
    mutationFn: ({ eventId, id }: { eventId: number; id: number }): Promise<ApiResult<null>> => registrationService.removeQuestion(eventId, id),
  })
}
