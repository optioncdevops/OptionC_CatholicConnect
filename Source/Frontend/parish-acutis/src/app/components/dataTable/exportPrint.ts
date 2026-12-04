import type { ExportTable } from './exportOffice'

/** Text safe inside HTML. */
const html = (text: string): string => text.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;')

/**
 * Prints (or saves as PDF) the table exactly as the Word export lays it out: the title in bold, then the same columns and rows with a bold shaded header
 * row that repeats on every sheet, thin borders and 9 pt text, on a landscape sheet. It is drawn in a hidden frame, so the page around the table (menu, panels,
 * summary cards, tooltips, the screen's current page of rows) is never part of the sheet.
 */
export function printTable(table: ExportTable, title: string): void {
  const head = table.headers.map((header) => `<th>${html(header)}</th>`).join('')
  const body = table.rows.map((row) => `<tr>${row.map((value) => `<td>${html(String(value))}</td>`).join('')}</tr>`).join('')
  const style = `@page{size:landscape;margin:0}body{margin:0;padding:12mm 14mm;font-family:Calibri,Arial,sans-serif;color:#000}h1{margin:0 0 6px;font-size:16pt}table{width:100%;border-collapse:collapse;table-layout:auto;font-size:9pt}th,td{border:1px solid #bfc8d2;padding:2px 5px;text-align:left;vertical-align:top;overflow-wrap:break-word}th{background:#e4ebf2;font-weight:bold}thead{display:table-header-group}tr{break-inside:avoid}`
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
  frame.srcdoc = `<!DOCTYPE html><html><head><meta charset="utf-8"><title>${html(title)}</title><style>${style}</style></head><body><h1>${html(title)}</h1><table><thead><tr>${head}</tr></thead><tbody>${body}</tbody></table></body></html>`
  document.body.appendChild(frame)
}
