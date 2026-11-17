import type { ReactElement } from 'react'
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { describe, expect, it, vi } from 'vitest'
import type { ColumnDef } from '@tanstack/react-table'
import { Pencil, Trash2 } from 'lucide-react'
import { DataTable } from './DataTable'
import { actionsColumn } from './RowActions'

interface Row { id: string; name: string }
const data: Row[] = [{ id: '1', name: 'Alice' }]

/** The table refreshes through the query client, so it renders inside a provider. */
const renderTable = (ui: ReactElement) => render(<QueryClientProvider client={new QueryClient()}>{ui}</QueryClientProvider>)

describe('actionsColumn', () => {
  it('shows one icon button per action, with the id of its definition, and runs the action on click', async () => {
    const onEdit = vi.fn()
    const columns: ColumnDef<Row>[] = [
      { accessorKey: 'name', header: 'Name' },
      actionsColumn<Row>((row) => [
        { key: 'edit', id: `ibtnEditRow${row.id}`, label: 'Edit', icon: <Pencil className="size-4" />, onSelect: onEdit },
        { key: 'delete', id: `ibtnDeleteRow${row.id}`, label: 'Delete', tone: 'danger', icon: <Trash2 className="size-4" />, onSelect: vi.fn() },
      ]),
    ]
    renderTable(<DataTable id="tblRows" columns={columns} data={data} getRowId={(r) => r.id} />)
    const edit = screen.getByRole('button', { name: 'Edit' })
    expect(edit.id).toBe('ibtnEditRow1')
    expect(screen.getByRole('button', { name: 'Delete' }).id).toBe('ibtnDeleteRow1')
    await userEvent.click(edit)
    expect(onEdit).toHaveBeenCalledTimes(1)
  })

  it('moves an action without an icon into the More Actions menu', async () => {
    const onView = vi.fn()
    const columns: ColumnDef<Row>[] = [
      { accessorKey: 'name', header: 'Name' },
      actionsColumn<Row>(() => [{ key: 'view', id: 'menuItemViewRow', label: 'View', onSelect: onView }]),
    ]
    renderTable(<DataTable id="tblRows" columns={columns} data={data} getRowId={(r) => r.id} />)
    expect(screen.queryByRole('button', { name: 'View' })).toBeNull()
    const more = screen.getByRole('button', { name: 'More Actions' })
    expect(more.id).toBe('tblRowsRow1Actions')
    await userEvent.click(more)
    await userEvent.click(screen.getByRole('menuitem', { name: 'View' }))
    expect(onView).toHaveBeenCalledTimes(1)
  })

  it('renders no button for a row without actions', () => {
    const columns: ColumnDef<Row>[] = [{ accessorKey: 'name', header: 'Name' }, actionsColumn<Row>(() => [])]
    renderTable(<DataTable columns={columns} data={data} getRowId={(r) => r.id} />)
    expect(screen.queryByRole('button', { name: 'More Actions' })).toBeNull()
  })
})
