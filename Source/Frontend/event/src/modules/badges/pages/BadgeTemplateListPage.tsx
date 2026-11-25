import { useMemo, useState } from 'react'
import { ArrowLeftRight, Plus, Printer, Trash2 } from 'lucide-react'
import { useNavigate, useSearchParams } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon, IconButton } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { EventBand, EventMoreMenu } from '@modules/event-context'
import { useBadgeTemplates, useDeleteBadgeTemplate } from '../hooks/useBadges'
import type { BadgeFormState, BadgeTemplate } from '../types/Badge.types'
import { badgeListPath, eventIdFromQuery } from '../utils/badgeUtils'
import { BadgeEventPicker } from './partials/BadgeEventPicker'
import { BadgeTemplateThumbnail } from './partials/BadgeTemplateThumbnail'

const PAGE_TITLE = 'Badge Templates'

/**
 * Badge Templates: the system templates and the custom templates of one event of the signed-in user's parish. The event comes from the address
 * (`/badge-templates?eventId=12`); without it the page shows the event picker. The list is not paged (at most 200 rows, so the table works in the
 * browser). Add Badge Template and Delete show only with Write; a system template cannot be deleted and has no Delete. A Completed event does not lock
 * templates.
 */
export default function BadgeTemplateListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const [params, setParams] = useSearchParams()
  const access = useFeatureAccess('/badges')
  const remove = useDeleteBadgeTemplate()
  //#endregion

  //#region States
  const eventId = eventIdFromQuery(params.get('eventId'))
  const [toDelete, setToDelete] = useState<BadgeTemplate | null>(null)
  const { data, isLoading, isFetching, error } = useBadgeTemplates(eventId ?? 0)
  //#endregion

  //#region Handlers
  const addTemplate = () => {
    const formState: BadgeFormState = { eventId: eventId ?? 0 }
    void navigate('/add-badge-template', { state: formState })
  }

  const confirmDelete = () => {
    if (!toDelete || eventId === undefined) return
    remove.mutate({ eventId, id: toDelete.id }, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setToDelete(null) },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<BadgeTemplate>[]>(() => [
    { id: 'image', header: 'Background', enableSorting: false, cell: ({ row }) => <BadgeTemplateThumbnail eventId={eventId ?? 0} template={row.original} />, meta: { title: 'Background' } },
    { id: 'title', header: 'Title', accessorKey: 'title' },
    { id: 'type', header: 'Type', accessorFn: (row) => (row.isSystem ? 'System' : 'Custom'), cell: ({ row }) => <Badge tone={row.original.isSystem ? 'neutral' : 'primary'}>{row.original.isSystem ? 'System' : 'Custom'}</Badge> },
    { id: 'bodyText', header: 'Badge Text', accessorKey: 'bodyText', enableSorting: false },
    {
      id: 'actions',
      header: 'Actions',
      enableSorting: false,
      enableHiding: false,
      meta: { align: 'right', system: true },
      cell: ({ row }) => access.canWrite && !row.original.isSystem
        ? <IconButton id={`ibtnDeleteBadgeTemplate${String(row.original.id)}`} label="Delete Template" tone="danger" size="sm" icon={<Icon as={Trash2} />} onClick={() => { setToDelete(row.original) }} />
        : null,
    },
  ], [eventId, access.canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Show when={eventId !== undefined}>
            <EventMoreMenu
              id="menuBadgeTemplateMore"
              items={[
                { key: 'chooseEvent', id: 'menuItemChooseAnotherEvent', label: 'Choose Another Event', icon: <Icon as={ArrowLeftRight} />, onSelect: () => { setParams({}) } },
                { key: 'print', id: 'menuItemPrintBadges', label: 'Print Badges', icon: <Icon as={Printer} />, onSelect: () => { void navigate(badgeListPath(eventId ?? 0)) } },
              ]}
            />
            <Show when={access.canWrite}>
              <Button id="btnAddBadgeTemplate" startIcon={<Icon as={Plus} />} onClick={addTemplate}>Add Badge Template</Button>
            </Show>
          </Show>
        }
      />
      <Show when={eventId === undefined}>
        <BadgeEventPicker pageTitle={PAGE_TITLE} onPick={(id) => { setParams({ eventId: String(id) }) }} />
      </Show>
      <Show when={eventId !== undefined}>
        <Show when={error}>
          <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
        </Show>
        <Show when={data}>
          <EventBand id="txtBadgeTemplateEventName" eventId={eventId} name={data?.eventName} />
        </Show>
        <DataTable
          id="tblBadgeTemplates"
          columns={columns}
          data={data?.items ?? []}
          getRowId={(row) => String(row.id)}
          loading={isLoading || isFetching}
          searchPlaceholder="Search Templates"
          emptyTitle="No Badge Templates Found"
          emptyDescription={access.canWrite ? 'Try a different search, or add a badge template.' : 'Try a different search.'}
        />
      </Show>
      <ConfirmDialog
        id="dlgDeleteBadgeTemplate"
        open={toDelete !== null}
        title="Delete Badge Template"
        message={toDelete ? `${toDelete.title} Will Be Deleted. This Cannot Be Undone.` : ''}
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
