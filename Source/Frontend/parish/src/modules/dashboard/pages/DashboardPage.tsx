import { Church, Users } from 'lucide-react'
import { AreaChartCard, BarChartCard, DonutChartCard } from '@app/components/charts'
import { Grid, PageHeader, Show, Stack, StatCard } from '@app/components/layout'
import { Alert, Icon, Skeleton } from '@app/components/ui'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { formatCompact } from '@app/utilities/format'
import { useParishSummary } from '@modules/parishes/hooks/useParishes'

export default function DashboardPage() {
  const { data, isLoading, error } = useParishSummary()

  return (
    <Stack gap={6}>
      <PageHeader title="Dashboard" description="A snapshot of parishes and membership." />
      <Show when={error}>
        <Alert tone="danger" title="Dashboard">{errorMessage(error)}</Alert>
      </Show>
      <Show when={!isLoading && data} fallback={<Grid cols={2}><Skeleton height="lg" /><Skeleton height="lg" /></Grid>}>
        <Grid cols={2}>
          <StatCard label="Parishes" value={String(data?.total ?? 0)} icon={<Icon as={Church} size="md" />} trend={4.2} hint="vs last quarter" />
          <StatCard label="Parishioners" value={formatCompact(data?.members ?? 0)} icon={<Icon as={Users} size="md" />} trend={2.1} hint="registered" />
        </Grid>
        <Grid cols="2-1">
          <AreaChartCard title="Mass Attendance" description="Average weekly attendance, last 7 months" data={data?.growth ?? []} />
          <DonutChartCard title="Parish Status" data={data?.byStatus ?? []} />
        </Grid>
        <BarChartCard title="Parishes By Diocese" data={data?.byDiocese ?? []} height={240} />
      </Show>
    </Stack>
  )
}
