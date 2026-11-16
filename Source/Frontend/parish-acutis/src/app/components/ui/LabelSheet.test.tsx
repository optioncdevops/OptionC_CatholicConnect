import { render, screen, within } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { LABELS_PER_SHEET, LabelSheet, toLabelSheets } from './LabelSheet'

const label = (id: number) => ({ key: String(id), lines: [`Name ${String(id)}`, '', null, `${String(id)} Main Street`] })

describe('LabelSheet', () => {
  it('cuts the labels into sheets of 30', () => {
    expect(LABELS_PER_SHEET).toBe(30)
    expect(toLabelSheets([]).length).toBe(0)
    expect(toLabelSheets(Array.from({ length: 61 }, (_, index) => index)).map((sheet) => sheet.length)).toEqual([30, 30, 1])
  })

  it('prints one sheet per 30 labels with the filled lines of each label', () => {
    render(<LabelSheet id="docLabels" title="Mailing Labels" printButtonId="btnPrintLabels" labels={Array.from({ length: 31 }, (_, index) => label(index + 1))} />)
    const document = screen.getByRole('document', { name: 'Mailing Labels' })
    const sheets = within(document).getAllByRole('region')
    expect(sheets.map((sheet) => sheet.getAttribute('aria-label'))).toEqual(['Sheet 1', 'Sheet 2'])
    expect(within(within(document).getByRole('region', { name: 'Sheet 2' })).getByText('Name 31')).toBeTruthy()
    expect(within(within(document).getByRole('region', { name: 'Sheet 1' })).getByText('1 Main Street')).toBeTruthy()
    expect(document.id).toBe('docLabels')
    expect(screen.getByRole('button', { name: 'Print' }).id).toBe('btnPrintLabels')
  })

  it('shows the empty text and disables Print without labels', () => {
    render(<LabelSheet id="docLabels" title="Mailing Labels" printButtonId="btnPrintLabels" labels={[]} emptyText="No Families To Label." />)
    expect(screen.getByText('No Families To Label.')).toBeTruthy()
    expect(screen.getByRole('button', { name: 'Print' }).hasAttribute('disabled')).toBe(true)
  })
})
