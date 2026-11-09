import { describe, expect, it } from 'vitest'
import { getCoreRowModel, createTable, type ColumnDef } from '@tanstack/react-table'
import { toCsv } from './exportCsv'

interface Row { name: string; note: string }

describe('toCsv', () => {
  it('quotes commas, doubles quotes and neutralises spreadsheet formulas', () => {
    const columns: ColumnDef<Row>[] = [{ accessorKey: 'name', header: 'Name' }, { accessorKey: 'note', header: 'Note' }]
    const table = createTable<Row>({
      data: [{ name: 'A, B', note: '=SUM(1,2)' }, { name: 'Say "hi"', note: 'ok' }],
      columns,
      state: {},
      onStateChange: () => undefined,
      renderFallbackValue: '',
      getCoreRowModel: getCoreRowModel(),
    })
    // The first character is the BOM that makes Excel read the file as UTF-8.
    const csv = toCsv(table.getAllLeafColumns(), table.getRowModel().rows).slice(1)
    expect(csv.split('\r\n')).toEqual(['Name,Note', '"A, B","\'=SUM(1,2)"', '"Say ""hi""",ok'])
  })
})
