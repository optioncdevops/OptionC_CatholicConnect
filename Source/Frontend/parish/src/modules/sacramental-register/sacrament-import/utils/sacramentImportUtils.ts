import type { TableState } from '@app/components/dataTable'
import { emptyToUndefined } from '@app/utilities/valueConvert'
import type { ImportRowFilter, ImportRowQuery, SacramentImportRegister, SacramentImportSummary, SacramentRegister } from '../types/SacramentImport.types'

/** The import page of each register (legacy `import-baptism`, `import-eucharist`, `import-confirmation`, `import-matrimony`). */
export const SACRAMENT_IMPORT_REGISTERS: Readonly<Record<SacramentRegister, SacramentImportRegister>> = Object.freeze({
  baptism: {
    key: 'baptism', controller: 'BaptismImport', action: 'Baptism', path: '/import-baptism', listPath: '/baptism', title: 'Import Baptism', listLabel: 'Baptism',
    templateFileName: 'Baptism Import Template.xlsx', codeLabel: 'Baptism Id',
    instructions: 'Gender, the father, the mother, the baptism name and a godfather or godmother are required, as on the baptism form.',
  },
  eucharist: {
    key: 'eucharist', controller: 'EucharistImport', action: 'Eucharist', path: '/import-eucharist', listPath: '/eucharist', title: 'Import Holy Eucharist', listLabel: 'Holy Eucharist',
    templateFileName: 'Holy Eucharist Import Template.xlsx', codeLabel: 'Eucharist Id',
    instructions: 'A member needs a baptism entry or a baptism date on the member profile; the date of reconciliation cannot be after the eucharist.',
  },
  confirmation: {
    key: 'confirmation', controller: 'ConfirmationImport', action: 'Confirmation', path: '/import-confirmation', listPath: '/confirmation', title: 'Import Confirmation',
    listLabel: 'Confirmation', templateFileName: 'Confirmation Import Template.xlsx', codeLabel: 'Confirmation Id',
    instructions: 'A member needs a baptism entry or a baptism date on the member profile; the confirmation name and the sponsor are optional.',
  },
  matrimony: {
    key: 'matrimony', controller: 'MatrimonyImport', action: 'Matrimony', path: '/import-matrimony', listPath: '/matrimony', title: 'Import Matrimony', listLabel: 'Matrimony',
    templateFileName: 'Matrimony Import Template.xlsx', codeLabel: 'Matrimony Id',
    instructions: 'Fill the groom and the bride; a linked member needs a baptism, the groom and the bride cannot be the same member, and both witnesses are required.',
  },
})

/** The register of an import page path, or `undefined` for another path. */
export const sacramentRegisterOfPath = (pathname: string): SacramentImportRegister | undefined =>
  Object.values(SACRAMENT_IMPORT_REGISTERS).find((register) => register.path === pathname)

/** The query of a grid of pending rows: the page, the search, the row order (the API sorts by row number only) and the filter on errors. */
export const toImportRowQuery = (state: TableState, filter: ImportRowFilter): ImportRowQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0] ? 'rowNo' : undefined,
  sortDescending: state.sorting[0]?.desc,
  hasErrors: filter === 'errors',
})

/** The number of pending rows a confirm saves. */
export const rowsToImport = (summary: SacramentImportSummary): number => summary.totalRows - summary.errorRows

/** The grid to open after an upload: the rows with an error when there are any, else the rows to import. */
export const firstFilter = (summary: SacramentImportSummary): ImportRowFilter => (summary.errorRows > 0 ? 'errors' : 'valid')
