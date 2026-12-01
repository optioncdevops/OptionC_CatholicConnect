import { useState } from 'react'
import { ArrowLeftRight, CheckCheck, ListTodo, Plus, RotateCcw, Save } from '@app/components/icons/fontAwesome'
import { useSearchParams } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Badge, Alert, Button, ConfirmDialog, Icon, ButtonNavbar, PageSpinner, type ButtonNavbarItem } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { EventBand, EventMoreMenu } from '@modules/event-context'
import { useChecklist, useDeleteTask, useSaveTaskOrder, useSetTaskCompleted, useSetTaskImportant } from '../hooks/useChecklist'
import type { ChecklistTask } from '../types/Checklist.types'
import { applyOrder, completedTasks, eventIdFromQuery, moveId, pendingTasks, toTaskIds } from '../utils/checklistUtils'
import { ChecklistEventPicker } from './partials/ChecklistEventPicker'
import { ChecklistLockNotice } from './partials/ChecklistLockNotice'
import { QuickAddTask } from './partials/QuickAddTask'
import { TaskModal } from './partials/TaskModal'
import { TaskTable } from './partials/TaskTable'

const PAGE_TITLE = 'Checklist'

/** The two lists of the page. */
type ChecklistTab = 'pending' | 'completed'

/** What the task drawer shows: nothing, a new task, or the task of a row. */
type Editing = { kind: 'none' } | { kind: 'add' } | { kind: 'row'; id: number }

/**
 * Checklist: the tasks of one event of the signed-in user's parish. The event comes from the address (`/checklist?eventId=12`); without it the page
 * shows the event picker (searched on the server). The API returns the whole list in one call (at most 500 tasks): the Pending Tasks tab keeps
 * the order and moves a task up or down until Save Order, the Completed Tasks tab lists the finished ones. The quick add box, the task drawer
 * (add, edit, view), the completion and important toggles, Save Order and Delete show only with Write, for an event that is not Completed and
 * whose Checklist module is on.
 */
export default function ChecklistListPage() {
  //#region Hooks
  const [params, setParams] = useSearchParams()
  const access = useFeatureAccess('/checklist')
  const remove = useDeleteTask()
  const setCompleted = useSetTaskCompleted()
  const setImportant = useSetTaskImportant()
  const saveOrder = useSaveTaskOrder()
  //#endregion

  //#region States
  const eventId = eventIdFromQuery(params.get('eventId'))
  const [tab, setTab] = useState<ChecklistTab>('pending')
  const [order, setOrder] = useState<number[] | null>(null)
  const [editing, setEditing] = useState<Editing>({ kind: 'none' })
  const [toDelete, setToDelete] = useState<ChecklistTask | null>(null)
  const { data, isLoading, isFetching, error } = useChecklist(eventId ?? 0)
  //#endregion

  //#region Functions
  const canChange = access.canWrite && data !== undefined && !data.isCompleted && data.isModuleEnabled
  const pending = applyOrder(pendingTasks(data?.items ?? []), order)
  const completed = completedTasks(data?.items ?? [])
  const tabs: ButtonNavbarItem<ChecklistTab>[] = [
    { key: 'pending', id: 'tabPendingTasks', label: <>Pending Tasks <Badge tone="primary">{data?.pendingCount ?? 0}</Badge></>, icon: <Icon as={ListTodo} /> },
    { key: 'completed', id: 'tabCompletedTasks', label: <>Completed Tasks <Badge tone="neutral">{data?.completedCount ?? 0}</Badge></>, icon: <Icon as={CheckCheck} /> },
  ]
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
          <Show when={eventId !== undefined}>
            <EventMoreMenu id="menuChecklistMore" items={[{ key: 'chooseEvent', id: 'menuItemChooseAnotherEvent', label: 'Choose Another Event', icon: <Icon as={ArrowLeftRight} />, onSelect: () => { setParams({}); setOrder(null) } }]} />
            <Show when={canChange}>
              <Button id="btnAddTask" startIcon={<Icon as={Plus} />} onClick={() => { setEditing({ kind: 'add' }) }}>Add Task</Button>
            </Show>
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
          <EventBand id="txtChecklistEventName" eventId={eventId} name={data?.eventName} />
          <ChecklistLockNotice pageTitle={PAGE_TITLE} isCompleted={data?.isCompleted ?? false} isModuleEnabled={data?.isModuleEnabled ?? true} />
          <Show when={canChange}>
            <QuickAddTask eventId={eventId ?? 0} pageTitle={PAGE_TITLE} />
          </Show>
          <ButtonNavbar id="navChecklist" ariaLabel="Choose Task List" items={tabs} value={tab} onChange={setTab} />
          <Show when={tab === 'pending'}>
            <Show when={canChange && pending.length > 1}>
              <Text id="txtChecklistReorderHint" tone="muted" size="sm">To change the order of the tasks, open the row menu and choose Move Up or Move Down, then press Save Order.</Text>
            </Show>
            <Show when={canChange && order !== null}>
              <Row gap={3} wrap>
                <Text id="txtChecklistOrderNote" tone="muted">The new order is not saved yet.</Text>
                <Button id="btnSaveTaskOrder" startIcon={<Icon as={Save} />} loading={saveOrder.isPending} onClick={submitOrder}>Save Order</Button>
                <Button id="btnResetTaskOrder" variant="outline" startIcon={<Icon as={RotateCcw} />} onClick={() => { setOrder(null) }} disabled={saveOrder.isPending}>Reset Order</Button>
              </Row>
            </Show>
            <TaskTable
              id="tblPendingTasks"
              tasks={pending}
              isPendingList
              canChange={canChange}
              loading={isFetching || setCompleted.isPending || setImportant.isPending}
              onOpen={(task) => { setEditing({ kind: 'row', id: task.id }) }}
              onToggleCompleted={toggleCompleted}
              onToggleImportant={toggleImportant}
              onMove={move}
              onDelete={setToDelete}
            />
          </Show>
          <Show when={tab === 'completed'}>
            <TaskTable
              id="tblCompletedTasks"
              tasks={completed}
              isPendingList={false}
              canChange={canChange}
              loading={isFetching || setCompleted.isPending || setImportant.isPending}
              onOpen={(task) => { setEditing({ kind: 'row', id: task.id }) }}
              onToggleCompleted={toggleCompleted}
              onToggleImportant={toggleImportant}
              onMove={move}
              onDelete={setToDelete}
            />
          </Show>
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
        message={toDelete ? `The Task ${toDelete.title} Will Be Deleted. This Cannot Be Undone.` : ''}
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
