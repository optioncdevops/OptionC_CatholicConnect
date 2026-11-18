import { useMemo } from 'react'
import { ArrowDown, ArrowUp, Check, Eye, Pencil, RotateCcw, Star, Trash2 } from 'lucide-react'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { Checkbox } from '@app/components/form'
import { Badge, Icon, IconButton, type MenuItemDef } from '@app/components/ui'
import { formatDate, formatDateTime } from '@app/utilities/dateFormat'
import type { ChecklistTask } from '../../types/Checklist.types'

export interface TaskTableProps {
  /** Id of the table (`tblPendingTasks`, `tblCompletedTasks`). */
  id: string
  tasks: ChecklistTask[]
  /** True for the pending list: its rows can be moved and the Completed On column is left out. */
  isPendingList: boolean
  /** False for a Read Only role, a Completed event or a switched-off module: the rows only open as View. */
  canChange: boolean
  loading: boolean
  onOpen: (task: ChecklistTask) => void
  onToggleCompleted: (task: ChecklistTask) => void
  onToggleImportant: (task: ChecklistTask) => void
  onMove: (task: ChecklistTask, step: -1 | 1) => void
  onDelete: (task: ChecklistTask) => void
}

/**
 * One list of the checklist (the pending tasks in their order or the completed ones), a client-side `DataTable` because the API returns the whole
 * list (at most 500 tasks). Sorting is off so the pending order is the order of the rows; the row menu holds Edit, the completion and important
 * toggles, Move Up / Move Down (pending only) and Delete.
 */
export function TaskTable({ id, tasks, isPendingList, canChange, loading, onOpen, onToggleCompleted, onToggleImportant, onMove, onDelete }: TaskTableProps) {
  //#region Columns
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
    const base: ColumnDef<ChecklistTask>[] = [
      ...(canChange ? [doneColumn] : []),
      { id: 'title', header: 'Task Name', accessorKey: 'title', enableSorting: false },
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
      { id: 'categoryName', header: 'Category', accessorFn: (row) => row.categoryName ?? '', enableSorting: false },
      { id: 'assignedUserName', header: 'Assigned To', accessorFn: (row) => row.assignedUserName ?? '', enableSorting: false },
      { id: 'dueDate', header: 'Due Date', accessorFn: (row) => formatDate(row.dueDate), enableSorting: false },
    ]
    if (!isPendingList) base.push({ id: 'completedAt', header: 'Completed On', accessorFn: (row) => formatDateTime(row.completedAt), enableSorting: false })
    base.push({ id: 'createdByName', header: 'Created By', accessorFn: (row) => row.createdByName ?? '', enableSorting: false })
    base.push(actionsColumn<ChecklistTask>((row) => {
      if (!canChange) return [{ key: 'view', id: 'menuItemViewTask', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { onOpen(row) } }]
      const index = tasks.findIndex((task) => task.id === row.id)
      const items: MenuItemDef[] = [
        { key: 'edit', id: 'menuItemEditTask', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { onOpen(row) } },
        row.isCompleted
          ? { key: 'reopen', id: 'menuItemReopenTask', label: 'Mark As Pending', icon: <Icon as={RotateCcw} />, onSelect: () => { onToggleCompleted(row) } }
          : { key: 'complete', id: 'menuItemCompleteTask', label: 'Mark As Completed', icon: <Icon as={Check} />, onSelect: () => { onToggleCompleted(row) } },
        { key: 'important', id: 'menuItemImportantTask', label: row.isImportant ? 'Remove Important' : 'Mark As Important', icon: <Icon as={Star} />, onSelect: () => { onToggleImportant(row) } },
      ]
      if (isPendingList) {
        items.push({ key: 'up', id: 'menuItemMoveTaskUp', label: 'Move Up', icon: <Icon as={ArrowUp} />, disabled: index <= 0, onSelect: () => { onMove(row, -1) } })
        items.push({ key: 'down', id: 'menuItemMoveTaskDown', label: 'Move Down', icon: <Icon as={ArrowDown} />, disabled: index < 0 || index >= tasks.length - 1, onSelect: () => { onMove(row, 1) } })
      }
      items.push({ key: 'delete', id: 'menuItemDeleteTask', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger', onSelect: () => { onDelete(row) } })
      return items
    }))
    return base
  }, [tasks, isPendingList, canChange, onOpen, onToggleCompleted, onToggleImportant, onMove, onDelete])
  //#endregion

  //#region Render
  return (
    <DataTable
      id={id}
      columns={columns}
      data={tasks}
      getRowId={(row) => String(row.id)}
      loading={loading}
      searchPlaceholder="Search By Task Name"
      exportFileName={isPendingList ? 'pending-tasks' : 'completed-tasks'}
      emptyTitle={isPendingList ? 'No Pending Tasks' : 'No Completed Tasks'}
      emptyDescription={isPendingList && canChange ? 'Add the first task of this event.' : undefined}
    />
  )
  //#endregion
}
