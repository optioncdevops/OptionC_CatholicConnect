import { useMemo, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { Plus } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useVicariateParishes } from '../../hooks/useVicariates'
import type { VicariateParish } from '../../types/Vicariate.types'
import { VICARIATE_PARISH_PATHS, VICARIATE_PATHS, toVicariateParishQuery } from '../../utils/vicariateUtils'
import { AddParishToVicariateModal } from './AddParishToVicariateModal'

export interface VicariateParishGridProps {
  vicariateId: number
  title: string
  /** The user may change the vicariate: shows "Add Parish To The Vicariate". */
  canWrite: boolean
}

/**
 * The parishes of one vicariate (the legacy "Parish Details" panel of the vicariate edit page), bound on the server, with each parish's pastor. A row opens the parish
 * and its Save or Cancel returns to the vicariate (`returnTo` and `returnId` in the state), as the legacy page did. Deleted parishes are
 * never listed and parishes without a pastor are (the legacy grid did the opposite). "Add Parish To The Vicariate" opens the picker dialog.
 */
export function VicariateParishGrid({ vicariateId, title, canWrite }: VicariateParishGridProps) {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(VICARIATE_PARISH_PATHS.list)
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [picking, setPicking] = useState(false)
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
        onRowClick={access.canRead ? (row) => { void navigate(VICARIATE_PARISH_PATHS.edit, { state: { id: row.id, returnTo: VICARIATE_PATHS.edit, returnId: vicariateId } }) } : undefined}
        toolbarActions={canWrite ? <Button id="btnAddParishToVicariate" size="sm" startIcon={<Icon as={Plus} />} onClick={() => { setPicking(true) }}>Add Parish To The Vicariate</Button> : undefined}
        error={error ? errorMessage(error) : undefined}
        onRetry={() => { void refetch() }}
        emptyTitle="No Parishes"
        emptyDescription="No parish belongs to this vicariate yet."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      {picking ? <AddParishToVicariateModal vicariateId={vicariateId} title={title} onClose={() => { setPicking(false) }} /> : null}
    </Stack>
  )
  //#endregion
}
