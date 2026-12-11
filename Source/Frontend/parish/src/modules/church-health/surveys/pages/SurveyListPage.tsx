import { useMemo, useState } from 'react'
import { ChartColumn, Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { useDeleteSurvey, useSurveys } from '../hooks/useSurveys'
import type { Survey } from '../types/Survey.types'
import { toSurveyQuery } from '../utils/surveyUtils'

const PAGE_TITLE = 'Survey'

/**
 * Survey (legacy `survey`, the survey categories): the surveys of the parish, paged, searched (prefix of the name) and sorted on the server (`name`, `status`,
 * `createdAt`), with their question and response counts. The questions are added on the edit form; Results opens the counts of the answers; deleting a
 * survey deletes its questions.
 */
export default function SurveyListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/surveys')
  const remove = useDeleteSurvey()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [toDelete, setToDelete] = useState<Survey | null>(null)
  const { data, isLoading, isFetching, error } = useSurveys(toSurveyQuery(state))
  //#endregion

  //#region Handlers
  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => {
        notify.result(PAGE_TITLE, result)
        setToDelete(null)
        if (data?.items.length === 1 && state.pageIndex > 0) setState((current) => ({ ...current, pageIndex: current.pageIndex - 1 }))
      },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<Survey>[]>(() => [
    { id: 'name', header: 'Survey Name', accessorKey: 'name' },
    { id: 'description', header: 'Description', accessorFn: (row) => row.description ?? '-', enableSorting: false },
    { id: 'questions', header: 'Questions', accessorKey: 'questionCount', enableSorting: false },
    { id: 'responses', header: 'Responses', accessorKey: 'responseCount', enableSorting: false },
    { id: 'status', header: 'Status', accessorFn: (row) => (row.isActive ? 'Active' : 'Inactive'), cell: ({ row }) => (
      <Badge tone={row.original.isActive ? 'success' : 'neutral'} dot>{row.original.isActive ? 'Active' : 'Inactive'}</Badge>
    ) },
    { id: 'createdAt', header: 'Created On', accessorFn: (row) => formatDate(row.createdAt) },
    actionsColumn<Survey>((row) => [
      { key: 'edit', id: access.canWrite ? 'menuItemEditSurvey' : 'menuItemViewSurvey', label: access.canWrite ? 'Edit' : 'View', icon: <Icon as={Pencil} />, onSelect: () => { void navigate('/edit-survey', { state: { id: row.id } }) } },
      { key: 'results', id: 'menuItemSurveyResults', label: 'Results', icon: <Icon as={ChartColumn} />, onSelect: () => { void navigate('/survey-results', { state: { id: row.id } }) } },
      ...(access.canWrite
        ? [{ key: 'delete', id: 'menuItemDeleteSurvey', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } }]
        : []),
    ]),
  ], [navigate, access.canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Show when={access.canWrite}>
            <Button id="btnAddSurvey" startIcon={<Icon as={Plus} />} onClick={() => { void navigate('/add-survey') }}>Add Survey</Button>
          </Show>
        }
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblSurveys"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        onRowClick={(row) => { void navigate('/edit-survey', { state: { id: row.id } }) }}
        loading={isLoading || isFetching}
        exportFileName="surveys"
        emptyTitle="No Surveys Found"
        emptyDescription={access.canWrite ? 'Try a different search, or add the first survey.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id="dlgDeleteSurvey"
        open={toDelete !== null}
        title="Delete Survey"
        message="Are you sure to delete this Survey? Its questions are deleted too. This cannot be undone."
        recordName={toDelete?.name}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </Stack>
  )
  //#endregion
}
