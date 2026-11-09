import { ArrowLeft, Pencil } from 'lucide-react'
import { useNavigate, useParams } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Grid, PageHeader, Row, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, Card, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { CLERGY_ROLE, type ParishClergyMember } from '@app/types/parish'
import { formatDate } from '@app/utilities/dateFormat'
import { MissionParishGrid } from '../components/MissionParishGrid'
import { useParish } from '../hooks/useParishes'

const PAGE_TITLE = 'Parish Profile'

function Fact({ label, value }: { label: string; value: string | null | undefined }) {
  return (
    <Stack gap={0}>
      <Text size="xs" tone="muted">{label}</Text>
      <Text weight="medium">{value || '-'}</Text>
    </Stack>
  )
}

const namesOf = (clergy: ParishClergyMember[], roleId: number) => clergy.filter((member) => member.roleId === roleId).map((member) => member.name).join(', ')

/**
 * The profile of one parish (legacy `/parish-profile/:id`, read only): its details, administrator login, pastor and clergy, history and
 * mission parishes, from one call. The legacy count tiles and the pastor history come with the modules that own that data.
 */
export default function ParishProfilePage() {
  const params = useParams()
  const id = params.id ? Number(params.id) : undefined
  const navigate = useNavigate()
  const access = useFeatureAccess('/parishes')
  const missionAccess = useFeatureAccess('/mission-parishes')
  const { data, isLoading, error } = useParish(id)

  if (isLoading) return <PageSpinner />
  if (error || !data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
  const { parish, administrator, clergy, missionParishes } = data
  const address = [parish.addressLine1, parish.addressLine2, parish.city, `${parish.stateName} ${parish.zipCode}`, parish.countryName].filter(Boolean).join(', ')

  return (
    <Stack gap={6}>
      <PageHeader
        title={parish.name}
        description={parish.vicariateName ? `${parish.patron} - ${parish.vicariateName}` : parish.patron}
        breadcrumbs={[{ label: 'Home', to: '/' }, { label: 'Parish Details', to: '/parishes' }, { label: parish.name }]}
        actions={
          <Row gap={2}>
            <Button variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate('/parishes') }}>Back</Button>
            {access.canWrite ? <Button startIcon={<Icon as={Pencil} />} onClick={() => { void navigate(`/parishes/${String(parish.id)}/edit`) }}>Edit</Button> : null}
          </Row>
        }
      />
      <Grid cols="2-1">
        <Card title="Parish Details" actions={<Badge tone="primary">{parish.code}</Badge>}>
          <Grid cols={3}>
            <Fact label="Patron" value={parish.patron} />
            <Fact label="Vicariate Name" value={parish.vicariateName} />
            <Fact label="Pastor" value={parish.pastorName} />
            <Fact label="Start Date" value={formatDate(parish.startedOn)} />
            <Fact label="Establishment Date" value={formatDate(parish.establishedOn)} />
            <Fact label="Mobile Number" value={parish.mobile} />
            <Fact label="Phone (Landline)" value={parish.landline} />
            <Fact label="Email" value={parish.email} />
            <Fact label="Website" value={parish.website} />
          </Grid>
        </Card>
        <Stack gap={6}>
          <Card title="Clergy">
            <Stack gap={4}>
              <Fact label="Pastor" value={parish.pastorName} />
              <Fact label="Associate Pastors" value={namesOf(clergy, CLERGY_ROLE.associatePastor)} />
              <Fact label="Assistant Pastors" value={namesOf(clergy, CLERGY_ROLE.assistantPastor)} />
            </Stack>
          </Card>
          <Card title="User Account">
            <Stack gap={4}>
              <Fact label="Name" value={administrator ? [administrator.firstName, administrator.lastName].filter(Boolean).join(' ') : null} />
              <Fact label="Email" value={administrator?.email} />
            </Stack>
          </Card>
        </Stack>
      </Grid>
      <Card title="Address">
        <Grid cols={2}>
          <Fact label="Address" value={address} />
          <Fact label="Landmark" value={parish.landmark} />
        </Grid>
      </Card>
      <Card title="History">
        <Text tone={parish.history ? 'default' : 'muted'}>{parish.history ?? 'No history recorded.'}</Text>
      </Card>
      <Card title="Mission Parish Details" flush>
        <MissionParishGrid rows={missionParishes} canOpen={missionAccess.canRead} />
      </Card>
    </Stack>
  )
}
