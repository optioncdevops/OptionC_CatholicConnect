import { describe, expect, it } from 'vitest'
import { getCoreRowModel, createTable, type ColumnDef } from '@tanstack/react-table'
import { toCsv, toCsvFromItems } from './exportCsv'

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

describe('toCsvFromItems', () => {
  it('writes every given row with the same headers, accessor values and escaping as the page export', () => {
    const columns: ColumnDef<Row>[] = [
      { accessorKey: 'name', header: 'Name' },
      { id: 'upper', header: 'Upper Name', accessorFn: (row) => row.name.toUpperCase() },
      { id: 'actions', header: 'Actions', meta: { system: true } },
    ]
    const table = createTable<Row>({ data: [], columns, state: {}, onStateChange: () => undefined, renderFallbackValue: '', getCoreRowModel: getCoreRowModel() })
    const items: Row[] = [{ name: 'A, B', note: '' }, { name: '=x', note: '' }, { name: 'plain', note: '' }]
    const csv = toCsvFromItems(table.getAllLeafColumns(), items).slice(1)
    expect(csv.split(String.fromCharCode(13, 10))).toEqual(['Name,Upper Name', '"A, B","A, B"', "'=x,'=X", 'plain,PLAIN'])
  })

  it('writes only the header row for no rows', () => {
    const table = createTable<Row>({ data: [], columns: [{ accessorKey: 'name', header: 'Name' }], state: {}, onStateChange: () => undefined, renderFallbackValue: '', getCoreRowModel: getCoreRowModel() })
    expect(toCsvFromItems(table.getAllLeafColumns(), []).slice(1)).toBe('Name')
  })
})
