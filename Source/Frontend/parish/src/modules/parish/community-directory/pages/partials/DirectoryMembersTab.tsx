import { useState } from 'react'
import { Stack } from '@app/components/layout'
import { Badge, ContactCard, Icon, LetterFilter } from '@app/components/ui'
import { HeartHandshake, Mail, MapPin, Phone } from '@app/components/icons/fontAwesome'
import { useCommunityDirectoryFamilies, useCommunityDirectoryLetters } from '../../hooks/useCommunityDirectory'
import { addressText, familyTitle, memberCountText } from '../../utils/communityDirectoryUtils'
import DirectoryCardGrid from './DirectoryCardGrid'
import DirectoryMessageButton from './DirectoryMessageButton'

/**
 * Members tab: the households that chose to be listed, as cards with only the details each one shares (the API decides), filtered by the first letter of the
 * family name, 24 at a time. A household chooses its listing in Account & Security, Privacy Settings (profile module).
 */
export default function DirectoryMembersTab() {
  //#region States
  const [letter, setLetter] = useState('')
  //#endregion

  //#region Hooks
  const letters = useCommunityDirectoryLetters()
  const families = useCommunityDirectoryFamilies(letter)
  //#endregion

  //#region Render
  const items = families.data?.items ?? []
  return (
    <Stack gap={4}>
      <LetterFilter id="filterDirectoryLetter" ariaLabel="Filter Households By Letter" available={letters.data ?? []} value={letter} onChange={setLetter} />
      <DirectoryCardGrid
        id="gridDirectoryMembers"
        loading={families.isLoading}
        error={families.error ?? letters.error}
        isEmpty={items.length === 0}
        emptyTitle="No Households Found"
        emptyDescription="Households appear here once they choose to be listed in the directory."
        hasMore={families.hasNextPage}
        loadingMore={families.isFetchingNextPage}
        onMore={() => void families.fetchNextPage()}
      >
        {items.map((family) => {
          const key = String(family.id)
          return (
            <ContactCard
              key={family.id}
              id={`cardFamily${key}`}
              title={familyTitle(family.name)}
              avatarName={family.name}
              subtitle={family.headName ?? undefined}
              description={family.childrenNames ?? undefined}
              badge={family.isMine ? <Badge tone="primary">You</Badge> : <Badge tone="neutral">{memberCountText(family.memberCount)}</Badge>}
              highlighted={family.isMine}
              lines={[
                ...(family.homePhone ? [{ id: `txtFamilyPhone${key}`, icon: <Icon as={Phone} />, text: family.homePhone }] : []),
                ...(family.email ? [{ id: `txtFamilyEmail${key}`, icon: <Icon as={Mail} />, text: family.email }] : []),
                ...(family.city || family.streetAddress ? [{ id: `txtFamilyAddress${key}`, icon: <Icon as={MapPin} />, text: addressText([family.streetAddress, family.city, family.stateName]) }] : []),
                ...(family.ministryNames ? [{ id: `txtFamilyMinistries${key}`, icon: <Icon as={HeartHandshake} />, text: family.ministryNames }] : []),
              ]}
              emptyText="No contact details shared."
              meta={family.isMine ? memberCountText(family.memberCount) : undefined}
              actions={family.messageUserId === null ? undefined : <DirectoryMessageButton id={`ibtnMessageFamily${key}`} userId={family.messageUserId} name={familyTitle(family.name)} />}
            />
          )
        })}
      </DirectoryCardGrid>
    </Stack>
  )
  //#endregion
}
