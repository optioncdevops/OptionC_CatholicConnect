import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { religiousCongregationService } from '../services/religiousCongregationService'
import type { ParishCongregationQuery } from '../types/ReligiousCongregation.types'

/** Query keys of the Religious Congregations module; each list key holds the whole query. */
export const religiousCongregationKeys = {
  all: ['religiousCongregations'] as const,
  congregations: (query: ParishCongregationQuery) => ['religiousCongregations', 'congregations', query] as const,
  serving: (query: ParishCongregationQuery) => ['religiousCongregations', 'serving', query] as const,
  detail: (id: number) => ['religiousCongregations', 'detail', id] as const,
}

/** One page of the Congregations tab; the previous rows stay on screen while the next page loads. */
export const useParishCongregations = (query: ParishCongregationQuery) =>
  useQuery({
    queryKey: religiousCongregationKeys.congregations(query),
    queryFn: () => religiousCongregationService.congregations(query),
    select: (result) => result.data,
    placeholderData: keepPreviousData,
  })

/** One page of the Religious Serving Here tab. */
export const useReligiousServing = (query: ParishCongregationQuery) =>
  useQuery({
    queryKey: religiousCongregationKeys.serving(query),
    queryFn: () => religiousCongregationService.serving(query),
    select: (result) => result.data,
    placeholderData: keepPreviousData,
  })

/** One related congregation for the View dialog; nothing is read without an id. */
export const useParishCongregation = (id: number | undefined) =>
  useQuery({ queryKey: religiousCongregationKeys.detail(id ?? 0), queryFn: () => religiousCongregationService.congregation(id ?? 0), select: (result) => result.data, enabled: Boolean(id) })
