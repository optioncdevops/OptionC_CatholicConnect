import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable } from './DataTable'
import { actionsColumn } from './RowActions'

interface Row { id: string; name: string }
const data: Row[] = [{ id: '1', name: 'Alice' }]

describe('actionsColumn', () => {
  it('shows an Actions header as the first column and one icon button per action', async () => {
    const onEdit = vi.fn()
    const columns: ColumnDef<Row>[] = [
      { accessorKey: 'name', header: 'Name' },
      actionsColumn<Row>(() => [
        { key: 'edit', label: 'Edit', onSelect: onEdit },
        { key: 'delete', label: 'Delete', tone: 'danger', onSelect: vi.fn() },
      ]),
    ]
    render(<DataTable id="tblRows" columns={columns} data={data} getRowId={(r) => r.id} />)
    const headers = screen.getAllByRole('columnheader').map((h) => h.textContent)
    expect(headers[0]).toBe('Actions')
    const edit = screen.getByRole('button', { name: 'Edit' })
    expect(edit.id).toBe('ibtnEditRows1')
    expect(screen.getByRole('button', { name: 'Delete' }).id).toBe('ibtnDeleteRows1')
    await userEvent.click(edit)
    expect(onEdit).toHaveBeenCalledTimes(1)
  })

  it('renders no button for a row without actions', () => {
    const columns: ColumnDef<Row>[] = [{ accessorKey: 'name', header: 'Name' }, actionsColumn<Row>(() => [])]
    render(<DataTable columns={columns} data={data} getRowId={(r) => r.id} />)
    expect(screen.queryByRole('button', { name: 'Edit' })).toBeNull()
  })
})
