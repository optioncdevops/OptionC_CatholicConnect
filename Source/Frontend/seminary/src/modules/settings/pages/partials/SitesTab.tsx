import { useEffect, useMemo, useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import type { ColumnDef } from '@tanstack/react-table'
import { Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Form, FormGrid, FormMultiSelect, FormRequiredNote, FormSelect, FormSpan, FormSwitch, FormTextField } from '@app/components/formControls'
import { Row, Stack, Text } from '@app/components/layout'
import { Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { useSettingsChange, useSettingsSponsors } from '../../hooks/useSettings'
import { settingsService } from '../../services/settingsService'
import type { InternshipSite, SiteValues } from '../../types/Settings.types'
import { SITE_TYPE_OPTIONS, toSite, toSiteValues } from '../../utils/settingsUtils'
import { SETTINGS_FIELD_LIMITS, siteSchema } from '../../validators/Settings.validator'
import { SettingsFormModal } from './SettingsFormModal'

const TITLE = 'Internship Sites'

/** The places seminarians serve (parish, hospital, school, prison), with the supervisor and the sponsors who approved the site. */
export function SitesTab({ rows }: { rows: InternshipSite[] }) {
  //#region Hooks
  const { data: sponsors = [] } = useSettingsSponsors()
  const save = useSettingsChange((row: InternshipSite) => settingsService.saveSite(row))
  const remove = useSettingsChange((id: number) => settingsService.deleteSite(id))
  //#endregion

  //#region States
  const [editing, setEditing] = useState<InternshipSite | null>(null)
  const [open, setOpen] = useState(false)
  const [toDelete, setToDelete] = useState<InternshipSite | null>(null)
  //#endregion

  //#region Form
  const { control, handleSubmit, reset } = useForm<SiteValues>({ resolver: zodResolver(siteSchema), mode: 'onBlur', defaultValues: toSiteValues(null) })
  //#endregion

  //#region Effects
  useEffect(() => { if (open) reset(toSiteValues(editing)) }, [open, editing, reset])
  //#endregion

  //#region Handlers
  const submit = handleSubmit((values) => {
    save.mutate(toSite(editing, values, toPositiveInt), {
      onSuccess: (result) => { notify.result(TITLE, result); setOpen(false) },
      onError: (e) => { notify.failure(TITLE, e) },
    })
  }, (errors) => { notify.error(TITLE, collectFieldErrorMessages(errors)) })

  const handleDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => { notify.result(TITLE, result); setToDelete(null) },
      onError: (e) => { notify.failure(TITLE, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<InternshipSite>[]>(() => [
    { id: 'name', header: 'Site', accessorKey: 'name', cell: ({ row }) => <Stack gap={0}><Text weight="semibold">{row.original.name}</Text><Text size="xs" tone="muted">{row.original.address}</Text></Stack> },
    { id: 'type', header: 'Type', accessorKey: 'type', cell: ({ row }) => <Badge tone="primary">{row.original.type}</Badge> },
    { id: 'supervisor', header: 'Supervisor', accessorKey: 'supervisorName', cell: ({ row }) => <Stack gap={0}><Text>{row.original.supervisorName}</Text><Text size="xs" tone="muted">{row.original.supervisorEmail} · {row.original.supervisorPhone}</Text></Stack> },
    { id: 'parishPortal', header: 'Uses Parish Portal', accessorFn: (row) => (row.usesParishPortal ? 'Yes' : 'No'), cell: ({ row }) => <Badge tone={row.original.usesParishPortal ? 'success' : 'neutral'}>{row.original.usesParishPortal ? 'Yes' : 'No'}</Badge> },
    {
      id: 'approved',
      header: 'Sponsor-Approved For',
      accessorFn: (row) => row.approvedForSponsorIds.length,
      cell: ({ row }) => <Row gap={1} wrap>{row.original.approvedForSponsorIds.map((id) => <Badge key={id}>{sponsors.find((sponsor) => sponsor.value === String(id))?.label ?? String(id)}</Badge>)}</Row>,
    },
    actionsColumn<InternshipSite>((site) => [
      { key: 'edit', id: 'menuItemEditSite', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setEditing(site); setOpen(true) } },
      { key: 'delete', id: 'menuItemDeleteSite', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger', onSelect: () => { setToDelete(site) } },
    ], (site) => site.name),
  ], [sponsors])
  //#endregion

  //#region Render
  return (
    <>
      <DataTable
        id="tblSites"
        columns={columns}
        data={rows}
        getRowId={(row) => String(row.id)}
        columnMenu={false}
        toolbarActions={<Row><Button id="btnAddSite" size="sm" startIcon={<Icon as={Plus} />} onClick={() => { setEditing(null); setOpen(true) }}>Add Site</Button></Row>}
        emptyTitle="No Internship Sites"
      />
      <SettingsFormModal id="dlgSite" formId="formSite" open={open} title={editing ? 'Edit Internship Site' : 'Add Internship Site'} saving={save.isPending} placement="right" onClose={() => { setOpen(false) }}>
        <Form id="formSite" onSubmit={(e) => { void submit(e) }}>
          <FormRequiredNote placement="inline" />
          <FormGrid cols={2}>
            <FormTextField control={control} id="txtSiteName" name="name" label="Site Name" placeholder="Enter site name" maxLength={SETTINGS_FIELD_LIMITS.name} autoFocus required />
            <FormSelect control={control} id="ddlSiteType" name="type" label="Site Type" placeholder="Select site type" options={SITE_TYPE_OPTIONS} searchable={false} required />
            <FormSpan>
              <FormTextField control={control} id="txtSiteAddress" name="address" label="Address" placeholder="Enter address" maxLength={SETTINGS_FIELD_LIMITS.address} required />
            </FormSpan>
            <FormTextField control={control} id="txtSupervisorName" name="supervisorName" label="Supervisor Name" placeholder="Enter supervisor name" maxLength={SETTINGS_FIELD_LIMITS.name} required />
            <FormTextField control={control} id="txtSupervisorEmail" name="supervisorEmail" label="Supervisor Email" type="email" placeholder="Enter supervisor email" maxLength={SETTINGS_FIELD_LIMITS.email} />
            <FormTextField control={control} id="txtSupervisorPhone" name="supervisorPhone" label="Supervisor Phone" type="tel" inputFormat="phone" placeholder="Enter supervisor phone" />
            <FormSwitch control={control} id="chkUsesParishPortal" name="usesParishPortal" label="Uses Parish Portal" description="The supervisor evaluates the intern in the Parish Portal." fieldAligned />
            <FormSpan>
              <FormMultiSelect control={control} id="ddlApprovedSponsors" name="approvedForSponsorIds" label="Sponsor-Approved For" placeholder="Select sponsors" options={sponsors} />
            </FormSpan>
          </FormGrid>
        </Form>
      </SettingsFormModal>
      <ConfirmDialog id="dlgDeleteSite" open={toDelete !== null} title="Delete Internship Site" message={`Delete ${toDelete?.name ?? 'this site'}?`} confirmLabel="Delete" tone="danger" loading={remove.isPending} onConfirm={handleDelete} onCancel={() => { setToDelete(null) }} />
    </>
  )
  //#endregion
}
