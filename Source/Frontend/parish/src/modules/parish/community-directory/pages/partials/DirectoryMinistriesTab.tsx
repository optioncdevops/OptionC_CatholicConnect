import { useState } from 'react'
import { Row } from '@app/components/layout'
import { Badge, Button, ContactCard, Icon } from '@app/components/ui'
import { CircleCheck, HandHeart, HeartHandshake, UserRound, UsersRound } from '@app/components/icons/fontAwesome'
import { useCommunityDirectoryMinistries } from '../../hooks/useCommunityDirectory'
import type { CommunityDirectoryMinistry, CommunityDirectoryMinistryKind } from '../../types/CommunityDirectory.types'
import { memberCountText, ministryHeadName } from '../../utils/communityDirectoryUtils'
import DirectoryCardGrid from './DirectoryCardGrid'
import DirectoryMessageButton from './DirectoryMessageButton'
import { MinistryInterestModal } from './MinistryInterestModal'

interface DirectoryMinistriesTabProps {
  /** 1 lists the associations (Ministries tab), 4 the communities (Groups tab). */
  kind: CommunityDirectoryMinistryKind
}

/**
 * Ministries and Groups tabs: one card per association or community with its leaders and member count, 24 at a time. A card the signed-in user
 * serves in shows "You Serve Here"; any other active one has "I'm Interested" (a portal message to its leader), "Interest Sent" once sent. A card whose head
 * signs in has a Message button to the head.
 */
export default function DirectoryMinistriesTab({ kind }: DirectoryMinistriesTabProps) {
  //#region Hooks
  const ministries = useCommunityDirectoryMinistries(kind)
  //#endregion

  //#region States
  const [interestIn, setInterestIn] = useState<CommunityDirectoryMinistry | null>(null)
  //#endregion

  //#region Render
  const isGroup = kind === 4
  const items = ministries.data?.items ?? []
  return (
    <>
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
          badge={ministry.isMine ? <Badge tone="primary">You Serve Here</Badge> : undefined}
          highlighted={ministry.isMine}
          actions={(
            <Row gap={2}>
              {ministry.isMine || !ministry.isActive ? null : ministry.interestSent
                ? <Button id={`btnInterestSent${String(ministry.id)}`} size="sm" variant="outline" startIcon={<Icon as={CircleCheck} />} disabled>Interest Sent</Button>
                : <Button id={`btnInterested${String(ministry.id)}`} size="sm" variant="outline" startIcon={<Icon as={HandHeart} />} onClick={() => { setInterestIn(ministry) }}>I'm Interested</Button>}
              <DirectoryMessageButton id={`ibtnMessageMinistry${String(ministry.id)}`} userId={ministry.leaderUserId} name={ministryHeadName(ministry.name)} />
            </Row>
          )}
        />
      ))}
    </DirectoryCardGrid>
    <MinistryInterestModal ministry={interestIn} onClose={() => { setInterestIn(null) }} />
    </>
  )
  //#endregion
}
