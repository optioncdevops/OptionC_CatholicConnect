import { useMemo, useState } from 'react'
import { Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon, SecondaryCard } from '@app/components/ui'
import { formatAmount } from '@app/utilities/format'
import { formatDateTime } from '@app/utilities/dateFormat'
import { useDeleteActivity, useActivityList } from '../../hooks/useActivities'
import type { ActivitySummary } from '../../types/Activity.types'
import { ACTIVITY_PATHS, activityStatusLabel, activityStatusTone, type ActivityOwnerConfig } from '../../utils/activityUtils'
import { toMinistryQuery } from '../../utils/ministryUtils'

export interface ActivitiesTabProps {
  owner: ActivityOwnerConfig
  ownerId: number
  /** The title of the owner's page, used for the toasts. */
  pageTitle: string
  canWrite: boolean
  /** The owner is active: an inactive body takes no new activity (the server refuses it as well). */
  ownerIsActive: boolean
}

/**
 * The Activities tab of a ministry body or a program (legacy "Activities" tab): the activities of the owner, paged, sorted and searched on the server. Add and edit open the
 * activity form page (`/add-activity`, `/edit-activity`, the owner and the id in the router state); a delete asks first and answers with the API's message.
 */
export function ActivitiesTab({ owner, ownerId, pageTitle, canWrite, ownerIsActive }: ActivitiesTabProps) {
  //#region Hooks
  const navigate = useNavigate()
  const remove = useDeleteActivity(owner)
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [toDelete, setToDelete] = useState<ActivitySummary | null>(null)
  //#endregion

  //#region Functions
  const { data, isLoading, isFetching, error } = useActivityList(owner, ownerId, toMinistryQuery(state))
  //#endregion

  //#region Handlers
  const handleConfirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToDelete(null) },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<ActivitySummary>[]>(() => [
    { id: 'title', header: 'Title', accessorKey: 'title' },
    { id: 'startsAt', header: 'Date And Time', accessorFn: (activity) => formatDateTime(activity.startsAt) },
    { id: 'organizerNames', header: 'Headed By', accessorFn: (activity) => activity.organizerNames ?? '-', enableSorting: false },
    { id: 'sponsoredBy', header: 'Sponsored By', accessorFn: (activity) => activity.sponsoredBy ?? '-', enableSorting: false },
    { id: 'expenses', header: 'Expenses', accessorFn: (activity) => formatAmount(activity.expenses), enableSorting: false, meta: { align: 'right' } },
    {
      id: 'status',
      header: 'Status',
      accessorFn: (activity) => activityStatusLabel(activity.status),
      cell: ({ row }) => <Badge tone={activityStatusTone(row.original.status)} dot>{activityStatusLabel(row.original.status)}</Badge>,
      enableSorting: false,
    },
    ...(canWrite
      ? [actionsColumn<ActivitySummary>((activity) => [
          { key: 'edit', id: `menuItemEdit${owner.label}Activity`, label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate(ACTIVITY_PATHS.edit, { state: { owner: owner.key, ownerId, id: activity.id } }) } },
          { key: 'delete', id: `menuItemDelete${owner.label}Activity`, label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger', onSelect: () => { setToDelete(activity) } },
        ])]
      : []),
  ], [canWrite, navigate, owner, ownerId])
  //#endregion

  //#region Render
  return (
    <Stack gap={3}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <SecondaryCard title="Activities" actions={canWrite ? <Button size="sm" id={`btnAdd${owner.label}Activity`} startIcon={<Icon as={Plus} />} disabled={!ownerIsActive} onClick={() => { void navigate(ACTIVITY_PATHS.add, { state: { owner: owner.key, ownerId } }) }}>Add Activity</Button> : undefined}>
        <DataTable level="tertiary"
          id={`tbl${owner.label}Activities`}
          columns={columns}
          data={data?.items ?? []}
          getRowId={(activity) => String(activity.id)}
          loading={isLoading || isFetching}
          searchPlaceholder="Search by title..."
          columnMenu={false}
          emptyTitle="No Activities Found"
          emptyDescription={canWrite ? 'Try a different search, or add the first activity.' : 'Try a different search.'}
          server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
        />
      </SecondaryCard>
      <Show when={canWrite}>
        <Show when={!ownerIsActive}>
          <Text id={`txt${owner.label}ActivityInactiveHint`} tone="muted">An inactive {owner.noun} cannot get new activities. Set the status to Active first.</Text>
        </Show>
      </Show>
      <ConfirmDialog
        id={`dlgDelete${owner.label}Activity`}
        open={toDelete !== null}
        title="Delete Activity"
        message={`Delete ${toDelete?.title ?? 'This Activity'}? This Cannot Be Undone.`}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={handleConfirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </Stack>
  )
  //#endregion
}
