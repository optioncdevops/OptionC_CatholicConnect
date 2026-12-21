import { toExportInfoLines, toExportTitle, withRowNumbers, type ExportTable } from './exportOffice'

/** Text safe inside HTML. */
const html = (text: string): string => text.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;')

/**
 * Prints (or saves as PDF) the table on a landscape sheet with the same content as the Word export: the title as a heading with the record count and the time made
 * beside it, then the numbered columns and rows with a shaded header row that repeats on every sheet, striped rows, thin borders, right-aligned numbers and 9.5 pt
 * text. It is drawn in a hidden frame, so the page around the table (menu, panels, summary cards, tooltips, the screen's current page of rows) is never part of the sheet.
 */
export function printTable(source: ExportTable, title: string): void {
  const table = withRowNumbers(source)
  const heading = toExportTitle(title)
  const head = table.headers.map((header) => `<th>${html(header)}</th>`).join('')
  const body = table.rows.length > 0
    ? table.rows.map((row) => `<tr>${row.map((value) => `<td${typeof value === 'number' ? ' class="n"' : ''}>${html(String(value))}</td>`).join('')}</tr>`).join('')
    : `<tr><td class="empty" colspan="${String(table.headers.length)}">No records to print.</td></tr>`
  const info = toExportInfoLines(source).map((line) => html(line)).join('<br>')
  const style = '@page{size:landscape;margin:12mm 12mm 14mm}'
    + 'body{margin:0;font-family:Calibri,"Segoe UI",Arial,sans-serif;color:#1f2933;-webkit-print-color-adjust:exact;print-color-adjust:exact}'
    + 'header{display:flex;justify-content:space-between;align-items:flex-end;border-bottom:2px solid #4c3d99;padding-bottom:6px;margin-bottom:10px}'
    + 'h1{margin:0;font-size:18pt;font-weight:600;color:#2d2366}'
    + '.meta{text-align:right;font-size:9pt;color:#52606d;line-height:1.4}'
    + 'table{width:100%;border-collapse:collapse;table-layout:auto;font-size:9.5pt}'
    + 'th,td{border:1px solid #d3d9e0;padding:5px 7px;text-align:left;vertical-align:top;overflow-wrap:break-word}'
    + 'td.n{text-align:right}'
    + 'th{background:#ece9f8;color:#2d2366;font-weight:600}'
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
    + `<header><h1>${html(heading)}</h1><div class="meta">${info}</div></header>`
    + `<table><thead><tr>${head}</tr></thead><tbody>${body}</tbody></table></body></html>`
  document.body.appendChild(frame)
}
