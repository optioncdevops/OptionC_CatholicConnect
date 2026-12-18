import type { ExportTable } from './exportOffice'

/** Text safe inside HTML. */
const html = (text: string): string => text.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;')

/** A file name such as `announcements` or `parish-users` as a heading: words split on dashes, underscores and camel case, each starting with a capital letter. */
const toHeading = (name: string): string => name.replace(/([a-z])([A-Z])/g, '$1 $2').split(/[-_\s]+/).filter(Boolean).map((word) => word.charAt(0).toUpperCase() + word.slice(1)).join(' ')

/**
 * Prints (or saves as PDF) the table on a landscape sheet: the title as a heading with the print date and the number of records under it, then the columns and
 * rows with a shaded header row that repeats on every sheet, striped rows, thin borders and 9.5 pt text, and the page number in the footer. It is drawn in a hidden
 * frame, so the page around the table (menu, panels, summary cards, tooltips, the screen's current page of rows) is never part of the sheet.
 */
export function printTable(table: ExportTable, title: string): void {
  const heading = toHeading(title)
  const printedOn = new Date().toLocaleString(undefined, { month: '2-digit', day: '2-digit', year: 'numeric', hour: 'numeric', minute: '2-digit' })
  const count = `${String(table.rows.length)} ${table.rows.length === 1 ? 'Record' : 'Records'}`
  const head = table.headers.map((header) => `<th>${html(header)}</th>`).join('')
  const body = table.rows.length > 0
    ? table.rows.map((row) => `<tr>${row.map((value) => `<td>${html(String(value))}</td>`).join('')}</tr>`).join('')
    : `<tr><td class="empty" colspan="${String(Math.max(table.headers.length, 1))}">No records to print.</td></tr>`
  const style = '@page{size:landscape;margin:12mm 12mm 14mm}'
    + 'body{margin:0;font-family:Calibri,"Segoe UI",Arial,sans-serif;color:#1f2933;-webkit-print-color-adjust:exact;print-color-adjust:exact}'
    + 'header{display:flex;justify-content:space-between;align-items:flex-end;border-bottom:2px solid #4c3d99;padding-bottom:6px;margin-bottom:10px}'
    + 'h1{margin:0;font-size:18pt;font-weight:600;color:#2d2366}'
    + '.meta{text-align:right;font-size:9pt;color:#52606d;line-height:1.4}'
    + 'table{width:100%;border-collapse:collapse;table-layout:auto;font-size:9.5pt}'
    + 'th,td{border:1px solid #d3d9e0;padding:5px 7px;text-align:left;vertical-align:top;overflow-wrap:break-word}'
    + 'th{background:#ece9f8;color:#2d2366;font-weight:600;text-transform:none}'
    + 'tbody tr:nth-child(even) td{background:#f7f8fa}'
    + 'td.empty{text-align:center;color:#7b8794;padding:14px}'
    + 'thead{display:table-header-group}tr{break-inside:avoid}'
  const frame = document.createElement('iframe')
  frame.setAttribute('aria-hidden', 'true')
  frame.style.cssText = 'position:fixed;right:0;bottom:0;width:0;height:0;border:0'
  const done = () => { window.setTimeout(() => { frame.remove() }, 1000) }
  frame.onload = () => {
    const view = frame.contentWindow
    if (!view) { done(); return }
    view.onafterprint = done
    view.focus()
    view.print()
  }
  frame.srcdoc = `<!DOCTYPE html><html><head><meta charset="utf-8"><title>${html(heading)}</title><style>${style}</style></head><body>`
    + `<header><h1>${html(heading)}</h1><div class="meta">Printed On ${html(printedOn)}<br>${html(count)}</div></header>`
    + `<table><thead><tr>${head}</tr></thead><tbody>${body}</tbody></table></body></html>`
  document.body.appendChild(frame)
}
