import { Network, UserRound } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Stack, Text } from '@app/components/layout'
import { PortalCard } from '@app/components/portal'
import { Alert, Avatar, Badge, EmptyState, Icon, Skeleton } from '@app/components/ui'
import { RowList } from '@app/components/workspace'
import { formatDate } from '@app/utilities/dateFormat'
import { useParishCluster } from '../../hooks/useParishProfile'

/**
 * The read-only Cluster card of the Parish page: the cluster the parish belongs to, its parishes (the main parish marked) and the priests serving it.
 * Clusters are kept by the Diocese portal (Cluster Details), so the parish only reads them here.
 */
export function ParishClusterSection({ pageTitle }: { pageTitle: string }) {
  //#region Hooks
  const cluster = useParishCluster()
  //#endregion

  //#region Render
  const detail = cluster.data
  const description = detail?.cluster ? `${detail.cluster.name} - main parish ${detail.cluster.mainParishName}` : 'The cluster of parishes set by the diocese'

  const body = () => {
    if (cluster.isLoading) return <Skeleton height="lg" />
    if (cluster.error) return <Alert tone="danger" title={pageTitle}>{errorMessage(cluster.error)}</Alert>
    if (!detail?.cluster) return <EmptyState compact title="This Parish Is Not In A Cluster." icon={<Icon as={Network} size="md" />} />
    return (
      <Stack gap={4}>
        <Text size="sm" tone="muted">{description}</Text>
        <RowList
          id="ParishClusterParishes"
          items={detail.parishes.map((member) => ({
            id: String(member.parishId),
            leading: <Avatar name={member.parishName} size="md" />,
            primary: member.parishName,
            secondary: member.city ?? undefined,
            action: member.isMainParish ? <Badge tone="primary">Main Parish</Badge> : undefined,
          }))}
        />
        {detail.clergy.length === 0 ? (
          <EmptyState compact title="No Priest Assigned To The Cluster." icon={<Icon as={UserRound} size="md" />} />
        ) : (
          <RowList
            id="ParishClusterClergy"
            items={detail.clergy.map((member) => ({
              id: String(member.userId),
              leading: <Avatar name={member.name} size="md" />,
              primary: member.name,
              secondary: `From ${formatDate(member.dateFrom)}`,
              action: <Badge tone="neutral">{member.roleName}</Badge>,
            }))}
          />
        )}
      </Stack>
    )
  }

  return (
    <PortalCard id="cardParishCluster" title="Cluster" icon={<Icon as={Network} size="md" />}>
      {body()}
    </PortalCard>
  )
  //#endregion
}
