import { useNavigate } from 'react-router-dom'
import { Settings } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Alert, Button, EmptyState, Icon, PrimaryCard, Skeleton } from '@app/components/ui'
import { RowList } from '@app/components/workspace'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useDirectoryContacts } from '../../hooks/useCommunityDirectory'
import { COMMUNITY_DIRECTORY_PAGE_TITLE, COMMUNITY_DIRECTORY_PATH, DIRECTORY_CONTACTS_PATH, contactDetailText } from '../../utils/communityDirectoryUtils'
import DirectoryMessageButton from './DirectoryMessageButton'

/**
 * Parish tab, "Who To Contact For" (script 868): the topics the parish keeps and who to contact for each, with a Message icon when the topic names a priest or
 * staff member who signs in. A Read/Write role on the directory gets a Manage button (`/directory-contacts`); for any other role the card is hidden while the
 * list is empty.
 */
export default function DirectoryContactsCard() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(COMMUNITY_DIRECTORY_PATH)
  const contacts = useDirectoryContacts()
  //#endregion

  //#region Render
  const rows = contacts.data ?? []
  if (!access.canWrite && !contacts.isLoading && !contacts.error && rows.length === 0) return null
  const manage = access.canWrite
    ? <Button id="btnManageDirectoryContacts" variant="outline" size="sm" startIcon={<Icon as={Settings} />} onClick={() => { void navigate(DIRECTORY_CONTACTS_PATH) }}>Manage</Button>
    : undefined

  return (
    <PrimaryCard id="cardDirectoryContacts" title="Who To Contact For" actions={manage}>
      {contacts.error ? (
        <Alert tone="danger" title={COMMUNITY_DIRECTORY_PAGE_TITLE}>{errorMessage(contacts.error)}</Alert>
      ) : contacts.isLoading ? (
        <Skeleton height="lg" />
      ) : rows.length === 0 ? (
        <EmptyState compact title="No Topics Listed" description="Add the topics parishioners ask about and who to contact for each." />
      ) : (
        <RowList
          id="rowDirectoryContacts"
          items={rows.map((contact) => ({
            id: String(contact.id),
            primary: contact.topic,
            secondary: contactDetailText(contact),
            action: contact.canMessage && contact.messageUserId !== null
              ? <DirectoryMessageButton id={`ibtnMessageContact${String(contact.id)}`} userId={contact.messageUserId} name={contact.messageUserName ?? contact.contactName} />
              : undefined,
          }))}
        />
      )}
    </PrimaryCard>
  )
  //#endregion
}
