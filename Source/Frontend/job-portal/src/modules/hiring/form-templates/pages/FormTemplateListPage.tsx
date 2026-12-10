import { useMemo, useState } from 'react'
import { Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type RowActionItem, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { PageHeader, Stack } from '@app/components/layout'
import { Button, ConfirmDialog, Icon } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import { useDeleteFormTemplate, useFormTemplateList } from '../hooks/useFormTemplates'
import type { FormTemplateRow } from '../types/FormTemplate.types'
import { FORM_TEMPLATE_PATHS, toFormTemplateQuery } from '../utils/formTemplateUtils'

const PAGE_TITLE = 'Form Templates'

/**
 * Form Templates (`/form-templates`, posters only): the application-form templates of the poster's unit, paged, searched (name) and sorted (Name, Updated) on
 * the server. Row actions Edit and Delete (asks first); Add Template opens the form. A job loads a template in its How To Apply step.
 */
export default function FormTemplateListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const remove = useDeleteFormTemplate()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [toDelete, setToDelete] = useState<FormTemplateRow | null>(null)
  const { data, isLoading, isFetching, error, refetch } = useFormTemplateList(toFormTemplateQuery(state))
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
  const columns = useMemo<ColumnDef<FormTemplateRow>[]>(() => {
    const rowActions = (row: FormTemplateRow): RowActionItem[] => [
      { key: 'edit', id: 'menuItemEditFormTemplate', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate(FORM_TEMPLATE_PATHS.edit, { state: { id: row.id } }) } },
      { key: 'delete', id: 'menuItemDeleteFormTemplate', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
    ]
    return [
      { id: 'name', header: 'Name', accessorKey: 'name' },
      { id: 'questionCount', header: 'Questions', accessorFn: (row) => intToText(row.questionCount), enableSorting: false },
      { id: 'updatedAt', header: 'Updated', accessorFn: (row) => formatUtcDateTime(row.updatedAt) },
      actionsColumn<FormTemplateRow>(rowActions, (row) => row.name),
    ]
  }, [navigate])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={<Button id="btnAddFormTemplate" startIcon={<Icon as={Plus} />} onClick={() => { void navigate(FORM_TEMPLATE_PATHS.add) }}>Add Template</Button>}
      />
      <DataTable
        id="tblFormTemplates"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        onRowClick={(row) => { void navigate(FORM_TEMPLATE_PATHS.edit, { state: { id: row.id } }) }}
        loading={isLoading || isFetching}
        error={error ? errorMessage(error) : null}
        onRetry={() => { void refetch() }}
        exportFileName="form-templates"
        emptyTitle="No Templates Found"
        emptyDescription="Try a different search, or add the first template."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id="dlgDeleteFormTemplate"
        open={toDelete !== null}
        title="Delete Template"
        message="Are you sure to delete this form template? Jobs that used it keep their questions."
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
