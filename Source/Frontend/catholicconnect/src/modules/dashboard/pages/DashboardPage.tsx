import { Church, Users, Wallet, CalendarCheck } from 'lucide-react'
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
      <PageHeader title="Dashboard" description="A snapshot of parishes, membership and activity across your dioceses." />
      <Show when={error}>
        <Alert tone="danger" title="Could not load the dashboard">{errorMessage(error, 'Try again in a moment.')}</Alert>
      </Show>
      <Show when={!isLoading && data} fallback={<Grid cols={4}><Skeleton height="lg" /><Skeleton height="lg" /><Skeleton height="lg" /><Skeleton height="lg" /></Grid>}>
        <Grid cols={4}>
          <StatCard label="Parishes" value={String(data?.total ?? 0)} icon={<Icon as={Church} size="md" />} trend={4.2} hint="vs last quarter" />
          <StatCard label="Parishioners" value={formatCompact(data?.members ?? 0)} icon={<Icon as={Users} size="md" />} trend={2.1} hint="registered" />
          <StatCard label="Donations (YTD)" value="$184k" icon={<Icon as={Wallet} size="md" />} trend={-1.4} hint="vs last year" />
          <StatCard label="Events This Month" value="23" icon={<Icon as={CalendarCheck} size="md" />} trend={8} hint="scheduled" />
        </Grid>
        <Grid cols="2-1">
          <AreaChartCard title="Mass attendance" description="Average weekly attendance, last 7 months" data={data?.growth ?? []} />
          <DonutChartCard title="Parish status" data={data?.byStatus ?? []} />
        </Grid>
        <BarChartCard title="Parishes by diocese" data={data?.byDiocese ?? []} height={240} />
      </Show>
    </Stack>
  )
}
