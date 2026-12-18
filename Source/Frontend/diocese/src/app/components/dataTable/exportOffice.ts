import type { Column, Row } from '@tanstack/react-table'
import { toExportDateText, toExportGeneratedText } from '@app/utilities/exportDate'
import { saveFile } from '@app/utilities/fileDownload'
import { columnTitle } from './exportCsv'

/** A table ready to write: the header texts and the rows of cell values (a number stays a number in a spreadsheet). */
export interface ExportTable {
  headers: string[]
  rows: (string | number)[][]
}

const XLSX_TYPE = 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet'
const DOCX_TYPE = 'application/vnd.openxmlformats-officedocument.wordprocessingml.document'

/** A cell as text or a number: empty for nothing, the US `MM/dd/yyyy` for a date (an ISO date text too), JSON for an object. */
const cellOf = (value: unknown): string | number => {
  if (value === null || value === undefined) return ''
  if (typeof value === 'number' && Number.isFinite(value)) return value
  if (value instanceof Date) return toExportDateText(value)
  return typeof value === 'object' ? JSON.stringify(value) : toExportDateText(String(value))
}

const exportable = <T,>(columns: Column<T, unknown>[]) => columns.filter((column) => !column.columnDef.meta?.system)

/** The visible, non-system columns and the rows of the table as an export table. */
export function toExportTable<T>(columns: Column<T, unknown>[], rows: Row<T>[]): ExportTable {
  const use = exportable(columns)
  return { headers: use.map(columnTitle), rows: rows.map((row) => use.map((column) => cellOf(row.getValue(column.id)))) }
}

/** The same from plain data rows that are not on the table (every row of a server list fetched for the export of the whole filtered list). */
export function toExportTableFromItems<T>(columns: Column<T, unknown>[], items: T[]): ExportTable {
  const use = exportable(columns)
  return { headers: use.map(columnTitle), rows: items.map((item, index) => use.map((column) => cellOf(column.accessorFn?.(item, index)))) }
}

//#region Sheet layout (shared by the Excel, Word and print outputs)
/** The title of an export from its file name: `school-groups` becomes "School Groups". */
export const toExportTitle = (fileName: string): string =>
  fileName.replace(/\.(xlsx|docx)$/i, '').split(/[\s_-]+/).filter(Boolean).map((word) => word.charAt(0).toUpperCase() + word.slice(1)).join(' ') || 'Export'

/** The lines under the title: how many records the file holds and when it was made. */
export const toExportInfoLines = (table: ExportTable): string[] => [`Total Records: ${String(table.rows.length)}`, `Generated: ${toExportGeneratedText(new Date())}`]

/** The table with a leading "#" column that numbers the rows from 1, as the report sheets do. */
export const withRowNumbers = (table: ExportTable): ExportTable => ({ headers: ['#', ...table.headers], rows: table.rows.map((row, index) => [index + 1, ...row]) })
//#endregion

//#region Zip (stored, no compression: an OOXML file is a zip of XML parts)
const CRC_TABLE = (() => {
  const table = new Uint32Array(256)
  for (let n = 0; n < 256; n += 1) {
    let c = n
    for (let k = 0; k < 8; k += 1) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1
    table[n] = c >>> 0
  }
  return table
})()

const crc32 = (bytes: Uint8Array): number => {
  let crc = 0xffffffff
  for (const byte of bytes) crc = (CRC_TABLE[(crc ^ byte) & 0xff] ?? 0) ^ (crc >>> 8)
  return (crc ^ 0xffffffff) >>> 0
}

/** A zip of the given text parts, stored without compression (the files of a table export are small). */
function zip(parts: readonly (readonly [string, string])[]): Uint8Array<ArrayBuffer> {
  const encoder = new TextEncoder()
  const locals: Uint8Array[] = []
  const centrals: Uint8Array[] = []
  let offset = 0
  for (const [name, text] of parts) {
    const nameBytes = encoder.encode(name)
    const data = encoder.encode(text)
    const crc = crc32(data)
    const local = new DataView(new ArrayBuffer(30))
    local.setUint32(0, 0x04034b50, true)
    local.setUint16(4, 20, true)
    local.setUint16(6, 0x0800, true)
    local.setUint16(10, 0, true)
    local.setUint16(12, 0x0021, true)
    local.setUint32(14, crc, true)
    local.setUint32(18, data.length, true)
    local.setUint32(22, data.length, true)
    local.setUint16(26, nameBytes.length, true)
    locals.push(new Uint8Array(local.buffer), nameBytes, data)
    const central = new DataView(new ArrayBuffer(46))
    central.setUint32(0, 0x02014b50, true)
    central.setUint16(4, 20, true)
    central.setUint16(6, 20, true)
    central.setUint16(8, 0x0800, true)
    central.setUint16(14, 0x0021, true)
    central.setUint32(16, crc, true)
    central.setUint32(20, data.length, true)
    central.setUint32(24, data.length, true)
    central.setUint16(28, nameBytes.length, true)
    central.setUint32(42, offset, true)
    centrals.push(new Uint8Array(central.buffer), nameBytes)
    offset += 30 + nameBytes.length + data.length
  }
  const centralSize = centrals.reduce((sum, chunk) => sum + chunk.length, 0)
  const end = new DataView(new ArrayBuffer(22))
  end.setUint32(0, 0x06054b50, true)
  end.setUint16(8, parts.length, true)
  end.setUint16(10, parts.length, true)
  end.setUint32(12, centralSize, true)
  end.setUint32(16, offset, true)
  const chunks = [...locals, ...centrals, new Uint8Array(end.buffer)]
  const out = new Uint8Array(chunks.reduce((sum, chunk) => sum + chunk.length, 0))
  let at = 0
  for (const chunk of chunks) {
    out.set(chunk, at)
    at += chunk.length
  }
  return out
}
//#endregion

