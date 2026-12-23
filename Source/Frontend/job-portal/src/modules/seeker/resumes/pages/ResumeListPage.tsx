import { useMemo, useState } from 'react'
import { CircleCheck, FileDown, Pencil, Trash2, Upload } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn, type RowActionItem } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { PageHeader, PagePanel, Row, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { saveFile } from '@app/utilities/fileDownload'
import { formatFileSize } from '@app/utilities/fileSize'
import { useDeleteResume, useResumeDownload, useResumes, useSetDefaultResume } from '../hooks/useResumes'
import type { ResumeRow } from '../types/Resume.types'
import { resumeFileName, resumeTypeLabel } from '../utils/resumeUtils'
import { RESUME_FIELD_LIMITS, RESUME_HINTS } from '../validators/Resume.validator'
import { ResumeRenameModal } from './partials/ResumeRenameModal'
import { ResumeUploadModal } from './partials/ResumeUploadModal'

const PAGE_TITLE = 'My Résumés'

/**
 * My Résumés (`/resumes`, Job Seekers only): the library of up to five files (a bounded list, so the table holds it whole), with Upload, and per row
 * Download (through the API, owner only), Rename, Set As Default and Delete after a confirmation. The router's seeker guard sends a poster to the dashboard.
 */
export default function ResumeListPage() {
  //#region Hooks
  const { data, isLoading, isFetching, error, refetch } = useResumes()
  const setDefault = useSetDefaultResume()
  const remove = useDeleteResume()
  const { mutate: download } = useResumeDownload()
  //#endregion

  //#region States
  const [uploading, setUploading] = useState(false)
  const [toRename, setToRename] = useState<ResumeRow | null>(null)
  const [toDelete, setToDelete] = useState<ResumeRow | null>(null)
  const rows = data ?? []
  const full = rows.length >= RESUME_FIELD_LIMITS.countMax
  //#endregion

  //#region Handlers
  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setToDelete(null) },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<ResumeRow>[]>(() => {
    const makeDefault = (row: ResumeRow) => {
      setDefault.mutate(row.id, {
        onSuccess: (result) => { notify.result(PAGE_TITLE, result) },
        onError: (e) => { notify.failure(PAGE_TITLE, e) },
      })
    }
    const downloadFile = (row: ResumeRow) => {
      download(row.id, {
        onSuccess: (content) => { saveFile(content, resumeFileName(row)) },
        onError: (e) => { notify.failure(PAGE_TITLE, e) },
      })
    }
    const rowActions = (row: ResumeRow): RowActionItem[] => [
      { key: 'download', id: 'menuItemDownloadResume', label: 'Download', icon: <Icon as={FileDown} />, onSelect: () => { downloadFile(row) } },
      { key: 'rename', id: 'menuItemRenameResume', label: 'Rename', icon: <Icon as={Pencil} />, onSelect: () => { setToRename(row) } },
      ...(row.isDefault ? [] : [{ key: 'default', id: 'menuItemSetDefaultResume', label: 'Set As Default', icon: <Icon as={CircleCheck} />, disabled: setDefault.isPending, onSelect: () => { makeDefault(row) } }]),
      { key: 'delete', id: 'menuItemDeleteResume', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
    ]
    return [
      {
        id: 'name',
        header: 'Name',
        accessorKey: 'name',
        cell: ({ row }) => (
          <Row gap={2} wrap>
            <Text weight="medium" breakWords>{row.original.name}</Text>
            {row.original.isDefault ? <Badge tone="success" dot>Default</Badge> : null}
          </Row>
        ),
      },
      { id: 'fileType', header: 'Type', accessorFn: (row) => resumeTypeLabel(row) },
      { id: 'sizeBytes', header: 'Size', accessorFn: (row) => formatFileSize(row.sizeBytes) },
      { id: 'uploadedAt', header: 'Uploaded', accessorFn: (row) => formatUtcDateTime(row.uploadedAt) },
      actionsColumn<ResumeRow>(rowActions, (row) => row.name),
    ]
  }, [setDefault, download])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={<Button id="btnUploadResume" startIcon={<Icon as={Upload} />} disabled={full || isLoading} onClick={() => { setUploading(true) }}>Upload Résumé</Button>}
      />
      <PagePanel>
        <Alert tone="info">{full ? RESUME_HINTS.full : RESUME_HINTS.library}</Alert>
        <DataTable
          level="secondary"
          id="tblResumes"
          columns={columns}
          data={rows}
          getRowId={(row) => String(row.id)}
          loading={isLoading || isFetching}
          error={error ? errorMessage(error) : null}
          onRetry={() => { void refetch() }}
          searchable={false}
          hideSinglePagePager
          hidePrint
          columnMenu={false}
          emptyTitle="No Résumés Yet"
          emptyDescription="Upload a PDF, DOC or DOCX file to apply with it."
        />
      </PagePanel>
      <ResumeUploadModal open={uploading} pageTitle={PAGE_TITLE} onClose={() => { setUploading(false) }} />
      <ResumeRenameModal resume={toRename} pageTitle={PAGE_TITLE} onClose={() => { setToRename(null) }} />
      <ConfirmDialog
        id="dlgDeleteResume"
        open={toDelete !== null}
        title="Delete Résumé"
        message={toDelete?.isDefault ? 'Are you sure to delete this résumé? Your newest remaining résumé becomes the default. This cannot be undone.' : 'Are you sure to delete this résumé? This cannot be undone.'}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </Stack>
  )
  //#endregion
}
