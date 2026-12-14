import { errorMessage } from '@app/api/unwrapEnvelope'
import { DetailList, Grid, Heading, Row, Stack, Text } from '@app/components/layout'
import { Alert, Badge, ContactCard, EmptyState, Icon, PrimaryCard, Skeleton } from '@app/components/ui'
import { Church, Clock } from '@app/components/icons/fontAwesome'
import { joinFilled } from '@app/utilities/valueConvert'
import { useCommunityDirectoryParish } from '../../hooks/useCommunityDirectory'
import { COMMUNITY_DIRECTORY_PAGE_TITLE, addressText, massTimeText } from '../../utils/communityDirectoryUtils'
import DirectoryContactsCard from './DirectoryContactsCard'
import DirectoryMessageButton from './DirectoryMessageButton'

/** Parish tab: the parish card (address, phones, email, website, patron), its priests, its recurring Mass times and "Who To Contact For" (script 868). */
export default function DirectoryParishTab() {
  //#region Hooks
  const parish = useCommunityDirectoryParish()
  //#endregion

  //#region Render
  if (parish.error) return <Alert tone="danger" title={COMMUNITY_DIRECTORY_PAGE_TITLE}>{errorMessage(parish.error)}</Alert>
  if (parish.isLoading) return <Skeleton height="lg" />
  const info = parish.data?.parish
  if (!info) return <EmptyState title="No Parish Found" description="The parish of your account could not be found." compact />

  const clergy = parish.data?.clergy ?? []
  const massTimes = parish.data?.massTimes ?? []
  return (
    <Stack gap={6}>
      <PrimaryCard id="cardDirectoryParish">
        <Stack gap={4}>
          <Stack gap={1}>
            <Row><Badge tone="primary">Your Parish</Badge></Row>
            <Heading id="txtDirectoryParishName" level={3}>{info.name}</Heading>
            <Text tone="muted">{joinFilled([info.dioceseName, info.vicariateName], ' · ')}</Text>
          </Stack>
          <DetailList
            compact
            id="listDirectoryParish"
            items={[
              { id: 'txtDirectoryParishAddress', label: 'Address', value: addressText([info.addressLine1, info.addressLine2, info.city, info.stateName, info.zipCode]) },
              { id: 'txtDirectoryParishOffice', label: 'Main Office', value: info.landline },
              { id: 'txtDirectoryParishMobile', label: 'Mobile', value: info.mobile },
              { id: 'txtDirectoryParishEmail', label: 'Email', value: info.email },
              { id: 'txtDirectoryParishWebsite', label: 'Website', value: info.website },
              { id: 'txtDirectoryParishPatron', label: 'Patron', value: info.patron },
            ]}
          />
        </Stack>
      </PrimaryCard>
      <Grid cols={2}>
        <PrimaryCard id="cardDirectoryClergy" title="Clergy">
          {clergy.length === 0 ? (
            <EmptyState title="No Clergy Listed" compact />
          ) : (
            <Stack gap={3}>
              {clergy.map((priest) => (
                <ContactCard
                  key={priest.id}
                  id={`cardClergy${String(priest.id)}`}
                  title={priest.name}
                  subtitle={priest.roleName ?? undefined}
                  actions={priest.messageUserId === null ? undefined : <DirectoryMessageButton id={`ibtnMessageClergy${String(priest.id)}`} userId={priest.messageUserId} name={priest.name} />}
                />
              ))}
            </Stack>
          )}
        </PrimaryCard>
        <PrimaryCard id="cardDirectoryMassTimes" title="Mass Times">
          {massTimes.length === 0 ? (
            <EmptyState title="No Mass Times Listed" compact />
          ) : (
            <Stack gap={3}>
              {massTimes.map((mass) => (
                <ContactCard
                  key={mass.id}
                  id={`cardMass${String(mass.id)}`}
                  title={massTimeText(mass)}
                  icon={<Icon as={Clock} />}
                  description={mass.note ?? undefined}
                  lines={[{ id: `txtMassPlace${String(mass.id)}`, icon: <Icon as={Church} />, text: mass.placeName }]}
                />
              ))}
            </Stack>
          )}
        </PrimaryCard>
      </Grid>
      <DirectoryContactsCard />
    </Stack>
  )
  //#endregion
}