/** Text safe inside XML: the five markup characters escaped and the control characters a document cannot hold removed. */
const xml = (text: string): string =>
  Array.from(text)
    .filter((character) => { const code = character.charCodeAt(0); return code >= 32 || code === 9 || code === 10 || code === 13 })
    .join('')
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;')

const HEAD = '<?xml version="1.0" encoding="UTF-8" standalone="yes"?>'

/** A column letter for a zero-based index (0 is A, 26 is AA). */
const letter = (index: number): string => {
  let n = index
  let out = ''
  do {
    out = String.fromCharCode(65 + (n % 26)) + out
    n = Math.floor(n / 26) - 1
  } while (n >= 0)
  return out
}

/** An Excel workbook (`.xlsx`) with one sheet laid out as a report: a bold title, the record count and the time made, then a numbered table with a shaded bold header (frozen, with filters), thin borders on every cell, numbers right-aligned and column widths from the longest text; landscape, one page wide. Text is stored as text, so no cell is run as a formula. */
export function toXlsx(source: ExportTable, sheetName: string): Blob {
  const table = withRowNumbers(source)
  const info = toExportInfoLines(source)
  const headerRow = info.length + 3
  const widths = table.headers.map((header, c) => Math.min(60, Math.max(6, header.length, ...table.rows.map((row) => String(row[c] ?? '').length)) + 2))
  const text = (value: string, r: number, c: number, style: number) => `<c r="${letter(c)}${String(r)}" s="${String(style)}" t="inlineStr"><is><t xml:space="preserve">${xml(value)}</t></is></c>`
  const cell = (value: string | number, r: number, c: number, style: number) =>
    typeof value === 'number' ? `<c r="${letter(c)}${String(r)}" s="4"><v>${String(value)}</v></c>` : text(value, r, c, style)
  const lead = [`<row r="1">${text(toExportTitle(sheetName), 1, 0, 2)}</row>`, ...info.map((line, i) => `<row r="${String(i + 2)}">${text(line, i + 2, 0, 3)}</row>`)].join('')
  const rows = `<row r="${String(headerRow)}">${table.headers.map((value, c) => text(value, headerRow, c, 1)).join('')}</row>` + table.rows.map((row, r) => `<row r="${String(headerRow + 1 + r)}">${row.map((value, c) => cell(value, headerRow + 1 + r, c, 0)).join('')}</row>`).join('')
  const last = `${letter(table.headers.length - 1)}${String(headerRow + table.rows.length)}`
  const sheet = `${HEAD}<worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"><sheetPr><pageSetUpPr fitToPage="1"/></sheetPr><sheetViews><sheetView showGridLines="0" workbookViewId="0"><pane ySplit="${String(headerRow)}" topLeftCell="A${String(headerRow + 1)}" activePane="bottomLeft" state="frozen"/></sheetView></sheetViews><cols>${widths.map((w, i) => `<col min="${String(i + 1)}" max="${String(i + 1)}" width="${String(w)}" customWidth="1"/>`).join('')}</cols><sheetData>${lead}${rows}</sheetData><autoFilter ref="A${String(headerRow)}:${last}"/><pageMargins left="0.5" right="0.5" top="0.6" bottom="0.6" header="0.3" footer="0.3"/><pageSetup orientation="landscape" fitToWidth="1" fitToHeight="0"/></worksheet>`
  const border = '<border><left style="thin"><color rgb="FFA6B3C2"/></left><right style="thin"><color rgb="FFA6B3C2"/></right><top style="thin"><color rgb="FFA6B3C2"/></top><bottom style="thin"><color rgb="FFA6B3C2"/></bottom><diagonal/></border>'
  const styles = `${HEAD}<styleSheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"><fonts count="4"><font><sz val="11"/><name val="Calibri"/></font><font><b/><sz val="11"/><name val="Calibri"/></font><font><b/><sz val="16"/><name val="Calibri"/></font><font><sz val="10"/><color rgb="FF444444"/><name val="Calibri"/></font></fonts><fills count="3"><fill><patternFill patternType="none"/></fill><fill><patternFill patternType="gray125"/></fill><fill><patternFill patternType="solid"><fgColor rgb="FFDCE6F1"/></patternFill></fill></fills><borders count="2"><border><left/><right/><top/><bottom/><diagonal/></border>${border}</borders><cellStyleXfs count="1"><xf numFmtId="0" fontId="0" fillId="0" borderId="0"/></cellStyleXfs><cellXfs count="5"><xf numFmtId="0" fontId="0" fillId="0" borderId="1" xfId="0" applyBorder="1"><alignment vertical="top"/></xf><xf numFmtId="0" fontId="1" fillId="2" borderId="1" xfId="0" applyFont="1" applyFill="1" applyBorder="1"><alignment vertical="center"/></xf><xf numFmtId="0" fontId="2" fillId="0" borderId="0" xfId="0" applyFont="1"/><xf numFmtId="0" fontId="3" fillId="0" borderId="0" xfId="0" applyFont="1"/><xf numFmtId="0" fontId="0" fillId="0" borderId="1" xfId="0" applyBorder="1"><alignment horizontal="right" vertical="top"/></xf></cellXfs></styleSheet>`
  const safeName = xml(sheetName.replace(/[\\/?*[\]:]/g, ' ').slice(0, 31) || 'Sheet1')
  const bytes = zip([
    ['[Content_Types].xml', `${HEAD}<Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/><Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/><Override PartName="/xl/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml"/></Types>`],
    ['_rels/.rels', `${HEAD}<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/></Relationships>`],
    ['xl/workbook.xml', `${HEAD}<workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships"><sheets><sheet name="${safeName}" sheetId="1" r:id="rId1"/></sheets></workbook>`],
    ['xl/_rels/workbook.xml.rels', `${HEAD}<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/><Relationship Id="rId2" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" Target="styles.xml"/></Relationships>`],
    ['xl/worksheets/sheet1.xml', sheet],
    ['xl/styles.xml', styles],
  ])
  return new Blob([bytes], { type: XLSX_TYPE })
}

