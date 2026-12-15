import { useNavigate } from 'react-router-dom'
import { Settings } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Alert, Button, EmptyState, Icon, PrimaryCard, Skeleton } from '@app/components/ui'
import { RowList } from '@app/components/workspace'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useCommunityDirectoryMinistries, useDirectoryContacts } from '../../hooks/useCommunityDirectory'
import { COMMUNITY_DIRECTORY_PAGE_TITLE, COMMUNITY_DIRECTORY_PATH, DIRECTORY_CONTACTS_PATH, contactDetailText, ministryHeadName, ministryMessageSubject, ministryOfficeName } from '../../utils/communityDirectoryUtils'
import DirectoryMessageButton from './DirectoryMessageButton'

/**
 * Parish tab, "Who To Contact For" (script 868): the topics the parish keeps and who to contact for each, with a Message icon when the topic names a priest or
 * staff member who signs in, then the parish's associations (the Ministries tab) with their heads and a Message icon on each: to the head when the head signs
 * in, else to the parish office (subject "About {Name}"). A
 * Read/Write role on the directory gets a Manage button (`/directory-contacts`, the topics only); for any other role the card is hidden while both lists are empty.
 */
export default function DirectoryContactsCard() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(COMMUNITY_DIRECTORY_PATH)
  const contacts = useDirectoryContacts()
  const associations = useCommunityDirectoryMinistries(1)
  //#endregion

  //#region Render
  const rows = contacts.data ?? []
  const heads = (associations.data?.items ?? []).filter((ministry) => ministry.isActive)
  const loading = contacts.isLoading || associations.isLoading
  const error = contacts.error ?? associations.error
  if (!access.canWrite && !loading && !error && rows.length === 0 && heads.length === 0) return null
  const manage = access.canWrite
    ? <Button id="btnManageDirectoryContacts" variant="outline" size="sm" startIcon={<Icon as={Settings} />} onClick={() => { void navigate(DIRECTORY_CONTACTS_PATH) }}>Manage</Button>
    : undefined

  return (
    <PrimaryCard id="cardDirectoryContacts" title="Who To Contact For" actions={manage}>
      {error ? (
        <Alert tone="danger" title={COMMUNITY_DIRECTORY_PAGE_TITLE}>{errorMessage(error)}</Alert>
      ) : loading ? (
        <Skeleton height="lg" />
      ) : rows.length === 0 && heads.length === 0 ? (
        <EmptyState compact title="No Topics Listed" description="Add the topics parishioners ask about and who to contact for each." />
      ) : (
        <RowList
          id="rowDirectoryContacts"
          items={[
            ...rows.map((contact) => ({
              id: String(contact.id),
              primary: contact.topic,
              secondary: contactDetailText(contact),
              action: contact.canMessage && contact.messageUserId !== null
                ? <DirectoryMessageButton id={`ibtnMessageContact${String(contact.id)}`} userId={contact.messageUserId} name={contact.messageUserName ?? contact.contactName} />
                : undefined,
            })),
            ...heads.map((ministry) => ({
              id: `association${String(ministry.id)}`,
              primary: ministry.name,
              secondary: ministry.leaderNames ?? 'No head listed',
              action: (
                <DirectoryMessageButton id={`ibtnMessageAssociation${String(ministry.id)}`} userId={ministry.leaderUserId} toOffice subject={ministryMessageSubject(ministry.name)}
                  name={ministry.leaderUserId === null ? ministryOfficeName(ministry.name) : ministryHeadName(ministry.name)} />
              ),
            })),
          ]}
        />
      )}
      {associations.hasNextPage && !error && (
        <Button id="btnMoreDirectoryAssociations" variant="ghost" size="sm" loading={associations.isFetchingNextPage} onClick={() => { void associations.fetchNextPage() }}>Show More</Button>
      )}
    </PrimaryCard>
  )
  //#endregion
}
