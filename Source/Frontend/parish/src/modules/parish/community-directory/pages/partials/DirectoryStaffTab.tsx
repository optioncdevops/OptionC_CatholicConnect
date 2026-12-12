import { ContactCard, Icon } from '@app/components/ui'
import { Mail } from '@app/components/icons/fontAwesome'
import { useCommunityDirectoryStaff } from '../../hooks/useCommunityDirectory'
import DirectoryCardGrid from './DirectoryCardGrid'
import DirectoryMessageButton from './DirectoryMessageButton'

/** Parish Staff tab: one card per staff member who is not archived (name, role, email), 24 at a time. */
export default function DirectoryStaffTab() {
  //#region Hooks
  const staff = useCommunityDirectoryStaff()
  //#endregion

  //#region Render
  const items = staff.data?.items ?? []
  return (
    <DirectoryCardGrid
      id="gridDirectoryStaff"
      loading={staff.isLoading}
      error={staff.error}
      isEmpty={items.length === 0}
      emptyTitle="No Staff Found"
      emptyDescription="This parish has no staff listed yet."
      hasMore={staff.hasNextPage}
      loadingMore={staff.isFetchingNextPage}
      onMore={() => void staff.fetchNextPage()}
    >
      {items.map((person) => (
        <ContactCard
          key={person.userId}
          id={`cardStaff${String(person.userId)}`}
          title={person.fullName || person.name}
          subtitle={person.roleName ?? undefined}
          lines={person.email ? [{ id: `txtStaffEmail${String(person.userId)}`, icon: <Icon as={Mail} />, text: person.email }] : []}
          emptyText="No contact details shared."
          actions={person.messageUserId === null ? undefined : <DirectoryMessageButton id={`ibtnMessageStaff${String(person.userId)}`} userId={person.messageUserId} name={person.fullName || person.name} />}
        />
      ))}
    </DirectoryCardGrid>
  )
  //#endregion
}
