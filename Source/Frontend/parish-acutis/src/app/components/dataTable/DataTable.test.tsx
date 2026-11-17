import type { ReactElement } from 'react'
import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { describe, expect, it } from 'vitest'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable } from './DataTable'

interface Row { id: string; name: string; qty: number }
const data: Row[] = [
  { id: '1', name: 'Charlie', qty: 3 },
  { id: '2', name: 'Alice', qty: 9 },
  { id: '3', name: 'Bob', qty: 1 },
]
const columns: ColumnDef<Row>[] = [
  { accessorKey: 'name', header: 'Name' },
  { accessorKey: 'qty', header: 'Qty' },
]

/** The table refreshes through the query client, so it renders inside a provider. */
const renderTable = (ui: ReactElement) => render(<QueryClientProvider client={new QueryClient()}>{ui}</QueryClientProvider>)

const names = () => within(screen.getAllByRole('rowgroup')[1] as HTMLElement).getAllByRole('row').map((r) => r.textContent)

describe('DataTable (client mode)', () => {
  it('sorts when a header is clicked', async () => {
    renderTable(<DataTable columns={columns} data={data} getRowId={(r) => r.id} />)
    await userEvent.click(screen.getByRole('button', { name: /name/i }))
    expect(names()).toEqual(['Alice9', 'Bob1', 'Charlie3'])
  })

  it('filters by the search text and shows the empty state', async () => {
    renderTable(<DataTable columns={columns} data={data} getRowId={(r) => r.id} emptyTitle="No rows" />)
    await userEvent.type(screen.getByRole('searchbox'), 'ali')
    expect(names()).toEqual(['Alice9'])
    await userEvent.clear(screen.getByRole('searchbox'))
    await userEvent.type(screen.getByRole('searchbox'), 'zzz')
    expect(screen.getByText('No rows')).toBeInTheDocument()
  })

  it('reports the selected rows', async () => {
    let selected: Row[] = []
    renderTable(<DataTable columns={columns} data={data} getRowId={(r) => r.id} selectable onSelectionChange={(rows) => { selected = rows }} />)
    await userEvent.click(screen.getAllByRole('checkbox', { name: 'Select Row' })[1] as HTMLElement)
    expect(selected.map((r) => r.id)).toEqual(['2'])
  })
})
