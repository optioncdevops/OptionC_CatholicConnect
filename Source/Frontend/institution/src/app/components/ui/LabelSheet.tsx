import type { ReactNode } from 'react'
import { Printer } from '@app/components/icons/fontAwesome'
import { Button } from './Button'
import { Icon } from './Icon'

/** One label: a stable key (its record id) and its lines, top to bottom; empty lines are skipped. */
export interface LabelSheetItem {
  key: string
  lines: readonly (string | null | undefined)[]
}

export interface LabelSheetProps {
  /** Id of the sheets (`docMailingLabels`). */
  id: string
  /** Accessible name of the sheets (`Mailing Labels`). */
  title: string
  labels: readonly LabelSheetItem[]
  /** Id of the Print button (`btnPrintLabels`). */
  printButtonId: string
  /** Other toolbar buttons shown before Print; the toolbar is not printed. */
  actions?: ReactNode
  /** The text shown when there is no label. */
  emptyText?: string
}

/** The labels of one Avery 5160 / 8160 sheet: 3 columns of 10 rows. */
export const LABELS_PER_SHEET = 30

/** The labels cut into sheets of `LABELS_PER_SHEET`, in order. */
export const toLabelSheets = <T,>(labels: readonly T[]): T[][] => {
  const sheets: T[][] = []
  for (let start = 0; start < labels.length; start += LABELS_PER_SHEET) sheets.push(labels.slice(start, start + LABELS_PER_SHEET))
  return sheets
}

const filled = (lines: readonly (string | null | undefined)[]) => lines.filter((line): line is string => typeof line === 'string' && line.trim() !== '')

/**
 * Address labels laid out for Avery 5160 / 8160 sheets (US Letter, 30 labels of 2.625 x 1 in in 3 columns of 10, 0.5 in top margin, 0.1875 in side margin,
 * 0.125 in between the columns): a toolbar with Print that is not printed, then one sheet per 30 labels. When the browser prints, only the sheets are printed
 * (`.print-area`), each on its own page with no browser margin (`.label-sheet`, the `labels` page of base.css); print at 100 % scale ("Actual Size").
 */
export function LabelSheet({ id, title, labels, printButtonId, actions, emptyText = 'No Labels To Print.' }: LabelSheetProps) {
  const sheets = toLabelSheets(labels)
  return (
    <div className="flex flex-col gap-4">
      <div className="no-print flex flex-wrap items-center justify-end gap-2">
        {actions}
        <Button id={printButtonId} startIcon={<Icon as={Printer} />} disabled={labels.length === 0} onClick={() => { window.print() }}>Print</Button>
      </div>
      {labels.length === 0 ? (
        <p className="py-6 text-center text-sm text-fg-muted">{emptyText}</p>
      ) : (
        <div id={id} aria-label={title} role="document" className="print-area label-sheet flex flex-col items-center gap-6 overflow-x-auto print:block print:overflow-visible">
          {sheets.map((sheet, index) => (
            <section
              key={sheet[0]?.key}
              aria-label={`Sheet ${String(index + 1)}`}
              className="grid h-[11in] w-[8.5in] shrink-0 grid-cols-[repeat(3,2.625in)] grid-rows-[repeat(10,1in)] gap-x-[0.125in] bg-white px-[0.1875in] py-[0.5in] text-black shadow-card [break-after:page] last:[break-after:auto] print:shadow-none"
            >
              {sheet.map((label) => (
                <div key={label.key} className="flex flex-col justify-center overflow-hidden px-[0.125in] text-[9pt] leading-tight">
                  {filled(label.lines).map((line, lineIndex) => (
                    <span key={`${String(lineIndex)}-${line}`} className={lineIndex === 0 ? 'truncate font-semibold' : 'truncate'}>{line}</span>
                  ))}
                </div>
              ))}
            </section>
          ))}
        </div>
      )}
    </div>
  )
}
