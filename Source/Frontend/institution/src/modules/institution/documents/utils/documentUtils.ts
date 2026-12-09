import type { TableState } from '@app/components/dataTable'
import { isoDatePart } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type { DocumentRecordState, DocumentTypeOption, InstitutionDocumentDetail, InstitutionDocumentFieldsInput, InstitutionDocumentFormValues, InstitutionDocumentQuery } from '../types/Document.types'

/** The routes of the module (F-22: list, add, edit; the edit id travels in `location.state`). */
export const DOCUMENT_PATHS = Object.freeze({ list: '/documents', add: '/add-document', edit: '/edit-document' } as const)

/** The list query from the table state and the type filter. */
export const toDocumentQuery = (state: TableState, documentTypeId: string | null): InstitutionDocumentQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  documentTypeId: toPositiveInt(documentTypeId),
})

/** The options of a type select. */
export const toTypeOptions = (types: readonly DocumentTypeOption[]) => types.map((item) => ({ value: idToText(item.id), label: item.name }))

/** An empty form. */
export const emptyDocument = (): InstitutionDocumentFormValues => ({ documentTypeId: '', title: '', documentDate: '', validTo: '', notes: '' })

/** The form values of a stored document. */
export const toDocumentFormValues = (row: InstitutionDocumentDetail): InstitutionDocumentFormValues => ({
  documentTypeId: idToText(row.documentTypeId),
  title: row.title,
  documentDate: isoDatePart(row.documentDate),
  validTo: isoDatePart(row.validTo),
  notes: row.notes ?? '',
})

/** The described fields of a save (an empty date or note is not sent). */
export const toDocumentFieldsInput = (v: InstitutionDocumentFormValues): InstitutionDocumentFieldsInput => ({
  documentTypeId: toPositiveInt(v.documentTypeId) ?? 0,
  title: v.title.trim(),
  documentDate: emptyToUndefined(v.documentDate),
  validTo: emptyToUndefined(v.validTo),
  notes: emptyToUndefined(v.notes),
})

/** The edit identity from `location.state`, or `undefined` when the page was opened without one. */
export const documentStateFromLocation = (state: unknown): DocumentRecordState | undefined => {
  const id = (state as Partial<DocumentRecordState> | null)?.id
  return typeof id === 'number' && id > 0 ? { id } : undefined
}
