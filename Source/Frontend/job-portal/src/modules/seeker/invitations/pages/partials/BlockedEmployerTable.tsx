import { useMemo, useState } from 'react'
import { RotateCcw } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type RowActionItem, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Text } from '@app/components/layout'
import { ConfirmDialog, Icon } from '@app/components/ui'
import { useBlockedEmployers, useUnblockEmployer } from '../../hooks/useInvitations'
import type { BlockedEmployerRow } from '../../types/Invitation.types'
import { blockedRowId, instantText, toBlockedQuery, withinPageSize } from '../../utils/invitationUtils'
import { INVITATION_HINTS } from '../../validators/Invitation.validator'

export interface BlockedEmployerTableProps {
  pageTitle: string
}

/** Blocked Employers (PHASE.md JP7 T5, D7-11): the employers the person blocked, newest first, paged on the server, with Unblock after a confirmation. */
export function BlockedEmployerTable({ pageTitle }: BlockedEmployerTableProps) {
  //#region Hooks
  const unblock = useUnblockEmployer()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [toUnblock, setToUnblock] = useState<BlockedEmployerRow | null>(null)
  const list = useBlockedEmployers(toBlockedQuery(state))
  //#endregion

  //#region Handlers
  const confirmUnblock = () => {
    if (!toUnblock) return
    unblock.mutate({ employerKind: toUnblock.employerKind, employerId: toUnblock.employerId }, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToUnblock(null) },
      onError: (e) => { notify.failure(pageTitle, e); setToUnblock(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<BlockedEmployerRow>[]>(() => {
    const rowActions = (row: BlockedEmployerRow): RowActionItem[] => [
      { key: 'unblock', id: 'menuItemUnblockEmployer', label: 'Unblock', icon: <Icon as={RotateCcw} />, onSelect: () => { setToUnblock(row) } },
    ]
    return [
      { id: 'employerName', header: 'Employer', accessorKey: 'employerName', enableSorting: false, cell: ({ row }) => <Text weight="semibold" breakWords>{row.original.employerName}</Text> },
      { id: 'blockedAt', header: 'Blocked On', accessorFn: (row) => instantText(row.blockedAt), enableSorting: false },
      actionsColumn<BlockedEmployerRow>(rowActions, (row) => row.employerName),
    ]
  }, [])
  //#endregion

  //#region Render
  return (
    <>
      <DataTable
        level="secondary"
        id="tblBlockedEmployers"
        columns={columns}
        data={list.data?.items ?? []}
        getRowId={blockedRowId}
        loading={list.isLoading || list.isFetching}
        error={list.error ? errorMessage(list.error) : null}
        onRetry={() => { void list.refetch() }}
        searchable={false}
        hidePrint
        columnMenu={false}
        emptyTitle="No Blocked Employers"
        emptyDescription={INVITATION_HINTS.blocked}
        server={{ total: list.data?.totalCount ?? 0, state, onStateChange: (next) => { setState(withinPageSize(next)) } }}
      />
      <ConfirmDialog
        id="dlgUnblockEmployer"
        open={toUnblock !== null}
        title="Unblock Employer"
        message={`Are you sure to unblock this employer? ${INVITATION_HINTS.unblock}`}
        confirmLabel="Unblock"
        confirmIcon={<Icon as={RotateCcw} />}
        loading={unblock.isPending}
        onConfirm={confirmUnblock}
        onCancel={() => { setToUnblock(null) }}
      />
    </>
  )
  //#endregion
}
