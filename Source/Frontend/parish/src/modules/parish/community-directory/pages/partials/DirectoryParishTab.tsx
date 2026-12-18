import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Church, Phone } from '@app/components/icons/fontAwesome'
import { Row, Stack } from '@app/components/layout'
import { DefinitionGrid, IdentityHero, PortalCard } from '@app/components/portal'
import { Alert, Badge, Button, EmptyState, Icon, Skeleton } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { joinFilled } from '@app/utilities/valueConvert'
import { useCommunityDirectoryParish } from '../../hooks/useCommunityDirectory'
import { COMMUNICATION_CENTER_PATH, COMMUNITY_DIRECTORY_PAGE_TITLE, PARISH_OFFICE_NAME, PARISH_PROFILE_PATH, addressText, messageRouteState, phoneText } from '../../utils/communityDirectoryUtils'
import DirectoryContactsCard from './DirectoryContactsCard'

/** Parish tab: the parish card (address, main office, email) and "Who To Contact For" (script 868). The card ends with "Full Parish Profile" (the Parish page, for a role that may open it) and "Message The Office" (New Message to the parish office). No clergy, Mass times, mobile, website or patron, as in the design `directory.html`. */
export default function DirectoryParishTab() {
  //#region Hooks
  const navigate = useNavigate()
  const parish = useCommunityDirectoryParish()
  const profileAccess = useFeatureAccess(PARISH_PROFILE_PATH)
  //#endregion

  //#region Render
  if (parish.error) return <Alert tone="danger" title={COMMUNITY_DIRECTORY_PAGE_TITLE}>{errorMessage(parish.error)}</Alert>
  if (parish.isLoading) return <Skeleton height="lg" />
  const info = parish.data?.parish
  if (!info) return <EmptyState title="No Parish Found" description="The parish of your account could not be found." compact />

  return (
    <Stack gap={6}>
      <IdentityHero
        id="cardDirectoryParish"
        name={info.name}
        eyebrow={joinFilled([info.dioceseName, info.vicariateName], ' · ')}
        leading={<Icon as={Church} size="xl" />}
        actions={
          <Row gap={2} wrap>
            {profileAccess.canRead && <Button id="btnFullParishProfile" variant="primary" size="sm" onClick={() => { void navigate(PARISH_PROFILE_PATH) }}>Full Parish Profile</Button>}
            <Button id="btnMessageParishOffice" variant="outline" size="sm" onClick={() => { void navigate(COMMUNICATION_CENTER_PATH, { state: messageRouteState(null, PARISH_OFFICE_NAME) }) }}>Message The Office</Button>
          </Row>
        }
      >
        <Badge tone="primary">Your Parish</Badge>
      </IdentityHero>
      <PortalCard id="cardDirectoryParishContact" title="Parish Contact" icon={<Icon as={Phone} size="md" />}>
        <DefinitionGrid
          columns={3}
          items={[
            { id: 'txtDirectoryParishAddress', label: 'Address', value: addressText([info.addressLine1, info.addressLine2, info.city, info.stateName, info.zipCode]) },
            { id: 'txtDirectoryParishOffice', label: 'Main Office', value: phoneText(info.landline) },
            { id: 'txtDirectoryParishEmail', label: 'Email', value: info.email },
          ]}
        />
      </PortalCard>
      <DirectoryContactsCard />
    </Stack>
  )
  //#endregion
}
