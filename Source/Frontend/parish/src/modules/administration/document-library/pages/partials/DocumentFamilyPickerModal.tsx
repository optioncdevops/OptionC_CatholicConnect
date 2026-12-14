import { useMemo, useState } from 'react'
import { Check, X } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { CommonCheckbox } from '@app/components/formControls'
import { Show } from '@app/components/layout'
import { Alert, Badge, Button, Icon, Modal } from '@app/components/ui'
import { idToText, intToText } from '@app/utilities/valueConvert'
import { useDocumentFamilies } from '../../hooks/useDocumentLibrary'
import type { DocumentFamily, DocumentFamilyPick } from '../../types/DocumentLibrary.types'
import { familyLabel, toFamilyPickQuery } from '../../utils/documentLibraryUtils'
import { DOCUMENT_FIELD_LIMITS } from '../../validators/DocumentLibrary.validator'

export interface DocumentFamilyPickerModalProps {
  /** The families chosen so far: they start ticked. */
  chosen: readonly DocumentFamily[]
  pageTitle: string
  /** Save: the ticked families, in the order they were ticked. */
  onSave: (families: DocumentFamily[]) => void
  onClose: () => void
}

/**
 * Choose Families of a Selected Families document: the families of the parish, paged and searched (code or name) on the server, always by family name; a tick
 * adds a family, untick removes it, across pages, up to 500. Save hands the ticked families to the form (saved with the document); Cancel keeps the form as it was.
 */
export function DocumentFamilyPickerModal({ chosen, pageTitle, onSave, onClose }: DocumentFamilyPickerModalProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [ticked, setTicked] = useState<DocumentFamily[]>(() => [...chosen])
  const { data, isLoading, isFetching, error } = useDocumentFamilies(toFamilyPickQuery(state), true)
  //#endregion

  //#region Handlers
  const tickedIds = useMemo(() => new Set(ticked.map((family) => family.id)), [ticked])
  const full = ticked.length >= DOCUMENT_FIELD_LIMITS.maxAudienceFamilies
  const toggle = (family: DocumentFamilyPick, checked: boolean) => {
    setTicked((current) => (checked
      ? (current.some((item) => item.id === family.id) ? current : [...current, { id: family.id, code: family.code, name: family.name }])
      : current.filter((item) => item.id !== family.id)))
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<DocumentFamilyPick>[]>(() => [
    {
      id: 'pick',
      header: 'Choose',
      enableSorting: false,
      meta: { system: true },
      cell: ({ row }) => {
        const isTicked = tickedIds.has(row.original.id)
        return (
          <CommonCheckbox
            name={`chkPickFamily${idToText(row.original.id)}`}
            label={`Choose ${familyLabel(row.original)}`}
            hideLabel
            checked={isTicked}
            disabled={!isTicked && full}
            onCheckedChange={(checked) => { toggle(row.original, checked) }}
          />
        )
      },
    },
    { id: 'code', header: 'Family Code', accessorKey: 'code', enableSorting: false },
    { id: 'name', header: 'Family Name', accessorKey: 'name', enableSorting: false },
    { id: 'headName', header: 'Head Of Family', accessorFn: (row) => row.headName ?? '-', enableSorting: false },
    { id: 'members', header: 'Members', accessorFn: (row) => intToText(row.memberCount), enableSorting: false, meta: { align: 'right' } },
  ], [tickedIds, full])
  //#endregion

  //#region Render
  return (
    <Modal
      id="dlgPickFamilies"
      open
      onClose={onClose}
      title="Choose Families"
      badge={<Badge tone="info">{`${intToText(ticked.length)} Chosen`}</Badge>}
      size="xl"
      footer={
        <>
          <Button id="btnSaveFamilyPick" variant="primary" startIcon={<Icon as={Check} />} onClick={() => { onSave(ticked) }}>Save</Button>
          <Button id="btnCancelFamilyPick" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>
        </>
      }
    >
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblPickFamilies"
        level="secondary"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        columnMenu={false}
        hidePrint
        fitDialog
        emptyTitle="No Families Found"
        emptyDescription="Try a different search."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Modal>
  )
  //#endregion
}
