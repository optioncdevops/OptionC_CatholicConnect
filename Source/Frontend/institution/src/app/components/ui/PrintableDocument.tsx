import type { ReactNode } from 'react'
import { Printer } from '@app/components/icons/fontAwesome'
import { Button } from './Button'
import { Icon } from './Icon'

/** One labelled value of a printable document. */
export interface PrintableField {
  /** Id of the value (`txtBaptismDate`). */
  id?: string
  label: string
  /** The value; an empty one (`undefined`, `null`, `''`) prints `-`. */
  value?: ReactNode
  /** True for a long text (agenda, remarks): it spans both columns and keeps its line breaks. */
  wide?: boolean
}

/** A small table printed under the values (action items, attachments): the header texts and the rows of cell texts; an empty cell prints `-`. */
export interface PrintableDocumentTable {
  /** Id of the table (`tblMeetingActionItemsPrint`). */
  id?: string
  /** The heading above the table (Title Case). */
  title: string
  headers: readonly string[]
  rows: readonly (readonly string[])[]
  /** The text of a table without rows. */
  emptyText?: string
}

/** One signature line at the foot of a printable document. */
export interface PrintableSignature {
  /** Id of the line (`txtSignaturePastor`). */
  id?: string
  /** The role printed under the line (`Parish Priest`). */
  label: string
  /** The name printed above the role, if known. */
  name?: string
  /** The signature image drawn just above the line (a `data:` URL built with `toImageDataUrl`), or nothing: the line is then left blank for a hand signature. */
  imageSrc?: string
  /** Accessible name of the signature image. */
  imageAlt?: string
}

export interface PrintableDocumentProps {
  /** Id of the document (`docBaptismCertificate`). */
  id: string
  /** The document title (`Certificate Of Baptism`). */
  title: string
  /** The letterhead under the logo: the issuer's name first, then its address or other lines; empty lines are skipped. */
  letterhead?: readonly (string | null | undefined)[]
  /** The logo image URL (a `data:` URL built with `toImageDataUrl`), or nothing. */
  logoSrc?: string
  /** Accessible name of the logo. */
  logoAlt?: string
  /** A sentence under the title. */
  intro?: ReactNode
  /** The labelled values, printed in two columns on paper and on wide screens. */
  fields: readonly PrintableField[]
  /** A free text printed under the values (notations, remarks). */
  notes?: ReactNode
  /** The heading of the notes. */
  notesLabel?: string
  /** Small tables printed after the values and the notes. */
  tables?: readonly PrintableDocumentTable[]
  /** The issue line at the foot (`Issued On 11/12/2026`). */
  issued?: string
  /** The signature lines at the foot. */
  signatures?: readonly PrintableSignature[]
  /** Id of the Print button (`btnPrintCertificate`); without it the document has no toolbar. */
  printButtonId?: string
  /** Other toolbar buttons shown before Print (a Back button); the toolbar is not printed. */
  actions?: ReactNode
  /** True for a document that exists only on paper: hidden on screen (no toolbar, no card) and shown when the browser prints, so a page's own Print button can call `window.print()`. */
  printOnly?: boolean
}

const isEmpty = (value: ReactNode) => value === undefined || value === null || value === ''

/**
 * A document laid out for paper (a certificate, a letter): a toolbar with Print that is not printed, then the sheet with the letterhead, the title, the
 * labelled values, the notes and the signature lines. When the browser prints, only the sheet is printed (`.print-area`, base.css), in black on white.
 */
