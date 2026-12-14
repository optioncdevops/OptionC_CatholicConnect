import { ContactCard, Icon } from '@app/components/ui'
import { HeartHandshake, UserRound, UsersRound } from '@app/components/icons/fontAwesome'
import { useCommunityDirectoryMinistries } from '../../hooks/useCommunityDirectory'
import type { CommunityDirectoryMinistryKind } from '../../types/CommunityDirectory.types'
import { memberCountText } from '../../utils/communityDirectoryUtils'
import DirectoryCardGrid from './DirectoryCardGrid'

interface DirectoryMinistriesTabProps {
  /** 1 lists the associations (Ministries tab), 4 the communities (Groups tab). */
  kind: CommunityDirectoryMinistryKind
}

/** Ministries and Groups tabs: one card per association or community with its leaders and member count, 24 at a time. */
export default function DirectoryMinistriesTab({ kind }: DirectoryMinistriesTabProps) {
  //#region Hooks
  const ministries = useCommunityDirectoryMinistries(kind)
  //#endregion

  //#region Render
  const isGroup = kind === 4
  const items = ministries.data?.items ?? []
  return (
    <DirectoryCardGrid
      id={isGroup ? 'gridDirectoryGroups' : 'gridDirectoryMinistries'}
      loading={ministries.isLoading}
      error={ministries.error}
      isEmpty={items.length === 0}
      emptyTitle={isGroup ? 'No Groups Found' : 'No Ministries Found'}
      emptyDescription={isGroup ? 'This parish has no active groups yet.' : 'This parish has no active ministries yet.'}
      hasMore={ministries.hasNextPage}
      loadingMore={ministries.isFetchingNextPage}
      onMore={() => void ministries.fetchNextPage()}
    >
      {items.map((ministry) => (
        <ContactCard
          key={ministry.id}
          id={`cardMinistry${String(ministry.id)}`}
          title={ministry.name}
          icon={<Icon as={isGroup ? UsersRound : HeartHandshake} />}
          iconTone={isGroup ? 'gold' : 'primary'}
          description={ministry.description ?? undefined}
          lines={ministry.leaderNames ? [{ id: `txtMinistryLeaders${String(ministry.id)}`, icon: <Icon as={UserRound} />, text: ministry.leaderNames }] : []}
          meta={memberCountText(ministry.memberCount)}
        />
      ))}
    </DirectoryCardGrid>
  )
  //#endregion
}