/** A Word document (`.docx`) laid out as a report: a bold title, the record count and the time made, then a numbered table with a bold shaded header that repeats on every page, thin borders and right-aligned numbers, in landscape so a wide table fits. */
export function toDocx(source: ExportTable, title: string): Blob {
  const table = withRowNumbers(source)
  const info = toExportInfoLines(source)
  const para = (text: string, bold: boolean, size: number, after = 60, align = '') => `<w:p><w:pPr><w:spacing w:before="0" w:after="${String(after)}"/>${align}</w:pPr><w:r><w:rPr>${bold ? '<w:b/>' : ''}<w:sz w:val="${String(size)}"/></w:rPr><w:t xml:space="preserve">${xml(text)}</w:t></w:r></w:p>`
  const cell = (value: string | number, header: boolean) => `<w:tc><w:tcPr>${header ? '<w:shd w:val="clear" w:color="auto" w:fill="DCE6F1"/>' : ''}</w:tcPr>${para(String(value), header, 18, 60, typeof value === 'number' ? '<w:jc w:val="right"/>' : '')}</w:tc>`
  const row = (values: (string | number)[], header: boolean) => `<w:tr>${header ? '<w:trPr><w:cantSplit/><w:tblHeader/></w:trPr>' : '<w:trPr><w:cantSplit/></w:trPr>'}${values.map((value) => cell(value, header)).join('')}</w:tr>`
  const borders = ['top', 'left', 'bottom', 'right', 'insideH', 'insideV'].map((side) => `<w:${side} w:val="single" w:sz="4" w:space="0" w:color="A6B3C2"/>`).join('')
  const body = `${para(toExportTitle(title), true, 32, 40)}${info.map((line) => para(line, false, 20, 20)).join('')}${para('', false, 10, 80)}<w:tbl><w:tblPr><w:tblW w:w="5000" w:type="pct"/><w:tblBorders>${borders}</w:tblBorders><w:tblCellMar><w:left w:w="80" w:type="dxa"/><w:right w:w="80" w:type="dxa"/></w:tblCellMar></w:tblPr>${row(table.headers, true)}${table.rows.map((values) => row(values, false)).join('')}</w:tbl><w:sectPr><w:pgSz w:w="15840" w:h="12240" w:orient="landscape"/><w:pgMar w:top="1000" w:right="1000" w:bottom="1000" w:left="1000" w:header="720" w:footer="720" w:gutter="0"/></w:sectPr>`
  const bytes = zip([
    ['[Content_Types].xml', `${HEAD}<Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Override PartName="/word/document.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml"/></Types>`],
    ['_rels/.rels', `${HEAD}<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="word/document.xml"/></Relationships>`],
    ['word/document.xml', `${HEAD}<w:document xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main"><w:body>${body}</w:body></w:document>`],
  ])
  return new Blob([bytes], { type: DOCX_TYPE })
}

/** Saves the table as an Excel workbook named after the file name. */
export function downloadXlsx(table: ExportTable, fileName: string): void {
  saveFile(toXlsx(table, fileName), fileName.endsWith('.xlsx') ? fileName : `${fileName}.xlsx`)
}

/** Saves the table as a Word document named after the file name. */
export function downloadDocx(table: ExportTable, fileName: string): void {
  saveFile(toDocx(table, fileName.replace(/\.docx$/, '')), fileName.endsWith('.docx') ? fileName : `${fileName}.docx`)
}
