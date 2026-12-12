import { Heading, Stack } from '@app/components/layout'
import { Badge, ContactCard, Icon } from '@app/components/ui'
import { Briefcase, HeartHandshake, House, Landmark, UsersRound } from '@app/components/icons/fontAwesome'
import { toPascalCase } from '@app/utilities/valueConvert'
import { useCommunityDirectorySearch } from '../../hooks/useCommunityDirectory'
import type { CommunityDirectoryResultType } from '../../types/CommunityDirectory.types'
import { RESULT_TYPE_LABELS } from '../../utils/communityDirectoryUtils'
import DirectoryCardGrid from './DirectoryCardGrid'

/** The icon of each kind of hit. */
const RESULT_ICONS = { family: House, staff: Briefcase, association: HeartHandshake, council: Landmark, community: UsersRound } as const satisfies Record<CommunityDirectoryResultType, unknown>

interface DirectorySearchResultsProps {
  /** The debounced search text (not blank). */
  search: string
}

/** The hits of the banner search across households, staff, ministries, councils and groups, 24 at a time. */
export default function DirectorySearchResults({ search }: DirectorySearchResultsProps) {
  //#region Hooks
  const hits = useCommunityDirectorySearch(search)
  //#endregion

  //#region Render
  const items = hits.data?.items ?? []
  return (
    <Stack gap={4}>
      <Heading id="txtDirectorySearchTitle" level={3}>Search Results</Heading>
      <DirectoryCardGrid
        id="gridDirectorySearch"
        loading={hits.isLoading}
        error={hits.error}
        isEmpty={items.length === 0}
        emptyTitle="No Results Found"
        emptyDescription="Try another name, ministry or group."
        hasMore={hits.hasNextPage}
        loadingMore={hits.isFetchingNextPage}
        onMore={() => void hits.fetchNextPage()}
      >
        {items.map((hit) => (
          <ContactCard
            key={`${hit.resultType}-${String(hit.id)}`}
            id={`cardResult${toPascalCase(hit.resultType)}${String(hit.id)}`}
            title={hit.name}
            icon={<Icon as={RESULT_ICONS[hit.resultType]} />}
            badge={<Badge tone="primary">{RESULT_TYPE_LABELS[hit.resultType]}</Badge>}
            description={hit.detail ?? undefined}
          />
        ))}
      </DirectoryCardGrid>
    </Stack>
  )
  //#endregion
}
