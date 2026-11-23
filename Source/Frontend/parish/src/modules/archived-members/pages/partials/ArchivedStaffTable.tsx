import { useMemo, useState } from 'react'
import { ArchiveRestore } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Show, Stack } from '@app/components/layout'
import { Alert, ConfirmDialog, Icon } from '@app/components/ui'
import { formatDateTime } from '@app/utilities/dateFormat'
import { joinFilled } from '@app/utilities/valueConvert'
import { useArchivedStaffList, useRestoreStaff } from '../../hooks/useArchivedStaff'
import type { ArchivedStaffRow } from '../../types/ArchivedMember.types'
import { toArchivedMemberQuery } from '../../utils/archivedMemberUtils'

export interface ArchivedStaffTableProps {
  /** True when the signed-in role may restore (Read/Write on Archive Users). */
  canWrite: boolean
  pageTitle: string
}

/**
 * The Staff tab of Archive Users (legacy: archived staff were listed with the members): the archived staff of the signed-in user's parish, paged,
 * searched (prefix of the name, id or sign-in e-mail) and sorted on the server (`code`, `name`, `archivedOn`). A restore puts the staff member back
 * on the Staff screen with the account active again; the API refuses an Admin account for a user who is not Admin, with its message.
 */
export function ArchivedStaffTable({ canWrite, pageTitle }: ArchivedStaffTableProps) {
  //#region Hooks
  const restore = useRestoreStaff()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [toRestore, setToRestore] = useState<ArchivedStaffRow | null>(null)
  const { data, isLoading, isFetching, error } = useArchivedStaffList(toArchivedMemberQuery(state))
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
  const columns = useMemo<ColumnDef<ArchivedStaffRow>[]>(() => [
    { id: 'code', header: 'Id', accessorKey: 'code' },
    { id: 'name', header: 'Name', accessorFn: (row) => joinFilled([row.lastName, row.firstName]) },
    { id: 'roleName', header: 'Role', accessorKey: 'roleName', enableSorting: false },
    { id: 'mobile', header: 'Mobile Number', accessorFn: (row) => row.mobile ?? '-', enableSorting: false },
    { id: 'archivedOn', header: 'Archived At', accessorFn: (row) => formatDateTime(row.archivedAt) },
    actionsColumn<ArchivedStaffRow>((row) => [
      ...(canWrite
        ? [{ key: 'restore', id: 'menuItemRestoreStaff', label: 'Restore', icon: <Icon as={ArchiveRestore} />, onSelect: () => { setToRestore(row) } }]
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
        id="tblArchivedStaff"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by name, id or sign-in email"
        exportFileName="archived-staff"
        emptyTitle="No Archived Staff Found"
        emptyDescription="Try a different search."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id="dlgRestoreStaff"
        open={toRestore !== null}
        title="Restore Staff"
        message={toRestore ? `${joinFilled([toRestore.firstName, toRestore.lastName], ' ')} Will Be Restored To The Staff Screen With The Account Active.` : ''}
        confirmLabel="Restore"
        loading={restore.isPending}
        onConfirm={confirmRestore}
        onCancel={() => { setToRestore(null) }}
      />
    </Stack>
  )
  //#endregion
}
