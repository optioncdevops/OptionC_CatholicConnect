import { useMemo } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, PrimaryCard, Skeleton } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import type { CfrSyncEntityStatus, CfrSyncStatusData } from '../../types/CfrSync.types'
import { cfrSyncEntityLabel, type CfrSyncKindConfig } from '../../utils/cfrSyncUtils'

interface CfrSyncStatusCardProps {
  config: CfrSyncKindConfig
  data: CfrSyncStatusData | undefined
  isLoading: boolean
  error: unknown
}

/** The overview: is CFR configured, when the last run was and how many records of each type are synced, failed, skipped or never sent. */
export function CfrSyncStatusCard({ config, data, isLoading, error }: CfrSyncStatusCardProps) {
  //#region Columns
  const columns = useMemo<ColumnDef<CfrSyncEntityStatus>[]>(() => [
    { id: 'entityType', header: 'Type', accessorFn: (row) => cfrSyncEntityLabel(row.entityType) },
    { id: 'total', header: 'Total', accessorKey: 'total' },
    { id: 'synced', header: 'Synced', accessorKey: 'synced' },
    { id: 'failed', header: 'Failed', accessorKey: 'failed' },
    { id: 'skipped', header: 'Skipped', accessorKey: 'skipped' },
    { id: 'notSynced', header: 'Not Synced', accessorKey: 'notSynced' },
    { id: 'lastProcessedDate', header: 'Last Synced', accessorFn: (row) => formatUtcDateTime(row.lastProcessedDate) },
  ], [])
  //#endregion

  //#region Render
  return (
    <PrimaryCard
      id="sectionCfrSyncStatus"
      title="CFR Sync Status"
      actions={data ? <Badge tone={data.isConfigured ? 'success' : 'warning'} dot>{data.isConfigured ? 'Configured' : 'Not Configured'}</Badge> : undefined}
    >
      <Stack gap={4}>
        <Show when={error}>
          <Alert tone="danger" title={config.title}>{errorMessage(error)}</Alert>
        </Show>
        <Show when={isLoading}>
          <Skeleton height="md" />
          <Skeleton height="lg" />
        </Show>
        <Show when={data}>
          <Row gap={2} wrap>
            <Text id="txtCfrSyncLastRunLabel" size="sm" tone="muted">Last Run:</Text>
            <Text id="txtCfrSyncLastRun" size="sm" weight="semibold">{formatUtcDateTime(data?.lastRunDate)}</Text>
          </Row>
          <Text id="txtCfrSyncInfo" size="sm" tone="muted">{config.infoLine}</Text>
          <Show when={data && !data.isConfigured}>
            <Text id="txtCfrSyncNotConfigured" size="sm" tone="muted">The CFR identity of this page is not set up, so nothing can be sent. A preview still shows what would be sent.</Text>
          </Show>
          <DataTable
            id="tblCfrSyncCounts"
            level="secondary"
            columns={columns}
            data={data?.entities ?? []}
            getRowId={(row) => row.entityType}
            searchable={false}
            columnMenu={false}
            hidePrint
          />
        </Show>
      </Stack>
    </PrimaryCard>
  )
  //#endregion
}
