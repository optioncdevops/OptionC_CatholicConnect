import { Pencil } from 'lucide-react'
import { useNavigate, useParams } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Grid, PageHeader, Row, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, Card, Icon, PageSpinner } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { ParishStatusBadge } from '../components/ParishStatusBadge'
import { useParish } from '../hooks/useParishes'

function Fact({ label, value }: { label: string; value: string }) {
  return (
    <Stack gap={0}>
      <Text size="xs" tone="muted">{label}</Text>
      <Text weight="medium">{value || '-'}</Text>
    </Stack>
  )
}

export default function ParishDetailPage() {
  const { id } = useParams()
  const navigate = useNavigate()
  const { data, isLoading, error } = useParish(id)

  if (isLoading) return <PageSpinner />
  if (error || !data) return <Alert tone="danger" title="Could not load the parish">{errorMessage(error, 'The parish was not found.')}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader
        title={data.name}
        description={`${data.city} - ${data.diocese}`}
        breadcrumbs={[{ label: 'Home', to: '/' }, { label: 'Parishes', to: '/parishes' }, { label: data.name }]}
        actions={<Button startIcon={<Icon as={Pencil} />} onClick={() => { void navigate(`/parishes/${data.id}/edit`) }}>Edit</Button>}
      />
      <Grid cols="2-1">
        <Card title="Details" actions={<ParishStatusBadge status={data.status} />}>
          <Stack gap={5}>
            <Text tone="muted">{data.description}</Text>
            <Grid cols={3}>
              <Fact label="Pastor" value={data.priest} />
              <Fact label="Email" value={data.email} />
              <Fact label="Phone" value={data.phone} />
              <Fact label="Members" value={data.members.toLocaleString()} />
              <Fact label="Founded" value={formatDate(data.foundedOn)} />
              <Fact label="Languages" value={data.languages.join(', ')} />
            </Grid>
          </Stack>
        </Card>
        <Card title="Services">
          <Row wrap gap={2}>
            {data.services.length === 0 ? <Text tone="muted">None listed</Text> : data.services.map((s) => <Badge key={s} tone="primary">{s}</Badge>)}
            {data.tags.map((t) => <Badge key={t} tone="gold">{t}</Badge>)}
          </Row>
        </Card>
      </Grid>
    </Stack>
  )
}
