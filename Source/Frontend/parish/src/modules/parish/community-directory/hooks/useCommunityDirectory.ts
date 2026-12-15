import { useInfiniteQuery, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult, PagedResult } from '@app/api/unwrapEnvelope'
import { communityDirectoryService } from '../services/communityDirectoryService'
import type { CommunityDirectoryMinistryKind, DirectoryContactInput, DirectoryContactUpdateInput, MinistryInterestInput } from '../types/CommunityDirectory.types'
import { COMMUNITY_DIRECTORY_PAGE_SIZE, nextPageOf } from '../utils/communityDirectoryUtils'

/** Query keys of the Community Directory; a list key holds everything its query sends. */
export const communityDirectoryKeys = {
  all: ['communityDirectory'] as const,
  summary: ['communityDirectory', 'summary'] as const,
  letters: ['communityDirectory', 'letters'] as const,
  families: (letter: string) => ['communityDirectory', 'families', letter] as const,
  staff: ['communityDirectory', 'staff'] as const,
  ministries: (kind: CommunityDirectoryMinistryKind) => ['communityDirectory', 'ministries', kind] as const,
  parish: ['communityDirectory', 'parish'] as const,
  councils: ['communityDirectory', 'councils'] as const,
  meetings: ['communityDirectory', 'meetings'] as const,
  schools: ['communityDirectory', 'schools'] as const,
  search: (search: string) => ['communityDirectory', 'search', search] as const,
  contacts: ['communityDirectory', 'contacts'] as const,
  contact: (id: number) => ['communityDirectory', 'contacts', id] as const,
  contactOptions: ['communityDirectory', 'contactOptions'] as const,
}

/** The rows of every loaded page of a "Show More" list, in order. */
const flatten = <T>(data: { pages: ApiResult<PagedResult<T>>[] }) => ({
  items: data.pages.flatMap((page) => page.data.items),
  totalCount: data.pages.at(-1)?.data.totalCount ?? 0,
})

/** The counts of the directory (the banner figures and the tab badges). */
export const useCommunityDirectorySummary = () =>
  useQuery({ queryKey: communityDirectoryKeys.summary, queryFn: () => communityDirectoryService.summary(), select: (result) => result.data })

/** The first letters of the family names (the A to Z buttons). */
export const useCommunityDirectoryLetters = () =>
  useQuery({ queryKey: communityDirectoryKeys.letters, queryFn: () => communityDirectoryService.letters(), select: (result) => result.data })

/** The families of one letter ('' for all), one page at a time ("Show More"). */
export const useCommunityDirectoryFamilies = (letter: string) =>
  useInfiniteQuery({
    queryKey: communityDirectoryKeys.families(letter),
    queryFn: ({ pageParam }) => communityDirectoryService.families({ pageNumber: pageParam, pageSize: COMMUNITY_DIRECTORY_PAGE_SIZE, letter: letter || undefined }),
    initialPageParam: 1,
    getNextPageParam: (last) => nextPageOf(last.data),
    select: flatten,
  })

/** The staff, one page at a time. */
export const useCommunityDirectoryStaff = () =>
  useInfiniteQuery({
    queryKey: communityDirectoryKeys.staff,
    queryFn: ({ pageParam }) => communityDirectoryService.staff({ pageNumber: pageParam, pageSize: COMMUNITY_DIRECTORY_PAGE_SIZE }),
    initialPageParam: 1,
    getNextPageParam: (last) => nextPageOf(last.data),
    select: flatten,
  })

/** The associations or communities, one page at a time. */
export const useCommunityDirectoryMinistries = (kind: CommunityDirectoryMinistryKind) =>
  useInfiniteQuery({
    queryKey: communityDirectoryKeys.ministries(kind),
    queryFn: ({ pageParam }) => communityDirectoryService.ministries({ pageNumber: pageParam, pageSize: COMMUNITY_DIRECTORY_PAGE_SIZE, kind }),
    initialPageParam: 1,
    getNextPageParam: (last) => nextPageOf(last.data),
    select: flatten,
  })

/** The parish card, clergy and Mass times. */
export const useCommunityDirectoryParish = () =>
  useQuery({ queryKey: communityDirectoryKeys.parish, queryFn: () => communityDirectoryService.parish(), select: (result) => result.data })

/** The councils with their members. */
export const useCommunityDirectoryCouncils = () =>
  useQuery({ queryKey: communityDirectoryKeys.councils, queryFn: () => communityDirectoryService.councils(), select: (result) => result.data })

/** The next and the last council meetings. */
export const useCommunityDirectoryMeetings = () =>
  useQuery({ queryKey: communityDirectoryKeys.meetings, queryFn: () => communityDirectoryService.meetings(), select: (result) => result.data })

/** The schools with their staff. */
export const useCommunityDirectorySchools = () =>
  useQuery({ queryKey: communityDirectoryKeys.schools, queryFn: () => communityDirectoryService.schools(), select: (result) => result.data })

/** The search across the directory, one page at a time; nothing is read while the search is blank. */
export const useCommunityDirectorySearch = (search: string) =>
  useInfiniteQuery({
    queryKey: communityDirectoryKeys.search(search),
    queryFn: ({ pageParam }) => communityDirectoryService.search({ pageNumber: pageParam, pageSize: COMMUNITY_DIRECTORY_PAGE_SIZE, search }),
    initialPageParam: 1,
    getNextPageParam: (last) => nextPageOf(last.data),
    select: flatten,
    enabled: search !== '',
  })

/** The "Who to contact for..." topics (the Parish tab card and the Directory Contacts page). */
export const useDirectoryContacts = () =>
  useQuery({ queryKey: communityDirectoryKeys.contacts, queryFn: () => communityDirectoryService.contacts(), select: (result) => result.data })

/** The topic of the edit form, read from the API every time the form opens. */
export const useDirectoryContact = (id: number | undefined) =>
  useQuery({ queryKey: communityDirectoryKeys.contact(id ?? 0), queryFn: () => communityDirectoryService.contact(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

/** The priests and staff of the Message To select. */
export const useDirectoryContactOptions = () =>
  useQuery({ queryKey: communityDirectoryKeys.contactOptions, queryFn: () => communityDirectoryService.contactOptions(), select: (result) => result.data })

/** An add answers with the `ApiResult` for the page's toast; the topics refetch. */
export function useCreateDirectoryContact() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: DirectoryContactInput): Promise<ApiResult<number>> => communityDirectoryService.createContact(input),
    onSuccess: () => client.invalidateQueries({ queryKey: communityDirectoryKeys.contacts }),
  })
}

/** An update answers with the `ApiResult` for the page's toast; the topics refetch. */
export function useUpdateDirectoryContact() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: DirectoryContactUpdateInput): Promise<ApiResult<null>> => communityDirectoryService.updateContact(input),
    onSuccess: () => client.invalidateQueries({ queryKey: communityDirectoryKeys.contacts }),
  })
}

/** A delete answers with the `ApiResult` for the page's toast; the topics refetch. */
export function useDeleteDirectoryContact() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<null>> => communityDirectoryService.removeContact(id),
    onSuccess: () => client.invalidateQueries({ queryKey: communityDirectoryKeys.contacts }),
  })
}

/** An "I'm Interested" answers with the `ApiResult` for the page's toast; the cards of that kind refetch (the button becomes "Interest Sent"). */
export function useExpressMinistryInterest() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: MinistryInterestInput): Promise<ApiResult<number>> => communityDirectoryService.expressInterest(input),
    onSuccess: (_result, input) => client.invalidateQueries({ queryKey: communityDirectoryKeys.ministries(input.kind) }),
  })
}