export function PrintableDocument({ id, title, letterhead, logoSrc, logoAlt, intro, fields, notes, notesLabel, tables, issued, signatures, printButtonId, actions, printOnly = false }: PrintableDocumentProps) {
  const lines = (letterhead ?? []).filter((line): line is string => typeof line === 'string' && line.trim() !== '')
  return (
    <div className={printOnly ? 'hidden print:block' : 'flex flex-col gap-4'}>
      {!printOnly && printButtonId && (
        <div className="no-print flex flex-wrap items-center justify-end gap-2">
          {actions}
          <Button id={printButtonId} startIcon={<Icon as={Printer} />} onClick={() => { window.print() }}>Print</Button>
        </div>
      )}
      <article id={id} aria-label={title} className="print-area mx-auto flex w-full max-w-3xl flex-col gap-6 rounded-2xl border border-line bg-surface p-8 text-fg shadow-card print:max-w-none print:rounded-none print:border-0 print:bg-white print:p-0 print:text-black print:shadow-none">
        <header className="flex flex-col items-center gap-2 border-b border-line pb-4 text-center print:border-black">
          {logoSrc && <img src={logoSrc} alt={logoAlt ?? ''} className="h-20 w-auto object-contain" />}
          {lines.map((line, index) => (
            <p key={`${String(index)}-${line}`} className={index === 0 ? 'font-heading text-lg font-semibold' : 'text-sm text-fg-muted print:text-black'}>{line}</p>
          ))}
        </header>
        <h1 className="text-center font-heading text-2xl font-semibold tracking-wide">{title}</h1>
        {intro && <p className="text-center text-sm text-fg-muted print:text-black">{intro}</p>}
        <dl className="grid grid-cols-1 gap-x-8 gap-y-3 sm:grid-cols-2 print:grid-cols-2">
          {fields.map((field) => (
            <div key={field.label} className={`flex min-w-0 flex-col gap-0.5 border-b border-dashed border-line pb-1 print:border-black ${field.wide ? 'sm:col-span-2 print:col-span-2' : ''}`}>
              <dt className="text-xs font-medium text-fg-muted print:text-black">{field.label}</dt>
              <dd id={field.id} className={`m-0 text-sm break-words ${field.wide ? 'whitespace-pre-line' : ''}`}>{isEmpty(field.value) ? '-' : field.value}</dd>
            </div>
          ))}
        </dl>
        {!isEmpty(notes) && (
          <section className="flex flex-col gap-1">
            {notesLabel && <h2 className="text-xs font-medium text-fg-muted print:text-black">{notesLabel}</h2>}
            <p className="text-sm whitespace-pre-line">{notes}</p>
          </section>
        )}
        {(tables ?? []).map((table) => (
          <section key={table.title} className="flex flex-col gap-1">
            <h2 className="text-sm font-semibold">{table.title}</h2>
            <table id={table.id} className="w-full border-collapse text-xs">
              <thead>
                <tr className="border-b border-line-strong print:border-black">
                  {table.headers.map((header) => <th key={header} scope="col" className="px-2 py-1.5 text-left font-semibold">{header}</th>)}
                </tr>
              </thead>
              <tbody>
                {table.rows.length === 0 && (
                  <tr><td colSpan={table.headers.length} className="px-2 py-4 text-center text-fg-muted print:text-black">{table.emptyText ?? '-'}</td></tr>
                )}
                {table.rows.map((cells, rowIndex) => (
                  <tr key={`${String(rowIndex)}-${cells.join('|')}`} className="border-b border-line break-inside-avoid print:border-gray-400">
                    {cells.map((cell, cellIndex) => <td key={`${String(cellIndex)}-${table.headers[cellIndex] ?? ''}`} className="px-2 py-1 align-top break-words">{cell === '' ? '-' : cell}</td>)}
                  </tr>
                ))}
              </tbody>
            </table>
          </section>
        ))}
        <footer className="mt-6 flex flex-col gap-10">
          {issued && <p className="text-sm">{issued}</p>}
          {signatures && signatures.length > 0 && (
            <div className="flex flex-wrap justify-between gap-8">
              {signatures.map((signature) => (
                <div key={signature.label} id={signature.id} className="flex min-w-48 flex-col items-center text-center">
                  {signature.imageSrc && <img src={signature.imageSrc} alt={signature.imageAlt ?? ''} className="mb-1 h-16 w-auto max-w-56 object-contain print:grayscale" />}
                  <div className="flex w-full flex-col items-center gap-1 border-t border-fg pt-1 print:border-black">
                    {signature.name && <span className="text-sm font-medium">{signature.name}</span>}
                    <span className="text-xs text-fg-muted print:text-black">{signature.label}</span>
                  </div>
                </div>
              ))}
            </div>
          )}
        </footer>
      </article>
    </div>
  )
}
