import { useMemo, useState } from 'react'
import { X } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { Select } from '@app/components/formControls'
import { Show } from '@app/components/layout'
import { Alert, Badge, Button, Icon, Modal } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { useDocumentActivity } from '../../hooks/useDocumentLibrary'
import type { DocumentActivityRow, LibraryDocumentRow } from '../../types/DocumentLibrary.types'
import { ACTIVITY_TYPE_OPTIONS, activityTypeName, toDocumentActivityQuery } from '../../utils/documentLibraryUtils'
import { DOCUMENT_ACTIVITY_TYPE } from '../../validators/DocumentLibrary.validator'

export interface DocumentActivityModalProps {
  /** The document whose previews and downloads are listed. */
  document: LibraryDocumentRow
  pageTitle: string
  onClose: () => void
}

/**
 * View Activity of the Document Library: who previewed or downloaded one document, when and in which language, newest first, paged, sorted and searched (on the
 * user name) on the server, with an Activity filter (Preview, Download). Read only.
 */
export function DocumentActivityModal({ document, pageTitle, onClose }: DocumentActivityModalProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [activityType, setActivityType] = useState('')
  const { data, isLoading, isFetching, error } = useDocumentActivity(toDocumentActivityQuery(document.id, activityType, state))
  //#endregion

  //#region Handlers
  const changeActivityType = (value: string | null) => {
    setActivityType(value ?? '')
    setState((current) => ({ ...current, pageIndex: 0 }))
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<DocumentActivityRow>[]>(() => [
    { id: 'userName', header: 'User', accessorKey: 'userName' },
    {
      id: 'activityType',
      header: 'Activity',
      accessorFn: (row) => activityTypeName(row.activityType),
      cell: ({ row }) => <Badge tone={row.original.activityType === DOCUMENT_ACTIVITY_TYPE.download ? 'success' : 'info'}>{activityTypeName(row.original.activityType)}</Badge>,
    },
    { id: 'language', header: 'Language', accessorFn: (row) => (row.languageName === '' ? '-' : row.languageName), enableSorting: false },
    { id: 'createdAt', header: 'Date And Time', accessorFn: (row) => formatUtcDateTime(row.createdAt) },
  ], [])
  //#endregion

  //#region Render
  return (
    <Modal
      id="dlgDocumentActivity"
      open
      onClose={onClose}
      title="Document Activity"
      description={document.title}
      size="xl"
      footer={<Button id="btnCloseDocumentActivity" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Close</Button>}
    >
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblDocumentActivity"
        level="secondary"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        exportFileName="document-activity"
        hidePrint
        fitDialog
        filters={<Select id="filterActivityType" label="Activity" placeholder="All" value={activityType} onChange={changeActivityType} options={ACTIVITY_TYPE_OPTIONS} searchable={false} />}
        emptyTitle="No Activity Found"
        emptyDescription="Nobody has previewed or downloaded this document yet, or none matches the search."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Modal>
  )
  //#endregion
}
