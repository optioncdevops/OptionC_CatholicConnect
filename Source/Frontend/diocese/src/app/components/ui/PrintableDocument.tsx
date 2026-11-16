import type { ReactNode } from 'react'
import { Printer } from 'lucide-react'
import { Button } from './Button'
import { Icon } from './Icon'

/** One labelled value of a printable document. */
export interface PrintableField {
  /** Id of the value (`txtBaptismDate`). */
  id?: string
  label: string
  /** The value; an empty one (`undefined`, `null`, `''`) prints `-`. */
  value?: ReactNode
}

/** One signature line at the foot of a printable document. */
export interface PrintableSignature {
  /** Id of the line (`txtSignaturePastor`). */
  id?: string
  /** The role printed under the line (`Parish Priest`). */
  label: string
  /** The name printed above the role, if known. */
  name?: string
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
  /** The issue line at the foot (`Issued On 12 Nov 2026`). */
  issued?: string
  /** The signature lines at the foot. */
  signatures?: readonly PrintableSignature[]
  /** Id of the Print button (`btnPrintCertificate`). */
  printButtonId: string
  /** Other toolbar buttons shown before Print (a Back button); the toolbar is not printed. */
  actions?: ReactNode
}

const isEmpty = (value: ReactNode) => value === undefined || value === null || value === ''

/**
 * A document laid out for paper (a certificate, a letter): a toolbar with Print that is not printed, then the sheet with the letterhead, the title, the
 * labelled values, the notes and the signature lines. When the browser prints, only the sheet is printed (`.print-area`, base.css), in black on white.
 */
export function PrintableDocument({ id, title, letterhead, logoSrc, logoAlt, intro, fields, notes, notesLabel, issued, signatures, printButtonId, actions }: PrintableDocumentProps) {
  const lines = (letterhead ?? []).filter((line): line is string => typeof line === 'string' && line.trim() !== '')
  return (
    <div className="flex flex-col gap-4">
      <div className="no-print flex flex-wrap items-center justify-end gap-2">
        {actions}
        <Button id={printButtonId} startIcon={<Icon as={Printer} />} onClick={() => { window.print() }}>Print</Button>
      </div>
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
            <div key={field.label} className="flex min-w-0 flex-col gap-0.5 border-b border-dashed border-line pb-1 print:border-black">
              <dt className="text-xs font-medium text-fg-muted print:text-black">{field.label}</dt>
              <dd id={field.id} className="m-0 text-sm break-words">{isEmpty(field.value) ? '-' : field.value}</dd>
            </div>
          ))}
        </dl>
        {!isEmpty(notes) && (
          <section className="flex flex-col gap-1">
            {notesLabel && <h2 className="text-xs font-medium text-fg-muted print:text-black">{notesLabel}</h2>}
            <p className="text-sm whitespace-pre-line">{notes}</p>
          </section>
        )}
        <footer className="mt-6 flex flex-col gap-10">
          {issued && <p className="text-sm">{issued}</p>}
          {signatures && signatures.length > 0 && (
            <div className="flex flex-wrap justify-between gap-8">
              {signatures.map((signature) => (
                <div key={signature.label} id={signature.id} className="flex min-w-48 flex-col items-center gap-1 border-t border-fg pt-1 text-center print:border-black">
                  {signature.name && <span className="text-sm font-medium">{signature.name}</span>}
                  <span className="text-xs text-fg-muted print:text-black">{signature.label}</span>
                </div>
              ))}
            </div>
          )}
        </footer>
      </article>
    </div>
  )
}
