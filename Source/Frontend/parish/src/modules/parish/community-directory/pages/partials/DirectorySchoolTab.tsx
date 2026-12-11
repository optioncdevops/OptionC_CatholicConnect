import { errorMessage } from '@app/api/unwrapEnvelope'
import { DetailList, Grid, Heading, Row, Stack } from '@app/components/layout'
import { Alert, Avatar, Badge, ContactCard, EmptyState, Icon, PrimaryCard, Skeleton } from '@app/components/ui'
import { RowList } from '@app/components/workspace'
import { Mail, Phone } from '@app/components/icons/fontAwesome'
import { useCommunityDirectorySchools } from '../../hooks/useCommunityDirectory'
import { COMMUNITY_DIRECTORY_PAGE_TITLE, addressText } from '../../utils/communityDirectoryUtils'

/**
 * School tab: per school of the parish, the school card (address and contacts) beside its leadership (President, Vice President, Dean: the API decides),
 * then the teachers and staff with their class.
 */
export default function DirectorySchoolTab() {
  //#region Hooks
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
                    <Row><Badge tone="gold">{school.typeName}</Badge></Row>
                    <Heading id={`txtSchoolName${key}`} level={3}>{school.name}</Heading>
                  </Stack>
                  <DetailList
                    id={`listSchool${key}`}
                    items={[
                      { id: `txtSchoolAddress${key}`, label: 'Address', value: addressText([school.addressLine1, school.addressLine2, school.city, school.stateName, school.zipCode]) },
                      { id: `txtSchoolPhone${key}`, label: 'Phone', value: school.phone },
                      { id: `txtSchoolEmail${key}`, label: 'Email', value: school.email },
                      { id: `txtSchoolWebsite${key}`, label: 'Website', value: school.website },
                    ]}
                  />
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
                          ...(person.phone ? [{ id: `txtSchoolLeaderPhone${String(person.id)}`, icon: <Icon as={Phone} />, text: person.phone }] : []),
                          ...(person.email ? [{ id: `txtSchoolLeaderEmail${String(person.id)}`, icon: <Icon as={Mail} />, text: person.email }] : []),
                        ]}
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
                <RowList
                  id={`rowSchool${key}Staff`}
                  items={others.map((person) => ({
                    id: String(person.id),
                    primary: person.name,
                    secondary: person.roleNote ?? person.email ?? undefined,
                    leading: <Avatar name={person.name} size="sm" />,
                    badge: person.roleName ?? undefined,
                  }))}
                />
              )}
            </PrimaryCard>
          </Stack>
        )
      })}
    </Stack>
  )
  //#endregion
}
