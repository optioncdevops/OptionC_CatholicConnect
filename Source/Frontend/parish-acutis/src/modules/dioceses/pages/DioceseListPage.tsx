import { useCallback, useMemo, useState } from 'react'
import { LogIn, Pencil, Plus, Printer, Trash2, Users } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage, type PageQuery } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { PageHeader, Row, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { openInNewTab } from '@app/utilities/openInNewTab'
import { loadAllDioceses, useCreateDioceseLoginTransfer, useDeleteDiocese, useDioceseList } from '../hooks/useDioceses'
import type { DioceseSummary } from '../types/Diocese.types'
import { DIOCESE_PATHS, dioceseAddress, toAutoLoginUrl } from '../utils/dioceseUtils'

const PAGE_TITLE = 'Diocese Details'

/**
 * The dioceses (legacy `/diocese-details`): paged, sorted and searched on the server. The column ids are the sort keys the API whitelists
 * (`name`, `code`, `startedOn`, `establishedOn`); the other columns are not sortable. A diocese that other records refer to cannot be deleted.
 */
export default function DioceseListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(DIOCESE_PATHS.list)
  const remove = useDeleteDiocese()
  const signIn = useCreateDioceseLoginTransfer()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [deleteId, setDeleteId] = useState<number | null>(null)
  //#endregion

  //#region Functions
  const query: PageQuery = {
    pageNumber: state.pageIndex + 1,
    pageSize: state.pageSize,
    search: state.search || undefined,
    sortBy: state.sorting[0]?.id,
    sortDescending: state.sorting[0]?.desc,
  }
  const { data, isLoading, isFetching, error } = useDioceseList(query)
  //#endregion

  //#region Handlers
  /** Sign in as the administrator of the diocese: the API makes a single-use transfer and the Diocese portal opens in a new tab (no toast: the tab is the feedback). */
  const createTransfer = signIn.mutate
  const handleSignIn = useCallback((id: number) => {
    createTransfer(id, {
      onSuccess: (result) => { openInNewTab(toAutoLoginUrl(result.data)) },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }, [createTransfer])

  const handleConfirmDelete = () => {
    if (deleteId === null) return
    const lastOnPage = data?.items.length === 1 && state.pageIndex > 0
    remove.mutate(deleteId, {
      onSuccess: (result) => {
        notify.result(PAGE_TITLE, result)
        setDeleteId(null)
        if (lastOnPage) setState((current) => ({ ...current, pageIndex: current.pageIndex - 1 }))
      },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setDeleteId(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<DioceseSummary>[]>(() => [
    { id: 'code', header: 'Id', accessorKey: 'code' },
    { id: 'name', header: 'Diocese Name', accessorKey: 'name' },
    { id: 'startedOn', header: 'Start Date', accessorFn: (diocese) => formatDate(diocese.startedOn) },
    { id: 'establishedOn', header: 'Establishment Date', accessorFn: (diocese) => formatDate(diocese.establishedOn) },
    { id: 'mobile', header: 'Mobile', accessorKey: 'mobile', enableSorting: false },
    { id: 'address', header: 'Address', accessorFn: dioceseAddress, enableSorting: false },
    { id: 'email', header: 'Email', accessorKey: 'email', enableSorting: false },
    {
      id: 'isClosed',
      header: 'Status',
      accessorFn: (diocese) => (diocese.isClosed ? 'Closed' : 'Open'),
      cell: ({ row }) => <Badge tone={row.original.isClosed ? 'warning' : 'success'} dot>{row.original.isClosed ? 'Closed' : 'Open'}</Badge>,
      enableSorting: false,
    },
    actionsColumn<DioceseSummary>((diocese) => [
      { key: 'edit', id: 'menuItemEditDiocese', label: access.canWrite ? 'Edit' : 'View', icon: <Icon as={Pencil} />, onSelect: () => { void navigate(DIOCESE_PATHS.edit, { state: { id: diocese.id } }) } },
      { key: 'users', id: 'menuItemUsersDiocese', label: 'Users', icon: <Icon as={Users} />, onSelect: () => { void navigate(DIOCESE_PATHS.users, { state: { id: diocese.id } }) } },
      ...(access.canWrite && !diocese.isClosed
        ? [{ key: 'signIn', id: 'menuItemSignInDiocese', label: 'Sign In', icon: <Icon as={LogIn} />, disabled: signIn.isPending, onSelect: () => { handleSignIn(diocese.id) } }]
        : []),
      ...(access.canWrite
        ? [{ key: 'delete', id: 'menuItemDeleteDiocese', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, disabled: diocese.inUse, onSelect: () => { setDeleteId(diocese.id) } }]
        : []),
    ]),
  ], [navigate, access.canWrite, handleSignIn, signIn.isPending])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Row gap={2}>
            <Button id="btnPrintDioceses" variant="outline" startIcon={<Icon as={Printer} />} onClick={() => { void navigate(DIOCESE_PATHS.report) }}>Print</Button>
            <Show when={access.canWrite}>
              <Button id="btnAddDiocese" startIcon={<Icon as={Plus} />} onClick={() => { void navigate(DIOCESE_PATHS.add) }}>Add Diocese</Button>
            </Show>
          </Row>
        }
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblDioceses"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        exportFileName="diocese-details"
        emptyTitle="No Dioceses Found"
        emptyDescription={access.canWrite ? 'Try a different search, or add the first diocese.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
        exportAll={{ load: () => loadAllDioceses(query), onError: (e) => { notify.failure(PAGE_TITLE, e) } }}
      />
      <ConfirmDialog
        id="dlgDeleteDiocese"
        open={deleteId !== null}
        title="Delete Diocese"
        message="This Diocese Will Be Deleted With Its Administrator Account. This Cannot Be Undone."
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={handleConfirmDelete}
        onCancel={() => { setDeleteId(null) }}
      />
    </Stack>
  )
  //#endregion
}
