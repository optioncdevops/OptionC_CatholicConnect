import { useMemo } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable } from '@app/components/dataTable'
import { PrimaryCard } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { formatInteger } from '@app/utilities/numberFormat'
import type { AISecurityTopUser } from '../../types/AISecurity.types'

export interface AISecurityTopUsersProps {
  users: AISecurityTopUser[]
  loading: boolean
}

/** "Most Frequent Users": the users with the most blocked requests in the range, as the API ranks them (a short list, so the table is client-side and has no search). */
export function AISecurityTopUsers({ users, loading }: AISecurityTopUsersProps) {
  //#region Columns
  const columns = useMemo<ColumnDef<AISecurityTopUser>[]>(() => [
    { id: 'userName', header: 'User', accessorFn: (row) => row.userName ?? '-', enableSorting: false },
    { id: 'tenantName', header: 'Organization', accessorFn: (row) => row.tenantName ?? '-', enableSorting: false },
    { id: 'attempts', header: 'Attempts', accessorFn: (row) => formatInteger(row.attempts), enableSorting: false, meta: { align: 'right' } },
    { id: 'lastAt', header: 'Last Attempt', accessorFn: (row) => formatUtcDateTime(row.lastAt), enableSorting: false },
  ], [])
  //#endregion

  //#region Render
  return (
    <PrimaryCard id="cardSecurityTopUsers" title="Most Frequent Users" flush>
      <DataTable
        id="tblAISecurityTopUsers"
        embedded
        columns={columns}
        data={users}
        getRowId={(row) => String(row.userId)}
        loading={loading}
        searchable={false}
        columnMenu={false}
        initialPageSize={5}
        emptyTitle="No Blocked Requests Found"
        emptyDescription="No user has a blocked request in this range."
      />
    </PrimaryCard>
  )
  //#endregion
}
