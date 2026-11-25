import { useMemo, useState } from 'react'
import { Eye, Pencil, Plus, Trash2 } from 'lucide-react'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon, PrimaryCard } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { SpeakerAvatar } from '../../components/SpeakerLogo'
import { SpeakerLockNotice } from '../../components/SpeakerLockNotice'
import { useDeleteSpeaker, useSpeakerList } from '../../hooks/useSpeakers'
import type { Speaker, SpeakerFormState } from '../../types/Speaker.types'
import { speakerName, toSpeakerQuery } from '../../utils/speakerUtils'

export interface SpeakersPanelProps {
  /** The event whose speakers are shown. */
  eventId: number
  /** The title of the page the panel sits on: the title of every toast and alert (rule F-11). */
  pageTitle: string
}

/**
 * The Speakers section of the Speakers And Sponsors page: the speakers of one event, paged, searched (start of the first or last name) and sorted on the server
 * (the column ids `name` and `email` are the sort keys the API whitelists), as cards (default) or a table. Add, Edit and Delete show only with Write, for an event that is
 * not Completed and whose Speakers module is on; otherwise the row opens the read-only form (View).
 */
export function SpeakersPanel({ eventId, pageTitle }: SpeakersPanelProps) {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/speakers')
  const remove = useDeleteSpeaker()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [toDelete, setToDelete] = useState<Speaker | null>(null)
  const { data, isLoading, isFetching, error } = useSpeakerList(toSpeakerQuery(eventId, state))
  //#endregion

  //#region Functions
  const canChange = access.canWrite && data !== undefined && !data.isCompleted && data.isModuleEnabled
  //#endregion

  //#region Handlers
  const addSpeaker = () => {
    const formState: SpeakerFormState = { eventId }
    void navigate('/add-speaker', { state: formState })
  }

  const confirmDelete = () => {
    if (!toDelete) return
    const lastOnPage = data?.items.length === 1 && state.pageIndex > 0
    remove.mutate({ eventId, id: toDelete.id }, {
      onSuccess: (result) => {
        notify.result(pageTitle, result)
        setToDelete(null)
        if (lastOnPage) setState((current) => ({ ...current, pageIndex: current.pageIndex - 1 }))
      },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<Speaker>[]>(() => [
    { id: 'logo', header: 'Photo', enableSorting: false, cell: ({ row }) => <SpeakerAvatar eventId={eventId} speaker={row.original} /> },
    { id: 'name', header: 'Name', accessorFn: (row) => speakerName(row) },
    { id: 'email', header: 'Email', accessorKey: 'email' },
    { id: 'jobTitle', header: 'Job Title', accessorKey: 'jobTitle', enableSorting: false },
    { id: 'organization', header: 'Organization', accessorKey: 'organization', enableSorting: false },
    actionsColumn<Speaker>((row) => {
      const formState: SpeakerFormState = { eventId, id: row.id }
      return canChange
        ? [
            { key: 'edit', id: 'menuItemEditSpeaker', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate('/edit-speaker', { state: formState }) } },
            { key: 'delete', id: 'menuItemDeleteSpeaker', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
          ]
        : [{ key: 'view', id: 'menuItemViewSpeaker', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate('/edit-speaker', { state: formState }) } }]
    }),
  ], [eventId, canChange, navigate])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={data}>
        <SpeakerLockNotice pageTitle={pageTitle} isCompleted={data?.isCompleted ?? false} isModuleEnabled={data?.isModuleEnabled ?? true} />
      </Show>
      <PrimaryCard
        id="sectionSpeakers"
        title="Speakers"
        actions={
          <Show when={canChange}>
            <Button id="btnAddSpeaker" startIcon={<Icon as={Plus} />} onClick={addSpeaker}>Add Speaker</Button>
          </Show>
        }
        flush
      >
        <DataTable
          id="tblSpeakers"
          embedded
          columns={columns}
          data={data?.items ?? []}
          getRowId={(row) => String(row.id)}
          loading={isLoading || isFetching}
          searchPlaceholder="Search By First Or Last Name"
          exportFileName="speakers"
          emptyTitle="No Speakers Found"
          emptyDescription={state.search !== '' ? 'Try a different search.' : (canChange ? 'Add the first speaker to get started.' : 'No speakers have been added to this event.')}
          server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
        />
        <ConfirmDialog
          id="dlgDeleteSpeaker"
          open={toDelete !== null}
          title="Delete Speaker"
          message={toDelete ? `${speakerName(toDelete)} Will Be Deleted. This Cannot Be Undone.` : ''}
          confirmLabel="Delete"
          tone="danger"
          loading={remove.isPending}
          onConfirm={confirmDelete}
          onCancel={() => { setToDelete(null) }}
        />
      </PrimaryCard>
    </Stack>
  )
  //#endregion
}
