import { useMemo, useState } from 'react'
import { CalendarPlus, Pencil, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate, formatDateTime } from '@app/utilities/dateFormat'
import { useRemoveWorshipTemplate, useWorshipTemplates } from '../hooks/useWorshipPlanner'
import type { WorshipServiceRow } from '../types/WorshipPlanner.types'
import { toWorshipQuery } from '../utils/worshipPlannerUtils'

const PAGE_TITLE = 'Worship Service Templates'

/**
 * Templates (legacy `worship-templates`): the services flagged as templates (P50), paged on the server (`templatedAt`, latest first, `title`). Use For Worship
 * copies the template into a new service (the Worship Services right), Edit opens the service, Remove clears the flag (the service stays).
 */
export default function WorshipTemplateListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/worship-templates')
  const services = useFeatureAccess('/worship-services')
  const remove = useRemoveWorshipTemplate()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [toRemove, setToRemove] = useState<WorshipServiceRow | null>(null)
  const { data, isLoading, isFetching, error } = useWorshipTemplates(toWorshipQuery(state))
  //#endregion

  //#region Handlers
  const confirmRemove = () => {
    if (!toRemove) return
    remove.mutate(toRemove.id, {
      onSuccess: (result) => {
        notify.result(PAGE_TITLE, result)
        setToRemove(null)
        if (data?.items.length === 1 && state.pageIndex > 0) setState((current) => ({ ...current, pageIndex: current.pageIndex - 1 }))
      },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToRemove(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<WorshipServiceRow>[]>(() => [
    { id: 'title', header: 'Template Name', accessorKey: 'title' },
    { id: 'serviceDate', header: 'Date Of Service', accessorFn: (row) => formatDate(row.serviceDate), enableSorting: false },
    { id: 'templatedAt', header: 'Created At', accessorFn: (row) => formatDateTime(row.templatedAt) },
    actionsColumn<WorshipServiceRow>((row) => [
      ...(services.canWrite
        ? [{ key: 'use', id: 'menuItemUseWorshipTemplate', label: 'Use For Worship', icon: <Icon as={CalendarPlus} />, onSelect: () => { void navigate('/clone-worship-service', { state: { sourceId: row.id } }) } }]
        : []),
      ...(services.canRead
        ? [{ key: 'edit', id: 'menuItemEditWorshipTemplate', label: services.canWrite ? 'Edit' : 'View', icon: <Icon as={Pencil} />, onSelect: () => { void navigate('/edit-worship-service', { state: { id: row.id } }) } }]
        : []),
      ...(access.canWrite
        ? [{ key: 'remove', id: 'menuItemRemoveWorshipTemplate', label: 'Remove', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToRemove(row) } }]
        : []),
    ]),
  ], [navigate, access.canWrite, services.canRead, services.canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblWorshipTemplates"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        onRowClick={services.canRead ? (row) => { void navigate('/edit-worship-service', { state: { id: row.id } }) } : undefined}
        loading={isLoading || isFetching}
        exportFileName="worship-service-templates"
        emptyTitle="No Templates Found"
        emptyDescription="Turn on Use As A Template on a worship service to list it here."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id="dlgRemoveWorshipTemplate"
        open={toRemove !== null}
        title="Remove Template"
        message="Are you sure to remove this Template? The service is kept."
        recordName={toRemove?.title}
        confirmLabel="Remove"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmRemove}
        onCancel={() => { setToRemove(null) }}
      />
    </Stack>
  )
  //#endregion
}