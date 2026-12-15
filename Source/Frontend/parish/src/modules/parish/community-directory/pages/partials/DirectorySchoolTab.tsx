import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DetailList, Grid, Heading, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Avatar, Badge, Button, ContactCard, EmptyState, Icon, PrimaryCard, Skeleton } from '@app/components/ui'
import { RowList } from '@app/components/workspace'
import { Phone } from '@app/components/icons/fontAwesome'
import { useCommunityDirectorySchools } from '../../hooks/useCommunityDirectory'
import { COMMUNICATION_CENTER_PATH, COMMUNITY_DIRECTORY_PAGE_TITLE, addressText, childClassText, phoneText, schoolOfficeMessageState } from '../../utils/communityDirectoryUtils'
import DirectoryMessageButton from './DirectoryMessageButton'

/**
 * School tab: per school of the parish, the school card (address and contacts) beside its leadership (President, Vice President, Dean: the API decides),
 * then the teachers and staff with their class; the school card ends with "Message The School Office" (to the first leader who signs in, else the parish office); a teacher of one of the signed-in user's children (matched by the API) comes first, with a green badge naming the child.
 */
export default function DirectorySchoolTab() {
  //#region Hooks
  const navigate = useNavigate()
  const schools = useCommunityDirectorySchools()
  //#endregion

  //#region Render
  if (schools.error) return <Alert tone="danger" title={COMMUNITY_DIRECTORY_PAGE_TITLE}>{errorMessage(schools.error)}</Alert>
  if (schools.isLoading) return <Skeleton height="lg" />
  const list = schools.data ?? []
  if (list.length === 0) return <EmptyState title="No Schools Found" description="No school is linked to this parish yet." compact />

  return (
    <Stack gap={6}>
      {list.map((school) => {
        const leaders = school.staff.filter((person) => person.isLeader)
        const others = school.staff.filter((person) => !person.isLeader)
        const key = String(school.id)
        return (
          <Stack key={school.id} gap={6}>
            <Grid cols={2}>
              <PrimaryCard id={`cardSchool${key}`}>
                <Stack gap={4}>
                  <Stack gap={1}>
                    <Heading id={`txtSchoolName${key}`} level={3}>{school.name}</Heading>
                  </Stack>
                  <DetailList
                    compact
                    id={`listSchool${key}`}
                    items={[
                      { id: `txtSchoolAddress${key}`, label: 'Address', value: addressText([school.addressLine1, school.addressLine2, school.city, school.stateName, school.zipCode]) },
                      { id: `txtSchoolPhone${key}`, label: 'Phone', value: phoneText(school.phone) },
                      { id: `txtSchoolWebsite${key}`, label: 'Website', value: school.website },
                    ]}
                  />
                  <Row gap={2}>
                    <Button id={`btnMessageSchoolOffice${key}`} variant="primary" size="sm" onClick={() => { void navigate(COMMUNICATION_CENTER_PATH, { state: schoolOfficeMessageState(school) }) }}>Message The School Office</Button>
                  </Row>
                </Stack>
              </PrimaryCard>
              <PrimaryCard id={`cardSchoolLeadership${key}`} title="Leadership">
                {leaders.length === 0 ? (
                  <EmptyState title="No Leadership Listed" compact />
                ) : (
                  <Stack gap={3}>
                    {leaders.map((person) => (
                      <ContactCard
                        key={person.id}
                        id={`cardSchoolLeader${String(person.id)}`}
                        title={person.name}
                        subtitle={person.roleNote ?? person.roleName ?? undefined}
                        lines={[
                          ...(person.phone ? [{ id: `txtSchoolLeaderPhone${String(person.id)}`, icon: <Icon as={Phone} />, text: phoneText(person.phone) }] : []),
                        ]}
                        actions={person.messageUserId === null ? undefined : <DirectoryMessageButton id={`ibtnMessageSchoolLeader${String(person.id)}`} userId={person.messageUserId} name={person.name} />}
                      />
                    ))}
                  </Stack>
                )}
              </PrimaryCard>
            </Grid>
            <PrimaryCard id={`cardSchoolStaff${key}`} title="Teachers And Staff">
              {others.length === 0 ? (
                <EmptyState title="No Teachers Listed" compact />
              ) : (
                <Stack gap={3}>
                  <Show when={others.some((person) => person.childNames !== null)}>
                    <Text size="sm" tone="muted">Your children's classes are highlighted.</Text>
                  </Show>
                  <RowList
                    id={`rowSchool${key}Staff`}
                    items={others.map((person) => ({
                      id: String(person.id),
                      primary: person.name,
                      secondary: person.roleNote ?? person.email ?? undefined,
                      leading: <Avatar name={person.name} size="sm" />,
                      action: (
                        <Row gap={2}>
                          {person.childNames && <Badge tone="success">{childClassText(person.childNames)}</Badge>}
                          <DirectoryMessageButton id={`ibtnMessageSchoolStaff${String(person.id)}`} userId={person.messageUserId} name={person.name} />
                        </Row>
                      ),
                    }))}
                  />
                </Stack>
              )}
            </PrimaryCard>
          </Stack>
        )
      })}
    </Stack>
  )
  //#endregion
}
