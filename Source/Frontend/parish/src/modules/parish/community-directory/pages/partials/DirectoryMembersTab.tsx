import { useState } from 'react'
import { Stack } from '@app/components/layout'
import { Badge, ContactCard, Icon, LetterFilter } from '@app/components/ui'
import { Mail, MapPin, Phone } from '@app/components/icons/fontAwesome'
import { useCommunityDirectoryFamilies, useCommunityDirectoryLetters } from '../../hooks/useCommunityDirectory'
import { addressText, familyTitle, memberCountText } from '../../utils/communityDirectoryUtils'
import DirectoryCardGrid from './DirectoryCardGrid'

/** Members tab: the households of the parish as cards, filtered by the first letter of the family name, 24 at a time. */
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
        emptyDescription="No household of the parish matches this letter."
        hasMore={families.hasNextPage}
        loadingMore={families.isFetchingNextPage}
        onMore={() => void families.fetchNextPage()}
      >
        {items.map((family) => (
          <ContactCard
            key={family.id}
            id={`cardFamily${String(family.id)}`}
            title={familyTitle(family.name)}
            avatarName={family.name}
            subtitle={family.headName ?? undefined}
            badge={<Badge tone="neutral">{memberCountText(family.memberCount)}</Badge>}
            lines={[
              ...(family.homePhone ? [{ id: `txtFamilyPhone${String(family.id)}`, icon: <Icon as={Phone} />, text: family.homePhone }] : []),
              ...(family.email ? [{ id: `txtFamilyEmail${String(family.id)}`, icon: <Icon as={Mail} />, text: family.email }] : []),
              ...(family.city ? [{ id: `txtFamilyCity${String(family.id)}`, icon: <Icon as={MapPin} />, text: addressText([family.city, family.stateName]) }] : []),
            ]}
            emptyText="No contact details shared."
          />
        ))}
      </DirectoryCardGrid>
    </Stack>
  )
  //#endregion
}
