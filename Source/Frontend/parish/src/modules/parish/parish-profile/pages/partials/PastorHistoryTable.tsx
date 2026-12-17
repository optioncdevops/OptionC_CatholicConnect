import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, type TableState } from '@app/components/dataTable'
import { Badge } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { usePastorHistory } from '../../hooks/useParishProfile'
import type { PastorHistoryRow } from '../../types/ParishProfile.types'
import { INITIAL_PASTOR_HISTORY_STATE, toPastorHistoryQuery } from '../../utils/parishProfileUtils'

/**
 * The Pastor History grid at the bottom of the Parish page (inside its card, so the table draws no frame of its own): the priests posted to the parish (`GetPastorHistory`, the postings the Diocese portal
 * records), paged, searched and sorted on the server (the column ids are the sort keys the API whitelists), newest first. A posting without an end
 * date is still running and shows "Current"; the current priest is listed even when the diocese recorded no posting, then without a start date (`-`).
 */
export function PastorHistoryTable() {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_PASTOR_HISTORY_STATE)
  const { data, isLoading, isFetching, error } = usePastorHistory(toPastorHistoryQuery(state))
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<PastorHistoryRow>[]>(() => [
    { id: 'pastor', header: 'Pastor', accessorKey: 'name' },
    { id: 'role', header: 'Role', accessorKey: 'roleName' },
    { id: 'dateFrom', header: 'Date From', accessorFn: (row) => formatDate(row.dateFrom) },
    { id: 'dateTo', header: 'Date To', accessorFn: (row) => (row.dateTo ? formatDate(row.dateTo) : 'Current'), cell: ({ row }) => (
      row.original.dateTo ? formatDate(row.original.dateTo) : <Badge tone="success" dot>Current</Badge>
    ) },
  ], [])
  //#endregion

  //#region Render
  return (
    <DataTable
      id="tblPastorHistory"
      embedded
      columns={columns}
      data={data?.items ?? []}
      getRowId={(row) => String(row.id)}
      loading={isLoading || isFetching}
      error={error ? errorMessage(error) : null}
      exportFileName="pastor-history"
      emptyTitle="No Pastor History Yet"
      emptyDescription="Postings made by the diocese appear here."
      server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
    />
  )
  //#endregion
}
