import { useMemo, useState } from 'react'
import { ArchiveRestore } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Show, Stack } from '@app/components/layout'
import { Alert, ConfirmDialog, Icon } from '@app/components/ui'
import { formatDate, formatDateTime } from '@app/utilities/dateFormat'
import { useArchivedMemberList, useRestoreMember } from '../../hooks/useArchivedMembers'
import type { ArchivedMemberRow } from '../../types/ArchivedMember.types'
import { toArchivedMemberQuery } from '../../utils/archivedMemberUtils'

export interface ArchivedMembersTableProps {
  /** True when the signed-in role may restore (Read/Write on Archive Users). */
  canWrite: boolean
  pageTitle: string
}

/**
 * The Members tab of Archive Users: the archived members of the signed-in user's parish, paged, searched (prefix of the name, id or family) and
 * sorted on the server (the column ids are the sort keys the API whitelists: `code`, `name`, `familyName`, `familyCode`, `archivedOn`). A restore
 * puts the member back on the Members screen; the sign-in access comes back when the member and the family are active.
 */
export function ArchivedMembersTable({ canWrite, pageTitle }: ArchivedMembersTableProps) {
  //#region Hooks
  const restore = useRestoreMember()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [toRestore, setToRestore] = useState<ArchivedMemberRow | null>(null)
  const { data, isLoading, isFetching, error } = useArchivedMemberList(toArchivedMemberQuery(state))
  //#endregion

  //#region Handlers
  const confirmRestore = () => {
    if (!toRestore) return
    const lastOnPage = data?.items.length === 1 && state.pageIndex > 0
    restore.mutate(toRestore.id, {
      onSuccess: (result) => {
        notify.result(pageTitle, result)
        setToRestore(null)
        if (lastOnPage) setState((current) => ({ ...current, pageIndex: current.pageIndex - 1 }))
      },
      onError: (e) => { notify.failure(pageTitle, e); setToRestore(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<ArchivedMemberRow>[]>(() => [
    { id: 'code', header: 'Id', accessorKey: 'code' },
    { id: 'name', header: 'Name', accessorFn: (row) => `${row.lastName}, ${row.firstName}` },
    { id: 'familyCode', header: 'Family Id', accessorKey: 'familyCode' },
    { id: 'familyName', header: 'Family Name', accessorKey: 'familyName' },
    { id: 'roleName', header: 'Role', accessorKey: 'roleName', enableSorting: false },
    { id: 'dateOfBirth', header: 'Date Of Birth', accessorFn: (row) => formatDate(row.dateOfBirth), enableSorting: false },
    { id: 'mobile', header: 'Mobile Number', accessorKey: 'mobile', enableSorting: false },
    { id: 'archivedOn', header: 'Archived At', accessorFn: (row) => formatDateTime(row.archivedAt) },
    actionsColumn<ArchivedMemberRow>((row) => [
      ...(canWrite
        ? [{ key: 'restore', id: 'menuItemRestoreMember', label: 'Restore', icon: <Icon as={ArchiveRestore} />, onSelect: () => { setToRestore(row) } }]
        : []),
    ]),
  ], [canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblArchivedMembers"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by name, id or family"
        exportFileName="archived-members"
        emptyTitle="No Archived Users Found"
        emptyDescription="Try a different search."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id="dlgRestoreMember"
        open={toRestore !== null}
        title="Restore Member"
        message={toRestore ? `${toRestore.firstName} ${toRestore.lastName} Will Be Restored To The Members Screen.` : ''}
        confirmLabel="Restore"
        loading={restore.isPending}
        onConfirm={confirmRestore}
        onCancel={() => { setToRestore(null) }}
      />
    </Stack>
  )
  //#endregion
}
