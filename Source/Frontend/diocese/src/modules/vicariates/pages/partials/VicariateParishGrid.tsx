import { useMemo, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { Show, Stack } from '@app/components/layout'
import { Alert } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useVicariateParishes } from '../../hooks/useVicariates'
import type { VicariateParish } from '../../types/Vicariate.types'
import { VICARIATE_PARISH_PATHS, VICARIATE_PATHS, toVicariateParishQuery } from '../../utils/vicariateUtils'

/**
 * The parishes of one vicariate (the legacy "Parish Details" panel of the vicariate edit page), bound on the server. A row opens the parish
 * and its Save or Cancel returns to the vicariate (`returnTo` and `returnId` in the state), as the legacy page did. Deleted parishes are
 * never listed and parishes without a pastor are (the legacy grid did the opposite).
 */
export function VicariateParishGrid({ vicariateId, title }: { vicariateId: number; title: string }) {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(VICARIATE_PARISH_PATHS.list)
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  //#endregion

  //#region Functions
  const { data, isLoading, isFetching, error, refetch } = useVicariateParishes(toVicariateParishQuery(state, vicariateId), access.canRead)
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<VicariateParish>[]>(() => [
    { id: 'name', header: 'Parish Name', accessorKey: 'name' },
    { id: 'code', header: 'Parish Id', accessorKey: 'code' },
    { id: 'pastorName', header: 'Pastor Name', accessorFn: (parish) => parish.pastorName ?? '-' },
    { id: 'city', header: 'City', accessorKey: 'city' },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={3}>
      <Show when={error}>
        <Alert tone="danger" title={title}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable level="secondary"
        id="tblVicariateParishes"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by name or id..."
        onRowClick={access.canRead ? (row) => { void navigate(VICARIATE_PARISH_PATHS.edit, { state: { id: row.id, returnTo: VICARIATE_PATHS.edit, returnId: vicariateId } }) } : undefined}
        error={error ? errorMessage(error) : undefined}
        onRetry={() => { void refetch() }}
        emptyTitle="No Parishes"
        emptyDescription="No parish belongs to this vicariate yet."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}
