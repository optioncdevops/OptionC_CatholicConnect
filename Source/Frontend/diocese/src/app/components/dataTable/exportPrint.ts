import { toExportInfoLines, toExportTitle, withRowNumbers, type ExportTable } from './exportOffice'

/** Text safe inside HTML. */
const html = (text: string): string => text.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;')

/**
 * Prints (or saves as PDF) the table exactly as the Word export lays it out: the title in bold, the record count and the time made, then the numbered columns and rows
 * with a bold shaded header row that repeats on every sheet, thin borders, right-aligned numbers and 9 pt text, on a landscape sheet. It is drawn in a hidden frame,
 * so the page around the table (menu, panels, summary cards, tooltips, the screen's current page of rows) is never part of the sheet.
 */
export function printTable(source: ExportTable, title: string): void {
  const table = withRowNumbers(source)
  const head = table.headers.map((header) => `<th>${html(header)}</th>`).join('')
  const body = table.rows.map((row) => `<tr>${row.map((value) => `<td${typeof value === 'number' ? ' class="n"' : ''}>${html(String(value))}</td>`).join('')}</tr>`).join('')
  const info = toExportInfoLines(source).map((line) => `<p>${html(line)}</p>`).join('')
  const style = `@page{size:landscape;margin:0}body{margin:0;padding:12mm 14mm;font-family:Calibri,Arial,sans-serif;color:#000}h1{margin:0 0 4px;font-size:16pt}p{margin:0 0 2px;font-size:10pt}table{width:100%;margin-top:8px;border-collapse:collapse;table-layout:auto;font-size:9pt}th,td{border:1px solid #a6b3c2;padding:2px 5px;text-align:left;vertical-align:top;overflow-wrap:break-word}td.n{text-align:right}th{background:#dce6f1;font-weight:bold}thead{display:table-header-group}tr{break-inside:avoid}`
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
  frame.srcdoc = `<!DOCTYPE html><html><head><meta charset="utf-8"><title>${html(toExportTitle(title))}</title><style>${style}</style></head><body><h1>${html(toExportTitle(title))}</h1>${info}<table><thead><tr>${head}</tr></thead><tbody>${body}</tbody></table></body></html>`
  document.body.appendChild(frame)
}
