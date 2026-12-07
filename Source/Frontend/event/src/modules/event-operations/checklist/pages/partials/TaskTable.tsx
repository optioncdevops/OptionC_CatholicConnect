import { useMemo } from 'react'
import { ArrowDown, ArrowUp, Eye, Pencil, Star, Trash2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { Checkbox, NativeSelect } from '@app/components/form'
import { Badge, Icon, IconButton, type MenuItemDef } from '@app/components/ui'
import { formatDate, formatUtcDateTime } from '@app/utilities/dateFormat'
import type { ChecklistFilter, ChecklistTask } from '../../types/Checklist.types'
import { EMPTY_CELL, TASK_STATUS_OPTIONS } from '../../utils/checklistUtils'

export interface TaskTableProps {
  /** Id of the table (`tblTasks`). */
  id: string
  tasks: ChecklistTask[]
  /** Which tasks the table shows: the pending list can be moved (Move Up and Move Down); the Completed On column shows unless only pending tasks are listed. */
  filter: ChecklistFilter
  /** False for a Read Only role, a Completed event or a switched-off module: the rows only open as View and the status is only text. */
  canChange: boolean
  loading: boolean
  onOpen: (task: ChecklistTask) => void
  onToggleCompleted: (task: ChecklistTask) => void
  onToggleImportant: (task: ChecklistTask) => void
  onStatusChange: (task: ChecklistTask, taskStatus: number) => void
  onMove: (task: ChecklistTask, step: -1 | 1) => void
  onDelete: (task: ChecklistTask) => void
}

/** The status text of a completed task: Done is the Completed state, so the stored status is not shown for it. */
const COMPLETED_LABEL = 'Completed'

const STATUS_LABELS = new Map(TASK_STATUS_OPTIONS.map((option) => [option.value, option.label]))

/**
 * The tasks of the checklist as one list (all of them, only the pending ones in their order, or only the completed ones), a client-side `DataTable` because the API
 * returns the whole list (at most 500 tasks). Sorting is off so the pending order is the order of the rows. The Task Status column is a dropdown (Not Started, In
 * Progress, On Hold: Completed is the Done checkbox); the row menu holds Edit, Move Up / Move Down (pending list only) and Delete.
 */
export function TaskTable({ id, tasks, filter, canChange, loading, onOpen, onToggleCompleted, onToggleImportant, onStatusChange, onMove, onDelete }: TaskTableProps) {
  const isPendingList = filter === 'pending'

  //#region Columns
  // The Done checkbox and the Important star are in the row itself, so the row menu does not repeat them.
  const columns = useMemo<ColumnDef<ChecklistTask>[]>(() => {
    const doneColumn: ColumnDef<ChecklistTask> = {
      id: 'isCompleted',
      header: 'Done',
      accessorFn: (row) => (row.isCompleted ? 'Yes' : 'No'),
      enableSorting: false,
      cell: ({ row }) => (
        <Checkbox
          id={`chkTaskDone${String(row.original.id)}`}
          label={null}
          aria-label={row.original.isCompleted ? 'Mark As Pending' : 'Mark As Completed'}
          checked={row.original.isCompleted}
          onChange={() => { onToggleCompleted(row.original) }}
        />
      ),
    }
    const statusColumn: ColumnDef<ChecklistTask> = {
      id: 'taskStatus',
      header: 'Task Status',
      accessorFn: (row) => (row.isCompleted ? COMPLETED_LABEL : STATUS_LABELS.get(String(row.taskStatus)) ?? EMPTY_CELL),
      enableSorting: false,
      meta: { minWidth: 'md' },
      cell: ({ row }) => (canChange && !row.original.isCompleted
        ? (
          <NativeSelect
            id={`ddlTaskStatus${String(row.original.id)}`}
            aria-label="Task Status"
            options={TASK_STATUS_OPTIONS}
            value={String(row.original.taskStatus)}
            onChange={(event) => { onStatusChange(row.original, Number(event.target.value)) }}
          />
        )
        : (row.original.isCompleted ? COMPLETED_LABEL : STATUS_LABELS.get(String(row.original.taskStatus)) ?? EMPTY_CELL)),
    }
    const base: ColumnDef<ChecklistTask>[] = [
      ...(canChange ? [doneColumn] : []),
      { id: 'title', header: 'Task Name', accessorKey: 'title', enableSorting: false },
      statusColumn,
      {
        id: 'isImportant',
        header: 'Important',
        accessorFn: (row) => (row.isImportant ? 'Important' : ''),
        enableSorting: false,
        cell: ({ row }) => (canChange
          ? (
            <IconButton
              id={`ibtnTaskImportant${String(row.original.id)}`}
              label={row.original.isImportant ? 'Remove Important' : 'Mark As Important'}
              icon={<Icon as={Star} />}
              size="sm"
              tone={row.original.isImportant ? 'warning' : 'neutral'}
              onClick={() => { onToggleImportant(row.original) }}
            />
          )
          : (row.original.isImportant ? <Badge tone="gold" dot>Important</Badge> : null)),
      },
      { id: 'categoryName', header: 'Category', accessorFn: (row) => row.categoryName ?? EMPTY_CELL, enableSorting: false },
      { id: 'assignedName', header: 'Assigned To', accessorFn: (row) => row.assignedName ?? EMPTY_CELL, enableSorting: false },
      { id: 'dueDate', header: 'Due Date', accessorFn: (row) => formatDate(row.dueDate), enableSorting: false },
    ]
    if (!isPendingList) base.push({ id: 'completedAt', header: 'Completed On', accessorFn: (row) => formatUtcDateTime(row.completedAt), enableSorting: false })
    base.push({ id: 'createdByName', header: 'Created By', accessorFn: (row) => row.createdByName ?? EMPTY_CELL, enableSorting: false })
    base.push(actionsColumn<ChecklistTask>((row) => {
      if (!canChange) return [{ key: 'view', id: 'menuItemViewTask', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { onOpen(row) } }]
      const index = tasks.findIndex((task) => task.id === row.id)
      const items: MenuItemDef[] = [
        { key: 'edit', id: 'menuItemEditTask', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { onOpen(row) } },
        // Edit, Delete, then the other actions (owner order 2026-12-07).
        { key: 'delete', id: 'menuItemDeleteTask', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger', onSelect: () => { onDelete(row) } },
      ]
      if (isPendingList) {
        items.push({ key: 'up', id: 'menuItemMoveTaskUp', label: 'Move Up', icon: <Icon as={ArrowUp} />, disabled: index <= 0, onSelect: () => { onMove(row, -1) } })
        items.push({ key: 'down', id: 'menuItemMoveTaskDown', label: 'Move Down', icon: <Icon as={ArrowDown} />, disabled: index < 0 || index >= tasks.length - 1, onSelect: () => { onMove(row, 1) } })
      }
      return items
    }))
    return base
  }, [tasks, isPendingList, canChange, onOpen, onToggleCompleted, onToggleImportant, onStatusChange, onMove, onDelete])
  //#endregion

  //#region Render
  return (
    <DataTable
      id={id}
      columns={columns}
      data={tasks}
      getRowId={(row) => String(row.id)}
      loading={loading}
      exportFileName="tasks"
      emptyTitle={filter === 'completed' ? 'No Completed Tasks' : filter === 'pending' ? 'No Pending Tasks' : 'No Tasks'}
      emptyDescription={filter !== 'completed' && canChange ? 'Add the first task of this event.' : undefined}
    />
  )
  //#endregion
}
