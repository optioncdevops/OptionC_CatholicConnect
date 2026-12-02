import { useMemo, useState } from 'react'
import { Copy, Palette, Pencil, Trash2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { ConfirmDialog, Icon, PrimaryCard } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import { useDeleteCertificateTemplate } from '../../hooks/useReportSettings'
import type { CertificateTemplate, CertificateTemplateDialogMode } from '../../types/ReportSetting.types'
import { parishTemplatesOf, sacramentTitle } from '../../utils/reportSettingUtils'

/** The props of the parish templates card: every template the parish can use, the page title for the toast, whether the role may change them, and the page's actions. */
export interface ParishTemplatesCardProps {
  templates: readonly CertificateTemplate[]
  pageTitle: string
  readOnly: boolean
  /** Opens the template dialog (copy or edit). */
  onOpenDialog: (mode: CertificateTemplateDialogMode) => void
  /** Opens a parish template in the certificate designer. */
  onDesign: (template: CertificateTemplate) => void
}

/**
 * The parish's own certificate templates on Report Settings (a short list: a few per sacrament, so the table pages in the browser): name, certificate, description and last
 * change. A Read/Write role designs a template in the certificate designer, copies it, renames it or deletes it (after a confirmation); a Read Only role only sees the list.
 */
export function ParishTemplatesCard({ templates, pageTitle, readOnly, onOpenDialog, onDesign }: ParishTemplatesCardProps) {
  //#region Hooks
  const remove = useDeleteCertificateTemplate()
  //#endregion

  //#region States
  const [toDelete, setToDelete] = useState<CertificateTemplate | null>(null)
  const rows = useMemo(() => parishTemplatesOf(templates), [templates])
  //#endregion

  //#region Handlers
  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToDelete(null) },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<CertificateTemplate>[]>(() => [
    { id: 'name', header: 'Template Name', accessorKey: 'name' },
    { id: 'certificate', header: 'Certificate', accessorFn: (row) => sacramentTitle(row.sacramentType) },
    { id: 'description', header: 'Description', accessorFn: (row) => row.description ?? '-', enableSorting: false },
    { id: 'modifiedAt', header: 'Last Modified', accessorFn: (row) => formatUtcDateTime(row.modifiedAt) },
    actionsColumn<CertificateTemplate>((row) => (readOnly
      ? []
      : [
          { key: 'design', id: 'menuItemDesignTemplate', label: 'Design', icon: <Icon as={Palette} />, onSelect: () => { onDesign(row) } },
          { key: 'copy', id: 'menuItemCopyTemplate', label: 'Copy', icon: <Icon as={Copy} />, onSelect: () => { onOpenDialog({ kind: 'copy', source: row }) } },
          { key: 'edit', id: 'menuItemEditTemplate', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { onOpenDialog({ kind: 'edit', template: row }) } },
          { key: 'delete', id: 'menuItemDeleteTemplate', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
        ]), (row) => row.name),
  ], [readOnly, onDesign, onOpenDialog])
  //#endregion

  //#region Render
  return (
    <PrimaryCard id="cardParishTemplates" title="Parish Templates" description="The parish's own certificate designs. A copy never changes the template it was copied from.">
      <DataTable
        level="secondary"
        id="tblParishTemplates"
        columns={columns}
        data={rows}
        getRowId={(row) => intToText(row.id)}
        columnMenu={false}
        hidePrint
        emptyTitle="No Parish Templates"
        emptyDescription={readOnly ? 'The parish prints the built-in templates.' : 'Create a template blank or as a copy of another template, then design it.'}
      />
      <ConfirmDialog
        id="dlgDeleteTemplate"
        open={toDelete !== null}
        title="Delete Template"
        message={toDelete ? `${toDelete.name} Will Be Deleted. Where It Is Chosen, The Default Template Is Printed Again. This Cannot Be Undone.` : ''}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </PrimaryCard>
  )
  //#endregion
}
