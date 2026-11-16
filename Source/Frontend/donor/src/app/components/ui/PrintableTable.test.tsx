import { render, screen, within } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { PrintableTable, type PrintableTableColumn } from './PrintableTable'

interface Row {
  id: number
  name: string
  city?: string
}

const COLUMNS: PrintableTableColumn<Row>[] = [
  { key: 'name', header: 'Name', cell: (row) => row.name },
  { key: 'city', header: 'City', cell: (row) => row.city },
]

describe('PrintableTable', () => {
  it('prints the letterhead, the title, the filters, the rows and the footer, skipping empty lines', () => {
    render(
      <PrintableTable
        id="docReport"
        printButtonId="btnPrintReport"
        title="Birthday Report"
        letterhead={['Saint Mary', '', null, '1 Main Street']}
        subtitle={['Birthday From 01/11/2026 To 30/11/2026', undefined]}
        columns={COLUMNS}
        rows={[{ id: 1, name: 'Doe, John', city: 'Springfield' }, { id: 2, name: 'Roe, Ann' }]}
        getRowKey={(row) => String(row.id)}
        footer="Printed On 15 Nov 2026 By Jane Doe"
      />,
    )
    const sheet = screen.getByRole('article', { name: 'Birthday Report' })
    expect(within(sheet).getAllByRole('paragraph').map((p) => p.textContent)).toEqual(['Saint Mary', '1 Main Street', 'Birthday From 01/11/2026 To 30/11/2026', 'Printed On 15 Nov 2026 By Jane Doe'])
    expect(within(sheet).getAllByRole('columnheader').map((th) => th.textContent)).toEqual(['Name', 'City'])
    expect(within(sheet).getAllByRole('row').slice(1).map((tr) => tr.textContent)).toEqual(['Doe, JohnSpringfield', 'Roe, Ann-'])
    expect(screen.getByRole('button', { name: 'Print' }).id).toBe('btnPrintReport')
  })

  it('shows the empty text across the columns when there is no row', () => {
    render(<PrintableTable id="docReport" printButtonId="btnPrintReport" title="Report" columns={COLUMNS} rows={[]} getRowKey={(row) => String(row.id)} emptyText="No Members To Print." />)
    const cell = screen.getByRole('cell', { name: 'No Members To Print.' })
    expect(cell.getAttribute('colspan')).toBe('2')
  })
})
