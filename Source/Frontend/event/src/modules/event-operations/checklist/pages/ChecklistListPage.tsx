import { useState } from 'react'
import { Plus, RotateCcw, Save } from '@app/components/icons/fontAwesome'
import { useSearchParams } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { NativeSelect, FormPanelSection } from '@app/components/form'
import { Grid, PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { EventBand, useOpenLastEvent } from '@modules/event-context'
import { useChecklist, useDeleteTask, useSaveTaskOrder, useSetTaskCompleted, useSetTaskImportant, useSetTaskStatus } from '../hooks/useChecklist'
import type { ChecklistFilter, ChecklistTask } from '../types/Checklist.types'
import { CHECKLIST_FILTER_OPTIONS, applyOrder, completedTasks, eventIdFromQuery, filterFromValue, moveId, pendingTasks, toTaskIds } from '../utils/checklistUtils'
import { ChecklistEventPicker } from './partials/ChecklistEventPicker'
import { ChecklistLockNotice } from './partials/ChecklistLockNotice'
import { TaskModal } from './partials/TaskModal'
import { TaskTable } from './partials/TaskTable'

const PAGE_TITLE = 'Checklist'

/** What the task dialog shows: nothing, a new task, or the task of a row. */
type Editing = { kind: 'none' } | { kind: 'add' } | { kind: 'row'; id: number }

/**
 * Checklist: the tasks of one event of the signed-in user's parish. The event comes from the address (`/checklist?eventId=12`); without it the page
 * shows the event picker (searched on the server). The API returns the whole list in one call (at most 500 tasks); a dropdown above the list chooses
 * All Tasks, Pending or Completed. The Pending list keeps the order and moves a task up or down until Save Order. The task dialog (add, edit, view), the Done, Important and
 * Task Status controls of a row, Save Order and Delete show only with Write, for an event that is not Completed and whose Checklist module is on.
 */
export default function ChecklistListPage() {
  //#region Hooks
  const [params, setParams] = useSearchParams()
  const access = useFeatureAccess('/checklist')
  const remove = useDeleteTask()
  const setCompleted = useSetTaskCompleted()
  const setImportant = useSetTaskImportant()
  const setStatus = useSetTaskStatus()
  const saveOrder = useSaveTaskOrder()
  //#endregion

  //#region States
  const eventId = eventIdFromQuery(params.get('eventId'))
  useOpenLastEvent(eventId, setParams)
  const [filter, setFilter] = useState<ChecklistFilter>('all')
  const [order, setOrder] = useState<number[] | null>(null)
  const [editing, setEditing] = useState<Editing>({ kind: 'none' })
  const [toDelete, setToDelete] = useState<ChecklistTask | null>(null)
  const { data, isLoading, isFetching, error } = useChecklist(eventId ?? 0)
  //#endregion

  //#region Functions
  const canChange = access.canWrite && data !== undefined && !data.isCompleted && data.isModuleEnabled
  const pending = applyOrder(pendingTasks(data?.items ?? []), order)
  const completed = completedTasks(data?.items ?? [])
  // All Tasks: the pending ones in their order, then the completed ones (newest first), as the API sends them.
  const shown = filter === 'pending' ? pending : filter === 'completed' ? completed : [...pending, ...completed]
  //#endregion

  //#region Handlers
  const pickEvent = (id: number) => {
    setOrder(null)
    setParams({ eventId: String(id) })
  }

  const toggleCompleted = (task: ChecklistTask) => {
    if (eventId === undefined) return
    setCompleted.mutate({ eventId, id: task.id, isCompleted: !task.isCompleted }, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result) },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }

  const toggleImportant = (task: ChecklistTask) => {
    if (eventId === undefined) return
    setImportant.mutate({ eventId, id: task.id, isImportant: !task.isImportant }, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result) },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }

  const changeStatus = (task: ChecklistTask, taskStatus: number) => {
    if (eventId === undefined || taskStatus === task.taskStatus) return
    setStatus.mutate({ eventId, id: task.id, taskStatus }, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result) },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }

  const move = (task: ChecklistTask, step: -1 | 1) => {
    setOrder(moveId(toTaskIds(pending), task.id, step))
  }

  const submitOrder = () => {
    if (eventId === undefined) return
    saveOrder.mutate({ eventId, input: { ids: toTaskIds(pending) } }, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setOrder(null) },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }

  const confirmDelete = () => {
    if (!toDelete || eventId === undefined) return
    remove.mutate({ eventId, id: toDelete.id }, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setToDelete(null) },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Show when={eventId !== undefined && canChange}>
            <Button id="btnAddTask" startIcon={<Icon as={Plus} />} onClick={() => { setEditing({ kind: 'add' }) }}>Add Task</Button>
          </Show>
        }
      />
      <Show when={eventId === undefined}>
        <ChecklistEventPicker pageTitle={PAGE_TITLE} onPick={pickEvent} />
      </Show>
      <Show when={eventId !== undefined}>
        <Show when={error}>
          <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
        </Show>
        <Show when={isLoading}>
          <PageSpinner />
        </Show>
        <Show when={data}>
          <EventBand id="txtChecklistEventName" eventId={eventId} name={data?.eventName}>
            <FormPanelSection id="sectionChecklist" title="Tasks">
          <ChecklistLockNotice pageTitle={PAGE_TITLE} isCompleted={data?.isCompleted ?? false} isModuleEnabled={data?.isModuleEnabled ?? true} />
          <Grid cols={4}>
            <NativeSelect
              id="ddlChecklistFilter"
              aria-label="Task Filter"
              options={CHECKLIST_FILTER_OPTIONS}
              value={filter}
              onChange={(event) => { setFilter(filterFromValue(event.target.value)) }}
            />
          </Grid>
          <Show when={filter === 'pending' && canChange && pending.length > 1}>
            <Alert id="txtChecklistReorderHint" tone="info">To change the order of the tasks, open the row menu and choose Move Up or Move Down, then press Save Order.</Alert>
          </Show>
          <Show when={filter === 'pending' && canChange && order !== null}>
            <Row gap={3} wrap>
              <Text id="txtChecklistOrderNote" tone="muted">The new order is not saved yet.</Text>
              <Button id="btnSaveTaskOrder" startIcon={<Icon as={Save} />} loading={saveOrder.isPending} onClick={submitOrder}>Save Order</Button>
              <Button id="btnResetTaskOrder" variant="outline" startIcon={<Icon as={RotateCcw} />} onClick={() => { setOrder(null) }} disabled={saveOrder.isPending}>Reset Order</Button>
            </Row>
          </Show>
          <TaskTable
            id="tblTasks"
            tasks={shown}
            filter={filter}
            canChange={canChange}
            loading={isFetching || setCompleted.isPending || setImportant.isPending || setStatus.isPending}
            onOpen={(task) => { setEditing({ kind: 'row', id: task.id }) }}
            onToggleCompleted={toggleCompleted}
            onToggleImportant={toggleImportant}
            onStatusChange={changeStatus}
            onMove={move}
            onDelete={setToDelete}
          />
            </FormPanelSection>
          </EventBand>
        </Show>
      </Show>
      <Show when={editing.kind !== 'none' && eventId !== undefined}>
        <TaskModal
          key={editing.kind === 'row' ? editing.id : 0}
          eventId={eventId ?? 0}
          taskId={editing.kind === 'row' ? editing.id : undefined}
          canChange={canChange}
          pageTitle={PAGE_TITLE}
          onClose={() => { setEditing({ kind: 'none' }) }}
        />
      </Show>
      <ConfirmDialog
        id="dlgDeleteTask"
        open={toDelete !== null}
        title="Delete Task"
        message="Are you sure to delete this Task? This cannot be undone."
        recordName={toDelete?.title}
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
